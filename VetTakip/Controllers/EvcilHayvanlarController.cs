using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.ViewModels;

namespace VetTakip.Controllers;

/// <summary>
/// Evcil hayvanlar icin tam CRUD (Listele, Detay, Ekle, Duzenle, Sil) islemlerini yonetir.
/// Her islemde IDOR (adres cubugundan id degistirerek baska uyenin kaydina erisme) kontrolu yapilir.
/// </summary>
[Authorize]
public class EvcilHayvanlarController : Controller
{
    private readonly AppDbContext _db;

    public EvcilHayvanlarController(AppDbContext db)
    {
        _db = db;
    }

    // Giris yapan kullanicinin Identity Id'sini (oturum cerezinden) okur.
    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    // GET: /EvcilHayvanlar
    // Uye yalnizca kendi hayvanlarini, Admin ve Veteriner ise klinikteki tum hayvanlari gorur.
    public async Task<IActionResult> Index()
    {
        var sorgu = _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .AsQueryable();

        if (!AdminMi && !VeterinerMi)
        {
            sorgu = sorgu.Where(e => e.SahipId == KullaniciId);
        }

        var liste = await sorgu.OrderBy(e => e.Ad).ToListAsync();
        return View(liste);
    }

    // GET: /EvcilHayvanlar/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .Include(e => e.AsiKayitlari)
            .Include(e => e.Randevular).ThenInclude(r => r.Veteriner)
            .Include(e => e.Randevular).ThenInclude(r => r.Hizmet)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null) return NotFound();

        // IDOR kontrolu: Baska bir uye adres cubugundan /EvcilHayvanlar/Detay/3 yazarsa 403 doner.
        if (!AdminMi && !VeterinerMi && hayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        return View(hayvan);
    }

    // GET: /EvcilHayvanlar/Olustur
    [HttpGet]
    public IActionResult Olustur()
    {
        return View(new EvcilHayvanFormViewModel());
    }

    // POST: /EvcilHayvanlar/Olustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(EvcilHayvanFormViewModel model)
    {
        if (model.DogumTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var sahipId = KullaniciId;
        if (string.IsNullOrEmpty(sahipId)) return Challenge();

        var yeni = new EvcilHayvan
        {
            Ad = model.Ad.Trim(),
            Tur = model.Tur.Trim(),
            Irk = model.Irk.Trim(),
            DogumTarihi = model.DogumTarihi.Date,
            Kilo = model.Kilo,
            // SahipId formdan gelmez; dogrudan oturumdaki kullanicidan atanir.
            SahipId = sahipId
        };

        _db.EvcilHayvanlar.Add(yeni);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{yeni.Ad}' başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /EvcilHayvanlar/Duzenle/5
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();

        // Sadece hayvanin sahibi veya Admin duzenleyebilir.
        if (!AdminMi && hayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        var model = new EvcilHayvanFormViewModel
        {
            Id = hayvan.Id,
            Ad = hayvan.Ad,
            Tur = hayvan.Tur,
            Irk = hayvan.Irk,
            DogumTarihi = hayvan.DogumTarihi,
            Kilo = hayvan.Kilo
        };

        return View(model);
    }

    // POST: /EvcilHayvanlar/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, EvcilHayvanFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (model.DogumTarihi.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.DogumTarihi), "Doğum tarihi bugünden ileri bir tarih olamaz.");
        }

        var mevcut = await _db.EvcilHayvanlar.FindAsync(id);
        if (mevcut == null) return NotFound();

        // POST isteginde de IDOR kontrolu sarttir (sadece GET'te yapmak yetmez).
        if (!AdminMi && mevcut.SahipId != KullaniciId)
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        mevcut.Ad = model.Ad.Trim();
        mevcut.Tur = model.Tur.Trim();
        mevcut.Irk = model.Irk.Trim();
        mevcut.DogumTarihi = model.DogumTarihi.Date;
        mevcut.Kilo = model.Kilo;

        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{mevcut.Ad}' bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /EvcilHayvanlar/Sil/5
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var hayvan = await _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (hayvan == null) return NotFound();

        if (!AdminMi && hayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        ViewBag.AsiSayisi = await _db.AsiKayitlari.CountAsync(a => a.EvcilHayvanId == id);
        ViewBag.RandevuSayisi = await _db.Randevular.CountAsync(r => r.EvcilHayvanId == id);
        ViewBag.KorumaliRandevuSayisi = await _db.Randevular.CountAsync(r =>
            r.EvcilHayvanId == id && (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi));
        return View(hayvan);
    }

    // POST: /EvcilHayvanlar/Sil/5
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var hayvan = await _db.EvcilHayvanlar.FindAsync(id);
        if (hayvan == null) return NotFound();

        if (!AdminMi && hayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        // Onaylanmis/tamamlanmis randevularin ve ciro gecmisinin silinmesini engelle (Admin haric).
        var korumaliVarMi = await _db.Randevular.AnyAsync(r =>
            r.EvcilHayvanId == id && (r.Durum == RandevuDurumu.Onaylandi || r.Durum == RandevuDurumu.Tamamlandi));
        if (!AdminMi && korumaliVarMi)
        {
            TempData["Hata"] = "Onaylanmış veya tamamlanmış randevusu bulunan evcil hayvan kaydı silinemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        _db.EvcilHayvanlar.Remove(hayvan);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{hayvan.Ad}' kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }
}
