using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/evcilhayvanlar")]
public class EvcilHayvanlarApiController(IEvcilHayvanService hs, IAsiService asi) : ApiBase
{
	[HttpGet]
	public async Task<ActionResult<List<HayvanDto>>> Liste() => Ok(await hs.ListeAsync(UserId, Rol));

	// GET /api/evcilhayvanlar/1/asilar  (geçmiş + yaklaşan)
	[HttpGet("{id:int}/asilar")]
	public async Task<ActionResult<AsiTakvimDto>> Asilar(int id)
	{
		var t = await asi.TakvimAsync(id, UserId, Rol);
		return t == null ? NotFound(new { hata = "Evcil hayvan bulunamadı." }) : Ok(t);   // yetkisiz de 404
	}
}