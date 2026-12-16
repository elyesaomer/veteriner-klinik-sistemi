using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Bir randevunun yasam dongusundeki durumlari.
/// Yeni alinan her randevu "Bekliyor" olarak baslar; Admin veya ilgili veteriner onaylar/reddeder.
/// </summary>
public enum RandevuDurumu
{
    [Display(Name = "Bekliyor")]
    Bekliyor = 0,

    [Display(Name = "Onaylandı")]
    Onaylandi = 1,

    [Display(Name = "Reddedildi")]
    Reddedildi = 2,

    [Display(Name = "Tamamlandı")]
    Tamamlandi = 3
}
