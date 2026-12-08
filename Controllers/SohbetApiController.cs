using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers;

[ApiController, Route("api/sohbet"), Authorize]
public class SohbetApiController(SohbetServisi s) : ControllerBase
{
	public record SorGirdi(List<SohbetServisi.Mesaj> Mesajlar);

	[HttpPost]
	public async Task<IActionResult> Sor(SorGirdi g) =>
		g.Mesajlar is { Count: > 0 }
			? Ok(await s.SorAsync(g.Mesajlar))
			: BadRequest(new { hata = "Mesaj boş." });

	[HttpPost("onayla")]
	public async Task<IActionResult> Onayla(SohbetServisi.BekleyenIslem b) =>
		Ok(new { sonuc = await s.OnaylaAsync(b) });
}