using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public record KlinikOneriDto(int KlinikId, string KlinikAd, List<int> HizmetIdleri, decimal ToplamUcret, int ToplamSureDk);
public record OneriSonucDto(List<KlinikOneriDto> TekKlinik, Dictionary<int, List<int>> HizmetBazliKlinikler);

public record SecenekDto(int HizmetId, int TanimId, string HizmetAd, int KlinikId, string KlinikAd, int SureDk, decimal Ucret);

//seçilen hizmetlerin tek bir klinikte yapılıp yapılmayacağını hesaplar
public class KlinikOneriService(ApplicationDbContext db)
{

	public Task<List<SecenekDto>> TumHizmetlerAsync() =>
		db.Hizmetler.OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.HizmetTanimi!.Ad)
		  .Select(h => new SecenekDto(h.Id, h.HizmetTanimiId, h.HizmetTanimi!.Ad, h.KlinikId, h.Klinik!.Ad, h.SureDakika, h.Ucret))
		  .ToListAsync();

	//metin olan adları id olarak vt de eşitler
	public async Task<List<int>> TanimIdleriAsync(IEnumerable<string> adlar)
	{
		var a = adlar.Select(x => x.Trim().ToLowerInvariant()).Where(x => x.Length > 0).ToList();
		var hepsi = await db.HizmetTanimlari.Select(t => new { t.Id, t.Ad }).ToListAsync();
		return hepsi.Where(t => a.Any(x => t.Ad.ToLowerInvariant().Contains(x))).Select(t => t.Id).ToList();
	}
	public Task<List<SecenekDto>> SecenekleriAsync(List<int> tanimIdleri) =>
	db.Hizmetler.Where(h => tanimIdleri.Contains(h.HizmetTanimiId))
	  .OrderBy(h => h.HizmetTanimi!.Ad).ThenBy(h => h.Klinik!.Ad)
	  .Select(h => new SecenekDto(h.Id, h.HizmetTanimiId, h.HizmetTanimi!.Ad, h.KlinikId, h.Klinik!.Ad, h.SureDakika, h.Ucret))
	  .ToListAsync();

	public async Task<OneriSonucDto> OnerAsync(List<int> tanimIdleri)
	{
		var teklifler = await db.Hizmetler.Include(h => h.Klinik)
			.Where(h => tanimIdleri.Contains(h.HizmetTanimiId)).ToListAsync();

		// klinikleri gruplar istenen tüm hizmetlerin bulunduğu klinikleri , birden çok klinik varsa hepsini sunantoplam ücrete göre sıralar artan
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