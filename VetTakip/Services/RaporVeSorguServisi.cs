using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Dtos;
using VetTakip.Models;

namespace VetTakip.Services;

/// <summary>
/// Veteriner listeleme, asi takvimi ve hizmet bazli ciro raporunu LINQ sorgulariyla DTO olarak uretir.
/// </summary>
public class RaporVeSorguServisi : IRaporVeSorguServisi
{
    private readonly AppDbContext _db;

    public RaporVeSorguServisi(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<HizmetDto>> AktifHizmetleriGetirAsync()
    {
        return await _db.Hizmetler
            .AsNoTracking()
            .Where(h => h.AktifMi)
            .OrderBy(h => h.Ad)
            .Select(h => new HizmetDto
            {
                Id = h.Id,
                Ad = h.Ad,
                Aciklama = h.Aciklama,
                SureDakika = h.SureDakika,
                Ucret = h.Ucret,
                AktifMi = h.AktifMi
            })
            .ToListAsync();
    }

    public async Task<IReadOnlyList<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null)
    {
        var sorgu = _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .Where(v => v.AktifMi);

        if (hizmetId.HasValue)
        {
            sorgu = sorgu.Where(v => v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId.Value));
        }

        var liste = await sorgu.OrderBy(v => v.AdSoyad).ToListAsync();

        // SQLite'in LOWER() fonksiyonu Turkce karakterlerde (İ/ı/Ş/Ğ) tutarsiz olabildigi icin metin filtresi bellek icinde uygulanir.
        if (!string.IsNullOrWhiteSpace(uzmanlik))
        {
            var aranan = uzmanlik.Trim();
            liste = liste
                .Where(v => v.UzmanlikAlani.Contains(aranan, StringComparison.CurrentCultureIgnoreCase))
                .ToList();
        }

