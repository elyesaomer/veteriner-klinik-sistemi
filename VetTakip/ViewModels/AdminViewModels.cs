using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using VetTakip.Dtos;
using VetTakip.Models;

namespace VetTakip.ViewModels;

/// <summary>
/// Ana sayfada klinik bilgileri, aktif hizmetler ve veteriner hekimleri gostermek icin kullanilir.
/// </summary>
public class HomeIndexViewModel
{
    public Klinik? Klinik { get; set; }
    public IReadOnlyList<HizmetDto> Hizmetler { get; set; } = Array.Empty<HizmetDto>();
    public IReadOnlyList<VeterinerDto> Veterinerler { get; set; } = Array.Empty<VeterinerDto>();
}

/// <summary>
/// Admin panelinin ozet ekranindaki sayaclari ve son randevulari tasir.
/// </summary>
public class AdminDashboardViewModel
{
    public Klinik? Klinik { get; set; }
    public int HizmetSayisi { get; set; }
    public int VeterinerSayisi { get; set; }
    public int HayvanSayisi { get; set; }
    public int BekleyenRandevuSayisi { get; set; }
    public int ToplamRandevuSayisi { get; set; }
    public List<Randevu> SonRandevular { get; set; } = new();
}

/// <summary>
/// Veteriner ekleme ve duzenleme formlari icin gorunum modeli.
/// Hizmet secimleri (N-N) ve istege bagli giris hesabi (Veteriner rolu) bilgilerini birlikte tasir.
/// </summary>
public class VeterinerFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Geçerli bir telefon numarası giriniz.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [StringLength(500, ErrorMessage = "Kısa bilgi en fazla 500 karakter olabilir.")]
    [Display(Name = "Kısa Bilgi")]
    public string? Biyografi { get; set; }

    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    // Formdaki onay kutularindan (checkbox) secilen hizmetlerin Id listesi.
    [Display(Name = "Verebildiği Hizmetler")]
    public List<int> SecilenHizmetIds { get; set; } = new();

    // Sayfada tum hizmetleri listelemek icin doldurulur (formdan gelen veri degildir).
    [ValidateNever]
    public List<Hizmet> TumHizmetler { get; set; } = new();

    // Duzenleme ekraninda mevcut bagli hesabi gostermek icin.
    public string? MevcutBagliEmail { get; set; }

    // Admin isterse hekim icin yeni bir giris hesabi ("Veteriner" rolunde) olusturup baglayabilir.
    [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
    [Display(Name = "Giriş E-postası (İsteğe Bağlı)")]
    public string? KullaniciEmail { get; set; }

    [DataType(DataType.Password)]
    [Display(Name = "Giriş Şifresi (En az 3 karakter)")]
    public string? KullaniciSifre { get; set; }
}

/// <summary>
/// Bir veteriner hekimin haftalik musaitlik saatlerini listeleme ve yeni aralik ekleme ekrani modeli.
/// </summary>
public class MusaitlikYonetimViewModel
{
    public int VeterinerId { get; set; }

    // Yalnizca sayfada baslik gostermek icin doldurulur; POST formunda gonderilmez.
    [ValidateNever]
    public string VeterinerAdSoyad { get; set; } = string.Empty;

    [ValidateNever]
    public Klinik? Klinik { get; set; }

    [ValidateNever]
    public List<VeterinerMusaitlik> MevcutMusaitlikler { get; set; } = new();

    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;

    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; } = new(9, 0, 0);

    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; } = new(17, 0, 0);
}
