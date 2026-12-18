using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Services;
using VetTakip.ViewModels;

namespace VetTakip.Controllers;

/// <summary>
/// Herkese acik ana sayfayi ve genel hata sayfasini yonetir.
/// </summary>
public class HomeController : Controller
{
    private readonly AppDbContext _db;
    private readonly IRaporVeSorguServisi _sorguServisi;

    public HomeController(AppDbContext db, IRaporVeSorguServisi sorguServisi)
    {
        _db = db;
        _sorguServisi = sorguServisi;
    }

    // GET: / -> Klinik bilgilerini, aktif hizmetleri ve hekim kadrosunu gosterir.
    public async Task<IActionResult> Index()
    {
        var model = new HomeIndexViewModel
        {
            Klinik = await _db.Klinikler.AsNoTracking().FirstOrDefaultAsync(),
            // Ortak servis katmani kullanilarak aktif hizmetler ve veterinerler getirilir.
            Hizmetler = await _sorguServisi.AktifHizmetleriGetirAsync(),
            Veterinerler = await _sorguServisi.VeterinerleriGetirAsync()
        };

        return View(model);
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
