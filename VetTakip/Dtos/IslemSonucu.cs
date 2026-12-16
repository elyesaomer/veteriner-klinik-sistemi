namespace VetTakip.Dtos;

/// <summary>
/// Servis katmanindaki islemlerin sonucunu (basarili mi, mesaj, veri ve HTTP durum kodu) tek bicimde tasir.
/// Boylece ayni servisi cagiran MVC Controller, REST API ve MCP araclari tutarli yanit uretir.
/// </summary>
public class IslemSonucu<T>
{
    public bool Basarili { get; init; }
    public string Mesaj { get; init; } = string.Empty;
    public T? Veri { get; init; }
    public int HttpDurumKodu { get; init; } = 200;

    public static IslemSonucu<T> Tamam(T veri, string mesaj = "", int httpDurumKodu = 200) => new()
    {
        Basarili = true,
        Veri = veri,
        Mesaj = mesaj,
        HttpDurumKodu = httpDurumKodu
    };

    public static IslemSonucu<T> Hata(string mesaj, int httpDurumKodu = 400) => new()
    {
        Basarili = false,
        Mesaj = mesaj,
        HttpDurumKodu = httpDurumKodu
    };
}
