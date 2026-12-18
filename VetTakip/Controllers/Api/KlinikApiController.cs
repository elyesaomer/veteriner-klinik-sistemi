using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetTakip.Data;
using VetTakip.Dtos;
using VetTakip.Models;
using VetTakip.Services;

namespace VetTakip.Controllers.Api;

/// <summary>
/// LINQ tabanli sorgulama, raporlama ve randevu islemleri icin REST API uclari.
/// Tum uclar ham veritabani entity'si yerine DTO dondurur, dogru HTTP durum kodlarini (200, 201, 400, 401, 403, 404, 409) kullanir
/// ve MVC / MCP ile ayni ortak servis katmanini cagirir.
/// </summary>
[ApiController]
[Route("api/klinik")]
public class KlinikApiController : ControllerBase
{
    private readonly AppDbContext _db;
    private readonly IRandevuServisi _randevuServisi;
    private readonly IRaporVeSorguServisi _sorguServisi;

    public KlinikApiController(
        AppDbContext db,
        IRandevuServisi randevuServisi,
        IRaporVeSorguServisi sorguServisi)
    {
        _db = db;
        _randevuServisi = randevuServisi;
        _sorguServisi = sorguServisi;
    }

    private string? KullaniciId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private bool AdminMi => User.IsInRole(Roller.Admin);
    private bool VeterinerMi => User.IsInRole(Roller.Veteriner);

    // GET: /api/klinik/hizmetler
    // Aktif hizmetleri DTO listesi olarak dondurur (200 OK).
    [HttpGet("hizmetler")]
    public async Task<ActionResult<IReadOnlyList<HizmetDto>>> HizmetleriGetir()
    {
        var hizmetler = await _sorguServisi.AktifHizmetleriGetirAsync();
        return Ok(hizmetler);
    }

    // GET: /api/klinik/veterinerler?uzmanlik=Cerrahi&hizmetId=1
    // Tum aktif veterinerleri (istege bagli uzmanlik ve hizmetId LINQ filtresiyle) dondurur (200 OK).
    [HttpGet("veterinerler")]
    public async Task<ActionResult<IReadOnlyList<VeterinerDto>>> VeterinerleriGetir(
        [FromQuery] string? uzmanlik = null,
        [FromQuery] int? hizmetId = null)
    {
        if (hizmetId.HasValue && hizmetId.Value <= 0)
        {
            return BadRequest(new { mesaj = "hizmetId pozitif bir tam sayı olmalıdır." });
        }

        var liste = await _sorguServisi.VeterinerleriGetirAsync(uzmanlik, hizmetId);
        return Ok(liste);
    }

    // GET: /api/klinik/veterinerler/1
    // Tek bir veterineri dondurur; yoksa 404 Not Found.
    [HttpGet("veterinerler/{id:int}")]
    public async Task<ActionResult<VeterinerDto>> VeterinerGetir(int id)
    {
        var liste = await _sorguServisi.VeterinerleriGetirAsync();
        var vet = liste.FirstOrDefault(v => v.Id == id);
        if (vet == null)
        {
            return NotFound(new { mesaj = "Veteriner hekim bulunamadı." });
        }
        return Ok(vet);
    }

    // GET: /api/klinik/veterinerler/uygun?hizmetId=1&tarih=2026-12-20
    // Belirli bir tarihte, secilen hizmet icin bos saati olan veterinerleri dondurur (200 / 400 / 404).
    [HttpGet("veterinerler/uygun")]
    public async Task<ActionResult<IReadOnlyList<UygunVeterinerDto>>> UygunVeterinerleriGetir(
        [FromQuery] int hizmetId,
        [FromQuery] DateTime tarih)
    {
        if (hizmetId <= 0 || tarih == default)
        {
            return BadRequest(new { mesaj = "Geçerli bir hizmetId ve tarih (YYYY-AA-GG) zorunludur." });
        }

        var hizmetVarMi = await _db.Hizmetler.AsNoTracking().AnyAsync(h => h.Id == hizmetId && h.AktifMi);
        if (!hizmetVarMi)
        {
            return NotFound(new { mesaj = "Seçilen hizmet bulunamadı veya aktif değil." });
        }

        var uygunlar = await _randevuServisi.UygunVeterinerleriGetirAsync(hizmetId, tarih);
        return Ok(uygunlar);
    }

