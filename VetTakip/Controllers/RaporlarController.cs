using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetTakip.Models;

namespace VetTakip.Controllers;

/// <summary>
/// Raporlama sayfasini acar. Sayfadaki veriler dogrudan JavaScript (fetch) ile
/// /api/klinik/* REST API uclarindan cekilerek gosterilir.
/// </summary>
[Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
public class RaporlarController : Controller
{
    [HttpGet]
    public IActionResult Index()
    {
        return View();
    }
}
