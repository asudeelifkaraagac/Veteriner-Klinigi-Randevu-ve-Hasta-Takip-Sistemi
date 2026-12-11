using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IAsiService
{
	Task<AsiTakvimDto?> TakvimAsync(int hayvanId, string userId, string rol);
	Task<AsiTakvimDto?> TakvimAdlaAsync(string hayvanAdi, string userId, string rol);
}

//ortak servis katmanı mvc, rast api , asi_takvimi araci
public class AsiService(ApplicationDbContext db) : IAsiService
{
	//rest api id ile çağrılır; Gorunun filtresi ile sahiplik kontolü 
	public async Task<AsiTakvimDto?> TakvimAsync(int hayvanId, string userId, string rol) =>
		Map(await db.EvcilHayvanlar.Gorunen(userId, rol).Include(h => h.Asilar)
			.FirstOrDefaultAsync(h => h.Id == hayvanId));
	//yz hayvan adı ile çağırma
	public async Task<AsiTakvimDto?> TakvimAdlaAsync(string hayvanAdi, string userId, string rol) =>
		Map(await db.EvcilHayvanlar.Gorunen(userId, rol).Include(h => h.Asilar)
			.FirstOrDefaultAsync(h => h.Ad.ToLower() == hayvanAdi.ToLower()));

	//geçmiş ve yaklaşan aşılar olarak 2 liste DTO a dönüştürülür
	static AsiTakvimDto? Map(EvcilHayvan? h)
	{
		if (h == null) return null;
		var bugun = DateOnly.FromDateTime(DateTime.Now);
		var gecmis = h.Asilar.Where(a => a.YapilmaTarihi <= bugun).OrderByDescending(a => a.YapilmaTarihi)
			.Select(a => new AsiDto(a.AsiAdi, a.YapilmaTarihi, a.SonrakiDozTarihi)).ToList();
		var yaklasan = h.Asilar.Where(a => a.SonrakiDozTarihi >= bugun).OrderBy(a => a.SonrakiDozTarihi)
			.Select(a => new YaklasanAsiDto(a.AsiAdi, a.SonrakiDozTarihi!.Value,
				a.SonrakiDozTarihi.Value.DayNumber - bugun.DayNumber)).ToList();
		return new AsiTakvimDto(h.Id, h.Ad, gecmis, yaklasan);
	}
}