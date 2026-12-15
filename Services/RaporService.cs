using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

//raporlama ekranı ve mcp araçşarı iiçin hafif DTO modeli
public record CiroSatir(string Ad, int Adet, decimal Ciro);
public record DurumSayi(RandevuDurum Durum, int Adet);
public record PanelDto(decimal Ciro, decimal BeklenenCiro, List<DurumSayi> Durumlar,
	List<CiroSatir> Klinikler, List<CiroSatir> Hizmetler, List<CiroSatir> Hekimler);

//prtak kullanılır panel, REST aP ve mcp sunucu
public class RaporService(ApplicationDbContext db)
{
	public async Task<PanelDto> PanelAsync(DateOnly? bas, DateOnly? bit)
	{
		// tarih filtrelenir , vt ye işlenmedi
		var q = db.Randevular.AsQueryable();
		if (bas != null) { var d = bas.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic >= d); }
		if (bit != null) { var d = bit.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic < d); }

		//yalnızca gerekli olanları çeker, ciro ya sadece tamamlandı olanlar dahil edilrir
		var tam = await q.Where(r => r.Durum == RandevuDurum.Tamamlandi)
			.Select(r => new { Klinik = r.Hizmet!.Klinik!.Ad, Hizmet = r.Hizmet.HizmetTanimi!.Ad, Hekim = r.Veteriner!.AdSoyad, r.Ucret })
			.ToListAsync();

		return new PanelDto(
			//gerçekleşen toplam cire
			tam.Sum(x => x.Ucret),
			//tamamlanmamış ama onaylanmış randevular
			await q.Where(r => r.Durum == RandevuDurum.Onaylandi).SumAsync(r => (decimal?)r.Ucret) ?? 0,
			await q.GroupBy(r => r.Durum).Select(g => new DurumSayi(g.Key, g.Count())).ToListAsync(),
			//tekrar etmesini önlemek için
			Grupla(tam, x => x.Klinik, x => x.Ucret),
			Grupla(tam, x => x.Hizmet, x => x.Ucret),
			Grupla(tam, x => x.Hekim, x => x.Ucret));
	}

	static List<CiroSatir> Grupla<T>(List<T> liste, Func<T, string> anahtar, Func<T, decimal> ucret) =>
		liste.GroupBy(anahtar).Select(g => new CiroSatir(g.Key, g.Count(), g.Sum(ucret)))
			 .OrderByDescending(x => x.Ciro).ToList();
	
	//REST API ile çağrılan
	public async Task<List<HizmetOzetDto>> HizmetOzetAsync(DateOnly? bas, DateOnly? bit)
	{
		var q = db.Randevular.Where(r => r.Durum != RandevuDurum.Reddedildi);
		if (bas != null) { var d = bas.Value.ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic >= d); }
		if (bit != null) { var d = bit.Value.AddDays(1).ToDateTime(TimeOnly.MinValue); q = q.Where(r => r.Baslangic < d); }

		var satirlar = await q.Select(r => new { Hizmet = r.Hizmet!.HizmetTanimi!.Ad, r.Durum, r.Ucret }).ToListAsync();

		//hizmet türüne göre randevu sayısı ve ciro hesaplar
		return satirlar.GroupBy(x => x.Hizmet)
			.Select(g => new HizmetOzetDto(g.Key, g.Count(),
				g.Count(x => x.Durum == RandevuDurum.Tamamlandi),
				g.Where(x => x.Durum == RandevuDurum.Tamamlandi).Sum(x => x.Ucret)))
			.OrderByDescending(x => x.Ciro).ToList();
	}
}