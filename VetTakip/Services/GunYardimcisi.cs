using VetTakip.Models;

namespace VetTakip.Services;

/// <summary>
/// Haftanin gunleri ve randevu durumlari icin Turkce gorunum ve siralama yardimcilari.
/// </summary>
public static class GunYardimcisi
{
    public static string TurkceGunAdi(DayOfWeek gun) => gun switch
    {
        DayOfWeek.Monday => "Pazartesi",
        DayOfWeek.Tuesday => "Salı",
        DayOfWeek.Wednesday => "Çarşamba",
        DayOfWeek.Thursday => "Perşembe",
        DayOfWeek.Friday => "Cuma",
        DayOfWeek.Saturday => "Cumartesi",
        DayOfWeek.Sunday => "Pazar",
        _ => gun.ToString()
    };

    // Turkiye'de hafta Pazartesi basladigi icin siralama numarasi (1=Pazartesi ... 7=Pazar).
    public static int GunSirasi(DayOfWeek gun) => gun == DayOfWeek.Sunday ? 7 : (int)gun;

    public static string DurumMetni(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "Bekliyor",
        RandevuDurumu.Onaylandi => "Onaylandı",
        RandevuDurumu.Reddedildi => "Reddedildi",
        RandevuDurumu.Tamamlandi => "Tamamlandı",
        _ => durum.ToString()
    };

    public static string DurumRozetSinifi(RandevuDurumu durum) => durum switch
    {
        RandevuDurumu.Bekliyor => "bg-warning text-dark",
        RandevuDurumu.Onaylandi => "bg-primary",
        RandevuDurumu.Reddedildi => "bg-danger",
        RandevuDurumu.Tamamlandi => "bg-success",
        _ => "bg-secondary"
    };
}
