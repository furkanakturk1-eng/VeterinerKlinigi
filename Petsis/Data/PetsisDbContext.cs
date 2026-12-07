using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Petsis.Models.Entities;

namespace Petsis.Data;

public class PetsisDbContext(DbContextOptions<PetsisDbContext> options) : IdentityDbContext<Kullanici>(options)
{
    public DbSet<Klinik> Klinikler => Set<Klinik>();
    public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
    public DbSet<Uzmanlik> Uzmanliklar => Set<Uzmanlik>();
    public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
    public DbSet<Musaitlik> Musaitlikler => Set<Musaitlik>();
    public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
    public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
    public DbSet<Randevu> Randevular => Set<Randevu>();
    public DbSet<MuayeneNotu> MuayeneNotlari => Set<MuayeneNotu>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // Hekim <-> Uzmanlık ve Hekim <-> Hizmet çoka-çok ilişkileri
        b.Entity<Veteriner>().HasMany(v => v.Uzmanliklar).WithMany(u => u.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerUzmanliklari"));
        b.Entity<Veteriner>().HasMany(v => v.Hizmetler).WithMany(h => h.Veterinerler)
            .UsingEntity(j => j.ToTable("VeterinerHizmetleri"));

        b.Entity<Veteriner>().HasOne(v => v.Kullanici).WithMany()
            .HasForeignKey(v => v.KullaniciId).OnDelete(DeleteBehavior.SetNull);
        b.Entity<Veteriner>().HasIndex(v => v.KullaniciId).IsUnique();

        b.Entity<Hizmet>().HasOne(h => h.Klinik).WithMany(k => k.Hizmetler)
            .HasForeignKey(h => h.KlinikId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Veteriner>().HasOne(v => v.Klinik).WithMany(k => k.Veterinerler)
            .HasForeignKey(v => v.KlinikId).OnDelete(DeleteBehavior.Restrict);

        b.Entity<EvcilHayvan>().HasOne(e => e.Sahip).WithMany(k => k.EvcilHayvanlar)
            .HasForeignKey(e => e.SahipId).OnDelete(DeleteBehavior.Cascade);

        // Geçmiş randevusu olan hekim/hizmet silinemez; hayvan silinirse randevuları da silinir.
        b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany(v => v.Randevular)
            .HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany()
            .HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
        b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular)
            .HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Cascade);
        b.Entity<Randevu>().HasIndex(r => new { r.VeterinerId, r.Baslangic });

        b.Entity<MuayeneNotu>().HasOne(m => m.Randevu).WithOne(r => r.MuayeneNotu)
            .HasForeignKey<MuayeneNotu>(m => m.RandevuId);
        b.Entity<MuayeneNotu>().HasIndex(m => m.RandevuId).IsUnique();

        b.Entity<Uzmanlik>().HasIndex(u => u.Ad).IsUnique();
    }
}
