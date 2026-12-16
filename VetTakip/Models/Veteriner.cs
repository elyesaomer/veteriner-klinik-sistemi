using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Klinikte gorev yapan veteriner hekimlerin bilgilerini tutar.
/// </summary>
public class Veteriner
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hekim adı soyadı zorunludur.")]
    [StringLength(100, ErrorMessage = "Ad soyad en fazla 100 karakter olabilir.")]
    [Display(Name = "Ad Soyad")]
    public string AdSoyad { get; set; } = string.Empty;

    // Ornegin: "Kucuk Hayvan", "Cerrahi", "Dermatoloji", "Egzotik Hayvan".
    [Required(ErrorMessage = "Uzmanlık alanı zorunludur.")]
    [StringLength(150, ErrorMessage = "Uzmanlık alanı en fazla 150 karakter olabilir.")]
    [Display(Name = "Uzmanlık Alanı")]
    public string UzmanlikAlani { get; set; } = string.Empty;

    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string? Telefon { get; set; }

    [StringLength(500, ErrorMessage = "Kısa bilgi en fazla 500 karakter olabilir.")]
    [Display(Name = "Kısa Bilgi")]
    public string? Biyografi { get; set; }

    // Gecmis randevusu olan bir hekimi silmek yerine pasife alabilmek icin kullanilir.
    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    // Yabanci anahtar (Foreign Key): Hekimin sisteme giris yaptigi Identity kullanici hesabi.
    // Boylece hekim giris yaptiginda sadece kendi randevularini gorup onaylayabilir/reddedebilir.
    [Display(Name = "Bağlı Kullanıcı Hesabı")]
    public string? KullaniciId { get; set; }
    public ApplicationUser? Kullanici { get; set; }

    // Coktan coga (N-N) iliski: Hekimin verebildigi hizmetler (VeterinerHizmet ara tablosu ile).
    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();

    // 1-N iliski: Hekimin haftalik musait oldugu gun ve saat araliklari.
    public ICollection<VeterinerMusaitlik> Musaitlikler { get; set; } = new List<VeterinerMusaitlik>();

    // 1-N iliski: Hekime alinmis tum randevular.
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
