using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[Route("api/veterinerler")]
public class VeterinerlerApiController(ApplicationDbContext db, IRandevuService rs) : ApiBase
{
	// GET /api/veterinerler?klinikId=2
	//LINQ sorguları ile Entity yerine DTO döndürme
	[HttpGet]
	public async Task<ActionResult<List<VeterinerDto>>> Liste([FromQuery] int? klinikId) =>
		Ok(await db.Veterinerler
			.Where(v => v.Aktif && (klinikId == null || v.KlinikId == klinikId)) //sadece aktif hekim ve ilgili kliniğe ait hekimleri filtreler
			.OrderBy(v => v.Klinik!.Ad).ThenBy(v => v.AdSoyad)
			.Select(v => new VeterinerDto(v.Id, v.AdSoyad, v.UzmanlikAlanlari, v.KlinikId, v.Klinik!.Ad,
				v.VeterinerHizmetler.Select(x => x.Hizmet!.HizmetTanimi!.Ad).ToList())) //sadece gerekli alanları içeren hafif VeterinerDto nesnelerine dönüştürür
			.ToListAsync());

	// GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-07
	// belirli bir tarihtw seçilen hizmet için uygun hekim ve boş saatleri getirir
	[HttpGet("uygun")]
	public async Task<ActionResult<List<UygunSaatDto>>> Uygun([FromQuery] int hizmetId, [FromQuery] DateOnly? tarih)
	{
		if (hizmetId <= 0 || tarih is null) return BadRequest(new { hata = "hizmetId ve tarih zorunlu." });
		if (tarih < DateOnly.FromDateTime(DateTime.Today)) return BadRequest(new { hata = "Geçmiş tarih seçilemez." });
		if (!await db.Hizmetler.AnyAsync(h => h.Id == hizmetId)) return NotFound(new { hata = "Hizmet bulunamadı." });
		return Ok(await rs.UygunSaatlerAsync(hizmetId, tarih.Value)); //uygun saatler döner
	}
}