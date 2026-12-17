using System.ComponentModel.DataAnnotations;

namespace VetTakip.ViewModels;

/// <summary>
/// Evcil hayvan ekleme ve duzenleme formlari icin gorunum modeli.
/// Guvenlik (over-posting / IDOR) geregi burada SahipId alani YOKTUR;
/// sahibi her zaman sunucu tarafinda giris yapan kullanicidan atanir.
/// </summary>
public class EvcilHayvanFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Hayvan adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Hayvan Adı")]
    public string Ad { get; set; } = string.Empty;

    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; } = DateTime.Today.AddYears(-1);

    [Required(ErrorMessage = "Kilo alanı zorunludur.")]
    [Range(0.05, 250, ErrorMessage = "Kilo 0.05 ile 250 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }
}
