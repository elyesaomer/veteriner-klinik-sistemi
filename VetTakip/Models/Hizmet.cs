using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Klinigin sundugu hizmetleri (muayene, asi, kisirlastirma, dis temizligi, tiras vb.) tutar.
/// </summary>
public class Hizmet
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hizmet adı zorunludur.")]
    [StringLength(100, ErrorMessage = "Hizmet adı en fazla 100 karakter olabilir.")]
    [Display(Name = "Hizmet Adı")]
    public string Ad { get; set; } = string.Empty;

    [StringLength(400, ErrorMessage = "Açıklama en fazla 400 karakter olabilir.")]
    [Display(Name = "Açıklama")]
    public string? Aciklama { get; set; }

    // Hizmetin dakika cinsinden suresi; randevu cakisma hesabina bu sure dahil edilir.
    [Required(ErrorMessage = "Süre zorunludur.")]
    [Range(10, 360, ErrorMessage = "Süre 10 ile 360 dakika arasında olmalıdır.")]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    // Hizmetin guncel ucreti (TL).
    [Required(ErrorMessage = "Ücret zorunludur.")]
    [Range(0, 100000, ErrorMessage = "Ücret 0 ile 100.000 TL arasında olmalıdır.")]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    // Pasif yapilan hizmetler gecmis randevularda korunur ama yeni randevularda secilemez.
    [Display(Name = "Aktif mi?")]
    public bool AktifMi { get; set; } = true;

    // Coktan coga (N-N) iliski: Bu hizmeti hangi veterinerlerin verebildigini ara tablo uzerinden tutar.
    public ICollection<VeterinerHizmet> VeterinerHizmetler { get; set; } = new List<VeterinerHizmet>();

    // 1-N iliski: Bu hizmet icin alinmis tum randevular.
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
