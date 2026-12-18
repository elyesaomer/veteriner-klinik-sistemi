using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetTakip.Data;
using VetTakip.Models;

namespace VetTakip.Security;

/// <summary>
/// /mcp ucuna gelen istekleri "Authorization: Bearer vt_..." basligindaki kisisel anahtar ile dogrular.
/// Gelen anahtar SHA-256 ile ozetlenip veritabanindaki McpTokenHash ile eslestirilir;
/// boylece her MCP araci yalnizca o anahtarin sahibi olan kullanicinin verilerine erisir.
/// </summary>
public class McpBearerAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "McpBearer";

    private readonly AppDbContext _db;
    private readonly UserManager<ApplicationUser> _userManager;

    public McpBearerAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        AppDbContext db,
        UserManager<ApplicationUser> userManager)
        : base(options, logger, encoder)
    {
        _db = db;
        _userManager = userManager;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerDegeri))
        {
            return AuthenticateResult.NoResult();
        }

        var baslik = headerDegeri.ToString().Trim();
        const string onek = "Bearer ";
        if (!baslik.StartsWith(onek, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.NoResult();
        }

        var hamToken = baslik[onek.Length..].Trim();
        if (string.IsNullOrWhiteSpace(hamToken))
        {
            return AuthenticateResult.Fail("MCP erişim anahtarı boş olamaz.");
        }

        // Acik anahtar yerine veritabaninda tuttugumuz SHA-256 ozeti uzerinden arama yapilir.
        var tokenHash = TokenYardimcisi.Hashle(hamToken);
        var kullanici = await _db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(u => u.McpTokenHash == tokenHash);

        if (kullanici == null)
        {
            return AuthenticateResult.Fail("Geçersiz veya iptal edilmiş MCP erişim anahtarı.");
        }

        // Dogrulanan kullanicinin kimlik ve rol bilgilerini ClaimsPrincipal olarak olustur.
        var roller = await _userManager.GetRolesAsync(kullanici);
        var talepler = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, kullanici.Id),
            new(ClaimTypes.Name, kullanici.Email ?? kullanici.UserName ?? string.Empty),
            new(ClaimTypes.Email, kullanici.Email ?? string.Empty),
            new("AdSoyad", kullanici.AdSoyad)
        };

        foreach (var rol in roller)
        {
            talepler.Add(new Claim(ClaimTypes.Role, rol));
        }

        var kimlik = new ClaimsIdentity(talepler, SchemeName);
        var principal = new ClaimsPrincipal(kimlik);
        var bilet = new AuthenticationTicket(principal, SchemeName);

        return AuthenticateResult.Success(bilet);
    }

    protected override Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.Headers.WWWAuthenticate = "Bearer realm=\"VetTakip MCP\"";
        return Task.CompletedTask;
    }
}
