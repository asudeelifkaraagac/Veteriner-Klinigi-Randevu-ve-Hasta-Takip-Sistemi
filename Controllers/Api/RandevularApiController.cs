using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/randevular")]
public class RandevularApiController(IRandevuService rs) : ApiBase
{
	[HttpGet]
	public async Task<ActionResult<List<RandevuDto>>> Liste() => Ok(await rs.ListeAsync(UserId, Rol));

	[HttpGet("{id:int}")]
	public async Task<ActionResult<RandevuDto>> Getir(int id)
	{
		var r = await rs.GetirAsync(id, UserId, Rol);
		return r == null ? NotFound(new { hata = "Randevu bulunamadı." }) : Ok(r);
	}

	// POST /api/randevular  { "evcilHayvanId":1, "hizmetId":1, "veterinerId":1, "baslangic":"2026-12-07T10:00:00" }
	[HttpPost, Authorize(Roles = "Uye")]
	public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto)
	{
		var s = await rs.OlusturAsync(UserId, dto);
		if (!s.Basarili) return BadRequest(new { hata = s.Hata });
		var r = await rs.GetirAsync(s.Veri, UserId, Rol);
		return CreatedAtAction(nameof(Getir), new { id = s.Veri }, r);   // 201 + Location
	}
}