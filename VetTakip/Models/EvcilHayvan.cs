using System.ComponentModel.DataAnnotations;

namespace VetTakip.Models;

/// <summary>
/// Hayvan sahiplerinin sisteme kaydettigi evcil hayvanlari temsil eder.
/// </summary>
public class EvcilHayvan
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Hayvan adı zorunludur.")]
    [StringLength(80, ErrorMessage = "Hayvan adı en fazla 80 karakter olabilir.")]
    [Display(Name = "Hayvan Adı")]
    public string Ad { get; set; } = string.Empty;

    // Ornegin: Kedi, Kopek, Kus, Tavsan.
    [Required(ErrorMessage = "Tür alanı zorunludur.")]
    [StringLength(50, ErrorMessage = "Tür en fazla 50 karakter olabilir.")]
    [Display(Name = "Tür")]
    public string Tur { get; set; } = string.Empty;

    // Ornegin: Tekir, Golden Retriever, British Shorthair.
    [Required(ErrorMessage = "Irk alanı zorunludur.")]
    [StringLength(80, ErrorMessage = "Irk en fazla 80 karakter olabilir.")]
    [Display(Name = "Irk")]
    public string Irk { get; set; } = string.Empty;

    [Required(ErrorMessage = "Doğum tarihi zorunludur.")]
    [DataType(DataType.Date)]
    [Display(Name = "Doğum Tarihi")]
    public DateTime DogumTarihi { get; set; }

    [Required(ErrorMessage = "Kilo alanı zorunludur.")]
    [Range(0.05, 250, ErrorMessage = "Kilo 0.05 ile 250 kg arasında olmalıdır.")]
    [Display(Name = "Kilo (kg)")]
    public decimal Kilo { get; set; }

    // Guvenlik (IDOR) acisindan kritik alan: Hayvanin hangi uyeye ait oldugunu tutar.
    // Formdan gelen veriye guvenilmez; sunucu tarafinda giris yapan kullanicinin Id'si atanir.
    [Required]
    public string SahipId { get; set; } = string.Empty;
    public ApplicationUser? Sahip { get; set; }

    // 1-N iliski: Hayvana yapilan ve planlanan asi kayitlari.
    public ICollection<AsiKaydi> AsiKayitlari { get; set; } = new List<AsiKaydi>();

    // 1-N iliski: Hayvan icin alinmis randevular.
    public ICollection<Randevu> Randevular { get; set; } = new List<Randevu>();
}
