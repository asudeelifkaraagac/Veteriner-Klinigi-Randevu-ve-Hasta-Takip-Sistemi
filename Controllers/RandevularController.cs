using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class RandevularController(IRandevuService rs, IEvcilHayvanService hs,
	KlinikOneriService oneri, ApplicationDbContext db) : Controller
{
	string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
	string Rol => User.IsInRole(Roller.Admin) ? Roller.Admin
				: User.IsInRole(Roller.Veteriner) ? Roller.Veteriner : Roller.Uye;

	// randevu list, oluş, çakışma kontrolü ve onay süreci REST API ve MCP sunucusuyla ortak IRandevuService üzerinden 
	public async Task<IActionResult> Index() => View(await rs.ListeAsync(UserId, Rol));

	public async Task<IActionResult> Details(int id)
	{
		var r = await rs.GetirAsync(id, UserId, Rol);
		return r == null ? NotFound() : View(r);   // yetkisizse de 404, başkasının randevusuna erişmeye çalışırsa
	}

	[Authorize(Roles = "Uye")]
	public async Task<IActionResult> Create()
	{
		ViewBag.Hayvanlar = await hs.ListeAsync(UserId, Rol);
		ViewBag.Tanimlar = await db.HizmetTanimlari.OrderBy(t => t.Ad).ToListAsync();
		return View();
	}

	//seçilen hizmetlere göre tek klinikte yapılabilecek olanları önerir
	[Authorize(Roles = "Uye")]
	public async Task<IActionResult> Oneri(int[] tanimIds)
	{
		var ids = tanimIds.Distinct().ToList();
		if (ids.Count == 0) return Json(new { tek = Array.Empty<object>(), secenekler = Array.Empty<object>() });
		var sonuc = await oneri.OnerAsync(ids);
		return Json(new { tek = sonuc.TekKlinik, secenekler = await oneri.SecenekleriAsync(ids) });
	}

	[Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Saatler(int hizmetId, DateOnly tarih, int? haricId) =>
	Json(await rs.UygunSaatlerAsync(hizmetId, tarih, haricId)); //hekim boş randevu aralıklarını json döner

	[Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Edit(int id)
	{
		var r = await db.Randevular.Gorunen(UserId, Rol)
			.Include(x => x.EvcilHayvan).Include(x => x.Veteriner)
			.Include(x => x.Hizmet!).ThenInclude(h => h.HizmetTanimi)
			.FirstOrDefaultAsync(x => x.Id == id);
		if (r == null) return NotFound();
		if (!(r.Durum == RandevuDurum.Bekliyor || (Rol == Roller.Admin && r.Durum == RandevuDurum.Onaylandi))) //üye bekliyor olan randevuları düzenleyebilir
		{
			TempData["Hata"] = "Bu durumdaki randevu düzenlenemez.";
			return RedirectToAction(nameof(Details), new { id });
		}
		return View(r);
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Edit(int id, int veterinerId, string? baslangic)
	{
		if (!DateTime.TryParse(baslangic, CultureInfo.InvariantCulture, DateTimeStyles.None, out var b))
		{
			TempData["Hata"] = "Lütfen bir saat seçin.";
			return RedirectToAction(nameof(Edit), new { id });
		}
		var s = await rs.GuncelleAsync(id, UserId, Rol, veterinerId, b);
		if (!s.Basarili) { TempData["Hata"] = s.Hata; return RedirectToAction(nameof(Edit), new { id }); }
		TempData["Basari"] = "Randevu güncellendi.";
		return RedirectToAction(nameof(Details), new { id });
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Delete(int id)
	{
		var s = await rs.IptalEtAsync(id, UserId, Rol);
		if (!s.Basarili) { TempData["Hata"] = s.Hata; return RedirectToAction(nameof(Details), new { id }); }
		TempData["Basari"] = "Randevu silindi.";
		return RedirectToAction(nameof(Index));
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye")]
	public async Task<IActionResult> Create(int evcilHayvanId, int hizmetId, int veterinerId, string? baslangic)
	{
		if (!DateTime.TryParse(baslangic, CultureInfo.InvariantCulture, DateTimeStyles.None, out var b))
		{
			TempData["Hata"] = "Lütfen bir saat seçin.";
			return RedirectToAction(nameof(Create));
		}
		//ilk oluştu bekliyor olarak kaydedilir ve çakışma kontrolü yapılır
		var s = await rs.OlusturAsync(UserId, new RandevuOlusturDto(evcilHayvanId, hizmetId, veterinerId, b));
		if (!s.Basarili)
		{
			TempData["Hata"] = s.Hata;
			return RedirectToAction(nameof(Create));
		}
		TempData["Basari"] = "Randevunuz 'Bekliyor' durumunda oluşturuldu.";
		return RedirectToAction(nameof(Details), new { id = s.Veri });
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> Onayla(int id) => Sonuc(await rs.OnaylaAsync(id, UserId, Rol), id);

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> Reddet(int id, string? neden) =>
		Sonuc(await rs.ReddetAsync(id, UserId, Rol, neden?.Trim()), id);

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Admin,Veteriner")]
	public async Task<IActionResult> MuayeneNotu(int id, string? not)
	{
		if (string.IsNullOrWhiteSpace(not) || not.Length > 1000)
		{
			TempData["Hata"] = "Muayene notu boş olamaz ve 1000 karakteri aşamaz.";
			return RedirectToAction(nameof(Details), new { id });
		}
		return Sonuc(await rs.MuayeneNotuGirAsync(id, UserId, Rol, not.Trim()), id);
	}

	IActionResult Sonuc(Sonuc s, int id)
	{
		if (!s.Basarili) TempData["Hata"] = s.Hata;
		return RedirectToAction(nameof(Details), new { id });
	}
}