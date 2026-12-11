using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Models;

namespace VetKlinik.Services;

public interface IEvcilHayvanService
{
	Task<List<HayvanDto>> ListeAsync(string userId, string rol);
	Task<EvcilHayvan?> GetirAsync(int id, string userId, string rol);   // yetkisizse null (404)
	Task<EvcilHayvan?> AdlaBulAsync(string ad, string userId, string rol);
}

// Tüm hayvan sorgularını Gorunen() filtresinden geçirerek MVC, API ve MCP için ortak veri erişimi sağlar
public class EvcilHayvanService(ApplicationDbContext db) : IEvcilHayvanService
{
	public Task<List<HayvanDto>> ListeAsync(string userId, string rol) =>
		db.EvcilHayvanlar.Gorunen(userId, rol).OrderBy(h => h.Ad)
		  .Select(h => new HayvanDto(h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo)).ToListAsync();

	public Task<EvcilHayvan?> GetirAsync(int id, string userId, string rol) =>
		db.EvcilHayvanlar.Gorunen(userId, rol).FirstOrDefaultAsync(h => h.Id == id);

	public Task<EvcilHayvan?> AdlaBulAsync(string ad, string userId, string rol) =>
		db.EvcilHayvanlar.Gorunen(userId, rol).FirstOrDefaultAsync(h => h.Ad.ToLower() == ad.ToLower());
}