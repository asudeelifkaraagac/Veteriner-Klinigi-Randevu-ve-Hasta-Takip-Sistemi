using System.ComponentModel.DataAnnotations;
using VetKlinik.Data;
namespace VetKlinik.Models;

public class HayvanSahibi
{
	public int Id { get; set; }
	[Required, StringLength(100)] public string AdSoyad { get; set; } = "";
	[Phone] public string? Telefon { get; set; }
	[Required] public string UserId { get; set; } = ""; //benzersiz dış anahtar
	public ApplicationUser? User { get; set; }
	public List<EvcilHayvan> Hayvanlar { get; set; } = new(); //bir sahibin virden fazla hayvanı olabilir
}