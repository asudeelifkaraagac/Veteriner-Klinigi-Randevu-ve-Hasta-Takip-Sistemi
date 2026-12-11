using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")] //klinik bazlı işlemleri sadece admin yönetir
public class HizmetlerController(ApplicationDbContext db) : Controller
{
	public async Task<IActionResult> Index() => View(await db.Hizmetler
		.Include(h => h.Klinik).Include(h => h.HizmetTanimi)
		.OrderBy(h => h.Klinik!.Ad).ThenBy(h => h.HizmetTanimi!.Ad).ToListAsync());

	public async Task<IActionResult> Create() { await Listeler(); return View("Form", new Hizmet { SureDakika = 30 }); }

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(Hizmet m)
	{
		ModelState.Remove(nameof(m.Klinik)); ModelState.Remove(nameof(m.HizmetTanimi));
		await TekrarKontrol(m);
		if (!ModelState.IsValid) { await Listeler(m); return View("Form", m); }
		db.Add(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	public async Task<IActionResult> Edit(int id)
	{
		var m = await db.Hizmetler.FindAsync(id);
		if (m == null) return NotFound();
		await Listeler(m);
		return View("Form", m);
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, Hizmet m)
	{
		if (id != m.Id) return NotFound();
		ModelState.Remove(nameof(m.Klinik)); ModelState.Remove(nameof(m.HizmetTanimi));
		await TekrarKontrol(m);
		if (!ModelState.IsValid) { await Listeler(m); return View("Form", m); }
		db.Update(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var m = await db.Hizmetler.FindAsync(id);
		if (m == null) return NotFound();
		try { db.Remove(m); await db.SaveChangesAsync(); }
		catch (DbUpdateException) { TempData["Hata"] = "Bu hizmete ait randevular olduğu için silinemez."; }
		return RedirectToAction(nameof(Index));
	}

	async Task TekrarKontrol(Hizmet m)
	{
		if (await db.Hizmetler.AnyAsync(h => h.Id != m.Id && h.KlinikId == m.KlinikId && h.HizmetTanimiId == m.HizmetTanimiId))
			ModelState.AddModelError("", "Bu hizmet bu klinikte zaten tanımlı.");
	}

	async Task Listeler(Hizmet? m = null)
	{
		ViewBag.Klinikler = new SelectList(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync(), "Id", "Ad", m?.KlinikId);
		ViewBag.Tanimlar = new SelectList(await db.HizmetTanimlari.OrderBy(t => t.Ad).ToListAsync(), "Id", "Ad", m?.HizmetTanimiId);
	}
}