using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/klinikler")]
public class KliniklerApiController(KlinikOneriService oneri) : ApiBase
{
	// GET /api/klinikler/oneri?hizmetTanimIds=1&hizmetTanimIds=4
	[HttpGet("oneri")]
	public async Task<ActionResult<OneriSonucDto>> Oneri([FromQuery] int[] hizmetTanimIds)
	{
		var ids = hizmetTanimIds.Distinct().ToList(); //hizmet idlerini teilleşitirir. birden fazla gönderim durumunda
		if (ids.Count == 0) return BadRequest(new { hata = "En az bir hizmetTanimIds verin." });
		return Ok(await oneri.OnerAsync(ids)); // sonuç DTO olarak 200 OK döner
	}
}