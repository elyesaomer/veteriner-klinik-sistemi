namespace VetTakip.Models;

/// <summary>
/// Veteriner ve Hizmet arasindaki coktan coga (N-N) iliskiyi kuran ara tablo.
/// Bir veteriner birden fazla hizmet verebilir; bir hizmeti de birden fazla veteriner verebilir.
/// </summary>
public class VeterinerHizmet
{
    // Ikisi birlikte birlesik birincil anahtar (Composite Primary Key) olarak AppDbContext'te tanimlanir.
    public int VeterinerId { get; set; }
    public Veteriner? Veteriner { get; set; }

    public int HizmetId { get; set; }
    public Hizmet? Hizmet { get; set; }
}
