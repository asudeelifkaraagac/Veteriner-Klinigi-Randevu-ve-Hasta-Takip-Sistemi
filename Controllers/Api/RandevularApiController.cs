using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/randevular")]
public class RandevularApiController(IRandevuService rs) : ApiBase
{
	[HttpGet]
	public async Task<ActionResult<List<RandevuDto>>> Liste() => Ok(await rs.ListeAsync(UserId, Rol));  //rol bazlı filtreleme

	[HttpGet("{id:int}")]
	public async Task<ActionResult<RandevuDto>> Getir(int id)
	{
		// IDOR koruması url üzerinden değişikliklerde null döner
		var r = await rs.GetirAsync(id, UserId, Rol);
		return r == null ? NotFound(new { hata = "Randevu bulunamadı." }) : Ok(r);
	}

	// POST /api/randevular  { "evcilHayvanId":1, "hizmetId":1, "veterinerId":1, "baslangic":"2026-12-07T10:00:00" }
	[HttpPost, Authorize(Roles = "Uye")] // sadece hayvan sahibi üye yeni randevu oluşturabilir.
	public async Task<ActionResult<RandevuDto>> Olustur([FromBody] RandevuOlusturDto dto) 
	{
		var s = await rs.OlusturAsync(UserId, dto); //ortak servis katmanından hekim müsaitliği, hizmet süresi ve çakışma kontrolleri
		if (!s.Basarili) return BadRequest(new { hata = s.Hata }); //çakışma varsa veya aitlik yoksa hata
		var r = await rs.GetirAsync(s.Veri, UserId, Rol);
		return CreatedAtAction(nameof(Getir), new { id = s.Veri }, r);   // 201 + Location , yeni randevunun GET adresi eklenir
	}
}