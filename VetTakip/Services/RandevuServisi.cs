using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Dtos;
using VetTakip.Models;

namespace VetTakip.Services;

/// <summary>
/// Randevu olusturma, guncelleme, onay/red, muayene notu ve musaitlik/cakisma kontrollerini tek merkezde yonetir.
/// MVC, REST API ve MCP araclari dogrudan bu servisi cagirir.
/// </summary>
public class RandevuServisi : IRandevuServisi
{
    // Listelenen onerilen saat dilimleri 30'ar dakika arayla uretilir (ornegin 09:00, 09:30, 10:00).
    // Cakisma kontrolu ise secilen hizmetin gercek suresine (20, 30, 45, 60, 90 dk vb.) gore dakika bazinda yapilir.
    private const int SlotAdimiDakika = 30;
    private const int MaxMuayeneNotuUzunlugu = 1000;

    // Ayni anda gelen iki istegin ayni bos saati cifte rezerve etmesini (race condition) onlemek icin kilit.
    private static readonly SemaphoreSlim RandevuKilidi = new(1, 1);

    private readonly AppDbContext _db;

    public RandevuServisi(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? haricRandevuId = null)
    {
        var gunTarihi = tarih.Date;
        if (gunTarihi < DateTime.Today)
        {
            return Array.Empty<UygunSaatDto>();
        }

        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == hizmetId && h.AktifMi);

        if (hizmet == null)
        {
            return Array.Empty<UygunSaatDto>();
        }

        var klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        var gun = gunTarihi.DayOfWeek;

