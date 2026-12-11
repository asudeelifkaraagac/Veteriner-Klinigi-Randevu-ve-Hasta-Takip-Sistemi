using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
	public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

	public DbSet<Klinik> Klinikler => Set<Klinik>();
	public DbSet<HizmetTanimi> HizmetTanimlari => Set<HizmetTanimi>();
	public DbSet<Hizmet> Hizmetler => Set<Hizmet>();
	public DbSet<Veteriner> Veterinerler => Set<Veteriner>();
	public DbSet<VeterinerHizmet> VeterinerHizmetler => Set<VeterinerHizmet>();
	public DbSet<MusaitlikSaati> MusaitlikSaatleri => Set<MusaitlikSaati>();
	public DbSet<HayvanSahibi> HayvanSahipleri => Set<HayvanSahibi>();
	public DbSet<EvcilHayvan> EvcilHayvanlar => Set<EvcilHayvan>();
	public DbSet<AsiKaydi> AsiKayitlari => Set<AsiKaydi>();
	public DbSet<Randevu> Randevular => Set<Randevu>();
	public DbSet<ApiToken> ApiTokenlari => Set<ApiToken>();

	protected override void ConfigureConventions(ModelConfigurationBuilder b)
	{
		b.Properties<DateTime>().HaveColumnType("timestamp without time zone");
	}

	protected override void OnModelCreating(ModelBuilder b)
	{
		base.OnModelCreating(b);

		b.Entity<Veteriner>().Property(x => x.Aktif).HasDefaultValue(true);
		//çoka çok ara tablo için birleşik pk
		b.Entity<VeterinerHizmet>().HasKey(x => new { x.VeterinerId, x.HizmetId });

		//unique index aynı klinik aynı hizmet tanımlanmasın diye tekrardan
		b.Entity<Hizmet>().HasIndex(x => new { x.KlinikId, x.HizmetTanimiId }).IsUnique();

		b.Entity<Hizmet>().Property(x => x.Ucret).HasPrecision(10, 2);
		b.Entity<Randevu>().Property(x => x.Ucret).HasPrecision(10, 2);
		b.Entity<EvcilHayvan>().Property(x => x.Kilo).HasPrecision(6, 2);

		// Randevu geçmişi bozulmasın: zincirleme yok, veri bütünlülüğü için bir silmede
		b.Entity<Randevu>().HasOne(r => r.Hizmet).WithMany().HasForeignKey(r => r.HizmetId).OnDelete(DeleteBehavior.Restrict);
		b.Entity<Randevu>().HasOne(r => r.Veteriner).WithMany(v => v.Randevular).HasForeignKey(r => r.VeterinerId).OnDelete(DeleteBehavior.Restrict);
		b.Entity<Randevu>().HasOne(r => r.EvcilHayvan).WithMany(e => e.Randevular).HasForeignKey(r => r.EvcilHayvanId).OnDelete(DeleteBehavior.Restrict);

		//bire bir ilişki garantisi
		b.Entity<HayvanSahibi>().HasIndex(x => x.UserId).IsUnique();
		b.Entity<Veteriner>().HasIndex(x => x.UserId);

		b.Entity<Randevu>().HasIndex(x => new { x.VeterinerId, x.Baslangic, x.Bitis });

		b.Entity<ApiToken>().HasIndex(x => x.TokenHash).IsUnique();
		b.Entity<ApiToken>().HasIndex(x => x.UserId).IsUnique(); //tek bir benzersiz mcp anahtarı
	}
}