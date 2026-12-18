using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Dtos;
using VetTakip.Models;
using VetTakip.Services;
using VetTakip.ViewModels;

namespace VetTakip.Controllers;

/// <summary>
/// Randevu CRUD, onay/red/tamamlama ve muayene notu ekranlarini yonetir.
/// Tum is kurallari (cakisma, musaitlik, ucret/sure sabitleme, yetki) ortak IRandevuServisi uzerinden calisir.
/// </summary>
[Authorize]
public class RandevularController : Controller
{
    private readonly AppDbContext _db;
    private readonly IRandevuServisi _randevuServisi;

    public RandevularController(AppDbContext db, IRandevuServisi randevuServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
    }

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    // GET: /Randevular?durum=Bekliyor
    public async Task<IActionResult> Index(RandevuDurumu? durum = null)
    {
        var sorgu = _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .AsQueryable();

        // Admin tum randevulari, Veteriner kendi atandigi randevulari, Uye yalnizca kendi hayvanlarininkini gorur.
        if (!AdminMi)
        {
            if (VeterinerMi)
            {
                sorgu = sorgu.Where(r => r.Veteriner!.KullaniciId == KullaniciId || r.EvcilHayvan!.SahipId == KullaniciId);
            }
            else
            {
                sorgu = sorgu.Where(r => r.EvcilHayvan!.SahipId == KullaniciId);
            }
        }

        if (durum.HasValue)
        {
            sorgu = sorgu.Where(r => r.Durum == durum.Value);
        }

        ViewBag.SeciliDurum = durum;
        var liste = await sorgu
            .OrderByDescending(r => r.BaslangicZamani)
            .ToListAsync();

        return View(liste);
    }

    // GET: /Randevular/Detay/5
    public async Task<IActionResult> Detay(int id)
    {
        var randevu = await RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (string.IsNullOrEmpty(KullaniciId) || !_randevuServisi.RandevuGorebilirMi(randevu, KullaniciId, AdminMi, VeterinerMi))
        {
            return Forbid();
        }

        return View(randevu);
    }

    // GET: /Randevular/UygunSaatler?hizmetId=1&tarih=2026-12-20
    // Randevu formunda hizmet ve tarih secildiginde bos saat butonlarini dinamik doldurmak icin JSON doner.
    [HttpGet]
    public async Task<IActionResult> UygunSaatler(int hizmetId, DateTime tarih, int? haricRandevuId = null)
    {
        // IDOR kontrolu: Baska bir uyenin randevusunu haric tutarak saatini ogrenmeye calismayi engelle.
        if (haricRandevuId.HasValue)
        {
            var sahipId = await _db.Randevular
                .AsNoTracking()
                .Where(r => r.Id == haricRandevuId.Value)
                .Select(r => r.EvcilHayvan!.SahipId)
                .FirstOrDefaultAsync();

            if (sahipId == null)
            {
                haricRandevuId = null;
            }
            else if (!AdminMi && sahipId != KullaniciId)
            {
                return Forbid();
            }
        }

        var saatler = await _randevuServisi.UygunSaatleriGetirAsync(hizmetId, tarih, haricRandevuId);
        return Json(saatler);
    }

    // GET: /Randevular/Olustur
    [HttpGet]
    public async Task<IActionResult> Olustur(int? evcilHayvanId = null)
    {
        if (evcilHayvanId.HasValue)
        {
            var hayvan = await _db.EvcilHayvanlar.AsNoTracking().FirstOrDefaultAsync(e => e.Id == evcilHayvanId.Value);
            if (hayvan == null) return NotFound();
            if (!AdminMi && hayvan.SahipId != KullaniciId) return Forbid();
        }

        var model = new RandevuFormViewModel
        {
            EvcilHayvanId = evcilHayvanId ?? 0
        };
        await SecenekleriDoldurAsync(model);

        if (model.HayvanSecenekleri.Count == 0)
        {
            TempData["Hata"] = "Randevu alabilmek için önce bir evcil hayvan kaydetmelisiniz.";
            return RedirectToAction("Olustur", "EvcilHayvanlar");
        }

        return View(model);
    }

