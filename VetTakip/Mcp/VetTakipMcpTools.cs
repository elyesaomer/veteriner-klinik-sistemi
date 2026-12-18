using System.ComponentModel;
using System.Globalization;
using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.Json;
using ModelContextProtocol.Server;
using VetTakip.Dtos;
using VetTakip.Services;

namespace VetTakip.Mcp;

/// <summary>
/// Yapay zeka asistanlarinin (Claude Desktop, VS Code, MCP Inspector vb.) cagirabilecegi MCP araclari.
/// Tum araclar MVC sayfalari ve REST API ile ayni ortak servis katmanini (IRandevuServisi, IRaporVeSorguServisi) kullanir.
/// /mcp ucu Bearer token ile korunur ve kullaniciya ozel veriler yalnizca giris yapan kullaniciya ait kayitlarla sinirlidir.
/// </summary>
[McpServerToolType]
public class VetTakipMcpTools
{
    // Turkce karakterlerin (c, g, i, o, s, u) JSON icinde \u015f yerine duzgun okunmasi icin ayar.
    private static readonly JsonSerializerOptions JsonAyarlari = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    private readonly IRandevuServisi _randevuServisi;
    private readonly IRaporVeSorguServisi _sorguServisi;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public VetTakipMcpTools(
        IRandevuServisi randevuServisi,
        IRaporVeSorguServisi sorguServisi,
        IHttpContextAccessor httpContextAccessor)
    {
        _randevuServisi = randevuServisi;
        _sorguServisi = sorguServisi;
        _httpContextAccessor = httpContextAccessor;
    }

