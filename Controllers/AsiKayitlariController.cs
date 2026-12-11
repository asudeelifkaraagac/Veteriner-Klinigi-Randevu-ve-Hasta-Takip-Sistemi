using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize] //giriş yapmamış kimse erişemez
public class AsiKayitlariController(ApplicationDbContext db) : Controller
{
	string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
	string Rol => User.IsInRole(Roller.Admin) ? Roller.Admin
				: User.IsInRole(Roller.Veteriner) ? Roller.Veteriner : Roller.Uye;

	// Hayvan bu kullanıcıya görünüyor mu? (üye: kendi, veteriner: randevusu olan, admin: hepsi)
	Task<bool> HayvanGorunurMu(int hayvanId) =>
		db.EvcilHayvanlar.Gorunen(UserId, Rol).AnyAsync(h => h.Id == hayvanId);

	//üyeler kendi hayvanlarının aşı geçmişini görebilir
	public async Task<IActionResult> Index(int hayvanId)
	{
		var h = await db.EvcilHayvanlar.Gorunen(UserId, Rol).Include(x => x.Asilar)
			.FirstOrDefaultAsync(x => x.Id == hayvanId);
		return h == null ? NotFound() : View(h);
	}

	[Authorize(Roles = "Admin,Veteriner")] //aşı ekleme düzenleme silme yetkisi
	public async Task<IActionResult> Create(int hayvanId)
	{
		if (!await HayvanGorunurMu(hayvanId)) return NotFound();
		return View("Form", new AsiKaydi { EvcilHayvanId = hayvanId, YapilmaTarihi = DateOnly.FromDateTime(DateTime.Today) });
	}

	//formdan sadece izin verilen yerler alınır korunma amaçlı
	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> Create([Bind("EvcilHayvanId,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi m)
	{
		if (!await HayvanGorunurMu(m.EvcilHayvanId)) return NotFound();
		ModelState.Remove(nameof(m.EvcilHayvan));
		Dogrula(m);
		if (!ModelState.IsValid) return View("Form", m);
		m.AsiAdi = m.AsiAdi.Trim();
		db.Add(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index), new { hayvanId = m.EvcilHayvanId });
	}

	[Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> Edit(int id)
	{
		var a = await db.AsiKayitlari.FindAsync(id);
		if (a == null || !await HayvanGorunurMu(a.EvcilHayvanId)) return NotFound();
		return View("Form", a);
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> Edit(int id, [Bind("Id,AsiAdi,YapilmaTarihi,SonrakiDozTarihi")] AsiKaydi m)
	{
		var a = await db.AsiKayitlari.FindAsync(id);
		if (a == null || id != m.Id || !await HayvanGorunurMu(a.EvcilHayvanId)) return NotFound();
		m.EvcilHayvanId = a.EvcilHayvanId;   // hayvan formdan değiştirilemez
		ModelState.Remove(nameof(m.EvcilHayvan));
		Dogrula(m);
		if (!ModelState.IsValid) return View("Form", m);

		a.AsiAdi = m.AsiAdi.Trim();
		a.YapilmaTarihi = m.YapilmaTarihi;
		a.SonrakiDozTarihi = m.SonrakiDozTarihi;
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index), new { hayvanId = a.EvcilHayvanId });
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> Delete(int id)
	{
		var a = await db.AsiKayitlari.FindAsync(id);
		if (a == null || !await HayvanGorunurMu(a.EvcilHayvanId)) return NotFound();
		var hayvanId = a.EvcilHayvanId;
		db.Remove(a);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index), new { hayvanId });
	}

	void Dogrula(AsiKaydi m)
	{
		if (m.YapilmaTarihi > DateOnly.FromDateTime(DateTime.Today))
			ModelState.AddModelError(nameof(m.YapilmaTarihi), "Yapılma tarihi gelecekte olamaz");
		if (m.SonrakiDozTarihi != null && m.SonrakiDozTarihi <= m.YapilmaTarihi)
			ModelState.AddModelError(nameof(m.SonrakiDozTarihi), "Sonraki doz, yapılma tarihinden sonra olmalı");
	}
}