using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using Veteriner_Kliniği_Randevu_ve_Hasta_Takip_Sistemi.Models;

namespace Veteriner_Kliniği_Randevu_ve_Hasta_Takip_Sistemi.Controllers
{
	public class HomeController : Controller
	{
		public IActionResult Index()
		{
			return View();
		}

		public IActionResult Privacy()
		{
			return View();
		}

		[ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
		public IActionResult Error()
		{
			return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
		}
	}
}
