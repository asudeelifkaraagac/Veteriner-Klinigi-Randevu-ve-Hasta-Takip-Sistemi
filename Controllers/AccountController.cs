using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Controllers;

public class AccountController(UserManager<ApplicationUser> um, SignInManager<ApplicationUser> sm,
	ApplicationDbContext db) : Controller
{
	[HttpGet] public IActionResult Register() => View();

	[HttpPost, ValidateAntiForgeryToken] //Form dışardan sahte sitelerden POST edeilerk CSFR saldırılarını engeller
	public async Task<IActionResult> Register(RegisterViewModel m)
	{
		if (!ModelState.IsValid) return View(m);
		var user = new ApplicationUser { UserName = m.Email, Email = m.Email, AdSoyad = m.AdSoyad };
		var r = await um.CreateAsync(user, m.Password); ///şifre hashlenir
		if (!r.Succeeded)
		{
			foreach (var e in r.Errors) ModelState.AddModelError("", e.Description);
			return View(m);
		}
		await um.AddToRoleAsync(user, "Uye"); //yeni kullanıcıya oto atama
		db.HayvanSahipleri.Add(new HayvanSahibi { AdSoyad = m.AdSoyad, Telefon = m.Telefon, UserId = user.Id }); //kullanıcı hayvan sahibi profiline sahip olue
		await db.SaveChangesAsync();
		await sm.SignInAsync(user, false);
		return RedirectToAction("Index", "Home");
	}

	[HttpGet] public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Login(LoginViewModel m)
	{
		if (!ModelState.IsValid) return View(m);
		var r = await sm.PasswordSignInAsync(m.Email, m.Password, m.BeniHatirla, false);
		if (r.Succeeded)
			return !string.IsNullOrEmpty(m.ReturnUrl) && Url.IsLocalUrl(m.ReturnUrl) //sadece uyg içi url izinli
				? LocalRedirect(m.ReturnUrl) : RedirectToAction("Index", "Home");
		if (r.IsLockedOut) { ModelState.AddModelError("", "Hesabınız pasif. Yönetici ile iletişime geçin."); return View(m); } //hekimler için pasife alınma
		ModelState.AddModelError("", "E-posta veya parola hatalı");
		return View(m);
	}

	[HttpPost, ValidateAntiForgeryToken]
	public async Task<IActionResult> Logout()
	{
		await sm.SignOutAsync();
		return RedirectToAction("Index", "Home");
	}

	public IActionResult AccessDenied() => View(); //yetkisiz bir sayfaya girildiğinde göster
}