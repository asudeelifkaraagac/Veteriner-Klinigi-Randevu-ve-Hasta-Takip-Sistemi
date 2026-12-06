using System.Security.Claims;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class ApiAnahtarlariController(ApplicationDbContext db) : Controller
{
	string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;

	public async Task<IActionResult> Index() =>
		View(await db.ApiTokenlari.FirstOrDefaultAsync(t => t.UserId == UserId));

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Olustur()
	{
		db.ApiTokenlari.RemoveRange(await db.ApiTokenlari.Where(t => t.UserId == UserId).ToListAsync());
		await db.SaveChangesAsync();

		var token = "vk_" + WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));
		db.ApiTokenlari.Add(new ApiToken { UserId = UserId, TokenHash = ApiTokenHandler.Hash(token) });
		await db.SaveChangesAsync();
		return View("Olusturuldu", token);   // yalnızca bir kez gösterilir
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Iptal()
	{
		db.ApiTokenlari.RemoveRange(await db.ApiTokenlari.Where(t => t.UserId == UserId).ToListAsync());
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}
}