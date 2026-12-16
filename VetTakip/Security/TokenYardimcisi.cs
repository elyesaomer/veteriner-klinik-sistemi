using System.Security.Cryptography;
using System.Text;

namespace VetTakip.Security;

/// <summary>
/// Kullanicilarin MCP (yapay zeka asistani) baglantisi icin kisisel erisim anahtari uretir
/// ve veritabaninda guvenli saklamak icin SHA-256 ile ozetler (hashler).
/// </summary>
public static class TokenYardimcisi
{
    /// <summary>
    /// Tahmin edilemeyecek (kriptografik olarak guvenli) 32 baytlik rastgele bir anahtar uretir.
    /// Basina okunabilirlik icin "vt_" oneki eklenir.
    /// </summary>
    public static string YeniTokenUret()
    {
        var rastgeleBaytlar = RandomNumberGenerator.GetBytes(32);
        var metin = Convert.ToBase64String(rastgeleBaytlar)
            .Replace("+", "-")
            .Replace("/", "_")
            .TrimEnd('=');

        return $"vt_{metin}";
    }

    /// <summary>
    /// Verilen anahtarin geri donusturulemeyen SHA-256 ozetini (kucuk harfli hex metin) hesaplar.
    /// Boylece veritabani ele gecirilse bile kullanicinin gercek MCP anahtari gorunmez.
    /// </summary>
    public static string Hashle(string token)
    {
        var baytlar = Encoding.UTF8.GetBytes(token.Trim());
        var ozet = SHA256.HashData(baytlar);
        return Convert.ToHexString(ozet).ToLowerInvariant();
    }
}
