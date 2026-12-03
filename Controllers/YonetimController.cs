using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize(Roles = "Admin")]
public class YonetimController(RaporService rapor) : Controller
{
	public async Task<IActionResult> Panel(DateOnly? bas, DateOnly? bit)
	{
		ViewBag.Bas = bas; ViewBag.Bit = bit;
		return View(await rapor.PanelAsync(bas, bit));
	}
}