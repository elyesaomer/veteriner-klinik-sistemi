using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Veteriner kliniginin genel bilgilerini ve calisma saatlerini tutar.
/// Odev kapsaminda tek klinik uzerinden calisildigi icin sistemde 1 kayit bulunur ve Admin tarafindan duzenlenir.
/// </summary>
public class Klinik
{
    // Birincil anahtar (Primary Key): her kaydi benzersiz tanimlar.
    public int Id { get; set; }

    [Required(ErrorMessage = "Klinik adı zorunludur.")]
    [StringLength(120, ErrorMessage = "Klinik adı en fazla 120 karakter olabilir.")]
    [Display(Name = "Klinik Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Adres alanı zorunludur.")]
    [StringLength(300, ErrorMessage = "Adres en fazla 300 karakter olabilir.")]
    [Display(Name = "Adres")]
    public string Adres { get; set; } = string.Empty;

    [Required(ErrorMessage = "Telefon alanı zorunludur.")]
    [StringLength(20, ErrorMessage = "Telefon en fazla 20 karakter olabilir.")]
    [Display(Name = "Telefon")]
    public string Telefon { get; set; } = string.Empty;

    // Kullaniciya ana sayfada gostermek icin aciklama (ornegin: "Pazartesi - Cumartesi").
    [Required(ErrorMessage = "Çalışma günleri zorunludur.")]
    [StringLength(100, ErrorMessage = "Çalışma günleri en fazla 100 karakter olabilir.")]
    [Display(Name = "Çalışma Günleri")]
    public string CalismaGunleri { get; set; } = string.Empty;

    // Klinigin gunluk acilis saati (randevu saatleri bu saatten once olamaz).
    [Required(ErrorMessage = "Açılış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Açılış Saati")]
    public TimeSpan AcilisSaati { get; set; }

    // Klinigin gunluk kapanis saati (randevu bitisi bu saati gecemez).
    [Required(ErrorMessage = "Kapanış saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Kapanış Saati")]
    public TimeSpan KapanisSaati { get; set; }
}
