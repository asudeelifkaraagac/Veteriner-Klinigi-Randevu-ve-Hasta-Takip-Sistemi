using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public record KlinikOneriDto(int KlinikId, string KlinikAd, List<int> HizmetIdleri, decimal ToplamUcret, int ToplamSureDk);
public record OneriSonucDto(List<KlinikOneriDto> TekKlinik, Dictionary<int, List<int>> HizmetBazliKlinikler);

public class KlinikOneriService(ApplicationDbContext db)
{
	public async Task<OneriSonucDto> OnerAsync(List<int> tanimIdleri)
	{
		var teklifler = await db.Hizmetler.Include(h => h.Klinik)
			.Where(h => tanimIdleri.Contains(h.HizmetTanimiId)).ToListAsync();

		// Tüm hizmetleri veren klinikler
		var tek = teklifler.GroupBy(h => h.KlinikId)
			.Where(g => g.Select(x => x.HizmetTanimiId).Distinct().Count() == tanimIdleri.Count)
			.Select(g => new KlinikOneriDto(g.Key, g.First().Klinik!.Ad,
				g.Select(x => x.Id).ToList(), g.Sum(x => x.Ucret), g.Sum(x => x.SureDakika)))
			.OrderBy(x => x.ToplamUcret).ToList();

		// Tek klinik yoksa: hizmet başına klinik listesi
		var ayri = teklifler.GroupBy(h => h.HizmetTanimiId)
			.ToDictionary(g => g.Key, g => g.Select(x => x.KlinikId).ToList());

		return new OneriSonucDto(tek, ayri);
	}
}