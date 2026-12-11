using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Models;

namespace VetKlinik.Data;

public static class DbSeeder
{
	const string AdminEposta = "251210351@sakarya.edu.tr"; 
	static readonly string[] Roller = { "Admin", "Veteriner", "Uye" };

	public static async Task SeedAsync(IServiceProvider sp)
	{
		var db = sp.GetRequiredService<ApplicationDbContext>();
		var roleMgr = sp.GetRequiredService<RoleManager<IdentityRole>>();
		var userMgr = sp.GetRequiredService<UserManager<ApplicationUser>>();

		foreach (var r in Roller)
			if (!await roleMgr.RoleExistsAsync(r)) await roleMgr.CreateAsync(new IdentityRole(r));

		await EnsureUser(userMgr, AdminEposta, "sau", "Admin", "Admin"); //admin kullanıcısını oluşturur

		if (await db.Klinikler.AnyAsync()) return;

		// Ortak hizmet tanımlarını (HizmetTanimi) tekrar oluşturmadan farklı kliniklere (Hizmet) bağlamak için sözlük kullanılır.
		var tanimlar = new Dictionary<string, HizmetTanimi>();
		Hizmet H(string ad, int sure, decimal ucret)
		{
			if (!tanimlar.TryGetValue(ad, out var t)) tanimlar[ad] = t = new HizmetTanimi { Ad = ad };
			return new Hizmet { HizmetTanimi = t, SureDakika = sure, Ucret = ucret };
		}

		var klinikler = new List<Klinik>
		{
			new()
			{
				Ad = "Cerrahi ve Yatılı Tedavi Kliniği", Adres = "Adapazarı / Sakarya", Telefon = "0264 111 11 11",
				AcilisSaati = new(9, 0), KapanisSaati = new(18, 0),
				Hizmetler =
				{
					H("Kısırlaştırma Operasyonu", 90, 4500), H("Yumuşak Doku / Genel Ameliyat", 120, 7500),
					H("Yatılı Hasta Gözlem ve Bakımı", 180, 1800), H("Yara Bakımı ve Pansuman", 30, 600),
					H("Diş Temizliği ve Poliklinik Girişimi", 60, 2500), H("Genel Muayene", 30, 700),
					H("Aşı Uygulaması", 20, 500)
				}
			},
			new()
			{
				Ad = "Poliklinik, Koruyucu Hekimlik ve Tanı Kliniği", Adres = "Serdivan / Sakarya", Telefon = "0264 222 22 22",
				AcilisSaati = new(9, 0), KapanisSaati = new(18, 0),
				Hizmetler =
				{
					H("Genel Muayene", 30, 600), H("Aşı Uygulaması", 20, 450),
					H("İç ve Dış Parazit Uygulaması", 15, 350), H("Mikroçip Takma ve Kayıt", 20, 800),
					H("Kan Tahlili ve Laboratuvar", 30, 900), H("Ultrason / Röntgen Görüntüleme", 40, 1200),
					H("Pasaport / Seyahat Sağlık Kontrolü", 30, 750)
				}
			},
			new()
			{
				Ad = "Kuaför, Hijyen ve Günlük Bakım Kliniği", Adres = "Erenler / Sakarya", Telefon = "0264 333 33 33",
				AcilisSaati = new(9, 0), KapanisSaati = new(18, 0),
				Hizmetler =
				{
					H("Tıraş ve Tüy Bakımı", 60, 900), H("Banyo ve Kurutma", 45, 650),
					H("Tırnak Kesimi ve Törpüleme", 15, 200), H("Kulak Temizliği ve Bakımı", 20, 300),
					H("Pati Bakımı ve Nemlendirme", 15, 250), H("Tüy Dökülmesi Önleyici Bakım", 45, 800),
					H("Aşı Uygulaması", 20, 500)
				}
			}
		};
		db.Klinikler.AddRange(klinikler);
		await db.SaveChangesAsync();

		var hekimler = new[]
		{
			("Dr. Mehmet Kaya", "Cerrahi, Anestezi", "cerrah1@vetklinik.com"),
			("Dr. Elif Demir", "Ortopedi, Yatılı Bakım", "cerrah2@vetklinik.com"),
			("Dr. Ayşe Yıldız", "Küçük Hayvan, Dahiliye", "poli1@vetklinik.com"),
			("Dr. Can Arslan", "Egzotik Hayvan, Görüntüleme", "poli2@vetklinik.com"),
			("Dr. Zeynep Çelik", "Dermatoloji, Bakım", "kuafor1@vetklinik.com"),
			("Dr. Burak Şahin", "Küçük Hayvan, Hijyen", "kuafor2@vetklinik.com"),
		};
		var gunler = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday };

		for (int i = 0; i < klinikler.Count; i++)
			for (int j = 0; j < 2; j++)
			{
				var (ad, uzm, mail) = hekimler[i * 2 + j];
				var u = await EnsureUser(userMgr, mail, "vet123", ad, "Veteriner");
				var v = new Veteriner { AdSoyad = ad, UzmanlikAlanlari = uzm, KlinikId = klinikler[i].Id, UserId = u.Id };

				// 1. hekim tüm hizmetleri, 2. hekim ilk 4 hizmeti verir
				foreach (var h in klinikler[i].Hizmetler.Take(j == 0 ? 100 : 4))
					v.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = h.Id });
				foreach (var g in gunler)
					v.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = g, Baslangic = new(9 + j, 0), Bitis = new(17 + j, 0) });
				db.Veterinerler.Add(v);
			}

		// Yetki testi için iki üye
		foreach (var (mail, ad) in new[] { ("uye1@vetklinik.com", "Test Üye 1"), ("uye2@vetklinik.com", "Test Üye 2") })
		{
			var u = await EnsureUser(userMgr, mail, "uye123", ad, "Uye");
			db.HayvanSahipleri.Add(new HayvanSahibi { AdSoyad = ad, UserId = u.Id });
		}
		await db.SaveChangesAsync();
	}

	static async Task<ApplicationUser> EnsureUser(UserManager<ApplicationUser> um, string email, string pw, string ad, string role)
	{
		var u = await um.FindByEmailAsync(email);
		if (u != null) return u;
		u = new ApplicationUser { UserName = email, Email = email, EmailConfirmed = true, AdSoyad = ad };
		var r = await um.CreateAsync(u, pw);
		if (!r.Succeeded) throw new Exception(string.Join(", ", r.Errors.Select(e => e.Description)));
		await um.AddToRoleAsync(u, role);
		return u;
	}
}