using System.Globalization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.AspNetCore;
using VetTakip.Data;
using VetTakip.Models;
using VetTakip.Security;
using VetTakip.Services;

// Uygulamanin baslangic noktasi: servis kayitlari ve HTTP istek hatti (middleware) burada kurulur.
var builder = WebApplication.CreateBuilder(args);

// SQLite veritabani baglantisini appsettings.json dosyasindan okuyup EF Core'a kaydeder.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("appsettings.json içinde DefaultConnection bulunamadı.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// ASP.NET Core Identity (kullanici, sifre, rol yonetimi) yapilandirmasi.
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    // Odev geregi zorunlu Admin sifresi "sau" (3 kucuk harf) oldugu icin sifre kurali buna gore ayarlandi.
    options.Password.RequiredLength = 3;
    options.Password.RequireDigit = false;
    options.Password.RequireLowercase = false;
    options.Password.RequireUppercase = false;
    options.Password.RequireNonAlphanumeric = false;

    // Ayni e-posta ile birden fazla hesap acilamasin.
    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

// Oturum cerezi (cookie) ayarlari.
builder.Services.ConfigureApplicationCookie(options =>
{
    options.LoginPath = "/Account/Login";
    options.AccessDeniedPath = "/Account/AccessDenied";
    options.Cookie.HttpOnly = true;
    options.Cookie.SameSite = SameSiteMode.Lax;

    // /api veya /mcp isteklerinde HTML giris sayfasina yonlendirmek (302) yerine dogru HTTP durum kodu (401/403) don.
    options.Events.OnRedirectToLogin = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };

    options.Events.OnRedirectToAccessDenied = context =>
    {
        if (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/mcp"))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        }
        context.Response.Redirect(context.RedirectUri);
        return Task.CompletedTask;
    };
});

// Ortak is kurallari servisleri (Dependency Injection): MVC, REST API ve MCP ayni servisleri kullanir.
builder.Services.AddScoped<IRandevuServisi, RandevuServisi>();
builder.Services.AddScoped<IRaporVeSorguServisi, RaporVeSorguServisi>();
builder.Services.AddHttpContextAccessor();

// MCP ucu (/mcp) icin kisisel Bearer token kimlik dogrulama semasi ve yetki politikasi.
builder.Services.AddAuthentication()
    .AddScheme<AuthenticationSchemeOptions, McpBearerAuthenticationHandler>(
        McpBearerAuthenticationHandler.SchemeName, _ => { });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("McpPolicy", policy =>
    {
        policy.AddAuthenticationSchemes(McpBearerAuthenticationHandler.SchemeName);
        policy.RequireAuthenticatedUser();
    });

// Yerel MCP Inspector tarayici arayuzunun /mcp ucuna baglanabilmesi icin yalnizca localhost CORS izni.
builder.Services.AddCors(options =>
{
    options.AddPolicy("McpInspectorCors", policy =>
    {
        policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri) &&
                (uri.Host.Equals("localhost", StringComparison.OrdinalIgnoreCase) || uri.Host == "127.0.0.1"))
            .AllowAnyHeader()
            .AllowAnyMethod()
            .WithExposedHeaders("Mcp-Session-Id");
    });
});

// Resmi ModelContextProtocol.AspNetCore SDK ile MCP sunucusu kaydi.
// [McpServerToolType] sinifindaki araclar (uygun_saatler, asi_takvimi, randevu_olustur, hayvanlarim_ve_hizmetler) otomatik kesfedilir.
builder.Services.AddMcpServer(options =>
{
    options.ServerInfo = new()
    {
        Name = "VetTakip-MCP",
        Version = "1.0.0"
    };
})
.WithHttpTransport(options =>
{
    options.SessionMode = HttpServerSessionMode.Stateless;
})
.AddAuthorizationFilters()
.WithToolsFromAssembly();

// MVC desenindeki Controller ve View (Razor sayfasi) destegini ekler.
builder.Services.AddControllersWithViews();

// Turkce tarih/metin formatini korurken HTML5 <input type="number"> alanlarinin "." ondalik ayracini sorunsuz kabul et.
var kulturu = new CultureInfo("tr-TR");
kulturu.NumberFormat.NumberDecimalSeparator = ".";
kulturu.NumberFormat.CurrencyDecimalSeparator = ".";
kulturu.NumberFormat.NumberGroupSeparator = "";
kulturu.NumberFormat.CurrencyGroupSeparator = "";

var app = builder.Build();

app.UseRequestLocalization(new RequestLocalizationOptions
{
    DefaultRequestCulture = new RequestCulture(kulturu),
    SupportedCultures = [kulturu],
    SupportedUICultures = [kulturu]
});

// Uygulama baslarken migration'lari uygula, rolleri, Admin hesabini ve bos ise ornek verileri ekle.
await DbSeeder.SeedAsync(app.Services);

// Gelistirme disi ortamlarda genel hata sayfasi, HSTS ve HTTPS yonlendirmesi acilir.
// (Yerel gelistirmede HTTP uzerinden API/MCP testlerinin yonlendirmede Authorization basligini kaybetmemesi icin.)
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
    app.UseHttpsRedirection();
}

// Gelen istegin hangi Controller/Action'a gidecegini belirler.
app.UseRouting();

// MCP Inspector icin yalnizca localhost CORS politikasini devreye alir.
app.UseCors("McpInspectorCors");

// Onemli sira: Once kimlik dogrulama (kim bu?), sonra yetkilendirme (bunu yapmaya hakki var mi?) calisir.
app.UseAuthentication();
app.UseAuthorization();

// wwwroot altindaki CSS, JS ve kutuphane dosyalarini sunar.
app.MapStaticAssets();

// Yetkilendirme ile korunan MCP (Model Context Protocol) Streamable HTTP ucu.
app.MapMcp("/mcp")
   .RequireCors("McpInspectorCors")
   .RequireAuthorization("McpPolicy");

// Varsayilan MVC rotasi: ornegin /EvcilHayvanlar/Detay/3 -> EvcilHayvanlarController.Detay(3)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
