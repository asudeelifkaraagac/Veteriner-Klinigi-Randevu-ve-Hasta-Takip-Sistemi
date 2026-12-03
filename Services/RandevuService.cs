using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRandevuService
{
	Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateOnly tarih);
	Task<Sonuc<int>> OlusturAsync(string userId, RandevuOlusturDto dto);
	Task<List<RandevuDto>> ListeAsync(string userId, string rol);
	Task<RandevuDto?> GetirAsync(int id, string userId, string rol);
	Task<Sonuc> OnaylaAsync(int id, string userId, string rol);
	Task<Sonuc> ReddetAsync(int id, string userId, string rol, string? neden);
	Task<Sonuc> MuayeneNotuGirAsync(int id, string userId, string rol, string not);
}

public class RandevuService(ApplicationDbContext db) : IRandevuService
{
	const int AdimDk = 15;
	static readonly RandevuDurum[] Aktif = { RandevuDurum.Bekliyor, RandevuDurum.Onaylandi, RandevuDurum.Tamamlandi };

	public async Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateOnly tarih)
	{
		var hizmet = await db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == hizmetId);
		if (hizmet == null) return new();

		var gun = tarih.DayOfWeek;
		var vets = await db.Veterinerler
			.Where(v => v.Aktif && v.KlinikId == hizmet.KlinikId && v.VeterinerHizmetler.Any(x => x.HizmetId == hizmetId))
			.Include(v => v.MusaitlikSaatleri.Where(m => m.Gun == gun)).ToListAsync();

		var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
		var gunSon = gunBas.AddDays(1);
		var ids = vets.Select(v => v.Id).ToList();
		var dolu = await db.Randevular
			.Where(r => ids.Contains(r.VeterinerId) && Aktif.Contains(r.Durum) && r.Baslangic < gunSon && r.Bitis > gunBas)
			.Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis }).ToListAsync();

		var k = hizmet.Klinik!;
		var simdi = DateTime.Now;
		var sonuc = new List<UygunSaatDto>();
		foreach (var v in vets)
		{
			var saatler = new List<DateTime>();
			foreach (var m in v.MusaitlikSaatleri)
			{
				var bas = tarih.ToDateTime(m.Baslangic > k.AcilisSaati ? m.Baslangic : k.AcilisSaati);
				var son = tarih.ToDateTime(m.Bitis < k.KapanisSaati ? m.Bitis : k.KapanisSaati);
				for (var t = bas; t.AddMinutes(hizmet.SureDakika) <= son; t = t.AddMinutes(AdimDk))
				{
					var bit = t.AddMinutes(hizmet.SureDakika);
					// çakışma: yeniBas < mevcutBit && yeniBit > mevcutBas
					if (t > simdi && !dolu.Any(d => d.VeterinerId == v.Id && t < d.Bitis && bit > d.Baslangic))
						saatler.Add(t);
				}
			}
			if (saatler.Count > 0) sonuc.Add(new(v.Id, v.AdSoyad, k.Ad, saatler.Distinct().OrderBy(x => x).ToList()));
		}
		return sonuc;
	}

	public async Task<Sonuc<int>> OlusturAsync(string userId, RandevuOlusturDto dto)
	{
		// Hayvan bu kullanıcının mı?
		var hayvan = await db.EvcilHayvanlar
			.FirstOrDefaultAsync(h => h.Id == dto.EvcilHayvanId && h.HayvanSahibi!.UserId == userId);
		if (hayvan == null) return Sonuc<int>.Fail("Evcil hayvan bulunamadı.");

		var hizmet = await db.Hizmetler.Include(h => h.Klinik).Include(h => h.HizmetTanimi)
			.FirstOrDefaultAsync(h => h.Id == dto.HizmetId);
		if (hizmet == null) return Sonuc<int>.Fail("Hizmet bulunamadı.");

		var vet = await db.Veterinerler.Include(v => v.VeterinerHizmetler).Include(v => v.MusaitlikSaatleri)
			.FirstOrDefaultAsync(v => v.Id == dto.VeterinerId);
		if (vet == null) return Sonuc<int>.Fail("Veteriner bulunamadı.");
		if (!vet.Aktif) return Sonuc<int>.Fail("Bu hekim artık randevu almıyor.");
		if (vet.KlinikId != hizmet.KlinikId)
			return Sonuc<int>.Fail($"Bu hekim '{hizmet.Klinik!.Ad}' kliniğinde çalışmıyor.");
		if (!vet.VeterinerHizmetler.Any(x => x.HizmetId == hizmet.Id))
			return Sonuc<int>.Fail($"{vet.AdSoyad} bu hizmeti vermiyor.");

		var bas = dto.Baslangic;
		var bit = bas.AddMinutes(hizmet.SureDakika);
		var neden = await CakismaNedeniAsync(vet, hizmet.Klinik!, hayvan.Id, bas, bit);
		if (neden != null) return Sonuc<int>.Fail(neden);

		var r = new Randevu
		{
			EvcilHayvanId = hayvan.Id,
			HizmetId = hizmet.Id,
			VeterinerId = vet.Id,
			Baslangic = bas,
			Bitis = bit,
			SureDakika = hizmet.SureDakika,
			Ucret = hizmet.Ucret,
			Durum = RandevuDurum.Bekliyor
		};
		db.Randevular.Add(r);
		await db.SaveChangesAsync();
		return Sonuc<int>.Ok(r.Id);
	}

	// Uygun değilse nedenini döner, uygunsa null
	async Task<string?> CakismaNedeniAsync(Veteriner vet, Klinik klinik, int hayvanId, DateTime bas, DateTime bit)
	{
		if (bas <= DateTime.Now) return "Geçmiş bir zamana randevu alınamaz.";
		if (bas.Date != bit.Date) return "Randevu gün sınırını aşamaz.";

		var tb = TimeOnly.FromDateTime(bas);
		var tbit = TimeOnly.FromDateTime(bit);
		if (tb < klinik.AcilisSaati || tbit > klinik.KapanisSaati)
			return $"Klinik çalışma saatleri dışında ({klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}).";

		if (!vet.MusaitlikSaatleri.Any(m => m.Gun == bas.DayOfWeek && m.Baslangic <= tb && m.Bitis >= tbit))
			return $"{vet.AdSoyad} bu gün/saat aralığında müsait değil.";

		var hekimCakisma = await db.Randevular.FirstOrDefaultAsync(r => r.VeterinerId == vet.Id
			&& Aktif.Contains(r.Durum) && bas < r.Bitis && bit > r.Baslangic);
		if (hekimCakisma != null)
			return $"{vet.AdSoyad}'in {hekimCakisma.Baslangic:HH:mm}-{hekimCakisma.Bitis:HH:mm} arasında başka randevusu var.";

		var hayvanCakisma = await db.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId
			&& Aktif.Contains(r.Durum) && bas < r.Bitis && bit > r.Baslangic);
		if (hayvanCakisma) return "Bu evcil hayvanın aynı saatte başka bir randevusu var.";

		return null;
	}

	static RandevuDto Map(Randevu r) => new(r.Id, r.EvcilHayvan!.Ad, r.Hizmet!.HizmetTanimi!.Ad,
		r.Veteriner!.AdSoyad, r.Hizmet.Klinik!.Ad, r.Baslangic, r.Bitis, r.SureDakika, r.Ucret,
		r.Durum, r.MuayeneNotu, r.RedNedeni);

	IQueryable<Randevu> Detayli() => db.Randevular.Include(r => r.EvcilHayvan).Include(r => r.Veteriner)
		.Include(r => r.Hizmet!).ThenInclude(h => h.HizmetTanimi).Include(r => r.Hizmet!).ThenInclude(h => h.Klinik);

	public async Task<List<RandevuDto>> ListeAsync(string userId, string rol) =>
		(await Detayli().Gorunen(userId, rol).OrderByDescending(r => r.Baslangic).ToListAsync()).Select(Map).ToList();

	public async Task<RandevuDto?> GetirAsync(int id, string userId, string rol)
	{
		var r = await Detayli().Gorunen(userId, rol).FirstOrDefaultAsync(x => x.Id == id);
		return r == null ? null : Map(r);
	}

	// Veteriner (kendi randevusu) veya Admin
	async Task<(Randevu? r, Sonuc? hata)> YonetilebilirAsync(int id, string userId, string rol)
	{
		if (rol != Roller.Admin && rol != Roller.Veteriner) return (null, Sonuc.Fail("Bu işlem için yetkiniz yok."));
		var r = await db.Randevular.Gorunen(userId, rol).FirstOrDefaultAsync(x => x.Id == id);
		return r == null ? (null, Sonuc.Fail("Randevu bulunamadı.")) : (r, null);
	}

	public async Task<Sonuc> OnaylaAsync(int id, string userId, string rol)
	{
		var (r, hata) = await YonetilebilirAsync(id, userId, rol);
		if (r == null) return hata!;
		if (r.Durum != RandevuDurum.Bekliyor) return Sonuc.Fail("Yalnızca 'Bekliyor' durumundaki randevu onaylanabilir.");
		r.Durum = RandevuDurum.Onaylandi;
		await db.SaveChangesAsync();
		return Sonuc.Ok();
	}

	public async Task<Sonuc> ReddetAsync(int id, string userId, string rol, string? neden)
	{
		var (r, hata) = await YonetilebilirAsync(id, userId, rol);
		if (r == null) return hata!;
		if (r.Durum != RandevuDurum.Bekliyor) return Sonuc.Fail("Yalnızca 'Bekliyor' durumundaki randevu reddedilebilir.");
		r.Durum = RandevuDurum.Reddedildi;
		r.RedNedeni = neden;
		await db.SaveChangesAsync();
		return Sonuc.Ok();
	}

	public async Task<Sonuc> MuayeneNotuGirAsync(int id, string userId, string rol, string not)
	{
		var (r, hata) = await YonetilebilirAsync(id, userId, rol);
		if (r == null) return hata!;
		if (r.Durum is not (RandevuDurum.Onaylandi or RandevuDurum.Tamamlandi))
			return Sonuc.Fail("Muayene notu yalnızca onaylanmış randevuya girilir.");
		r.MuayeneNotu = not;
		r.Durum = RandevuDurum.Tamamlandi;
		await db.SaveChangesAsync();
		return Sonuc.Ok();
	}
}

