using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Bir veteriner hekimin haftanin hangi gununde, hangi saatler arasinda randevuya musait oldugunu tutar.
/// </summary>
public class VeterinerMusaitlik
{
    public int Id { get; set; }

    // Hangi veterinere ait oldugunu gosteren yabanci anahtar (Foreign Key).
    [Required]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    // C#'in hazir haftanin gunu enum'i (Pazar=0, Pazartesi=1, ..., Cumartesi=6).
    [Required(ErrorMessage = "Gün seçimi zorunludur.")]
    [Display(Name = "Gün")]
    public DayOfWeek Gun { get; set; }

    // Ornegin 09:00.
    [Required(ErrorMessage = "Başlangıç saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Başlangıç Saati")]
    public TimeSpan BaslangicSaati { get; set; }

    // Ornegin 17:00.
    [Required(ErrorMessage = "Bitiş saati zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Bitiş Saati")]
    public TimeSpan BitisSaati { get; set; }
}
