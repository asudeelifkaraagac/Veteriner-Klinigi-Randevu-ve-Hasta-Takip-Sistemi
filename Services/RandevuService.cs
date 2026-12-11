using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IRandevuService
{
	Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? haricRandevuId = null);
	Task<Sonuc<int>> OlusturAsync(string userId, RandevuOlusturDto dto);
	Task<List<RandevuDto>> ListeAsync(string userId, string rol);
	Task<List<RandevuDto>> ListeAsync(string userId, string rol, RandevuDurum? durum, bool yalnizcaGelecek);
	Task<RandevuDto?> GetirAsync(int id, string userId, string rol);
	Task<Sonuc> OnaylaAsync(int id, string userId, string rol);
	Task<Sonuc> ReddetAsync(int id, string userId, string rol, string? neden);
	Task<Sonuc> MuayeneNotuGirAsync(int id, string userId, string rol, string not);
	Task<Sonuc> GuncelleAsync(int id, string userId, string rol, int veterinerId, DateTime baslangic);
	Task<Sonuc> IptalEtAsync(int id, string userId, string rol);
}

//tüm iş kuralları burda tanımlı
public class RandevuService(ApplicationDbContext db) : IRandevuService
{
	const int AdimDk = 15; //randevu aralıkları
	static readonly RandevuDurum[] Aktif = { RandevuDurum.Bekliyor, RandevuDurum.Onaylandi, RandevuDurum.Tamamlandi }; //takvimi kapatan / boşa çıkaran