        // Sadece aktif, bu hizmeti verebilen ve o gun musaitlik tanimli veterinerleri getir.
        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.AktifMi && v.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmetId))
            .Include(v => v.Musaitlikler.Where(m => m.Gun == gun))
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();

        var gunSonu = gunTarihi.AddDays(1);

        // O gundeki reddedilmemis (yani hala yer tutan) tum randevulari tek sorguda cek.
        var mevcutRandevular = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.BaslangicZamani >= gunTarihi
                     && r.BaslangicZamani < gunSonu
                     && r.Durum != RandevuDurumu.Reddedildi
                     && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .Select(r => new { r.VeterinerId, r.BaslangicZamani, r.SureDakika })
            .ToListAsync();

        var simdi = DateTime.Now;
        var sonuc = new List<UygunSaatDto>();

        foreach (var vet in veterinerler)
        {
            var vetRandevulari = mevcutRandevular
                .Where(r => r.VeterinerId == vet.Id)
                .Select(r => (Baslangic: r.BaslangicZamani, Bitis: r.BaslangicZamani.AddMinutes(r.SureDakika)))
                .ToList();

            foreach (var musaitlik in vet.Musaitlikler.OrderBy(m => m.BaslangicSaati))
            {
                // Hem hekimin musaitlik saatini hem de klinigin acilis/kapanis saatini birlikte uygula.
                var pencereBaslangic = klinik != null && klinik.AcilisSaati > musaitlik.BaslangicSaati
                    ? klinik.AcilisSaati
                    : musaitlik.BaslangicSaati;

                var pencereBitis = klinik != null && klinik.KapanisSaati < musaitlik.BitisSaati
                    ? klinik.KapanisSaati
                    : musaitlik.BitisSaati;

                for (var saat = pencereBaslangic; saat.Add(TimeSpan.FromMinutes(hizmet.SureDakika)) <= pencereBitis; saat = saat.Add(TimeSpan.FromMinutes(SlotAdimiDakika)))
                {
                    var adayBaslangic = gunTarihi.Add(saat);
                    var adayBitis = adayBaslangic.AddMinutes(hizmet.SureDakika);

                    // Bugun icin gecmis saatleri listeleme.
                    if (adayBaslangic <= simdi)
                    {
                        continue;
                    }

                    // Cakisma formulu: yeni baslangic < mevcut bitis VE mevcut baslangic < yeni bitis.
                    var cakisiyor = vetRandevulari.Any(r => AralikCakisiyorMu(adayBaslangic, adayBitis, r.Baslangic, r.Bitis));
                    if (!cakisiyor)
                    {
                        sonuc.Add(new UygunSaatDto
                        {
                            VeterinerId = vet.Id,
                            VeterinerAdSoyad = vet.AdSoyad,
                            UzmanlikAlani = vet.UzmanlikAlani,
                            BaslangicSaati = saat.ToString(@"hh\:mm"),
                            BitisSaati = adayBitis.TimeOfDay.ToString(@"hh\:mm"),
                            BaslangicZamani = adayBaslangic
                        });
                    }
                }
            }
        }

        return sonuc
            .OrderBy(s => s.BaslangicZamani)
            .ThenBy(s => s.VeterinerAdSoyad)
            .ToList();
    }

    public async Task<IReadOnlyList<UygunVeterinerDto>> UygunVeterinerleriGetirAsync(int hizmetId, DateTime tarih)
    {
        var uygunSaatler = await UygunSaatleriGetirAsync(hizmetId, tarih);

        return uygunSaatler
            .GroupBy(s => new { s.VeterinerId, s.VeterinerAdSoyad, s.UzmanlikAlani })
            .Select(g => new UygunVeterinerDto
            {
                VeterinerId = g.Key.VeterinerId,
                AdSoyad = g.Key.VeterinerAdSoyad,
                UzmanlikAlani = g.Key.UzmanlikAlani,
                BosSaatler = g.OrderBy(x => x.BaslangicZamani).Select(x => x.BaslangicSaati).ToList()
            })
            .OrderBy(v => v.AdSoyad)
            .ToList();
    }

    public async Task<IslemSonucu<RandevuDto>> RandevuOlusturAsync(RandevuOlusturIstekDto istek, string kullaniciId, bool adminMi)
    {
        await RandevuKilidi.WaitAsync();
        try
        {
            var dogrulama = await RandevuKurallariniDogrulaAsync(istek, kullaniciId, adminMi, haricRandevuId: null);
            if (!dogrulama.Basarili)
            {
                return IslemSonucu<RandevuDto>.Hata(dogrulama.Mesaj, dogrulama.HttpDurumKodu);
            }

            var (hizmet, temizBaslangic) = dogrulama.Veri;

            var yeniRandevu = new Randevu
            {
                EvcilHayvanId = istek.EvcilHayvanId,
                VeterinerId = istek.VeterinerId,
                HizmetId = istek.HizmetId,
                BaslangicZamani = temizBaslangic,
                // Randevu anindaki sure ve ucreti sabitle (sonradan hizmete zam gelirse eski kayit degismesin).
                SureDakika = hizmet.SureDakika,
                Ucret = hizmet.Ucret,
                // Odev kurali: her yeni randevu "Bekliyor" durumunda olusur.
                Durum = RandevuDurumu.Bekliyor,
                SikayetNotu = istek.SikayetNotu?.Trim(),
                OlusturmaTarihi = DateTime.Now
            };

            _db.Randevular.Add(yeniRandevu);
            await _db.SaveChangesAsync();

            var kayit = await RandevuyuIliskileriyleGetirAsync(yeniRandevu.Id);
            return IslemSonucu<RandevuDto>.Tamam(
                DtoyaCevir(kayit!),
                "Randevunuz 'Bekliyor' durumunda oluşturuldu. Veteriner veya yönetici onayından sonra kesinleşecektir.",
                StatusCodes.Status201Created);
        }
        finally
        {
            RandevuKilidi.Release();
        }
    }

    public async Task<IslemSonucu<RandevuDto>> RandevuGuncelleAsync(int randevuId, RandevuOlusturIstekDto istek, string kullaniciId, bool adminMi)
    {
        await RandevuKilidi.WaitAsync();
        try
        {
            var randevu = await _db.Randevular
                .Include(r => r.EvcilHayvan)
                .FirstOrDefaultAsync(r => r.Id == randevuId);

            if (randevu == null)
            {
                return IslemSonucu<RandevuDto>.Hata("Randevu bulunamadı.", StatusCodes.Status404NotFound);
            }

            // IDOR kontrolu: Admin degilse sadece kendi hayvaninin randevusunu guncelleyebilir.
            if (!adminMi && randevu.EvcilHayvan?.SahipId != kullaniciId)
            {
                return IslemSonucu<RandevuDto>.Hata("Bu randevuyu güncelleme yetkiniz yok.", StatusCodes.Status403Forbidden);
            }

            if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.Reddedildi)
            {
                return IslemSonucu<RandevuDto>.Hata("Tamamlanan veya reddedilen randevular düzenlenemez.", StatusCodes.Status400BadRequest);
            }

            if (!adminMi && randevu.Durum != RandevuDurumu.Bekliyor)
            {
                return IslemSonucu<RandevuDto>.Hata("Onaylanmış randevuları doğrudan değiştiremezsiniz; lütfen klinik ile iletişime geçin.", StatusCodes.Status400BadRequest);
            }

            // Cakisma kontrolunde randevunun kendisini haric tutuyoruz (aksi halde kendi saatiyle cakisirdi).
            var dogrulama = await RandevuKurallariniDogrulaAsync(istek, kullaniciId, adminMi, haricRandevuId: randevuId);
            if (!dogrulama.Basarili)
            {
                return IslemSonucu<RandevuDto>.Hata(dogrulama.Mesaj, dogrulama.HttpDurumKodu);
            }

            var (hizmet, temizBaslangic) = dogrulama.Veri;

            // Hizmet degismediyse randevu anindaki sabitlenmis sure ve ucret korunur; degistiyse yeni hizmetinki alinir.
            if (randevu.HizmetId != istek.HizmetId)
            {
                randevu.SureDakika = hizmet.SureDakika;
                randevu.Ucret = hizmet.Ucret;
            }

            randevu.EvcilHayvanId = istek.EvcilHayvanId;
            randevu.VeterinerId = istek.VeterinerId;
            randevu.HizmetId = istek.HizmetId;
            randevu.BaslangicZamani = temizBaslangic;
            randevu.SikayetNotu = istek.SikayetNotu?.Trim();

            await _db.SaveChangesAsync();

            var guncel = await RandevuyuIliskileriyleGetirAsync(randevu.Id);
            return IslemSonucu<RandevuDto>.Tamam(DtoyaCevir(guncel!), "Randevu başarıyla güncellendi.");
        }
        finally
        {
            RandevuKilidi.Release();
        }
    }

    public async Task<IslemSonucu<RandevuDto>> DurumDegistirAsync(
        int randevuId,
        RandevuDurumu yeniDurum,
        string? muayeneNotu,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi)
    {
        // Disaridan uydurma bir sayisal enum degeri (ornegin 99) gonderilmesini engelle.
        if (!Enum.IsDefined(typeof(RandevuDurumu), yeniDurum))
        {
            return IslemSonucu<RandevuDto>.Hata("Geçersiz randevu durumu.", StatusCodes.Status400BadRequest);
        }

        var randevu = await RandevuyuIliskileriyleGetirAsync(randevuId);
        if (randevu == null)
        {
            return IslemSonucu<RandevuDto>.Hata("Randevu bulunamadı.", StatusCodes.Status404NotFound);
        }

        // Sadece Admin veya aktif "Veteriner" rolune sahip ilgili hekim onay/red/tamamlama yapabilir.
        var ilgiliVeterinerMi = veterinerMi && randevu.Veteriner?.KullaniciId == kullaniciId;
        if (!adminMi && !ilgiliVeterinerMi)
        {
            return IslemSonucu<RandevuDto>.Hata("Yalnızca yönetici veya randevunun ilgili veteriner hekimi durumu değiştirebilir.", StatusCodes.Status403Forbidden);
        }

        if (yeniDurum == randevu.Durum)
        {
            return IslemSonucu<RandevuDto>.Hata("Randevu zaten bu durumda.", StatusCodes.Status400BadRequest);
        }

        // Izin verilen durum gecisleri (geri alma veya atlama engellenir):
        // Bekliyor -> Onaylandi | Reddedildi
        // Onaylandi -> Tamamlandi | Reddedildi
        var gecisGecerli = (randevu.Durum, yeniDurum) switch
        {
            (RandevuDurumu.Bekliyor, RandevuDurumu.Onaylandi) => true,
            (RandevuDurumu.Bekliyor, RandevuDurumu.Reddedildi) => true,
            (RandevuDurumu.Onaylandi, RandevuDurumu.Tamamlandi) => true,
            (RandevuDurumu.Onaylandi, RandevuDurumu.Reddedildi) => true,
            _ => false
        };

        if (!gecisGecerli)
        {
            return IslemSonucu<RandevuDto>.Hata(
                $"'{GunYardimcisi.DurumMetni(randevu.Durum)}' durumundaki bir randevu '{GunYardimcisi.DurumMetni(yeniDurum)}' durumuna geçirilemez.",
                StatusCodes.Status400BadRequest);
        }

        // Muayene notu yalnizca randevu "Tamamlandi" yapilirken kaydedilir ve uzunlugu sunucuda da kontrol edilir.
        if (yeniDurum == RandevuDurumu.Tamamlandi && muayeneNotu != null)
        {
            var temizNot = muayeneNotu.Trim();
            if (temizNot.Length > MaxMuayeneNotuUzunlugu)
            {
                return IslemSonucu<RandevuDto>.Hata($"Muayene notu en fazla {MaxMuayeneNotuUzunlugu} karakter olabilir.", StatusCodes.Status400BadRequest);
            }
            randevu.MuayeneNotu = temizNot;
        }

        randevu.Durum = yeniDurum;
        await _db.SaveChangesAsync();

        var mesaj = $"Randevu durumu '{GunYardimcisi.DurumMetni(yeniDurum)}' olarak güncellendi.";
        return IslemSonucu<RandevuDto>.Tamam(DtoyaCevir(randevu), mesaj);
    }

    public async Task<IslemSonucu<RandevuDto>> MuayeneNotuKaydetAsync(
        int randevuId,
        string? muayeneNotu,
        string kullaniciId,
        bool adminMi,
        bool veterinerMi)
    {
        var randevu = await RandevuyuIliskileriyleGetirAsync(randevuId);
        if (randevu == null)
        {
            return IslemSonucu<RandevuDto>.Hata("Randevu bulunamadı.", StatusCodes.Status404NotFound);
        }

        var ilgiliVeterinerMi = veterinerMi && randevu.Veteriner?.KullaniciId == kullaniciId;
        if (!adminMi && !ilgiliVeterinerMi)
        {
            return IslemSonucu<RandevuDto>.Hata("Muayene notunu yalnızca yönetici veya ilgili veteriner hekim girebilir.", StatusCodes.Status403Forbidden);
        }

        if (randevu.Durum != RandevuDurumu.Tamamlandi)
        {
            return IslemSonucu<RandevuDto>.Hata("Muayene notu yalnızca tamamlanan randevular için kaydedilebilir.", StatusCodes.Status400BadRequest);
        }

        var temizNot = muayeneNotu?.Trim();
        if (temizNot != null && temizNot.Length > MaxMuayeneNotuUzunlugu)
        {
            return IslemSonucu<RandevuDto>.Hata($"Muayene notu en fazla {MaxMuayeneNotuUzunlugu} karakter olabilir.", StatusCodes.Status400BadRequest);
        }

        randevu.MuayeneNotu = temizNot;
        await _db.SaveChangesAsync();

        return IslemSonucu<RandevuDto>.Tamam(DtoyaCevir(randevu), "Muayene notu kaydedildi.");
    }

    public async Task<IslemSonucu<bool>> RandevuSilAsync(int randevuId, string kullaniciId, bool adminMi)
    {
        var randevu = await _db.Randevular
            .Include(r => r.EvcilHayvan)
            .FirstOrDefaultAsync(r => r.Id == randevuId);

        if (randevu == null)
        {
            return IslemSonucu<bool>.Hata("Randevu bulunamadı.", StatusCodes.Status404NotFound);
        }

        if (!adminMi && randevu.EvcilHayvan?.SahipId != kullaniciId)
        {
            return IslemSonucu<bool>.Hata("Bu randevuyu silme yetkiniz yok.", StatusCodes.Status403Forbidden);
        }

        // Uye yalnizca henuz onaylanmamis ("Bekliyor") randevusunu silebilir.
        if (!adminMi && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            return IslemSonucu<bool>.Hata("Yalnızca 'Bekliyor' durumundaki randevularınızı silebilirsiniz.", StatusCodes.Status400BadRequest);
        }

        _db.Randevular.Remove(randevu);
        await _db.SaveChangesAsync();

        return IslemSonucu<bool>.Tamam(true, "Randevu silindi.");
    }

    public bool RandevuGorebilirMi(Randevu randevu, string kullaniciId, bool adminMi, bool veterinerMi)
    {
        if (adminMi) return true;
        if (randevu.EvcilHayvan?.SahipId == kullaniciId) return true;
        if (veterinerMi && randevu.Veteriner?.KullaniciId == kullaniciId) return true;
        return false;
    }

    public RandevuDto DtoyaCevir(Randevu r) => new()
    {
        Id = r.Id,
        EvcilHayvanId = r.EvcilHayvanId,
        EvcilHayvanAdi = r.EvcilHayvan?.Ad ?? string.Empty,
        SahipAdSoyad = r.EvcilHayvan?.Sahip?.AdSoyad ?? string.Empty,
        VeterinerId = r.VeterinerId,
        VeterinerAdSoyad = r.Veteriner?.AdSoyad ?? string.Empty,
        HizmetId = r.HizmetId,
        HizmetAdi = r.Hizmet?.Ad ?? string.Empty,
        BaslangicZamani = r.BaslangicZamani,
        BitisZamani = r.BitisZamani,
        SureDakika = r.SureDakika,
        Ucret = r.Ucret,
        Durum = GunYardimcisi.DurumMetni(r.Durum),
        SikayetNotu = r.SikayetNotu,
        MuayeneNotu = r.MuayeneNotu
    };

    // Olusturma ve guncelleme icin ortak tum is kurallari burada tek seferde kontrol edilir.
    private async Task<IslemSonucu<(Hizmet Hizmet, DateTime TemizBaslangic)>> RandevuKurallariniDogrulaAsync(
        RandevuOlusturIstekDto istek,
        string kullaniciId,
        bool adminMi,
        int? haricRandevuId)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == istek.EvcilHayvanId);

        if (hayvan == null)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Seçilen evcil hayvan bulunamadı.", StatusCodes.Status404NotFound);
        }

        if (!adminMi && hayvan.SahipId != kullaniciId)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Yalnızca kendi evcil hayvanınız için randevu alabilirsiniz.", StatusCodes.Status403Forbidden);
        }

        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == istek.HizmetId && h.AktifMi);

        if (hizmet == null)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Seçilen hizmet bulunamadı veya aktif değil.", StatusCodes.Status404NotFound);
        }

        var veteriner = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.VeterinerHizmetler)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == istek.VeterinerId && v.AktifMi);

        if (veteriner == null)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Seçilen veteriner hekim bulunamadı veya aktif değil.", StatusCodes.Status404NotFound);
        }

        // Hekim bu hizmeti verebiliyor mu?
        if (!veteriner.VeterinerHizmetler.Any(vh => vh.HizmetId == hizmet.Id))
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata($"{veteriner.AdSoyad}, '{hizmet.Ad}' hizmetini vermemektedir.", StatusCodes.Status400BadRequest);
        }

        if (istek.BaslangicZamani == default)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Randevu tarih ve saati zorunludur.", StatusCodes.Status400BadRequest);
        }

        // UTC ("...Z") olarak gelen tarihleri yerel klinik saatine cevir; saniye/milisaniye farklarini temizle.
        var yerelZaman = istek.BaslangicZamani.Kind == DateTimeKind.Utc
            ? istek.BaslangicZamani.ToLocalTime()
            : istek.BaslangicZamani;

        var baslangic = new DateTime(
            yerelZaman.Year,
            yerelZaman.Month,
            yerelZaman.Day,
            yerelZaman.Hour,
            yerelZaman.Minute,
            0);

        if (baslangic <= DateTime.Now)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Geçmiş bir tarih veya saate randevu alınamaz.", StatusCodes.Status400BadRequest);
        }

        var bitis = baslangic.AddMinutes(hizmet.SureDakika);
        if (bitis.Date != baslangic.Date)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata("Randevu aynı gün içinde başlamalı ve bitmelidir.", StatusCodes.Status400BadRequest);
        }

        // Klinik calisma saatleri kontrolu.
        var klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        if (klinik != null && (baslangic.TimeOfDay < klinik.AcilisSaati || bitis.TimeOfDay > klinik.KapanisSaati))
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata(
                $"Seçilen saat klinik çalışma saatleri ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}) dışındadır.",
                StatusCodes.Status400BadRequest);
        }

        // Veterinerin o gunku musaitlik saatleri kontrolu.
        var gunMusaitlikleri = veteriner.Musaitlikler
            .Where(m => m.Gun == baslangic.DayOfWeek)
            .OrderBy(m => m.BaslangicSaati)
            .ToList();

        if (gunMusaitlikleri.Count == 0)
        {
            return IslemSonucu<(Hizmet, DateTime)>.Hata(
                $"{veteriner.AdSoyad} {GunYardimcisi.TurkceGunAdi(baslangic.DayOfWeek)} günü çalışmamaktadır.",
                StatusCodes.Status400BadRequest);
        }

        var pencereIci = gunMusaitlikleri.Any(m => baslangic.TimeOfDay >= m.BaslangicSaati && bitis.TimeOfDay <= m.BitisSaati);
        if (!pencereIci)
        {
            var saatMetni = string.Join(", ", gunMusaitlikleri.Select(m => $"{m.BaslangicSaati:hh\\:mm}-{m.BitisSaati:hh\\:mm}"));
            return IslemSonucu<(Hizmet, DateTime)>.Hata(
                $"Seçilen randevu ({baslangic:HH:mm}-{bitis:HH:mm}, {hizmet.SureDakika} dk), {veteriner.AdSoyad} için tanımlı müsaitlik saatleri ({saatMetni}) dışına taşmaktadır.",
                StatusCodes.Status400BadRequest);
        }

        // Cakisma kontrolu: hekimin ayni gundeki reddedilmemis randevulariyla aralik kesisiyor mu?
        var gunBaslangici = baslangic.Date;
        var gunSonu = gunBaslangici.AddDays(1);

        var ayniGunRandevulari = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.VeterinerId == veteriner.Id
                     && r.BaslangicZamani >= gunBaslangici
                     && r.BaslangicZamani < gunSonu
                     && r.Durum != RandevuDurumu.Reddedildi
                     && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .Select(r => new { r.BaslangicZamani, r.SureDakika })
            .ToListAsync();

        foreach (var mevcut in ayniGunRandevulari)
        {
            var mevcutBitis = mevcut.BaslangicZamani.AddMinutes(mevcut.SureDakika);
            if (AralikCakisiyorMu(baslangic, bitis, mevcut.BaslangicZamani, mevcutBitis))
            {
                return IslemSonucu<(Hizmet, DateTime)>.Hata(
                    $"Saat çakışması: {veteriner.AdSoyad} {mevcut.BaslangicZamani:HH:mm} - {mevcutBitis:HH:mm} arasında başka bir randevuya sahip (istediğiniz hizmet süresi: {hizmet.SureDakika} dk).",
                    StatusCodes.Status409Conflict);
            }
        }

        // Ayni evcil hayvan icin ayni saatte baska bir randevu var mi? (Cifte randevuyu engelle.)
        var hayvanRandevulari = await _db.Randevular
            .AsNoTracking()
            .Where(r => r.EvcilHayvanId == hayvan.Id
                     && r.BaslangicZamani >= gunBaslangici
                     && r.BaslangicZamani < gunSonu
                     && r.Durum != RandevuDurumu.Reddedildi
                     && (!haricRandevuId.HasValue || r.Id != haricRandevuId.Value))
            .Select(r => new { r.BaslangicZamani, r.SureDakika })
            .ToListAsync();

        foreach (var mevcut in hayvanRandevulari)
        {
            var mevcutBitis = mevcut.BaslangicZamani.AddMinutes(mevcut.SureDakika);
            if (AralikCakisiyorMu(baslangic, bitis, mevcut.BaslangicZamani, mevcutBitis))
            {
                return IslemSonucu<(Hizmet, DateTime)>.Hata(
                    $"Saat çakışması: {hayvan.Ad} için {mevcut.BaslangicZamani:HH:mm} - {mevcutBitis:HH:mm} arasında zaten başka bir randevu bulunmaktadır.",
                    StatusCodes.Status409Conflict);
            }
        }

        return IslemSonucu<(Hizmet, DateTime)>.Tamam((hizmet, baslangic));
    }

    // Iki zaman araliginin (biri tam biterken digeri basliyorsa cakisma sayilmadan) kesisip kesismedigini doner.
    private static bool AralikCakisiyorMu(DateTime baslangicA, DateTime bitisA, DateTime baslangicB, DateTime bitisB)
    {
        return baslangicA < bitisB && baslangicB < bitisA;
    }

    private Task<Randevu?> RandevuyuIliskileriyleGetirAsync(int id)
    {
        return _db.Randevular
            .Include(r => r.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);
    }
}
