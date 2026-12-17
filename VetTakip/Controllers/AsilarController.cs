using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.ViewModels;

namespace VetTakip.Controllers;

/// <summary>
/// Evcil hayvanlarin asi kayitlari icin tam CRUD islemlerini yonetir.
/// Admin ve Veteriner tum hastalarin, Uye ise yalnizca kendi hayvanlarinin asilarina erisebilir (IDOR korumasi).
/// </summary>
[Authorize]
public class AsilarController : Controller
{
    private readonly AppDbContext _db;

    public AsilarController(AppDbContext db)
    {
        _db = db;
    }

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminVeyaVeterinerMi => User.IsInRole(Roller.Admin) || User.IsInRole(Roller.Veteriner);

    // GET: /Asilar?evcilHayvanId=1
    public async Task<IActionResult> Index(int? evcilHayvanId = null)
    {
        var sorgu = _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .AsQueryable();

        if (!AdminVeyaVeterinerMi)
        {
            sorgu = sorgu.Where(a => a.EvcilHayvan!.SahipId == KullaniciId);
        }

        if (evcilHayvanId.HasValue)
        {
            var hayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value);
            if (hayvan == null) return NotFound();

            if (!AdminVeyaVeterinerMi && hayvan.SahipId != KullaniciId)
            {
                return Forbid();
            }

            sorgu = sorgu.Where(a => a.EvcilHayvanId == evcilHayvanId.Value);
            ViewBag.FiltreHayvan = hayvan;
        }

        var liste = await sorgu
            .OrderByDescending(a => a.YapildigiTarih)
            .ThenBy(a => a.AsiAdi)
            .ToListAsync();

        return View(liste);
    }

    // GET: /Asilar/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var asi = await _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null) return NotFound();

        if (!AdminVeyaVeterinerMi && asi.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        return View(asi);
    }

    // GET: /Asilar/Olustur?evcilHayvanId=1
    [HttpGet]
    public async Task<IActionResult> Olustur(int? evcilHayvanId = null)
    {
        if (evcilHayvanId.HasValue)
        {
            var hayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value);
            if (hayvan == null) return NotFound();
            if (!AdminVeyaVeterinerMi && hayvan.SahipId != KullaniciId) return Forbid();
        }

        var secenekler = await YetkiliHayvanSecenekleriAsync();
        if (secenekler.Count == 0)
        {
            TempData["Hata"] = "Aşı kaydı ekleyebilmek için önce bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Olustur", "EvcilHayvanlar");
        }

        var model = new AsiKaydiFormViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0,
            HayvanSecenekleri = secenekler
        };
        return View(model);
    }

    // POST: /Asilar/Olustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(AsiKaydiFormViewModel model)
    {
        TarihleriDogrula(model);

        var hayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == model.EvcilHayvanId);
        if (hayvan == null)
        {
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Seçilen evcil hayvan bulunamadı.");
        }
        else if (!AdminVeyaVeterinerMi && hayvan.SahipId != KullaniciId)
        {
            // Baska bir uyenin hayvanina POST ile asi eklemeye calisilmasini engelle.
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            model.HayvanSecenekleri = await YetkiliHayvanSecenekleriAsync();
            return View(model);
        }

        var yeni = new AsiKaydi
        {
            EvcilHayvanId = model.EvcilHayvanId,
            AsiAdi = model.AsiAdi.Trim(),
            YapildigiTarih = model.YapildigiTarih.Date,
            SonrakiDozTarihi = model.SonrakiDozTarihi?.Date,
            Not = model.Not?.Trim()
        };

        _db.AsiKayitlari.Add(yeni);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{yeni.AsiAdi}' kaydı eklendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Asilar/Duzenle/5
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var asi = await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null) return NotFound();

        if (!AdminVeyaVeterinerMi && asi.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        var model = new AsiKaydiFormViewModel
        {
            Id = asi.Id,
            EvcilHayvanId = asi.EvcilHayvanId,
            AsiAdi = asi.AsiAdi,
            YapildigiTarih = asi.YapildigiTarih,
            SonrakiDozTarihi = asi.SonrakiDozTarihi,
            Not = asi.Not,
            HayvanSecenekleri = await YetkiliHayvanSecenekleriAsync()
        };
        return View(model);
    }

    // POST: /Asilar/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, AsiKaydiFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        var mevcut = await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (mevcut == null) return NotFound();

        if (!AdminVeyaVeterinerMi && mevcut.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        // Kullanici asiyi baska bir uyenin hayvanina tasimaya calisiyorsa onu da engelle.
        var hedefHayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == model.EvcilHayvanId);
        if (hedefHayvan == null)
        {
            ModelState.AddModelError(nameof(model.EvcilHayvanId), "Seçilen evcil hayvan bulunamadı.");
        }
        else if (!AdminVeyaVeterinerMi && hedefHayvan.SahipId != KullaniciId)
        {
            return Forbid();
        }

        TarihleriDogrula(model);

        if (!ModelState.IsValid)
        {
            model.HayvanSecenekleri = await YetkiliHayvanSecenekleriAsync();
            return View(model);
        }

        mevcut.EvcilHayvanId = model.EvcilHayvanId;
        mevcut.AsiAdi = model.AsiAdi.Trim();
        mevcut.YapildigiTarih = model.YapildigiTarih.Date;
        mevcut.SonrakiDozTarihi = model.SonrakiDozTarihi?.Date;
        mevcut.Not = model.Not?.Trim();

        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{mevcut.AsiAdi}' kaydı güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    // GET: /Asilar/Sil/5
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var asi = await _db.AsiKayitlari
            .AsNoTracking()
            .Include(a => a.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null) return NotFound();

        if (!AdminVeyaVeterinerMi && asi.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        return View(asi);
    }

    // POST: /Asilar/Sil/5
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        var asi = await _db.AsiKayitlari
            .Include(a => a.EvcilHayvan)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (asi == null) return NotFound();

        if (!AdminVeyaVeterinerMi && asi.EvcilHayvan?.SahipId != KullaniciId)
        {
            return Forbid();
        }

        _db.AsiKayitlari.Remove(asi);
        await _db.SaveChangesAsync();

        TempData["Basari"] = $"'{asi.AsiAdi}' kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private void TarihleriDogrula(AsiKaydiFormViewModel model)
    {
        if (model.YapildigiTarih.Date > DateTime.Today)
        {
            ModelState.AddModelError(nameof(model.YapildigiTarih), "Yapıldığı tarih bugünden ileri olamaz.");
        }

        if (model.SonrakiDozTarihi.HasValue && model.SonrakiDozTarihi.Value.Date < model.YapildigiTarih.Date)
        {
            ModelState.AddModelError(nameof(model.SonrakiDozTarihi), "Bir sonraki doz tarihi, yapıldığı tarihten önce olamaz.");
        }
    }

    private async Task<List<SelectListItem>> YetkiliHayvanSecenekleriAsync()
    {
        var sorgu = _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .AsQueryable();

        if (!AdminVeyaVeterinerMi)
        {
            sorgu = sorgu.Where(e => e.SahipId == KullaniciId);
        }

        var hayvanlar = await sorgu.OrderBy(e => e.Ad).ToListAsync();
        return hayvanlar.Select(e => new SelectListItem
        {
            Value = e.Id.ToString(),
            Text = AdminVeyaVeterinerMi ? $"{e.Ad} ({e.Tur} – {e.Sahip?.AdSoyad})" : $"{e.Ad} ({e.Tur})"
        }).ToList();
    }
}
