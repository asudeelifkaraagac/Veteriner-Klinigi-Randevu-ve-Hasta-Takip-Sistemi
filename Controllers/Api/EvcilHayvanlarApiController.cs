using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/evcilhayvanlar")]
public class EvcilHayvanlarApiController(IEvcilHayvanService hs, IAsiService asi) : ApiBase
{
	[HttpGet]
	public async Task<ActionResult<List<HayvanDto>>> Liste() => Ok(await hs.ListeAsync(UserId, Rol)); //kullanıcı rolüne göre göre bilgiler gösterilir, DTO listesi

	// GET /api/evcilhayvanlar/1/asilar  (geçmiş + yaklaşan)
	[HttpGet("{id:int}/asilar")]
	public async Task<ActionResult<AsiTakvimDto>> Asilar(int id)
	{
		var t = await asi.TakvimAsync(id, UserId, Rol); //hayvan ,user ve rol birlikte değerlendirilir ve başkasının hayvanında null döner
		return t == null ? NotFound(new { hata = "Evcil hayvan bulunamadı." }) : Ok(t);   // yetkisiz de 404, kayıt yoksa bile güvenlik amaçlı engelleme
	}
}