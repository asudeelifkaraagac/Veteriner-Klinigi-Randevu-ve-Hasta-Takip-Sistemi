using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/raporlar"), Authorize(Roles = "Admin")] //ciro raporlarına sadece admin erişebilir
public class RaporlarApiController(RaporService rapor) : ApiBase
{
	// GET /api/raporlar/hizmet-ozet?bas=2026-12-01&bit=2026-12-31
	[HttpGet("hizmet-ozet")]
	public async Task<ActionResult<List<HizmetOzetDto>>> HizmetOzet([FromQuery] DateOnly? bas, [FromQuery] DateOnly? bit)
	{
		if (bas != null && bit != null && bas > bit) return BadRequest(new { hata = "bas, bit'ten büyük olamaz." }); //başlangıç ve bitiş tarihi farkı kontrolü
		return Ok(await rapor.HizmetOzetAsync(bas, bit));
	}
}