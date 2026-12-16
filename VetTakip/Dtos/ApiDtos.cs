using System.ComponentModel.DataAnnotations;

namespace VetTakip.Dtos;

// DTO (Data Transfer Object) siniflari:
// REST API ve MCP disariya veritabanindaki ham entity'leri (ornegin PasswordHash, McpTokenHash gibi gizli alanlari)
// gondermek yerine yalnizca gerekli ve temiz alanlari bu siniflar uzerinden dondurur.

public class HizmetDto
{
    public int Id { get; set; }
    public string Ad { get; set; } = string.Empty;
    public string? Aciklama { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public bool AktifMi { get; set; }
}

public class MusaitlikDto
{
    public int Id { get; set; }
    public DayOfWeek Gun { get; set; }
    public string GunAdi { get; set; } = string.Empty;
    public string BaslangicSaati { get; set; } = string.Empty;
    public string BitisSaati { get; set; } = string.Empty;
}

public class VeterinerDto
{
    public int Id { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string? Telefon { get; set; }
    public string? Biyografi { get; set; }
    public bool AktifMi { get; set; }
    public List<string> Hizmetler { get; set; } = new();
    public List<MusaitlikDto> Musaitlikler { get; set; } = new();
}

public class UygunSaatDto
{
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public string BaslangicSaati { get; set; } = string.Empty;
    public string BitisSaati { get; set; } = string.Empty;
    public DateTime BaslangicZamani { get; set; }
}

public class UygunVeterinerDto
{
    public int VeterinerId { get; set; }
    public string AdSoyad { get; set; } = string.Empty;
    public string UzmanlikAlani { get; set; } = string.Empty;
    public List<string> BosSaatler { get; set; } = new();
}

public class AsiKaydiDto
{
    public int Id { get; set; }
    public string AsiAdi { get; set; } = string.Empty;
    public string YapildigiTarih { get; set; } = string.Empty;
    public string? SonrakiDozTarihi { get; set; }
    public bool YaklasanMi { get; set; }
    public bool GecikmisMi { get; set; }
    public string? Not { get; set; }
}

public class HayvanAsiTakvimiDto
{
    public int EvcilHayvanId { get; set; }
    public string HayvanAdi { get; set; } = string.Empty;
    public string Tur { get; set; } = string.Empty;
    public string Irk { get; set; } = string.Empty;
    public List<AsiKaydiDto> GecmisAsilar { get; set; } = new();
    public List<AsiKaydiDto> YaklasanAsilar { get; set; } = new();
}

public class RandevuDto
{
    public int Id { get; set; }
    public int EvcilHayvanId { get; set; }
    public string EvcilHayvanAdi { get; set; } = string.Empty;
    public string SahipAdSoyad { get; set; } = string.Empty;
    public int VeterinerId { get; set; }
    public string VeterinerAdSoyad { get; set; } = string.Empty;
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public DateTime BaslangicZamani { get; set; }
    public DateTime BitisZamani { get; set; }
    public int SureDakika { get; set; }
    public decimal Ucret { get; set; }
    public string Durum { get; set; } = string.Empty;
    public string? SikayetNotu { get; set; }
    public string? MuayeneNotu { get; set; }
}

/// <summary>
/// Yeni randevu olusturma veya guncelleme istegi (MVC, REST API ve MCP ayni nesneyi kullanir).
/// </summary>
public class RandevuOlusturIstekDto
{
    [Required(ErrorMessage = "Evcil hayvan seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir evcil hayvan seçiniz.")]
    public int EvcilHayvanId { get; set; }

    [Required(ErrorMessage = "Veteriner hekim seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir veteriner hekim seçiniz.")]
    public int VeterinerId { get; set; }

    [Required(ErrorMessage = "Hizmet seçimi zorunludur.")]
    [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir hizmet seçiniz.")]
    public int HizmetId { get; set; }

    [Required(ErrorMessage = "Randevu tarih ve saati zorunludur.")]
    public DateTime BaslangicZamani { get; set; }

    [StringLength(400, ErrorMessage = "Not en fazla 400 karakter olabilir.")]
    public string? SikayetNotu { get; set; }
}

public class HizmetRaporDto
{
    public int HizmetId { get; set; }
    public string HizmetAdi { get; set; } = string.Empty;
    public int ToplamRandevuSayisi { get; set; }
    public int BekleyenSayisi { get; set; }
    public int OnaylananSayisi { get; set; }
    public int TamamlananSayisi { get; set; }
    public int ReddedilenSayisi { get; set; }
    // Yalnizca tamamlanmis randevularin toplami.
    public decimal GerceklesenCiro { get; set; }
    // Onaylanmis + tamamlanmis randevularin toplami (bekleyen ve reddedilen haric).
    public decimal OnayliVeTamamlananCiro { get; set; }
}

public class CiroRaporOzetDto
{
    public int GenelRandevuSayisi { get; set; }
    public decimal GenelGerceklesenCiro { get; set; }
    public decimal GenelOnayliVeTamamlananCiro { get; set; }
    public List<HizmetRaporDto> Hizmetler { get; set; } = new();
}
