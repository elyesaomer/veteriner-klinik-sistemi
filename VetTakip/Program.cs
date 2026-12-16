using Microsoft.EntityFrameworkCore;
using VetTakip.Data;

// Uygulamanin baslangic noktasi: servis kayitlari ve HTTP istek hatti (middleware) burada kurulur.
var builder = WebApplication.CreateBuilder(args);

// SQLite veritabani baglantisini appsettings.json dosyasindan okuyup EF Core'a kaydeder.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? throw new InvalidOperationException("appsettings.json içinde DefaultConnection bulunamadı.");

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(connectionString));

// MVC desenindeki Controller ve View (Razor sayfasi) destegini ekler.
builder.Services.AddControllersWithViews();

var app = builder.Build();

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

// Yetkilendirme kontrollerini devreye alir (sonraki adimda UseAuthentication da eklenecek).
app.UseAuthorization();

// wwwroot altindaki CSS, JS ve kutuphane dosyalarini sunar.
app.MapStaticAssets();

// Varsayilan MVC rotasi: ornegin /Pets/Details/3 -> PetsController.Details(3)
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();
