using VetKlinik.Models;
namespace VetKlinik.Services;

// sahiplik ve rol kontrolü tek bir yerde,
public static class Kapsam
{
	// Kullanıcının görebileceği hayvanlar 
	public static IQueryable<EvcilHayvan> Gorunen(this IQueryable<EvcilHayvan> q, string userId, string rol) => rol switch
	{
		Roller.Admin => q,
		Roller.Veteriner => q.Where(h => h.Randevular.Any(r => r.Veteriner!.UserId == userId)),
		_ => q.Where(h => h.HayvanSahibi!.UserId == userId)
	};

	// Kullanıcının görebileceği randevular
	public static IQueryable<Randevu> Gorunen(this IQueryable<Randevu> q, string userId, string rol) => rol switch
	{
		Roller.Admin => q,
		Roller.Veteriner => q.Where(r => r.Veteriner!.UserId == userId),
		_ => q.Where(r => r.EvcilHayvan!.HayvanSahibi!.UserId == userId)
	};
}