    // POST: /Randevular/Olustur
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Olustur(RandevuFormViewModel model)
    {
        if (model.Saat < TimeSpan.Zero || model.Saat >= TimeSpan.FromHours(24))
        {
            ModelState.AddModelError(nameof(model.Saat), "Saat 00:00 ile 23:59 arasında olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        if (string.IsNullOrEmpty(KullaniciId)) return Challenge();

        var istek = new RandevuOlusturIstekDto
        {
            EvcilHayvanId = model.EvcilHayvanId,
            HizmetId = model.HizmetId,
            VeterinerId = model.VeterinerId,
            BaslangicZamani = model.Tarih.Date.Add(model.Saat),
            SikayetNotu = model.SikayetNotu
        };

        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, KullaniciId, AdminMi);
        if (sonuc.HttpDurumKodu == StatusCodes.Status403Forbidden) return Forbid();

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id = sonuc.Veri!.Id });
    }

    // GET: /Randevular/Duzenle/5
    [HttpGet]
    public async Task<IActionResult> Duzenle(int id)
    {
        var randevu = await RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (!AdminMi && randevu.EvcilHayvan?.SahipId != KullaniciId) return Forbid();

        if (randevu.Durum == RandevuDurumu.Tamamlandi || randevu.Durum == RandevuDurumu.Reddedildi)
        {
            TempData["Hata"] = "Tamamlanan veya reddedilen randevular düzenlenemez.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        if (!AdminMi && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Onaylanmış randevuları doğrudan değiştiremezsiniz; lütfen klinik ile iletişime geçin.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        var model = new RandevuFormViewModel
        {
            Id = randevu.Id,
            EvcilHayvanId = randevu.EvcilHayvanId,
            HizmetId = randevu.HizmetId,
            VeterinerId = randevu.VeterinerId,
            Tarih = randevu.BaslangicZamani.Date,
            Saat = randevu.BaslangicZamani.TimeOfDay,
            SikayetNotu = randevu.SikayetNotu
        };
        await SecenekleriDoldurAsync(model);
        return View(model);
    }

    // POST: /Randevular/Duzenle/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Duzenle(int id, RandevuFormViewModel model)
    {
        if (id != model.Id) return BadRequest();

        if (model.Saat < TimeSpan.Zero || model.Saat >= TimeSpan.FromHours(24))
        {
            ModelState.AddModelError(nameof(model.Saat), "Saat 00:00 ile 23:59 arasında olmalıdır.");
        }

        if (!ModelState.IsValid)
        {
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        if (string.IsNullOrEmpty(KullaniciId)) return Challenge();

        var istek = new RandevuOlusturIstekDto
        {
            EvcilHayvanId = model.EvcilHayvanId,
            HizmetId = model.HizmetId,
            VeterinerId = model.VeterinerId,
            BaslangicZamani = model.Tarih.Date.Add(model.Saat),
            SikayetNotu = model.SikayetNotu
        };

        var sonuc = await _randevuServisi.RandevuGuncelleAsync(id, istek, KullaniciId, AdminMi);
        if (sonuc.HttpDurumKodu == StatusCodes.Status404NotFound) return NotFound();
        if (sonuc.HttpDurumKodu == StatusCodes.Status403Forbidden) return Forbid();

        if (!sonuc.Basarili)
        {
            ModelState.AddModelError(string.Empty, sonuc.Mesaj);
            await SecenekleriDoldurAsync(model);
            return View(model);
        }

        TempData["Basari"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    // POST: /Randevular/DurumDegistir -> Onayla, Reddet veya Tamamlandi yap (sadece Admin veya ilgili veteriner).
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DurumDegistir(int id, RandevuDurumu yeniDurum, string? muayeneNotu = null)
    {
        if (string.IsNullOrEmpty(KullaniciId)) return Challenge();

        var sonuc = await _randevuServisi.DurumDegistirAsync(id, yeniDurum, muayeneNotu, KullaniciId, AdminMi, VeterinerMi);
        if (sonuc.HttpDurumKodu == StatusCodes.Status404NotFound) return NotFound();
        if (sonuc.HttpDurumKodu == StatusCodes.Status403Forbidden) return Forbid();

        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    // POST: /Randevular/MuayeneNotuKaydet -> Tamamlanmis randevunun muayene notunu gunceller.
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MuayeneNotuKaydet(int id, string? muayeneNotu)
    {
        if (string.IsNullOrEmpty(KullaniciId)) return Challenge();

        var sonuc = await _randevuServisi.MuayeneNotuKaydetAsync(id, muayeneNotu, KullaniciId, AdminMi, VeterinerMi);
        if (sonuc.HttpDurumKodu == StatusCodes.Status404NotFound) return NotFound();
        if (sonuc.HttpDurumKodu == StatusCodes.Status403Forbidden) return Forbid();

        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Detay), new { id });
    }

    // GET: /Randevular/Sil/5
    [HttpGet]
    public async Task<IActionResult> Sil(int id)
    {
        var randevu = await RandevuGetirAsync(id);
        if (randevu == null) return NotFound();

        if (!AdminMi && randevu.EvcilHayvan?.SahipId != KullaniciId) return Forbid();

        if (!AdminMi && randevu.Durum != RandevuDurumu.Bekliyor)
        {
            TempData["Hata"] = "Yalnızca 'Bekliyor' durumundaki randevularınızı silebilirsiniz.";
            return RedirectToAction(nameof(Detay), new { id });
        }

        return View(randevu);
    }

    // POST: /Randevular/Sil/5
    [HttpPost, ActionName("Sil")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SilOnay(int id)
    {
        if (string.IsNullOrEmpty(KullaniciId)) return Challenge();

        var sonuc = await _randevuServisi.RandevuSilAsync(id, KullaniciId, AdminMi);
        if (sonuc.HttpDurumKodu == StatusCodes.Status404NotFound) return NotFound();
        if (sonuc.HttpDurumKodu == StatusCodes.Status403Forbidden) return Forbid();

        TempData[sonuc.Basarili ? "Basari" : "Hata"] = sonuc.Mesaj;
        return RedirectToAction(nameof(Index));
    }

    private Task<Randevu?> RandevuGetirAsync(int id)
    {
        return _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    private async Task SecenekleriDoldurAsync(RandevuFormViewModel model)
    {
        var hayvanSorgu = _db.EvcilHayvanlar
            .AsNoTracking()
            .Include(e => e.Sahip)
            .AsQueryable();

        if (!AdminMi)
        {
            hayvanSorgu = hayvanSorgu.Where(e => e.SahipId == KullaniciId);
        }

        var hayvanlar = await hayvanSorgu.OrderBy(e => e.Ad).ToListAsync();
        model.HayvanSecenekleri = hayvanlar.Select(e => new SelectListItem
        {
            Value = e.Id.ToString(),
            Text = AdminMi ? $"{e.Ad} ({e.Tur} – {e.Sahip?.AdSoyad})" : $"{e.Ad} ({e.Tur})"
        }).ToList();

        var hizmetler = await _db.Hizmetler
            .AsNoTracking()
            .Where(h => h.AktifMi)
            .OrderBy(h => h.Ad)
            .ToListAsync();
        model.HizmetSecenekleri = hizmetler.Select(h => new SelectListItem
        {
            Value = h.Id.ToString(),
            Text = $"{h.Ad} ({h.SureDakika} dk – {h.Ucret:0.##} TL)"
        }).ToList();

        var veterinerler = await _db.Veterinerler
            .AsNoTracking()
            .Where(v => v.AktifMi)
            .OrderBy(v => v.AdSoyad)
            .ToListAsync();
        model.VeterinerSecenekleri = veterinerler.Select(v => new SelectListItem
        {
            Value = v.Id.ToString(),
            Text = $"{v.AdSoyad} – {v.UzmanlikAlani}"
        }).ToList();
    }
}
