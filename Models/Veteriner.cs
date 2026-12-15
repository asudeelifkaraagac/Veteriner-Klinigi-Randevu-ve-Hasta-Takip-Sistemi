using System.ComponentModel.DataAnnotations;
using VetKlinik.Data;
namespace VetKlinik.Models;

public class Veteriner
{
	public int Id { get; set; }
	[Required, StringLength(100)] public string AdSoyad { get; set; } = "";
	[StringLength(200)] public string? UzmanlikAlanlari { get; set; } // "Cerrahi, Dermatoloji"
	public int KlinikId { get; set; }
	public Klinik? Klinik { get; set; }
	public string? UserId { get; set; }              // giriş hesabı kendisininkine
	public ApplicationUser? User { get; set; }
	public bool Aktif { get; set; } = true;     // geçmiş randevuları olan hekimler silinemz o yüzden pasife alınırlar
	public List<VeterinerHizmet> VeterinerHizmetler { get; set; } = new();
	public List<MusaitlikSaati> MusaitlikSaatleri { get; set; } = new();
	public List<Randevu> Randevular { get; set; } = new();
}
// Bir veteriner birden fazla hizmet verebilir, bir hizmet de birden fazla veteriner tarafından verilebilir
public class VeterinerHizmet
{
	public int VeterinerId { get; set; }
	public Veteriner? Veteriner { get; set; }
	public int HizmetId { get; set; }
	public Hizmet? Hizmet { get; set; }
}
//hekim hangi günler ve saatler çalışır onu tutan tablo
public class MusaitlikSaati
{
	public int Id { get; set; }
	public int VeterinerId { get; set; }
	public Veteriner? Veteriner { get; set; }
	public DayOfWeek Gun { get; set; }
	public TimeOnly Baslangic { get; set; }
	public TimeOnly Bitis { get; set; }
}