    private string? AktifKullaniciId()
    {
        return _httpContextAccessor.HttpContext?.User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    /// <summary>
    /// Arac 1 (Okuma): Secilen hizmet ve tarih icin bos olan veteriner hekim ve saatleri listeler.
    /// </summary>
    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirli bir hizmet ve tarih (YYYY-AA-GG) için kliniğimizde boş olan veteriner hekim ve saat aralıklarını listeler.")]
    public async Task<string> UygunSaatler(
        [Description("Hizmet ID numarası (örneğin 1: Genel Muayene, 2: Aşı Uygulaması).")] int hizmetId,
        [Description("Randevu tarihi, YYYY-AA-GG biçiminde (örneğin 2026-12-21).")] string tarih)
    {
        if (string.IsNullOrEmpty(AktifKullaniciId()))
        {
            return Json(new { basarili = false, mesaj = "Yetkilendirme gerekli." });
        }

        if (!DateTime.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
        {
            return Json(new { basarili = false, mesaj = "Tarih biçimi geçersiz. Lütfen YYYY-AA-GG şeklinde girin (örnek: 2026-12-21)." });
        }

        var hizmetler = await _sorguServisi.AktifHizmetleriGetirAsync();
        var hizmet = hizmetler.FirstOrDefault(h => h.Id == hizmetId);
        if (hizmet == null)
        {
            return Json(new
            {
                basarili = false,
                mesaj = $"ID={hizmetId} ile aktif bir hizmet bulunamadı.",
                aktifHizmetler = hizmetler.Select(h => new { h.Id, h.Ad, h.SureDakika, h.Ucret })
            });
        }

        var uygunSaatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, secilenTarih);

        return Json(new
        {
            basarili = true,
            tarih = secilenTarih.ToString("yyyy-MM-dd"),
            gun = GunYardimcisi.TurkceGunAdi(secilenTarih.DayOfWeek),
            hizmet = new { hizmet.Id, hizmet.Ad, hizmet.SureDakika, hizmet.Ucret },
            toplamBosSlot = uygunSaatler.Count,
            uygunSaatler
        });
    }

    /// <summary>
    /// Arac 2 (Okuma - Kullaniciya Ozel): Yalnizca oturum acan kullanicinin kendi evcil hayvaninin asi takvimini doner.
    /// </summary>
    [McpServerTool(Name = "asi_takvimi")]
    [Description("Yalnızca sizin hesabınıza kayıtlı olan bir evcil hayvanın geçmiş aşılarını ve yaklaşan bir sonraki doz tarihlerini döner.")]
    public async Task<string> AsiTakvimi(
        [Description("Evcil hayvanınızın adı (örneğin Pamuk).")] string hayvanAdi)
    {
        var kullaniciId = AktifKullaniciId();
        if (string.IsNullOrEmpty(kullaniciId))
        {
            return Json(new { basarili = false, mesaj = "Yetkilendirme gerekli." });
        }

        // Ortak servis yalnizca SahipId == kullaniciId olan hayvanlar icinde arama yapar.
        var sonuc = await _sorguServisi.HayvanAsiTakvimiByAdAsync(hayvanAdi, kullaniciId);
        if (!sonuc.Basarili)
        {
            return Json(new { basarili = false, mesaj = sonuc.Mesaj });
        }

        return Json(new
        {
            basarili = true,
            asiTakvimi = sonuc.Veri
        });
    }

    /// <summary>
    /// Arac 3 (Veri Yazan Arac): Kullanicinin kendi evcil hayvani icin "Bekliyor" durumunda randevu olusturur;
    /// cakisma veya musaitlik hatasi varsa ayrintili nedenini aciklar.
    /// </summary>
    [McpServerTool(Name = "randevu_olustur")]
    [Description("Hesabınıza kayıtlı evcil hayvanınız için 'Bekliyor' durumunda yeni bir randevu oluşturur. Saat çakışması veya müsaitlik sorunu varsa nedenini açıklar.")]
    public async Task<string> RandevuOlustur(
        [Description("Evcil hayvanınızın adı (örneğin Pamuk).")] string hayvanAdi,
        [Description("Hizmet ID numarası (örneğin 1: Genel Muayene).")] int hizmetId,
        [Description("Veteriner hekim ID numarası (örneğin 1: Elif Çelik).")] int veterinerId,
        [Description("Randevu tarihi, YYYY-AA-GG biçiminde (örneğin 2026-12-21).")] string tarih,
        [Description("Randevu başlangıç saati, SS:DD biçiminde (örneğin 12:00).")] string saat,
        [Description("İsteğe bağlı kısa şikâyet veya not.")] string? sikayetNotu = null)
    {
        var kullaniciId = AktifKullaniciId();
        if (string.IsNullOrEmpty(kullaniciId))
        {
            return Json(new { basarili = false, mesaj = "Yetkilendirme gerekli." });
        }

        if (!DateTime.TryParseExact(tarih?.Trim(), "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var secilenTarih))
        {
            return Json(new { basarili = false, mesaj = "Tarih biçimi geçersiz. Lütfen YYYY-AA-GG şeklinde girin (örnek: 2026-12-21)." });
        }

        if (!TimeSpan.TryParseExact(saat?.Trim(), @"hh\:mm", CultureInfo.InvariantCulture, out var secilenSaat)
            || secilenSaat < TimeSpan.Zero || secilenSaat >= TimeSpan.FromHours(24))
        {
            return Json(new { basarili = false, mesaj = "Saat biçimi geçersiz. Lütfen SS:DD şeklinde girin (örnek: 14:30)." });
        }

        // Yalnizca anahtarin sahibi olan kullanicinin kendi hayvanlari icinde eslestir.
        var hayvanlar = await _sorguServisi.KullanicininHayvanlariniGetirAsync(kullaniciId);
        var hayvan = hayvanlar.FirstOrDefault(h => h.Ad.Equals(hayvanAdi?.Trim(), StringComparison.CurrentCultureIgnoreCase));
        if (hayvan == null)
        {
            var listeMetni = hayvanlar.Count > 0
                ? $" Kayıtlı hayvanlarınız: {string.Join(", ", hayvanlar.Select(h => h.Ad))}."
                : " Hesabınızda henüz kayıtlı evcil hayvan bulunmuyor.";
            return Json(new { basarili = false, mesaj = $"'{hayvanAdi}' adında bir evcil hayvanınız bulunamadı.{listeMetni}" });
        }

        var istek = new RandevuOlusturIstekDto
        {
            EvcilHayvanId = hayvan.Id,
            HizmetId = hizmetId,
            VeterinerId = veterinerId,
            BaslangicZamani = secilenTarih.Date.Add(secilenSaat),
            SikayetNotu = sikayetNotu
        };

        // MVC ve REST API ile birebir ayni servis katmani cagrilir (adminMi: false -> daima sadece kendi hayvani).
        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, kullaniciId, adminMi: false);
        if (!sonuc.Basarili)
        {
            return Json(new
            {
                basarili = false,
                durumKodu = sonuc.HttpDurumKodu,
                neden = sonuc.Mesaj
            });
        }

        return Json(new
        {
            basarili = true,
            mesaj = sonuc.Mesaj,
            randevu = sonuc.Veri
        });
    }

    /// <summary>
    /// Arac 4 (Yardimci Okuma): Kullanicinin kendi hayvanlarini, aktif hizmetleri ve veteriner ID'lerini listeler.
    /// </summary>
    [McpServerTool(Name = "hayvanlarim_ve_hizmetler")]
    [Description("Yalnızca sizin hesabınıza kayıtlı evcil hayvanları, kliniğin aktif hizmetlerini ve veteriner hekim ID'lerini listeler.")]
    public async Task<string> HayvanlarimVeHizmetler()
    {
        var kullaniciId = AktifKullaniciId();
        if (string.IsNullOrEmpty(kullaniciId))
        {
            return Json(new { basarili = false, mesaj = "Yetkilendirme gerekli." });
        }

        var hayvanlar = await _sorguServisi.KullanicininHayvanlariniGetirAsync(kullaniciId);
        var hizmetler = await _sorguServisi.AktifHizmetleriGetirAsync();
        var veterinerler = await _sorguServisi.VeterinerleriGetirAsync();

        return Json(new
        {
            basarili = true,
            evcilHayvanlarim = hayvanlar.Select(h => new
            {
                h.Id,
                h.Ad,
                h.Tur,
                h.Irk,
                dogumTarihi = h.DogumTarihi.ToString("yyyy-MM-dd"),
                h.Kilo
            }),
            hizmetler,
            veterinerler = veterinerler.Select(v => new
            {
                v.Id,
                v.AdSoyad,
                v.UzmanlikAlani,
                v.Hizmetler
            })
        });
    }

    private static string Json(object veri) => JsonSerializer.Serialize(veri, JsonAyarlari);
}
