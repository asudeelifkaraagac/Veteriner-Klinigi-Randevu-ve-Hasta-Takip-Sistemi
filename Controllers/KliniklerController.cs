using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class KliniklerController(ApplicationDbContext db) : Controller
{
	public async Task<IActionResult> Index() => View(await db.Klinikler.OrderBy(k => k.Ad).ToListAsync());

	public IActionResult Create() => View("Form", new Klinik());

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(Klinik m)
	{
		Dogrula(m);
		if (!ModelState.IsValid) return View("Form", m);
		db.Add(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	public async Task<IActionResult> Edit(int id)
	{
		var m = await db.Klinikler.FindAsync(id);
		return m == null ? NotFound() : View("Form", m);
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, Klinik m)
	{
		if (id != m.Id) return NotFound();
		Dogrula(m);
		if (!ModelState.IsValid) return View("Form", m);
		db.Update(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var m = await db.Klinikler.FindAsync(id);
		if (m == null) return NotFound();
		try { db.Remove(m); await db.SaveChangesAsync(); }
		catch (DbUpdateException) { TempData["Hata"] = "Bu kliniğe bağlı randevu/kayıtlar olduğu için silinemez."; }
		return RedirectToAction(nameof(Index));
	}

	void Dogrula(Klinik m)
	{
		if (m.KapanisSaati <= m.AcilisSaati)
			ModelState.AddModelError(nameof(m.KapanisSaati), "Kapanış saati açılıştan sonra olmalı");
	}
}