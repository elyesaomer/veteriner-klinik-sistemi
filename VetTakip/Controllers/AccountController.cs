using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetTakip.Models;
using VetTakip.Security;
using VetTakip.ViewModels;

namespace VetTakip.Controllers;

/// <summary>
/// Kullanici girisi, yeni uye kaydi, cikis, erisim reddi ve profil / MCP anahtari islemlerini yonetir.
/// </summary>
public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    public AccountController(
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager)
    {
        _userManager = userManager;
        _signInManager = signInManager;
    }

    // GET: /Account/Login -> Giris sayfasini acar.
    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new LoginViewModel { ReturnUrl = returnUrl });
    }

    // POST: /Account/Login -> E-posta ve sifreyi kontrol edip oturum (cookie) acar.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var kullanici = await _userManager.FindByEmailAsync(model.Email.Trim());
        if (kullanici != null)
        {
            var sonuc = await _signInManager.PasswordSignInAsync(
                kullanici,
                model.Sifre,
                model.BeniHatirla,
                lockoutOnFailure: false);

            if (sonuc.Succeeded)
            {
                TempData["Basari"] = $"Hoş geldiniz, {kullanici.AdSoyad}!";

                // Open Redirect acigini onlemek icin sadece site ici adreslere yonlendirilir.
                if (!string.IsNullOrWhiteSpace(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                {
                    return Redirect(model.ReturnUrl);
                }

                return RedirectToAction("Index", "Home");
            }
        }

        // Hangi alanin yanlis oldugunu ayri ayri soylemek yerine genel mesaj verilir.
        ModelState.AddModelError(string.Empty, "E-posta adresi veya şifre hatalı.");
        return View(model);
    }

    // GET: /Account/Register -> Yeni uye kayit sayfasini acar.
    [HttpGet]
    public IActionResult Register()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Home");
        }

        return View(new RegisterViewModel());
    }

    // POST: /Account/Register -> Yeni hayvan sahibi kaydeder ve otomatik "Uye" rolunu verir.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var temizEmail = model.Email.Trim();
        var yeniKullanici = new ApplicationUser
        {
            UserName = temizEmail,
            Email = temizEmail,
            AdSoyad = model.AdSoyad.Trim(),
            PhoneNumber = model.Telefon?.Trim(),
            EmailConfirmed = true
        };

        var sonuc = await _userManager.CreateAsync(yeniKullanici, model.Sifre);
        if (sonuc.Succeeded)
        {
            // Kimse disaridan kendine Admin veya Veteriner rolu veremez; her yeni kayit "Uye" olur.
            await _userManager.AddToRoleAsync(yeniKullanici, Roller.Uye);
            await _signInManager.SignInAsync(yeniKullanici, isPersistent: false);

            TempData["Basari"] = "Kaydınız başarıyla oluşturuldu. Hoş geldiniz!";
            return RedirectToAction("Index", "Home");
        }

        foreach (var hata in sonuc.Errors)
        {
            ModelState.AddModelError(string.Empty, HataMesajiniTurkcelestir(hata));
        }

        return View(model);
    }

    // POST: /Account/Logout -> Oturumu kapatir (CSRF saldirisini onlemek icin sadece POST kabul edilir).
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signInManager.SignOutAsync();
        TempData["Basari"] = "Oturumunuz kapatıldı.";
        return RedirectToAction("Index", "Home");
    }

    // GET: /Account/AccessDenied -> Yetkisiz bir sayfaya girilmeye calisildiginda gosterilir.
    [HttpGet]
    public IActionResult AccessDenied()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        return View();
    }

    // GET: /Account/Profile -> Giris yapan kullanicinin bilgileri ve MCP anahtari durumu.
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> Profile()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        var roller = await _userManager.GetRolesAsync(kullanici);
        var model = new ProfileViewModel
        {
            AdSoyad = kullanici.AdSoyad,
            Email = kullanici.Email ?? string.Empty,
            Telefon = kullanici.PhoneNumber,
            Roller = roller,
            McpTokenVarMi = !string.IsNullOrEmpty(kullanici.McpTokenHash),
            McpTokenOlusturmaTarihi = kullanici.McpTokenOlusturmaTarihi,
            YeniUretilenToken = TempData["YeniMcpToken"] as string
        };

        return View(model);
    }

    // POST: /Account/GenerateMcpToken -> Kullanici icin yeni kisisel MCP anahtari uretir.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateMcpToken()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        // Gercek anahtari sadece bir kez ekranda gosterecegiz; veritabanina yalnizca SHA-256 ozetini kaydediyoruz.
        var yeniToken = TokenYardimcisi.YeniTokenUret();
        kullanici.McpTokenHash = TokenYardimcisi.Hashle(yeniToken);
        kullanici.McpTokenOlusturmaTarihi = DateTime.Now;

        await _userManager.UpdateAsync(kullanici);

        TempData["YeniMcpToken"] = yeniToken;
        TempData["Basari"] = "Yeni MCP erişim anahtarınız oluşturuldu. Bu anahtar yalnızca şimdi gösterilir, lütfen kaydedin.";
        return RedirectToAction(nameof(Profile));
    }

    // POST: /Account/RevokeMcpToken -> Mevcut MCP anahtarini iptal eder.
    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RevokeMcpToken()
    {
        var kullanici = await _userManager.GetUserAsync(User);
        if (kullanici == null)
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        kullanici.McpTokenHash = null;
        kullanici.McpTokenOlusturmaTarihi = null;

        await _userManager.UpdateAsync(kullanici);

        TempData["Basari"] = "MCP erişim anahtarınız iptal edildi.";
        return RedirectToAction(nameof(Profile));
    }

    private static string HataMesajiniTurkcelestir(IdentityError hata)
    {
        return hata.Code switch
        {
            "DuplicateEmail" or "DuplicateUserName" => "Bu e-posta adresi ile zaten bir hesap kayıtlı.",
            "InvalidEmail" => "Geçerli bir e-posta adresi giriniz.",
            "PasswordTooShort" => "Şifre en az 3 karakter olmalıdır.",
            _ => hata.Description
        };
    }
}
