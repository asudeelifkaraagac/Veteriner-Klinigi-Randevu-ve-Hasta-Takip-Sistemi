using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//veri tekrarını önleyen hizmet tanımları
public class HizmetTanimi
{
	public int Id { get; set; }
	[Required, StringLength(100)] public string Ad { get; set; } = "";   // "Aşı Uygulaması"
	[StringLength(250)] public string? Aciklama { get; set; }
	public List<Hizmet> Hizmetler { get; set; } = new();
}