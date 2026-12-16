using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetTakip.Models;

namespace VetTakip.Data;

/// <summary>
/// Uygulama ile SQLite veritabani arasindaki kopru (Entity Framework Core - Code First).
/// IdentityDbContext'ten miras aldigi icin kullanici ve rol tablolari (AspNetUsers, AspNetRoles vb.) otomatik olusur.
/// </summary>
public class AppDbContext : IdentityDbContext<ApplicationUser>
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // Her DbSet ozelligi veritabaninda bir tabloya karsilik gelir.
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
    public DbSet<VeterinerMusaitlik> VeterinerMusaitlikler => Set<VeterinerMusaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();

    /// <summary>
    /// Tablolar arasi iliskiler, birlesik anahtarlar, indeksler ve silme kurallari (Fluent API) burada tanimlanir.
    /// </summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        // Identity'nin kendi tablo anahtarlarini kurmasi icin bu satir mutlaka ilk cagrilmalidir.
        base.OnModelCreating(builder);

        // Her kullanicinin MCP token ozeti benzersiz olsun (NULL degerler SQLite'ta tekrar edebilir).
        builder.Entity<ApplicationUser>()
            .HasIndex(u => u.McpTokenHash)
            .IsUnique();

        // Ondalikli alanlarda basamak hassasiyeti (en fazla 10 basamak, virgulden sonra 2 basamak).
        builder.Entity<Hizmet>()
            .Property(h => h.Ucret)
            .HasPrecision(10, 2);

        builder.Entity<Randevu>()
            .Property(r => r.Ucret)
            .HasPrecision(10, 2);

        builder.Entity<EvcilHayvan>()
            .Property(e => e.Kilo)
            .HasPrecision(10, 2);

        // Veteriner - Hizmet ara tablosu icin birlesik birincil anahtar (ayni eslesme iki kez eklenemesin).
        builder.Entity<VeterinerHizmet>()
            .HasKey(vh => new { vh.VeterinerId, vh.HizmetId });

        builder.Entity<VeterinerHizmet>()
            .HasOne(vh => vh.Veteriner)
            .WithMany(v => v.VeterinerHizmetler)
            .HasForeignKey(vh => vh.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Entity<VeterinerHizmet>()
            .HasOne(vh => vh.Hizmet)
            .WithMany(h => h.VeterinerHizmetler)
            .HasForeignKey(vh => vh.HizmetId)
            .OnDelete(DeleteBehavior.Cascade);

        // Veteriner <-> ApplicationUser (1'e 0..1): Kullanici silinirse hekim kaydi silinmesin, sadece bag koparilsin.
        builder.Entity<Veteriner>()
            .HasOne(v => v.Kullanici)
            .WithOne(u => u.VeterinerProfili)
            .HasForeignKey<Veteriner>(v => v.KullaniciId)
            .OnDelete(DeleteBehavior.SetNull);

        // Veteriner silinirse ona ait haftalik musaitlik saatleri de silinir.
        builder.Entity<VeterinerMusaitlik>()
            .HasOne(m => m.Veteriner)
            .WithMany(v => v.Musaitlikler)
            .HasForeignKey(m => m.VeterinerId)
            .OnDelete(DeleteBehavior.Cascade);

        // Hayvan sahibi silinirse evcil hayvanlari da silinir.
        builder.Entity<EvcilHayvan>()
            .HasOne(e => e.Sahip)
            .WithMany(u => u.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId)
            .OnDelete(DeleteBehavior.Cascade);

        // Evcil hayvan silinirse ona ait asi kayitlari da silinir.
        builder.Entity<AsiKaydi>()
            .HasOne(a => a.EvcilHayvan)
            .WithMany(e => e.AsiKayitlari)
            .HasForeignKey(a => a.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Evcil hayvan silinirse randevulari da silinir.
        builder.Entity<Randevu>()
            .HasOne(r => r.EvcilHayvan)
            .WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId)
            .OnDelete(DeleteBehavior.Cascade);

        // Gecmis randevusu olan bir veteriner veya hizmet yanlislikla silinip gecmisi bozmasin (Restrict).
        builder.Entity<Randevu>()
            .HasOne(r => r.Veteriner)
            .WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<Randevu>()
            .HasOne(r => r.Hizmet)
            .WithMany(h => h.Randevular)
            .HasForeignKey(r => r.HizmetId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
