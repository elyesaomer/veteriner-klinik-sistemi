using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace VetTakip.Models;

/// <summary>
/// Sisteme giris yapan tum kullanicilari (Admin, Veteriner, Uye) temsil eder.
/// ASP.NET Core Identity'nin hazir IdentityUser sinifindan miras alir;
/// bu sayede Email, PasswordHash, PhoneNumber gibi alanlar otomatik gelir.
/// </summary>
public class ApplicationUser : IdentityUser
{
    // Kullanicinin ekranda gorunecek ad ve soyadi (zorunlu alan).
    [Required(ErrorMessage = "Ad soyad alanı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // MCP (yapay zeka asistani) baglantisi icin kullanicinin urettigi kisisel anahtarin SHA-256 ozeti (hash).
    // Guvenlik geregi anahtarin kendisi veritabaninda acik halde saklanmaz.
    [StringLength(128)]
    public string? McpTokenHash { get; set; }

    // Kisisel MCP anahtarinin en son ne zaman olusturuldugunu profil sayfasinda gostermek icin tutulur.
    [Display(Name = "MCP Anahtarı Oluşturma Tarihi")]
    public DateTime? McpTokenOlusturmaTarihi { get; set; }

    // 1'e cok (1-N) iliski: Bir uye (hayvan sahibi) birden fazla evcil hayvan kaydedebilir.
    public ICollection<EvcilHayvan> EvcilHayvanlar { get; set; } = new List<EvcilHayvan>();

    // 1'e 0..1 iliski: Kullanici "Veteriner" rolundeyse sistemdeki hekim kaydiyla buradan eslesir.
    public Veteriner? VeterinerProfili { get; set; }
}
