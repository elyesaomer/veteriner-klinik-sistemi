using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace VetTakip.ViewModels;

/// <summary>
/// Randevu olusturma ve duzenleme formlari icin gorunum modeli.
/// Tarih ve saat ayri alanlarda alinir; Controller'da birlestirilip ortak IRandevuServisi'ne gonderilir.
/// </summary>
public class RandevuFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner hekim seçiniz.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Tarih seçimi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Randevu Tarihi")]
    public DateTime Tarih { get; set; } = DateTime.Today.AddDays(1);

    [Required(ErrorMessage = "Saat seçimi zorunludur.")]
    [DataType(DataType.Time)]
    [Display(Name = "Randevu Saati")]
    public TimeSpan Saat { get; set; } = new(10, 0, 0);

    [StringLength(400, ErrorMessage = "Not en fazla 400 karakter olabilir.")]
    [Display(Name = "Şikâyet / Not (İsteğe Bağlı)")]
    public string? SikayetNotu { get; set; }

    [ValidateNever]
    public List<SelectListItem> HayvanSecenekleri { get; set; } = new();
    [ValidateNever]
    public List<SelectListItem> HizmetSecenekleri { get; set; } = new();
    [ValidateNever]
    public List<SelectListItem> VeterinerSecenekleri { get; set; } = new();
}
