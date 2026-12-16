using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Bir evcil hayvana yapilan asilari ve varsa bir sonraki doz tarihini tutar.
/// </summary>
public class AsiKaydi
{
    public int Id { get; set; }

    // Asinin hangi evcil hayvana ait oldugunu gosteren yabanci anahtar (Foreign Key).
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    // Ornegin: Kuduz, Karma Asi, Losemi.
    [Required(ErrorMessage = "Aşı adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Aşı adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Aşı Adı")]
    public string AsiAdi { get; set; } = string.Empty;

    [Required(ErrorMessage = "Yapıldığı tarih zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Yapıldığı Tarih")]
    public DateTime YapildigiTarih { get; set; }

    // Tek dozluk asilarda bos birakilabilmesi icin nullable (DateTime?) tanimlandi.
    [DataType(DataType.Date)]
    [Display(Name = "Bir Sonraki Doz Tarihi")]
    public DateTime? SonrakiDozTarihi { get; set; }

    [StringLength(300, ErrorMessage = "Not en fazla 300 karakter olabilir.")]
    [Display(Name = "Not")]
    public string? Not { get; set; }
}
