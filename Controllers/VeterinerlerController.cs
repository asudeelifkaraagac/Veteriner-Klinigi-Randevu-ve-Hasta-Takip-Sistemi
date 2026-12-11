using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class VeterinerlerController(ApplicationDbContext db, UserManager<ApplicationUser> um) : Controller
{
	public async Task<IActionResult> Index() => View(await db.Veterinerler
		.Include(v => v.Klinik).Include(v => v.User).Include(v => v.VeterinerHizmetler)
		.OrderBy(v => v.Klinik!.Ad).ThenBy(v => v.AdSoyad).ToListAsync());

	// Klinik seçilince sadece ordaki hizmetleri getirir (AJAX)
	public async Task<IActionResult> HizmetleriGetir(int klinikId) => Json(await db.Hizmetler
		.Where(h => h.KlinikId == klinikId).OrderBy(h => h.HizmetTanimi!.Ad)
		.Select(h => new { id = h.Id, ad = h.HizmetTanimi!.Ad, sure = h.SureDakika }).ToListAsync());

	public async Task<IActionResult> Create()
	{
		await Listeler();
		return View("Form", new VeterinerFormViewModel());
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(VeterinerFormViewModel m)
	{
		if (string.IsNullOrWhiteSpace(m.Email)) ModelState.AddModelError(nameof(m.Email), "E-posta zorunlu");
		if (string.IsNullOrWhiteSpace(m.Password)) ModelState.AddModelError(nameof(m.Password), "Parola zorunlu");
		await Dogrula(m);
		if (!ModelState.IsValid) { await Listeler(); return View("Form", m); }

		//Identity hesabı oluşur vet rolü verilir
		var user = new ApplicationUser { UserName = m.Email, Email = m.Email, EmailConfirmed = true, AdSoyad = m.AdSoyad };
		var r = await um.CreateAsync(user, m.Password!);
		if (!r.Succeeded)
		{
			foreach (var e in r.Errors) ModelState.AddModelError("", e.Description);
			await Listeler(); return View("Form", m);
		}
		await um.AddToRoleAsync(user, "Veteriner");

		//veteriner uzmanlık, hizmeti müsaitlik
		var v = new Veteriner { UserId = user.Id };
		Doldur(v, m);
		db.Veterinerler.Add(v);
		try { await db.SaveChangesAsync(); }
		catch { await um.DeleteAsync(user); throw; }   // yetim hesap kalmasın, kayıt sırasıda vt hatası olup sıfırlanırsa diye
		return RedirectToAction(nameof(Index));
	}

	public async Task<IActionResult> Edit(int id)
	{
		var v = await db.Veterinerler.Include(x => x.User).Include(x => x.VeterinerHizmetler)
			.Include(x => x.MusaitlikSaatleri).FirstOrDefaultAsync(x => x.Id == id);
		if (v == null) return NotFound();
		await Listeler();
		return View("Form", new VeterinerFormViewModel
		{
			Id = v.Id,
			AdSoyad = v.AdSoyad,
			UzmanlikAlanlari = v.UzmanlikAlanlari,
			KlinikId = v.KlinikId,
			Email = v.User?.Email,
			HizmetIdleri = v.VeterinerHizmetler.Select(x => x.HizmetId).ToList(),
			Musaitlikler = v.MusaitlikSaatleri.OrderBy(x => x.Gun == DayOfWeek.Sunday ? 7 : (int)x.Gun).ThenBy(x => x.Baslangic)
				.Select(x => new MusaitlikSatir { Gun = x.Gun, Baslangic = x.Baslangic, Bitis = x.Bitis }).ToList()
		});
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, VeterinerFormViewModel m)
	{
		if (id != m.Id) return NotFound();
		await Dogrula(m);
		if (!ModelState.IsValid) { await Listeler(); return View("Form", m); }

		var v = await db.Veterinerler.Include(x => x.VeterinerHizmetler).Include(x => x.MusaitlikSaatleri)
			.FirstOrDefaultAsync(x => x.Id == id);
		if (v == null) return NotFound();

		//çoka çok ilişkili hizmetler ve nüsaitlik güncel liste
		db.VeterinerHizmetler.RemoveRange(v.VeterinerHizmetler);
		db.MusaitlikSaatleri.RemoveRange(v.MusaitlikSaatleri);
		v.VeterinerHizmetler.Clear();
		v.MusaitlikSaatleri.Clear();
		Doldur(v, m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var v = await db.Veterinerler.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
		if (v == null) return NotFound();
		if (await db.Randevular.AnyAsync(r => r.VeterinerId == id))
		{
			TempData["Hata"] = "Bu hekimin randevu kayıtları olduğu için silinemez.";
			return RedirectToAction(nameof(Index));
		}
		var user = v.User;
		db.Remove(v);
		await db.SaveChangesAsync();
		if (user != null) await um.DeleteAsync(user);
		return RedirectToAction(nameof(Index));
	}

	//hekimi silmeden pasife alma
	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> AktiflikDegistir(int id)
	{
		var v = await db.Veterinerler.Include(x => x.User).FirstOrDefaultAsync(x => x.Id == id);
		if (v == null) return NotFound();

		if (v.Aktif && await db.Randevular.AnyAsync(r => r.VeterinerId == id && r.Baslangic > DateTime.Now
				&& (r.Durum == RandevuDurum.Bekliyor || r.Durum == RandevuDurum.Onaylandi)))
		{
			TempData["Hata"] = "Bu hekimin bekleyen/onaylı gelecek randevuları var. Önce onları reddedin veya tamamlayın.";
			return RedirectToAction(nameof(Index));
		}

		v.Aktif = !v.Aktif;
		await db.SaveChangesAsync();
		if (v.User != null)
		{
			await um.SetLockoutEnabledAsync(v.User, true);
			await um.SetLockoutEndDateAsync(v.User, v.Aktif ? null : DateTimeOffset.MaxValue);
			await um.UpdateSecurityStampAsync(v.User);   // açık oturumu düşürür
		}
		return RedirectToAction(nameof(Index));
	}
	static void Doldur(Veteriner v, VeterinerFormViewModel m)
	{
		v.AdSoyad = m.AdSoyad;
		v.UzmanlikAlanlari = m.UzmanlikAlanlari;
		v.KlinikId = m.KlinikId;
		foreach (var hid in m.HizmetIdleri.Distinct())
			v.VeterinerHizmetler.Add(new VeterinerHizmet { HizmetId = hid });
		foreach (var s in m.Musaitlikler)
			v.MusaitlikSaatleri.Add(new MusaitlikSaati { Gun = s.Gun, Baslangic = s.Baslangic, Bitis = s.Bitis });
	}

	async Task Dogrula(VeterinerFormViewModel m)
	{
		// Seçilen hizmetler bu kliniğe ait olmalı
		var gecerli = await db.Hizmetler.Where(h => h.KlinikId == m.KlinikId).Select(h => h.Id).ToListAsync();
		if (m.HizmetIdleri.Any(x => !gecerli.Contains(x)))
			ModelState.AddModelError("", "Seçilen hizmetlerden biri bu kliniğe ait değil.");
		if (m.HizmetIdleri.Count == 0)
			ModelState.AddModelError("", "En az bir hizmet seçin.");

		var klinik = await db.Klinikler.FindAsync(m.KlinikId);
		foreach (var s in m.Musaitlikler)
		{
			if (s.Bitis <= s.Baslangic)
				ModelState.AddModelError("", $"{s.Gun}: bitiş saati başlangıçtan sonra olmalı.");
			else if (klinik != null && (s.Baslangic < klinik.AcilisSaati || s.Bitis > klinik.KapanisSaati))
				ModelState.AddModelError("", $"{s.Gun}: saatler klinik çalışma saatleri ({klinik.AcilisSaati:HH\\:mm}-{klinik.KapanisSaati:HH\\:mm}) içinde olmalı.");
		}
		// Aynı gün çakışan müsaitlik aralıkları
		foreach (var g in m.Musaitlikler.GroupBy(x => x.Gun))
		{
			var l = g.OrderBy(x => x.Baslangic).ToList();
			for (int i = 1; i < l.Count; i++)
				if (l[i].Baslangic < l[i - 1].Bitis)
					ModelState.AddModelError("", $"{g.Key}: müsaitlik aralıkları çakışıyor.");
		}
	}

	async Task Listeler() =>
		ViewBag.Klinikler = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad");
}