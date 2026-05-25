using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using MangaKutuphane.Models;

namespace MangaKutuphane.Data
{
    /// <summary>
    /// Uygulamanın veritabanı bağlam sınıfı.
    /// Identity tablolarına ek olarak Mangalar ve KullaniciMangaKayitlari tablolarını yönetir.
    /// </summary>
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        public DbSet<Manga> Mangalar { get; set; }

        public DbSet<KullaniciMangaKaydi> KullaniciMangaKayitlari { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Manga>(entity =>
            {
                entity.ToTable("Mangalar");

                entity.Property(m => m.KapakGorseli)
                      .HasColumnType("varbinary(max)");

                entity.Property(m => m.Ad)
                      .IsRequired()
                      .HasMaxLength(200);

                entity.HasOne(m => m.EkleyenAdmin)
                      .WithMany()
                      .HasForeignKey(m => m.EkleyenAdminId)
                      .OnDelete(DeleteBehavior.SetNull);

                entity.HasIndex(m => m.Ad);
            });

            builder.Entity<KullaniciMangaKaydi>(entity =>
            {
                entity.ToTable("KullaniciMangaKayitlari");

                entity.Property(k => k.Durum)
                      .HasConversion<int>();

                entity.HasOne(k => k.Kullanici)
                      .WithMany(u => u.OkumaKayitlari)
                      .HasForeignKey(k => k.KullaniciId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(k => k.Manga)
                      .WithMany(m => m.KullaniciMangaKayitlari)
                      .HasForeignKey(k => k.MangaId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasIndex(k => new { k.KullaniciId, k.MangaId })
                      .IsUnique();
            });
        }
    }
}
