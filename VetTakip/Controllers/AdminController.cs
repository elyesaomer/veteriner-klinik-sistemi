using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Services;
using VetTakip.ViewModels;

namespace VetTakip.Controllers;

/// <summary>
/// Yalnizca "Admin" rolundeki kullanicilarin erisebildigi yonetim paneli.
/// Klinik bilgileri, hizmet CRUD, veteriner CRUD ve veteriner musaitlik saatleri buradan yonetilir.
/// </summary>
[Authorize(Roles = Roller.Admin)]
public class AdminController : Controller
{
    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AdminController(AppDbContext db, UserManager<ApplicationUser> userManager)
    {
        _db = db;
        _userManager = userManager;
    }

    // GET: /Admin -> Ozet sayaclar ve son randevular.
    public async Task<IActionResult> Index()
    {
        var model = new AdminDashboardViewModel
        {
            Klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            HizmetSayisi = await _db.Hizmetler.CountAsync(),
            VeterinerSayisi = await _db.Veterinerler.CountAsync(),
            HayvanSayisi = await _db.EvcilHayvanlar.CountAsync(),
            BekleyenRandevuSayisi = await _db.Randevular.CountAsync(r => r.Durum == RandevuDurumu.Bekliyor),
            ToplamRandevuSayisi = await _db.Randevular.CountAsync(),
            SonRandevular = await _db.Randevular
                .AsNoTracking()
                .Include(r => r.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
                .Include(r => r.Veteriner)
                .Include(r => r.Hizmet)
                .OrderByDescending(r => r.OlusturmaTarihi)
                .Take(5)
                .ToListAsync()
        };

        return View(model);
    }

    // ==================== KLINIK (TEK KLINIK) ====================

    [HttpGet]
    public async Task<IActionResult> KlinikDuzenle()
    {
        var klinik = await _db.Klinikler.FirstOrDefaultAsync() ?? new Klinik
        {
            CalismaGunleri = "Pazartesi - Cumartesi",
            AcilisSaati = new TimeSpan(9, 0, 0),
            KapanisSaati = new TimeSpan(18, 0, 0)
        };
        return View(klinik);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> KlinikDuzenle(Klinik model)
    {
        if (model.AcilisSaati < TimeSpan.Zero || model.KapanisSaati >= TimeSpan.FromHours(24))
        {
            ModelState.AddModelError(string.Empty, "Açılış ve kapanış saatleri 00:00 ile 23:59 arasında olmalıdır.");
        }
        else if (model.KapanisSaati <= model.AcilisSaati)
        {
            ModelState.AddModelError(nameof(model.KapanisSaati), "Kapanış saati, açılış saatinden sonra olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var mevcut = await _db.Klinikler.FirstOrDefaultAsync();
        if (mevcut == null)
        {
            _db.Klinikler.Add(new Klinik
            {
                Ad = model.Ad.Trim(),
                Adres = model.Adres.Trim(),
                Telefon = model.Telefon.Trim(),
                CalismaGunleri = model.CalismaGunleri.Trim(),
                AcilisSaati = model.AcilisSaati,
                KapanisSaati = model.KapanisSaati
            });
        }
        else
        {
            mevcut.Ad = model.Ad.Trim();
            mevcut.Adres = model.Adres.Trim();
            mevcut.Telefon = model.Telefon.Trim();
            mevcut.CalismaGunleri = model.CalismaGunleri.Trim();
            mevcut.AcilisSaati = model.AcilisSaati;
            mevcut.KapanisSaati = model.KapanisSaati;
        }

        await _db.SaveChangesAsync();
        TempData["Basari"] = "Klinik bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // ==================== HIZMET CRUD ====================

    [HttpGet]
    public async Task<IActionResult> Hizmetler()
    {
        var liste = await _db.Hizmetler
            .AsNoTracking()
            .OrderBy(h => h.Ad)
            .ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> HizmetDetay(int id)
    {
        var hizmet = await _db.Hizmetler
            .AsNoTracking()
            .Include(h => h.VeterinerHizmetler).ThenInclude(vh => vh.Veteriner)
            .FirstOrDefaultAsync(h => h.Id == id);

        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpGet]
    public IActionResult HizmetOlustur()
    {
        return View(new Hizmet { SureDakika = 30, AktifMi = true });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetOlustur(Hizmet model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        // Over-posting'i onlemek icin yalnizca izin verilen alanlar kopyalanir.
        var yeni = new Hizmet
        {
            Ad = model.Ad.Trim(),
            Aciklama = model.Aciklama?.Trim(),
            SureDakika = model.SureDakika,
            Ucret = model.Ucret,
            AktifMi = model.AktifMi
        };

        _db.Hizmetler.Add(yeni);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{yeni.Ad}' hizmeti eklendi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    [HttpGet]
    public async Task<IActionResult> HizmetDuzenle(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();
        return View(hizmet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetDuzenle(int id, Hizmet model)
    {
        if (id != model.Id) return BadRequest();

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var mevcut = await _db.Hizmetler.FindAsync(id);
        if (mevcut == null) return NotFound();

        mevcut.Ad = model.Ad.Trim();
        mevcut.Aciklama = model.Aciklama?.Trim();
        mevcut.SureDakika = model.SureDakika;
        mevcut.Ucret = model.Ucret;
        mevcut.AktifMi = model.AktifMi;

        await _db.SaveChangesAsync();
        TempData["Basari"] = $"'{mevcut.Ad}' hizmeti güncellendi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    [HttpGet]
    public async Task<IActionResult> HizmetSil(int id)
    {
        var hizmet = await _db.Hizmetler.AsNoTracking().FirstOrDefaultAsync(h => h.Id == id);
        if (hizmet == null) return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.HizmetId == id);
        return View(hizmet);
    }

    [HttpPost, ActionName("HizmetSil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> HizmetSilOnay(int id)
    {
        var hizmet = await _db.Hizmetler.FindAsync(id);
        if (hizmet == null) return NotFound();

        // AppDbContext'te DeleteBehavior.Restrict oldugu icin once randevu var mi kontrol edip anlasilir uyari veriyoruz.
        if (await _db.Randevular.AnyAsync(r => r.HizmetId == id))
        {
            TempData["Hata"] = $"'{hizmet.Ad}' hizmetine bağlı randevular bulunduğu için silinemez. Bunun yerine düzenleyip pasife alabilirsiniz.";
            return RedirectToAction(nameof(Hizmetler));
        }

        _db.Hizmetler.Remove(hizmet);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{hizmet.Ad}' hizmeti silindi.";
        return RedirectToAction(nameof(Hizmetler));
    }

    // ==================== VETERINER CRUD ====================

    [HttpGet]
    public async Task<IActionResult> Veterinerler()
    {
        var liste = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        return View(liste);
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerDetay(int id)
    {
        var vet = await _db.Veterinerler
            .AsNoTracking()
            .Include(v => v.Kullanici)
            .Include(v => v.VeterinerHizmetler).ThenInclude(vh => vh.Hizmet)
            .Include(v => v.Musaitlikler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();
        return View(vet);
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerOlustur()
    {
        var model = new VeterinerFormViewModel
        {
            AktifMi = true,
            TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerOlustur(VeterinerFormViewModel model)
    {
        var hesapIstendi = !string.IsNullOrWhiteSpace(model.KullaniciEmail);
        if (!hesapIstendi && !string.IsNullOrWhiteSpace(model.KullaniciSifre))
        {
            ModelState.AddModelError(nameof(model.KullaniciEmail), "Şifre girdiğinizde giriş e-postası da zorunludur.");
        }
        if (hesapIstendi && (string.IsNullOrWhiteSpace(model.KullaniciSifre) || model.KullaniciSifre.Length < 3))
        {
            ModelState.AddModelError(nameof(model.KullaniciSifre), "Giriş hesabı oluşturmak için en az 3 karakterlik şifre giriniz.");
        }

        if (!ModelState.IsValid)
        {
            model.TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            return View(model);
        }

        string? bagliKullaniciId = null;
        if (hesapIstendi)
        {
            var (ok, userId, hata) = await VeterinerHesabiOlusturAsync(model.KullaniciEmail!, model.AdSoyad, model.Telefon, model.KullaniciSifre!);
            if (!ok)
            {
                ModelState.AddModelError(nameof(model.KullaniciEmail), hata!);
                model.TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }
            bagliKullaniciId = userId;
        }

        var yeni = new Veteriner
        {
            AdSoyad = model.AdSoyad.Trim(),
            UzmanlikAlani = model.UzmanlikAlani.Trim(),
            Telefon = model.Telefon?.Trim(),
            Biyografi = model.Biyografi?.Trim(),
            AktifMi = model.AktifMi,
            KullaniciId = bagliKullaniciId
        };

        _db.Veterinerler.Add(yeni);
        await _db.SaveChangesAsync();

        await VeterinerHizmetleriniGuncelleAsync(yeni.Id, model.SecilenHizmetIds);

        TempData["Basari"] = $"'{yeni.AdSoyad}' eklendi. Şimdi haftalık müsaitlik saatlerini tanımlayabilirsiniz.";
        return RedirectToAction(nameof(Musaitlikler), new { veterinerId = yeni.Id });
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerDuzenle(int id)
    {
        var vet = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .Include(v => v.VeterinerHizmetler)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (vet == null) return NotFound();

        var model = new VeterinerFormViewModel
        {
            Id = vet.Id,
            AdSoyad = vet.AdSoyad,
            UzmanlikAlani = vet.UzmanlikAlani,
            Telefon = vet.Telefon,
            Biyografi = vet.Biyografi,
            AktifMi = vet.AktifMi,
            MevcutBagliEmail = vet.Kullanici?.Email,
            SecilenHizmetIds = vet.VeterinerHizmetler.Select(vh => vh.HizmetId).ToList(),
            TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync()
        };

        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerDuzenle(int id, VeterinerFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var mevcut = await _db.Veterinerler
            .Include(v => v.Kullanici)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (mevcut == null) return NotFound();

        var yeniHesapIstendi = mevcut.KullaniciId == null && !string.IsNullOrWhiteSpace(model.KullaniciEmail);
        if (mevcut.KullaniciId == null && !yeniHesapIstendi && !string.IsNullOrWhiteSpace(model.KullaniciSifre))
        {
            ModelState.AddModelError(nameof(model.KullaniciEmail), "Şifre girdiğinizde giriş e-postası da zorunludur.");
        }
        if (yeniHesapIstendi && (string.IsNullOrWhiteSpace(model.KullaniciSifre) || model.KullaniciSifre.Length < 3))
        {
            ModelState.AddModelError(nameof(model.KullaniciSifre), "Giriş hesabı oluşturmak için en az 3 karakterlik şifre giriniz.");
        }

        if (!ModelState.IsValid)
        {
            model.MevcutBagliEmail = mevcut.Kullanici?.Email;
            model.TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
            return View(model);
        }

        if (yeniHesapIstendi)
        {
            var (ok, userId, hata) = await VeterinerHesabiOlusturAsync(model.KullaniciEmail!, model.AdSoyad, model.Telefon, model.KullaniciSifre!);
            if (!ok)
            {
                ModelState.AddModelError(nameof(model.KullaniciEmail), hata!);
                model.TumHizmetler = await _db.Hizmetler.AsNoTracking().OrderBy(h => h.Ad).ToListAsync();
                return View(model);
            }
            mevcut.KullaniciId = userId;
        }

        mevcut.AdSoyad = model.AdSoyad.Trim();
        mevcut.UzmanlikAlani = model.UzmanlikAlani.Trim();
        mevcut.Telefon = model.Telefon?.Trim();
        mevcut.Biyografi = model.Biyografi?.Trim();
        mevcut.AktifMi = model.AktifMi;

        // Bagli kullanici hesabi varsa ad soyad ve telefon bilgisini de esitle.
        if (mevcut.Kullanici != null)
        {
            mevcut.Kullanici.AdSoyad = mevcut.AdSoyad;
            mevcut.Kullanici.PhoneNumber = mevcut.Telefon;
        }

        await _db.SaveChangesAsync();
        await VeterinerHizmetleriniGuncelleAsync(mevcut.Id, model.SecilenHizmetIds);

        TempData["Basari"] = $"'{mevcut.AdSoyad}' güncellendi.";
        return RedirectToAction(nameof(Veterinerler));
    }

    [HttpGet]
    public async Task<IActionResult> VeterinerSil(int id)
    {
        var vet = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == id);
        if (vet == null) return NotFound();

        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.VeterinerId == id);
        return View(vet);
    }

    [HttpPost, ActionName("VeterinerSil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VeterinerSilOnay(int id)
    {
        var vet = await _db.Veterinerler.FindAsync(id);
        if (vet == null) return NotFound();

        if (await _db.Randevular.AnyAsync(r => r.VeterinerId == id))
        {
            TempData["Hata"] = $"'{vet.AdSoyad}' adına kayıtlı randevular bulunduğu için silinemez. Bunun yerine düzenleyip pasife alabilirsiniz.";
            return RedirectToAction(nameof(Veterinerler));
        }

        var bagliKullaniciId = vet.KullaniciId;
        _db.Veterinerler.Remove(vet);
        await _db.SaveChangesAsync();

        // Silinen hekime bagli hesabin "Veteriner" rolunu kaldir (baska hastalarin kaydina erismeye devam etmesin).
        if (!string.IsNullOrEmpty(bagliKullaniciId))
        {
            var kullanici = await _userManager.FindByIdAsync(bagliKullaniciId);
            if (kullanici != null && await _userManager.IsInRoleAsync(kullanici, Roller.Veteriner))
            {
                await _userManager.RemoveFromRoleAsync(kullanici, Roller.Veteriner);
                var kalanRoller = await _userManager.GetRolesAsync(kullanici);
                if (kalanRoller.Count == 0)
                {
                    await _userManager.AddToRoleAsync(kullanici, Roller.Uye);
                }
            }
        }

        TempData["Basari"] = $"'{vet.AdSoyad}' kaydı silindi.";
        return RedirectToAction(nameof(Veterinerler));
    }

    // ==================== VETERINER MUSAITLIK SAATLERI ====================

    [HttpGet]
    public async Task<IActionResult> Musaitlikler(int veterinerId)
    {
        var model = await MusaitlikModeliHazirlaAsync(veterinerId);
        if (model == null) return NotFound();
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikEkle(MusaitlikYonetimViewModel model)
    {
        var vet = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == model.VeterinerId);
        if (vet == null) return NotFound();

        if (!Enum.IsDefined(typeof(DayOfWeek), model.Gun))
        {
            ModelState.AddModelError(nameof(model.Gun), "Geçersiz gün seçimi.");
        }

        if (model.BaslangicSaati < TimeSpan.Zero || model.BitisSaati >= TimeSpan.FromHours(24))
        {
            ModelState.AddModelError(string.Empty, "Saatler 00:00 ile 23:59 arasında olmalıdır.");
        }
        else if (model.BitisSaati <= model.BaslangicSaati)
        {
            ModelState.AddModelError(nameof(model.BitisSaati), "Bitiş saati, başlangıç saatinden sonra olmalıdır.");
        }

        var klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync();
        if (klinik != null && (model.BaslangicSaati < klinik.AcilisSaati || model.BitisSaati > klinik.KapanisSaati))
        {
            ModelState.AddModelError(string.Empty,
                $"Müsaitlik aralığı klinik çalışma saatleri ({klinik.AcilisSaati:hh\\:mm} - {klinik.KapanisSaati:hh\\:mm}) içinde olmalıdır.");
        }

        // Ayni gun icinde mevcut bir musaitlik dilimiyle cakisiyor mu?
        // SQLite'ta TimeSpan metin olarak tutuldugu icin o gunun az sayidaki kaydini cekip C# tarafinda karsilastiriyoruz.
        var gunKayitlari = await _db.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == model.VeterinerId && m.Gun == model.Gun)
            .ToListAsync();

        var cakisiyor = gunKayitlari.Any(m =>
            model.BaslangicSaati < m.BitisSaati &&
            m.BaslangicSaati < model.BitisSaati);

        if (cakisiyor)
        {
            ModelState.AddModelError(string.Empty, $"{GunYardimcisi.TurkceGunAdi(model.Gun)} günü için seçilen saat aralığı mevcut bir müsaitlikle çakışıyor.");
        }

        if (!ModelState.IsValid)
        {
            var dolu = await MusaitlikModeliHazirlaAsync(model.VeterinerId);
            dolu!.Gun = model.Gun;
            dolu.BaslangicSaati = model.BaslangicSaati;
            dolu.BitisSaati = model.BitisSaati;
            return View("Musaitlikler", dolu);
        }

        _db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
        {
            VeterinerId = model.VeterinerId,
            Gun = model.Gun,
            BaslangicSaati = model.BaslangicSaati,
            BitisSaati = model.BitisSaati
        });
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"{GunYardimcisi.TurkceGunAdi(model.Gun)} {model.BaslangicSaati:hh\\:mm}-{model.BitisSaati:hh\\:mm} müsaitliği eklendi.";
        return RedirectToAction(nameof(Musaitlikler), new { veterinerId = model.VeterinerId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MusaitlikSil(int id, int veterinerId)
    {
        var kayit = await _db.VeterinerMusaitlikler.FirstOrDefaultAsync(m => m.Id == id && m.VeterinerId == veterinerId);
        if (kayit == null) return NotFound();

        _db.VeterinerMusaitlikler.Remove(kayit);
        await _db.SaveChangesAsync();

        TempData["Basari"] = "Müsaitlik aralığı silindi.";
        return RedirectToAction(nameof(Musaitlikler), new { veterinerId });
    }

    // ==================== YARDIMCI METOTLAR ====================

    private async Task<MusaitlikYonetimViewModel?> MusaitlikModeliHazirlaAsync(int veterinerId)
    {
        var vet = await _db.Veterinerler.AsNoTracking().FirstOrDefaultAsync(v => v.Id == veterinerId);
        if (vet == null) return null;

        var liste = await _db.VeterinerMusaitlikler
            .AsNoTracking()
            .Where(m => m.VeterinerId == veterinerId)
            .ToListAsync();

        return new MusaitlikYonetimViewModel
        {
            VeterinerId = vet.Id,
            VeterinerAdSoyad = vet.AdSoyad,
            Klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            MevcutMusaitlikler = liste
                .OrderBy(m => GunYardimcisi.GunSirasi(m.Gun))
                .ThenBy(m => m.BaslangicSaati)
                .ToList()
        };
    }

    private async Task VeterinerHizmetleriniGuncelleAsync(int veterinerId, List<int>? secilenHizmetIds)
    {
        var mevcutlar = await _db.VeterinerHizmetler
            .Where(vh => vh.VeterinerId == veterinerId)
            .ToListAsync();

        _db.VeterinerHizmetler.RemoveRange(mevcutlar);

        if (secilenHizmetIds != null && secilenHizmetIds.Count > 0)
        {
            var gecerliIds = await _db.Hizmetler
                .Where(h => secilenHizmetIds.Contains(h.Id))
                .Select(h => h.Id)
                .ToListAsync();

            foreach (var hizmetId in gecerliIds.Distinct())
            {
                _db.VeterinerHizmetler.Add(new VeterinerHizmet
                {
                    VeterinerId = veterinerId,
                    HizmetId = hizmetId
                });
            }
        }

        await _db.SaveChangesAsync();
    }

    private async Task<(bool Ok, string? UserId, string? Hata)> VeterinerHesabiOlusturAsync(
        string email,
        string adSoyad,
        string? telefon,
        string sifre)
    {
        var temizEmail = email.Trim();
        var mevcutKullanici = await _userManager.FindByEmailAsync(temizEmail);
        if (mevcutKullanici != null)
        {
            return (false, null, "Bu e-posta adresi ile zaten kayıtlı bir kullanıcı var.");
        }

        var yeniKullanici = new ApplicationUser
        {
            UserName = temizEmail,
            Email = temizEmail,
            AdSoyad = adSoyad.Trim(),
            PhoneNumber = telefon?.Trim(),
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(yeniKullanici, sifre);
        if (!sonuc.Succeeded)
        {
            var hatalar = string.Join(" ", sonuc.Errors.Select(e => e.Description));
            return (false, null, $"Kullanıcı hesabı oluşturulamadı: {hatalar}");
        }

        await _userManager.AddToRoleAsync(yeniKullanici, Roller.Veteriner);
        return (true, yeniKullanici.Id, null);
    }
}
