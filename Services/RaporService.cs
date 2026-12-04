using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public record CiroSatir(string Ad, int Adet, decimal Ciro);
public record DurumSayi(RandevuDurum Durum, int Adet);
public record PanelDto(decimal Ciro, decimal BeklenenCiro, List<DurumSayi> Durumlar,
	List<CiroSatir> Klinikler, List<CiroSatir> Hizmetler, List<CiroSatir> Hekimler);

public class RaporService(ApplicationDbContext db)
{
	public async Task<PanelDto> PanelAsync(DateOnly? bas, DateOnly? bit)
	{
		var q = db.Randevular.AsQueryable();
		if (bas != null) { var d = bas.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic >= d); }
		if (bit != null) { var d = bit.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic < d); }

		var tam = q.Where(r => r.Durum == RandevuDurum.Tamamlandi);   // ciro = tamamlanan randevular

		return new PanelDto(
			await tam.SumAsync(r => (decimal?)r.Ucret) ?? 0,
			await q.Where(r => r.Durum == RandevuDurum.Onaylandi).SumAsync(r => (decimal?)r.Ucret) ?? 0,
			await q.GroupBy(r => r.Durum).Select(g => new DurumSayi(g.Key, g.Count())).ToListAsync(),
			await tam.GroupBy(r => r.Hizmet!.Klinik!.Ad).Select(g => new CiroSatir(g.Key, g.Count(), g.Sum(x => x.Ucret)))
				.OrderByDescending(x => x.Ciro).ToListAsync(),
			await tam.GroupBy(r => r.Hizmet!.HizmetTanimi!.Ad).Select(g => new CiroSatir(g.Key, g.Count(), g.Sum(x => x.Ucret)))
				.OrderByDescending(x => x.Ciro).ToListAsync(),
			await tam.GroupBy(r => r.Veteriner!.AdSoyad).Select(g => new CiroSatir(g.Key, g.Count(), g.Sum(x => x.Ucret)))
				.OrderByDescending(x => x.Ciro).ToListAsync());
	}

	public async Task<List<HizmetOzetDto>> HizmetOzetAsync(DateOnly? bas, DateOnly? bit)
	{
		var q = db.Randevular.Where(r => r.Durum != RandevuDurum.Reddedildi);
		if (bas != null) { var d = bas.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic >= d); }
		if (bit != null) { var d = bit.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic < d); }

		return await q.GroupBy(r => r.Hizmet!.HizmetTanimi!.Ad)
			.Select(g => new HizmetOzetDto(g.Key, g.Count(),
				g.Count(x => x.Durum == RandevuDurum.Tamamlandi),
				g.Sum(x => x.Durum == RandevuDurum.Tamamlandi ? x.Ucret : 0m)))
			.OrderByDescending(x => x.Ciro).ToListAsync();
	}
}