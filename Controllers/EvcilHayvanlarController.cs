using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[Authorize]
public class EvcilHayvanlarController(ApplicationDbContext db, IWebHostEnvironment env) : Controller
{
	static readonly string[] IzinliUzanti = { ".jpg", ".jpeg", ".png", ".webp" };
	string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!;
	string Rol => User.IsInRole(Roller.Admin) ? Roller.Admin
				: User.IsInRole(Roller.Veteriner) ? Roller.Veteriner : Roller.Uye;

	// Tüm sorgular buradan geçer: başkasının kaydı sorguda hiç gelmez, id değişse bile
	IQueryable<EvcilHayvan> Gorunenler() => db.EvcilHayvanlar.Gorunen(UserId, Rol);

	public async Task<IActionResult> Index() =>
		View(await Gorunenler().Include(h => h.HayvanSahibi).OrderBy(h => h.Ad).ToListAsync());

	public async Task<IActionResult> Details(int id)
	{
		var h = await Gorunenler().Include(x => x.HayvanSahibi).Include(x => x.Asilar)
			.FirstOrDefaultAsync(x => x.Id == id);
		return h == null ? NotFound() : View(h);
	}

	[Authorize(Roles = "Uye")] //sadece hayvan sahibi yeni hayvan ekleyebilir
	public IActionResult Create() => View("Form", new EvcilHayvanFormViewModel());

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye")]
	public async Task<IActionResult> Create(EvcilHayvanFormViewModel m)
	{
		Dogrula(m);
		var sahip = await db.HayvanSahipleri.FirstOrDefaultAsync(s => s.UserId == UserId); //formdan değil oturumdaki id ile vtden alınır güvenlik amaçlı
		if (sahip == null) return Forbid();
		if (!ModelState.IsValid) return View("Form", m);

		var h = new EvcilHayvan { HayvanSahibiId = sahip.Id };
		Doldur(h, m);
		h.FotografYolu = await FotoKaydet(m.Foto);
		db.Add(h);
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Details), new { id = h.Id });
	}

	[Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Edit(int id)
	{
		var h = await Gorunenler().FirstOrDefaultAsync(x => x.Id == id);
		if (h == null) return NotFound();
		return View("Form", new EvcilHayvanFormViewModel
		{
			Id = h.Id,
			Ad = h.Ad,
			Tur = h.Tur,
			Irk = h.Irk,
			DogumTarihi = h.DogumTarihi,
			Kilo = h.Kilo,
			FotografYolu = h.FotografYolu
		});
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Edit(int id, EvcilHayvanFormViewModel m)
	{
		if (id != m.Id) return NotFound();
		var h = await Gorunenler().FirstOrDefaultAsync(x => x.Id == id);
		if (h == null) return NotFound();
		Dogrula(m);
		if (!ModelState.IsValid) { m.FotografYolu = h.FotografYolu; return View("Form", m); }

		Doldur(h, m);
		if (m.Foto is { Length: > 0 }) //eski foroları siler,birikmesin
		{
			var yeni = await FotoKaydet(m.Foto);
			FotoSil(h.FotografYolu);
			h.FotografYolu = yeni;
		}
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Details), new { id });
	}

	[HttpPost, ValidateAntiForgeryToken, Authorize(Roles = "Uye,Admin")]
	public async Task<IActionResult> Delete(int id)
	{
		var h = await Gorunenler().FirstOrDefaultAsync(x => x.Id == id);
		if (h == null) return NotFound();
		if (await db.Randevular.AnyAsync(r => r.EvcilHayvanId == id)) //geçmiş/gelecek rand olan hayvan silinemz
		{
			TempData["Hata"] = "Randevu kaydı olan hayvan silinemez.";
			return RedirectToAction(nameof(Details), new { id });
		}
		FotoSil(h.FotografYolu);
		db.Remove(h);   // aşı kayıtları cascade ile silinir
		await db.SaveChangesAsync();
		return RedirectToAction(nameof(Index));
	}

	static void Doldur(EvcilHayvan h, EvcilHayvanFormViewModel m)
	{
		h.Ad = m.Ad.Trim(); h.Tur = m.Tur.Trim(); h.Irk = m.Irk?.Trim();
		h.DogumTarihi = m.DogumTarihi!.Value; h.Kilo = m.Kilo;
	}

	void Dogrula(EvcilHayvanFormViewModel m)
	{
		if (m.DogumTarihi > DateOnly.FromDateTime(DateTime.Today))
			ModelState.AddModelError(nameof(m.DogumTarihi), "Doğum tarihi gelecekte olamaz");
		if (m.Foto is { Length: > 0 } f)
		{
			if (f.Length > 2 * 1024 * 1024) ModelState.AddModelError(nameof(m.Foto), "Fotoğraf en fazla 2 MB olabilir");
			if (!IzinliUzanti.Contains(Path.GetExtension(f.FileName).ToLowerInvariant()))
				ModelState.AddModelError(nameof(m.Foto), "Yalnızca jpg, png, webp yüklenebilir");
		}
	}

	async Task<string?> FotoKaydet(IFormFile? f)
	{
		if (f == null || f.Length == 0) return null;
		var klasor = Path.Combine(env.WebRootPath, "uploads", "hayvanlar");
		Directory.CreateDirectory(klasor);
		var ad = Guid.NewGuid().ToString("N") + Path.GetExtension(f.FileName).ToLowerInvariant(); // kullanıcı adı kullanılmaz
		await using var fs = System.IO.File.Create(Path.Combine(klasor, ad));
		await f.CopyToAsync(fs);
		return "/uploads/hayvanlar/" + ad;
	}

	void FotoSil(string? yol)
	{
		if (string.IsNullOrEmpty(yol)) return;
		var p = Path.Combine(env.WebRootPath, yol.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
		if (System.IO.File.Exists(p)) System.IO.File.Delete(p);
	}
}