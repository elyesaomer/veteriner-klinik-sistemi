using VetTakip.Dtos;
using VetTakip.Models;

namespace VetTakip.Services;

/// <summary>
/// Randevu ve musaitlik is kurallarinin tek sozlesmesi.
/// MVC sayfalari, REST API ve MCP araclari ayni servisi kullanir; boylece is kurallari tek yerde kalir.
/// </summary>
public interface IRandevuServisi
{
    Task<IReadOnlyList<UygunSaatDto>> UygunSaatleriGetirAsync(int hizmetId, DateTime tarih, int? haricRandevuId = null);
    Task<IReadOnlyList<UygunVeterinerDto>> UygunVeterinerleriGetirAsync(int hizmetId, DateTime tarih);
    Task<IslemSonucu<RandevuDto>> RandevuOlusturAsync(RandevuOlusturIstekDto istek, string kullaniciId, bool adminMi);
    Task<IslemSonucu<RandevuDto>> RandevuGuncelleAsync(int randevuId, RandevuOlusturIstekDto istek, string kullaniciId, bool adminMi);
    Task<IslemSonucu<RandevuDto>> DurumDegistirAsync(int randevuId, RandevuDurumu yeniDurum, string? muayeneNotu, string kullaniciId, bool adminMi, bool veterinerMi);
    Task<IslemSonucu<RandevuDto>> MuayeneNotuKaydetAsync(int randevuId, string? muayeneNotu, string kullaniciId, bool adminMi, bool veterinerMi);
    Task<IslemSonucu<bool>> RandevuSilAsync(int randevuId, string kullaniciId, bool adminMi);
    bool RandevuGorebilirMi(Randevu randevu, string kullaniciId, bool adminMi, bool veterinerMi);
    RandevuDto DtoyaCevir(Randevu randevu);
}
