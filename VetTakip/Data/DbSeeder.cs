using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetTakip.Models;

namespace VetTakip.Data;

/// <summary>
/// Uygulama ilk acildiginda eksik migration'lari uygular;
/// rolleri, zorunlu Admin hesabini ve bos ise ornek klinik verilerini veritabanina ekler.
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        var db = provider.GetRequiredService<AppDbContext>();
        var roleManager = provider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = provider.GetRequiredService<UserManager<ApplicationUser>>();
        var config = provider.GetRequiredService<IConfiguration>();

        // 1) Veritabani yoksa olusturur, bekleyen EF Core migration varsa uygular.
        await db.Database.MigrateAsync();

        // 2) Sistemdeki 3 zorunlu rolun var oldugundan emin ol.
        string[] roller = [Roller.Admin, Roller.Veteriner, Roller.Uye];
        foreach (var rol in roller)
        {
            if (!await roleManager.RoleExistsAsync(rol))
            {
                await roleManager.CreateAsync(new IdentityRole(rol));
            }
        }

        // 3) Odevde istenen zorunlu Admin hesabi: b221200389@sakarya.edu.tr / sau
        // Istenirse ortam degiskeni veya User Secrets uzerinden Seed:AdminPassword ile degistirilebilir.
        var adminEmail = config["Seed:AdminEmail"] ?? "b221200389@sakarya.edu.tr";
        var adminSifre = config["Seed:AdminPassword"] ?? "sau";
        await KullaniciOlusturVeyaGetirAsync(userManager, adminEmail, "Elyesa Ömer Çelik", adminSifre, Roller.Admin);

        // Gelistirme/test ortamindaki ornek veteriner ve uye hesaplari icin varsayilan demo sifre.
        var demoSifre = config["Seed:DemoPassword"] ?? "sau";

        // 4) Tek klinik bilgisi (yoksa ekle).
        if (!await db.Klinikler.AnyAsync())
        {
            db.Klinikler.Add(new Klinik
            {
                Ad = "VetTakip Veteriner Kliniği",
                Adres = "Kemalpaşa Mah. Üniversite Cad. No: 42, Serdivan / Sakarya",
                Telefon = "0264 484 99 21",
                CalismaGunleri = "Pazartesi - Cumartesi",
                AcilisSaati = new TimeSpan(9, 0, 0),
                KapanisSaati = new TimeSpan(18, 0, 0)
            });
            await db.SaveChangesAsync();
        }

        // 5) Ornek hizmetler (yoksa ekle).
        if (!await db.Hizmetler.AnyAsync())
        {
            db.Hizmetler.AddRange(
                new Hizmet
                {
                    Ad = "Genel Muayene",
                    Aciklama = "Ateş, kalp-akciğer dinleme ve kapsamlı fiziksel kontrol.",
                    SureDakika = 30,
                    Ucret = 500m
                },
                new Hizmet
                {
                    Ad = "Aşı Uygulaması",
                    Aciklama = "Kuduz, karma, lösemi vb. koruyucu aşı ve karne kaydı.",
                    SureDakika = 20,
                    Ucret = 350m
                },
                new Hizmet
                {
                    Ad = "Diş Temizliği",
                    Aciklama = "Ultrasonik diş taşı temizliği ve ağız sağlığı kontrolü.",
                    SureDakika = 45,
                    Ucret = 1200m
                },
                new Hizmet
                {
                    Ad = "Tıraş ve Bakım",
                    Aciklama = "Tüy kesimi, banyo, tırnak kesimi ve kulak temizliği.",
                    SureDakika = 60,
                    Ucret = 800m
                },
                new Hizmet
                {
                    Ad = "Kısırlaştırma",
                    Aciklama = "Steril ameliyathane ortamında operasyon ve ilk gün takibi.",
                    SureDakika = 90,
                    Ucret = 3500m
                }
            );
            await db.SaveChangesAsync();
        }

        // 6) Ornek veteriner hekimler, bagli kullanici hesaplari, hizmet eslesmeleri ve musaitlikler.
        if (!await db.Veterinerler.AnyAsync())
        {
            var hizmetler = await db.Hizmetler.ToDictionaryAsync(h => h.Ad);
            string[] gerekliHizmetler = ["Genel Muayene", "Aşı Uygulaması", "Diş Temizliği", "Tıraş ve Bakım", "Kısırlaştırma"];
            if (!gerekliHizmetler.All(hizmetler.ContainsKey))
            {
                return;
            }

            var vetUser1 = await KullaniciOlusturVeyaGetirAsync(userManager, "elif@vettakip.com", "Elif Çelik", demoSifre, Roller.Veteriner);
            var vetUser2 = await KullaniciOlusturVeyaGetirAsync(userManager, "burak@vettakip.com", "Burak Aksoy", demoSifre, Roller.Veteriner);
            var vetUser3 = await KullaniciOlusturVeyaGetirAsync(userManager, "yasin@vettakip.com", "Yasin Çevik", demoSifre, Roller.Veteriner);

            var elif = new Veteriner
            {
                AdSoyad = "Elif Çelik",
                UzmanlikAlani = "Küçük Hayvan ve İç Hastalıkları",
                Telefon = "0532 100 10 01",
                Biyografi = "Kedi ve köpeklerde koruyucu hekimlik, iç hastalıkları ve aşı takibi alanında 8 yıl deneyimli.",
                KullaniciId = vetUser1.Id
            };
            var burak = new Veteriner
            {
                AdSoyad = "Burak Aksoy",
                UzmanlikAlani = "Cerrahi",
                Telefon = "0532 100 10 02",
                Biyografi = "Yumuşak doku cerrahisi, kısırlaştırma ve diş sağlığı uygulamalarında uzman.",
                KullaniciId = vetUser2.Id
            };
            var yasin = new Veteriner
            {
                AdSoyad = "Yasin Çevik",
                UzmanlikAlani = "Dermatoloji ve Egzotik Hayvan",
                Telefon = "0532 100 10 03",
                Biyografi = "Deri hastalıkları, tüy bakımı, kuş ve küçük egzotik evcil hayvan tedavisinde uzman.",
                KullaniciId = vetUser3.Id
            };

            db.Veterinerler.AddRange(elif, burak, yasin);
            await db.SaveChangesAsync();

            // Hekim - Hizmet (N-N) eslesmeleri
            db.VeterinerHizmetler.AddRange(
                new VeterinerHizmet { VeterinerId = elif.Id, HizmetId = hizmetler["Genel Muayene"].Id },
                new VeterinerHizmet { VeterinerId = elif.Id, HizmetId = hizmetler["Aşı Uygulaması"].Id },
                new VeterinerHizmet { VeterinerId = elif.Id, HizmetId = hizmetler["Diş Temizliği"].Id },

                new VeterinerHizmet { VeterinerId = burak.Id, HizmetId = hizmetler["Genel Muayene"].Id },
                new VeterinerHizmet { VeterinerId = burak.Id, HizmetId = hizmetler["Kısırlaştırma"].Id },
                new VeterinerHizmet { VeterinerId = burak.Id, HizmetId = hizmetler["Diş Temizliği"].Id },

                new VeterinerHizmet { VeterinerId = yasin.Id, HizmetId = hizmetler["Genel Muayene"].Id },
                new VeterinerHizmet { VeterinerId = yasin.Id, HizmetId = hizmetler["Aşı Uygulaması"].Id },
                new VeterinerHizmet { VeterinerId = yasin.Id, HizmetId = hizmetler["Tıraş ve Bakım"].Id }
            );

            // Hekim haftalik musaitlik saatleri
            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = elif.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                });
            }

            foreach (var gun in new[] { DayOfWeek.Monday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday })
            {
                db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = burak.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(10, 0, 0),
                    BitisSaati = new TimeSpan(18, 0, 0)
                });
            }
            db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
            {
                VeterinerId = burak.Id,
                Gun = DayOfWeek.Saturday,
                BaslangicSaati = new TimeSpan(9, 0, 0),
                BitisSaati = new TimeSpan(14, 0, 0)
            });

            foreach (var gun in new[] { DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Saturday })
            {
                db.VeterinerMusaitlikler.Add(new VeterinerMusaitlik
                {
                    VeterinerId = yasin.Id,
                    Gun = gun,
                    BaslangicSaati = new TimeSpan(9, 0, 0),
                    BitisSaati = new TimeSpan(17, 0, 0)
                });
            }

            await db.SaveChangesAsync();
        }

        // 7) Ornek iki uye (farkli uyelerin birbirinin kaydini goremedigini test edebilmek icin iki kisi eklenir).
        var ayse = await KullaniciOlusturVeyaGetirAsync(userManager, "ayse@ornek.com", "Ayşe Kaya", demoSifre, Roller.Uye);
        var mehmet = await KullaniciOlusturVeyaGetirAsync(userManager, "mehmet@ornek.com", "Mehmet Demir", demoSifre, Roller.Uye);

        // 8) Ornek evcil hayvanlar ve asi kayitlari (yoksa ekle).
        if (!await db.EvcilHayvanlar.AnyAsync())
        {
            var pamuk = new EvcilHayvan
            {
                Ad = "Pamuk",
                Tur = "Kedi",
                Irk = "British Shorthair",
                DogumTarihi = new DateTime(2023, 4, 12),
                Kilo = 4.2m,
                SahipId = ayse.Id
            };
            var karabas = new EvcilHayvan
            {
                Ad = "Karabaş",
                Tur = "Köpek",
                Irk = "Golden Retriever",
                DogumTarihi = new DateTime(2021, 9, 3),
                Kilo = 28.5m,
                SahipId = ayse.Id
            };
            var mavis = new EvcilHayvan
            {
                Ad = "Maviş",
                Tur = "Kuş",
                Irk = "Muhabbet Kuşu",
                DogumTarihi = new DateTime(2024, 2, 18),
                Kilo = 0.08m,
                SahipId = mehmet.Id
            };

            db.EvcilHayvanlar.AddRange(pamuk, karabas, mavis);
            await db.SaveChangesAsync();

            var bugun = DateTime.Today;
            db.AsiKayitlari.AddRange(
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-11),
                    SonrakiDozTarihi = bugun.AddDays(30),
                    Not = "Yan etki gözlenmedi."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = pamuk.Id,
                    AsiAdi = "Karma Aşı",
                    YapildigiTarih = bugun.AddMonths(-6),
                    SonrakiDozTarihi = bugun.AddMonths(6),
                    Not = "Yıllık tekrar gerekli."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = karabas.Id,
                    AsiAdi = "Kuduz Aşısı",
                    YapildigiTarih = bugun.AddMonths(-11).AddDays(-18),
                    SonrakiDozTarihi = bugun.AddDays(12),
                    Not = "Yaklaşan doz için randevu önerildi."
                },
                new AsiKaydi
                {
                    EvcilHayvanId = mavis.Id,
                    AsiAdi = "Parazit Koruma",
                    YapildigiTarih = bugun.AddMonths(-4),
                    SonrakiDozTarihi = bugun.AddMonths(2),
                    Not = "Sorunsuz uygulandı."
                }
            );
            await db.SaveChangesAsync();
        }

        // 9) Ornek randevular (tamamlanmis, onaylanmis ve bekleyen birer ornek).
        if (!await db.Randevular.AnyAsync())
        {
            var pamuk = await db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Pamuk");
            var karabas = await db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Karabaş");
            var mavis = await db.EvcilHayvanlar.FirstOrDefaultAsync(e => e.Ad == "Maviş");

            var elif = await db.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Elif Çelik");
            var yasin = await db.Veterinerler.FirstOrDefaultAsync(v => v.AdSoyad == "Yasin Çevik");

            var muayene = await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Genel Muayene");
            var disTemizligi = await db.Hizmetler.FirstOrDefaultAsync(h => h.Ad == "Diş Temizliği");

            if (pamuk == null || karabas == null || mavis == null || elif == null || yasin == null || muayene == null || disTemizligi == null)
            {
                return;
            }

            var elifIleriGun = SonrakiUygunGun(DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday);
            var yasinIleriGun = SonrakiUygunGun(DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Saturday);

            db.Randevular.AddRange(
                new Randevu
                {
                    EvcilHayvanId = pamuk.Id,
                    VeterinerId = elif.Id,
                    HizmetId = muayene.Id,
                    BaslangicZamani = DateTime.Today.AddDays(-5).AddHours(10),
                    SureDakika = muayene.SureDakika,
                    Ucret = muayene.Ucret,
                    Durum = RandevuDurumu.Tamamlandi,
                    SikayetNotu = "Rutin 6 aylık kontrol.",
                    MuayeneNotu = "Genel sağlık durumu çok iyi, ateş normal (38.4°C). Aşı takvimine uygun devam edilmeli."
                },
                new Randevu
                {
                    EvcilHayvanId = karabas.Id,
                    VeterinerId = elif.Id,
                    HizmetId = disTemizligi.Id,
                    BaslangicZamani = elifIleriGun.AddHours(11),
                    SureDakika = disTemizligi.SureDakika,
                    Ucret = disTemizligi.Ucret,
                    Durum = RandevuDurumu.Onaylandi,
                    SikayetNotu = "Diş taşı birikimi kontrolü."
                },
                new Randevu
                {
                    EvcilHayvanId = mavis.Id,
                    VeterinerId = yasin.Id,
                    HizmetId = muayene.Id,
                    BaslangicZamani = yasinIleriGun.AddHours(14),
                    SureDakika = muayene.SureDakika,
                    Ucret = muayene.Ucret,
                    Durum = RandevuDurumu.Bekliyor,
                    SikayetNotu = "Tüy dökümünde hafif artış var."
                }
            );
            await db.SaveChangesAsync();
        }
    }

    // Verilen e-posta ile kullanici yoksa olusturur ve belirtilen rolü atar; varsa mevcut kullaniciyi dondurur.
    private static async Task<ApplicationUser> KullaniciOlusturVeyaGetirAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string adSoyad,
        string sifre,
        string rol)
    {
        var kullanici = await userManager.FindByEmailAsync(email);
        if (kullanici == null)
        {
            kullanici = new ApplicationUser
            {
                UserName = email,
                Email = email,
                AdSoyad = adSoyad,
                EmailConfirmed = true
            };

            var sonuc = await userManager.CreateAsync(kullanici, sifre);
            if (!sonuc.Succeeded)
            {
                var hatalar = string.Join("; ", sonuc.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Başlangıç kullanıcısı ({email}) oluşturulamadı: {hatalar}");
            }
        }

        if (!await userManager.IsInRoleAsync(kullanici, rol))
        {
            await userManager.AddToRoleAsync(kullanici, rol);
        }

        return kullanici;
    }

    // Yarindan baslayarak verilen haftanin gunlerinden ilk denk geleni bulur.
    private static DateTime SonrakiUygunGun(params DayOfWeek[] gunler)
    {
        var tarih = DateTime.Today.AddDays(1);
        while (!gunler.Contains(tarih.DayOfWeek))
        {
            tarih = tarih.AddDays(1);
        }
        return tarih;
    }
}