    // GET: /api/klinik/hayvanlar/1/asilar
    // Bir evcil hayvanin gecmis ve yaklasan asilarini dondurur.
    // Giris yoksa 401, baska uyenin hayvaniysa 403, yoksa 404, yetkiliyse 200 doner.
    [Authorize]
    [HttpGet("hayvanlar/{evcilHayvanId:int}/asilar")]
    public async Task<ActionResult<HayvanAsiTakvimiDto>> HayvanAsilariniGetir(int evcilHayvanId)
    {
        if (string.IsNullOrEmpty(KullaniciId)) return Unauthorized();

        var sonuc = await _sorguServisi.HayvanAsiTakvimiByIdAsync(evcilHayvanId, KullaniciId, AdminMi, VeterinerMi);
        if (!sonuc.Basarili)
        {
            return StatusCode(sonuc.HttpDurumKodu, new { mesaj = sonuc.Mesaj });
        }

        return Ok(sonuc.Veri);
    }

    // GET: /api/klinik/rapor/ciro
    // Hizmet turune gore randevu sayisi ve ciro raporu (sadece Admin ve Veteriner gorebilir).
    [Authorize(Roles = $"{Roller.Admin},{Roller.Veteriner}")]
    [HttpGet("rapor/ciro")]
    public async Task<ActionResult<CiroRaporOzetDto>> CiroRaporuGetir()
    {
        var rapor = await _sorguServisi.HizmetCiroRaporuGetirAsync();
        return Ok(rapor);
    }

    // GET: /api/klinik/randevular/1
    // Tek bir randevunun DTO detayini dondurur (IDOR ve rol kontroluyle).
    [Authorize]
    [HttpGet("randevular/{id:int}")]
    public async Task<ActionResult<RandevuDto>> RandevuGetir(int id)
    {
        if (string.IsNullOrEmpty(KullaniciId)) return Unauthorized();

        var randevu = await _db.Randevular
            .AsNoTracking()
            .Include(r => r.EvcilHayvan)!.ThenInclude(e => e!.Sahip)
            .Include(r => r.Veteriner)
            .Include(r => r.Hizmet)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (randevu == null)
        {
            return NotFound(new { mesaj = "Randevu bulunamadı." });
        }

        if (!_randevuServisi.RandevuGorebilirMi(randevu, KullaniciId, AdminMi, VeterinerMi))
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { mesaj = "Bu randevuyu görüntüleme yetkiniz yok." });
        }

        return Ok(_randevuServisi.DtoyaCevir(randevu));
    }

    // POST: /api/klinik/randevular
    // Yeni randevu olusturur; ortak IRandevuServisi uzerinden cakisma ve musaitlik kontrolu yapar.
    // Basariliysa 201 Created, cakisma varsa 409 Conflict, gecersizse 400, yetkisizse 403, eksikse 404 doner.
    [Authorize]
    [HttpPost("randevular")]
    public async Task<ActionResult<RandevuDto>> RandevuOlustur([FromBody] RandevuOlusturIstekDto istek)
    {
        if (string.IsNullOrEmpty(KullaniciId)) return Unauthorized();

        var sonuc = await _randevuServisi.RandevuOlusturAsync(istek, KullaniciId, AdminMi);
        if (!sonuc.Basarili)
        {
            return StatusCode(sonuc.HttpDurumKodu, new { mesaj = sonuc.Mesaj });
        }

        return CreatedAtAction(nameof(RandevuGetir), new { id = sonuc.Veri!.Id }, sonuc.Veri);
    }
}
