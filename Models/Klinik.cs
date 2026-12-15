using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//çoklu klinik yapısnı desteklemesi 
public class Klinik
{
	public int Id { get; set; }
	[Required, StringLength(100)] public string Ad { get; set; } = "";
	[StringLength(250)] public string? Adres { get; set; }
	[Phone] public string? Telefon { get; set; }
	//gün olmadan saat aralıklarını tutar randevular çalışma saati dışına çıkamaz
	public TimeOnly AcilisSaati { get; set; } = new(9, 0);
	public TimeOnly KapanisSaati { get; set; } = new(18, 0);
	public List<Hizmet> Hizmetler { get; set; } = new();
	public List<Veteriner> Veterinerler { get; set; } = new();
}