        return liste.Select(v => new VeterinerDto
        {
            Id = v.Id,
            AdSoyad = v.AdSoyad,
            UzmanlikAlani = v.UzmanlikAlani,
            Telefon = v.Telefon,
            Biyografi = v.Biyografi,
            AktifMi = v.AktifMi,
            Hizmetler = v.VeterinerHizmetler
                .Where(vh => vh.Hizmet != null && vh.Hizmet.AktifMi)
                .Select(vh => vh.Hizmet!.Ad)
                .OrderBy(ad => ad)
                .ToList(),
            Musaitlikler = v.Musaitlikler
                .OrderBy(m => GunYardimcisi.GunSirasi(m.Gun))
                .ThenBy(m => m.BaslangicSaati)
                .Select(m => new MusaitlikDto
                {
                    Id = m.Id,
                    Gun = m.Gun,
                    GunAdi = GunYardimcisi.TurkceGunAdi(m.Gun),
                    BaslangicSaati = m.BaslangicSaati.ToString(@"hh\:mm"),
                    BitisSaati = m.BitisSaati.ToString(@"hh\:mm")
                })
                .ToList()
        }).ToList();
    }

    public async Task<IslemSonucu<HayvanAsiTakvimiDto>> HayvanAsiTakvimiByIdAsync(
        int evcilHayvanId,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .FirstOrDefaultAsync(e => e.Id == evcilHayvanId);

        if (hayvan == null)
        {
            return IslemSonucu<HayvanAsiTakvimiDto>.Hata("Evcil hayvan bulunamadı.", StatusCodes.Status404NotFound);
        }

        // IDOR kontrolu: Uye yalnizca kendi hayvaninin asi gecmisini gorebilir.
        if (!adminMi && !veterinerMi && hayvan.SahipId != kullaniciId)
        {
            return IslemSonucu<HayvanAsiTakvimiDto>.Hata("Başka bir üyenin hayvanına ait aşı bilgilerini görüntüleyemezsiniz.", StatusCodes.Status403Forbidden);
        }

        return IslemSonucu<HayvanAsiTakvimiDto>.Tamam(AsiTakvimiOlustur(hayvan));
    }

    public async Task<IslemSonucu<HayvanAsiTakvimiDto>> HayvanAsiTakvimiByAdAsync(string hayvanAdi, string kullaniciId)
    {
        if (string.IsNullOrWhiteSpace(hayvanAdi))
        {
            return IslemSonucu<HayvanAsiTakvimiDto>.Hata("Lütfen bir evcil hayvan adı belirtin.", StatusCodes.Status400BadRequest);
        }

        // MCP guvenligi: Her zaman yalnizca oturum acan kullanicinin kendi hayvanlari icinde arama yapilir.
        var kullanicininHayvanlari = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.AsiKayitlari)
            .Where(e => e.SahipId == kullaniciId)
            .ToListAsync();

        var aranan = hayvanAdi.Trim();
        var hayvan = kullanicininHayvanlari
            .FirstOrDefault(e => e.Ad.Equals(aranan, StringComparison.CurrentCultureIgnoreCase));

        if (hayvan == null)
        {
            var mevcutIsimler = kullanicininHayvanlari.Count > 0
                ? $" Kayıtlı hayvanlarınız: {string.Join(", ", kullanicininHayvanlari.Select(h => h.Ad))}."
                : " Hesabınızda henüz kayıtlı evcil hayvan bulunmuyor.";

            return IslemSonucu<HayvanAsiTakvimiDto>.Hata(
                $"'{aranan}' adında bir evcil hayvanınız bulunamadı.{mevcutIsimler}",
                StatusCodes.Status404NotFound);
        }

        return IslemSonucu<HayvanAsiTakvimiDto>.Tamam(AsiTakvimiOlustur(hayvan));
    }

    public async Task<IReadOnlyList<EvcilHayvan>> KullanicininHayvanlariniGetirAsync(string kullaniciId)
    {
        return await _db.EvcilHayvanlar
            .AsNoTracking()
            .Where(e => e.SahipId == kullaniciId)
            .OrderBy(e => e.Ad)
            .ToListAsync();
    }

    public async Task<CiroRaporOzetDto> HizmetCiroRaporuGetirAsync()
    {
        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .Select(h => new { h.Id, h.Ad })
            .ToListAsync();

        // SQLite, SQL tarafinda decimal Sum desteklemedigi icin sadece gerekli 3 alani cekip LINQ ile grupluyoruz.
        var randevular = await _db.Randevular
            .AsNoTracking()
            .Select(r => new { r.HizmetId, r.Durum, r.Ucret })
            .ToListAsync();

        var satirlar = hizmetler.Select(h =>
        {
            var gr = randevular.Where(r => r.HizmetId == h.Id).ToList();
            return new HizmetRaporDto
            {
                HizmetId = h.Id,
                HizmetAdi = h.Ad,
                ToplamRandevuSayisi = gr.Count,
                BekleyenSayisi = gr.Count(r => r.Durum == RandevuDurumu.Bekliyor),
                OnaylananSayisi = gr.Count(r => r.Durum == RandevuDurumu.Onaylandi),
                TamamlananSayisi = gr.Count(r => r.Durum == RandevuDurumu.Tamamlandi),
                ReddedilenSayisi = gr.Count(r => r.Durum == RandevuDurumu.Reddedildi),
                GerceklesenCiro = gr.Where(r => r.Durum == RandevuDurumu.Tamamlandi).Sum(r => r.Ucret),
                OnayliVeTamamlananCiro = gr
                    .Where(r => r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi)
                    .Sum(r => r.Ucret)
            };
        }).ToList();

        return new CiroRaporOzetDto
        {
            GenelRandevuSayisi = satirlar.Sum(s => s.ToplamRandevuSayisi),
            GenelGerceklesenCiro = satirlar.Sum(s => s.GerceklesenCiro),
            GenelOnayliVeTamamlananCiro = satirlar.Sum(s => s.OnayliVeTamamlananCiro),
            Hizmetler = satirlar
        };
    }

    private static HayvanAsiTakvimiDto AsiTakvimiOlustur(EvcilHayvan hayvan)
    {
        var bugun = DateTime.Today;

        var gecmis = hayvan.AsiKayitlari
            .OrderByDescending(a => a.YapildigiTarih)
            .Select(a => AsiDtoyaCevir(a, bugun))
            .ToList();

        var yaklasan = hayvan.AsiKayitlari
            .Where(a => a.SonrakiDozTarihi.HasValue)
            .OrderBy(a => a.SonrakiDozTarihi!.Value)
            .Select(a => AsiDtoyaCevir(a, bugun))
            .ToList();

        return new HayvanAsiTakvimiDto
        {
            EvcilHayvanId = hayvan.Id,
            HayvanAdi = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            GecmisAsilar = gecmis,
            YaklasanAsilar = yaklasan
        };
    }

    private static AsiKaydiDto AsiDtoyaCevir(AsiKaydi a, DateTime bugun) => new()
    {
        Id = a.Id,
        AsiAdi = a.AsiAdi,
        YapildigiTarih = a.YapildigiTarih.ToString("yyyy-MM-dd"),
        SonrakiDozTarihi = a.SonrakiDozTarihi?.ToString("yyyy-MM-dd"),
        // 30 gun icinde dozu gelecek asilar "yaklasan" olarak isaretlenir.
        YaklasanMi = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date >= bugun && a.SonrakiDozTarihi.Value.Date <= bugun.AddDays(30),
        GecikmisMi = a.SonrakiDozTarihi.HasValue && a.SonrakiDozTarihi.Value.Date < bugun,
        Not = a.Not
    };
}
