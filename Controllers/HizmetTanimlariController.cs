using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class HizmetTanimlariController(ApplicationDbContext db) : Controller
{
	public async Task<IActionResult> Index() => View(await db.HizmetTanimlari.OrderBy(t => t.Ad).ToListAsync());

	public IActionResult Create() => View("Form", new HizmetTanimi());

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Create(HizmetTanimi m)
	{
		if (!ModelState.IsValid) return View("Form", m);
		db.Add(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	public async Task<IActionResult> Edit(int id)
	{
		var m = await db.HizmetTanimlari.FindAsync(id);
		return m == null ? NotFound() : View("Form", m);
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Edit(int id, HizmetTanimi m)
	{
		if (id != m.Id) return NotFound();
		if (!ModelState.IsValid) return View("Form", m);
		db.Update(m);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Delete(int id)
	{
		var m = await db.HizmetTanimlari.FindAsync(id);
		if (m == null) return NotFound();
		try { db.Remove(m); await db.SaveChangesAsync(); }
		catch (DbUpdateException) { TempData["Hata"] = "Bu hizmet kliniklerde kullanıldığı için silinemez."; }
		return RedirectToAction(nameof(Index));
	}
}