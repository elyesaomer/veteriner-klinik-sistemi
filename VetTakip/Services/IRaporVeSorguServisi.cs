using VetTakip.Dtos;
using VetTakip.Models;

namespace VetTakip.Services;

/// <summary>
/// LINQ tabanli sorgu, asi takvimi ve raporlama islemlerinin ortak sozlesmesi.
/// REST API, Raporlama sayfasi ve MCP araclari ayni servisi kullanir.
/// </summary>
public interface IRaporVeSorguServisi
{
    Task<IReadOnlyList<HizmetDto>> AktifHizmetleriGetirAsync();
    Task<IReadOnlyList<VeterinerDto>> VeterinerleriGetirAsync(string? uzmanlik = null, int? hizmetId = null);
    Task<IslemSonucu<HayvanAsiTakvimiDto>> HayvanAsiTakvimiByIdAsync(int evcilHayvanId, string kullaniciId, bool adminMi, bool veterinerMi);
    Task<IslemSonucu<HayvanAsiTakvimiDto>> HayvanAsiTakvimiByAdAsync(string hayvanAdi, string kullaniciId);
    Task<IReadOnlyList<EvcilHayvan>> KullanicininHayvanlariniGetirAsync(string kullaniciId);
    Task<CiroRaporOzetDto> HizmetCiroRaporuGetirAsync();
}
