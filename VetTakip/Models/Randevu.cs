using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VetTakip.Models;

/// <summary>
/// Hayvan sahibinin bir evcil hayvan icin aldigi randevuyu, durumunu ve muayene notunu tutar.
/// </summary>
public class Randevu
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Display(Name = "Evcil Hayvan")]
    public int EvcilHayvanId { get; set; }
    public EvcilHayvan? EvcilHayvan { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Display(Name = "Veteriner Hekim")]
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Display(Name = "Hizmet")]
    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }

    // Randevunun baslangic tarih ve saati (ornegin: 2026-12-20 10:30).
    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    [Display(Name = "Tarih ve Saat")]
    public DateTime BaslangicZamani { get; set; }

    // Randevu olusturuldugu andaki hizmet suresi ve ucreti burada ayrica saklanir.
    // Boylece ileride hizmete zam gelirse veya suresi degisirse eski randevular etkilenmez.
    [Range(10, 360)]
    [Display(Name = "Süre (Dakika)")]
    public int SureDakika { get; set; }

    [Range(0, 100000)]
    [Display(Name = "Ücret (TL)")]
    public decimal Ucret { get; set; }

    // Yeni olusturulan randevular her zaman "Bekliyor" olarak baslar.
    [Display(Name = "Durum")]
    public RandevuDurumu Durum { get; set; } = RandevuDurumu.Bekliyor;

    // Hayvan sahibinin randevu alirken ekleyebilecegi kisa aciklama.
    [StringLength(400, ErrorMessage = "Not en fazla 400 karakter olabilir.")]
    [Display(Name = "Şikâyet / Not")]
    public string? SikayetNotu { get; set; }

    // Randevu tamamlandiginda veteriner hekimin girdigi muayene notu.
    [StringLength(1000, ErrorMessage = "Muayene notu en fazla 1000 karakter olabilir.")]
    [Display(Name = "Muayene Notu")]
    public string? MuayeneNotu { get; set; }

    [Display(Name = "Oluşturma Tarihi")]
    public DateTime OlusturmaTarihi { get; set; } = DateTime.Now;

    // Veritabaninda ayri kolon olusturmaz ([NotMapped]); baslangica sureyi ekleyip bitisi hesaplar.
    // Cakisma kontrollerinde kolaylik saglar.
    [NotMapped]
    public DateTime BitisZamani => BaslangicZamani.AddMinutes(SureDakika);
}
