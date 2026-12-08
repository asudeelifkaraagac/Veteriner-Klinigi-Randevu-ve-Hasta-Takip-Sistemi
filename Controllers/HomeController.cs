using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class HomeController(ApplicationDbContext db) : Controller
{
	public async Task<IActionResult> Index() => View(await db.Klinikler
		.Include(k => k.Hizmetler).ThenInclude(h => h.HizmetTanimi)
		.OrderBy(k => k.Ad).ToListAsync());

	public IActionResult Privacy() => View();

	[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
	public IActionResult Error() =>
		View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}