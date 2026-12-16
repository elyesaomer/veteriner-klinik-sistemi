using System.ComponentModel.DataAnnotations;

namespace VetTakip.ViewModels;

/// <summary>
/// Giris (Login) formundan gelen bilgileri tasir ve hem tarayici hem sunucu tarafinda dogrular.
/// </summary>
public class LoginViewModel
{
    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Display(Name = "Beni Hatırla")]
    public bool BeniHatirla { get; set; }

    // Kullanici korumali bir sayfaya giris yapmadan tikladiysa, giristen sonra oraya donmesi icin tutulur.
    public string? ReturnUrl { get; set; }
}

/// <summary>
/// Yeni uye kayit (Register) formu.
/// Guvenlik geregi burada Rol alani YOKTUR; kayit olan herkes sunucuda otomatik "Uye" rolune atanir.
/// </summary>
public class RegisterViewModel
{
    [Required(ErrorMessage = "Ad soyad zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "E-posta adresi zorunludur.")]
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "E-posta")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon (İsteğe Bağlı)")]
    public string? Telefon { get; set; }

    [Required(ErrorMessage = "Şifre zorunludur.")]
    [StringLength(100, MinimumLength = 3, ErrorMessage = "Şifre en az 3 karakter olmalıdır.")]
    [DataType(DataType.Password)]
    [Display(Name = "Şifre")]
    public string Sifre { get; set; } = string.Empty;

    [Required(ErrorMessage = "Şifre tekrarı zorunludur.")]
    [DataType(DataType.Password)]
    [Compare(nameof(Sifre), ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
    [Display(Name = "Şifre Tekrar")]
    public string SifreTekrar { get; set; } = string.Empty;
}

/// <summary>
/// Kullanici profili ve kisisel MCP erisim anahtari yonetimi sayfasi icin gorunum modeli.
/// </summary>
public class ProfileViewModel
{
    public string AdSoyad { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public IList<string> Roller { get; set; } = new List<string>();
    public bool McpTokenVarMi { get; set; }
    public DateTime? McpTokenOlusturmaTarihi { get; set; }

    // Sadece yeni anahtar uretildigi anda tek seferlik gosterilir (TempData ile tasinir).
    public string? YeniUretilenToken { get; set; }
}
