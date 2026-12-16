namespace VetTakip.Models;

/// <summary>
/// Sistemde kullanilan rol isimlerini tek yerde tutar.
/// Boylece kodun farkli yerlerinde "Admin" yerine yanlislikla "admin" yazma hatasi onlenir.
/// </summary>
public static class Roller
{
    public const string Admin = "Admin";
    public const string Veteriner = "Veteriner";
    public const string Uye = "Uye";
}