	//hizmet süresi, klinik çalışma saatleri, hekim müsaitliği mevcut randevulara göre
	public async Task<List<UygunSaatDto>> UygunSaatlerAsync(int hizmetId, DateOnly tarih, int? haricRandevuId = null)
	{
		var hizmet = await db.Hizmetler.Include(h => h.Klinik).FirstOrDefaultAsync(h => h.Id == hizmetId);
		if (hizmet == null) return new();

		var gun = tarih.DayOfWeek;
		// ilgili klinikte aktif, hizmeti veren doktorları listelt
		var vets = await db.Veterinerler
			.Where(v => v.Aktif && v.KlinikId == hizmet.KlinikId && v.VeterinerHizmetler.Any(x => x.HizmetId == hizmetId))
			.Include(v => v.MusaitlikSaatleri.Where(m => m.Gun == gun)).ToListAsync();

		//tek sorgu ile tüm aktif randevular belleğe alınır
		var gunBas = tarih.ToDateTime(TimeOnly.MinValue);
		var gunSon = gunBas.AddDays(1);
		var ids = vets.Select(v => v.Id).ToList();
		var dolu = await db.Randevular
			.Where(r => ids.Contains(r.VeterinerId) && Aktif.Contains(r.Durum)
					 && r.Baslangic < gunSon && r.Bitis > gunBas && r.Id != haricRandevuId)
			.Select(r => new { r.VeterinerId, r.Baslangic, r.Bitis }).ToListAsync();

		var k = hizmet.Klinik!;
		var simdi = DateTime.Now;
		var sonuc = new List<UygunSaatDto>();
		foreach (var v in vets)
		{
			var saatler = new List<DateTime>();
			foreach (var m in v.MusaitlikSaatleri)
			{
				// hekim çalışma ve klinik çalışma saatleri kesişimi
				var bas = tarih.ToDateTime(m.Baslangic > k.AcilisSaati ? m.Baslangic : k.AcilisSaati);
				var son = tarih.ToDateTime(m.Bitis < k.KapanisSaati ? m.Bitis : k.KapanisSaati);
				//hizmet siresi meesai aşmayacak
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

	//randevvu oluştırma aracı çağrılır
	public async Task<Sonuc<int>> OlusturAsync(string userId, RandevuOlusturDto dto)
	{
		// Hayvan bu kullanıcının mı? önce sahiplik kontrolü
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

		//randevu bitiş zamanı hesaplanır çakışma olmaması için
		var bas = dto.Baslangic;
		var bit = bas.AddMinutes(hizmet.SureDakika);
		var neden = await CakismaNedeniAsync(vet, hizmet.Klinik!, hayvan.Id, bas, bit);
		if (neden != null) return Sonuc<int>.Fail(neden);

		//ücret ve süreler sonra değişebilir o yüzden eskilerin kaydı alınır
		var r = new Randevu
		{
			EvcilHayvanId = hayvan.Id,
			HizmetId = hizmet.Id,
			VeterinerId = vet.Id,
			Baslangic = bas,
			Bitis = bit,
			SureDakika = hizmet.SureDakika,
			Ucret = hizmet.Ucret,
			Durum = RandevuDurum.Bekliyor //ilk oluşumda onay bekler
		};
		db.Randevular.Add(r);
		await db.SaveChangesAsync();
		return Sonuc<int>.Ok(r.Id);
	}

	//kullanıcı kendi güncelledi
	public async Task<Sonuc> GuncelleAsync(int id, string userId, string rol, int veterinerId, DateTime baslangic)
	{
		if (rol != Roller.Uye && rol != Roller.Admin) return Sonuc.Fail("Bu işlem için yetkiniz yok.");
		var r = await db.Randevular.Gorunen(userId, rol)
			.Include(x => x.Hizmet!).ThenInclude(h => h.Klinik)
			.FirstOrDefaultAsync(x => x.Id == id);
		if (r == null) return Sonuc.Fail("Randevu bulunamadı.");

		var izinli = r.Durum == RandevuDurum.Bekliyor || (rol == Roller.Admin && r.Durum == RandevuDurum.Onaylandi);
		if (!izinli) return Sonuc.Fail("Bu durumdaki randevu düzenlenemez.");

		var vet = await db.Veterinerler.Include(v => v.VeterinerHizmetler).Include(v => v.MusaitlikSaatleri)
			.FirstOrDefaultAsync(v => v.Id == veterinerId);
		if (vet == null || !vet.Aktif) return Sonuc.Fail("Veteriner bulunamadı veya aktif değil.");
		if (vet.KlinikId != r.Hizmet!.KlinikId) return Sonuc.Fail("Bu hekim hizmetin verildiği klinikte çalışmıyor.");
		if (!vet.VeterinerHizmetler.Any(x => x.HizmetId == r.HizmetId)) return Sonuc.Fail($"{vet.AdSoyad} bu hizmeti vermiyor.");

		var bit = baslangic.AddMinutes(r.SureDakika); 
		//kendi eski saati ile çakışmasını önler
		var neden = await CakismaNedeniAsync(vet, r.Hizmet.Klinik!, r.EvcilHayvanId, baslangic, bit, r.Id);
		if (neden != null) return Sonuc.Fail(neden);

		r.VeterinerId = vet.Id;
		r.Baslangic = baslangic;
		r.Bitis = bit;
		if (rol == Roller.Uye) { r.Durum = RandevuDurum.Bekliyor; r.RedNedeni = null; }  // üye değiştirirse yeniden onay
		await db.SaveChangesAsync();
		return Sonuc.Ok();
	}

	public async Task<Sonuc> IptalEtAsync(int id, string userId, string rol)
	{
		if (rol != Roller.Uye && rol != Roller.Admin) return Sonuc.Fail("Bu işlem için yetkiniz yok.");
		var r = await db.Randevular.Gorunen(userId, rol).FirstOrDefaultAsync(x => x.Id == id);
		if (r == null) return Sonuc.Fail("Randevu bulunamadı.");

		var izinli = rol == Roller.Admin ? r.Durum != RandevuDurum.Tamamlandi : r.Durum == RandevuDurum.Bekliyor;
		if (!izinli) return Sonuc.Fail("Bu durumdaki randevu silinemez.");

		db.Randevular.Remove(r);
		await db.SaveChangesAsync();
		return Sonuc.Ok();
	}

	// Uygun değilse nedenini döner, uygunsa null
	async Task<string?> CakismaNedeniAsync(Veteriner vet, Klinik klinik, int hayvanId, DateTime bas, DateTime bit, int? haricId = null)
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
			&& Aktif.Contains(r.Durum) && bas < r.Bitis && bit > r.Baslangic && r.Id != haricId);
		if (hekimCakisma != null)
			return $"{vet.AdSoyad}'in {hekimCakisma.Baslangic:HH:mm}-{hekimCakisma.Bitis:HH:mm} arasında başka randevusu var.";

		var hayvanCakisma = await db.Randevular.AnyAsync(r => r.EvcilHayvanId == hayvanId
			&& Aktif.Contains(r.Durum) && bas < r.Bitis && bit > r.Baslangic && r.Id != haricId);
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

	public async Task<List<RandevuDto>> ListeAsync(string userId, string rol, RandevuDurum? durum, bool yalnizcaGelecek)
	{
		var q = Detayli().Gorunen(userId, rol);
		if (durum != null) q = q.Where(r => r.Durum == durum);
		if (yalnizcaGelecek) q = q.Where(r => r.Baslangic >= DateTime.Now);
		q = yalnizcaGelecek ? q.OrderBy(r => r.Baslangic) : q.OrderByDescending(r => r.Baslangic);
		return (await q.Take(20).ToListAsync()).Select(Map).ToList();
	}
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

	//sadecce bekliyor olanları onay veya ret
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

	//muayne notu ile randevu tamamlanı olaak işaretlenir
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