using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//dinamik çalışma saatleini yakalr
public class MusaitlikSatir
{
	public DayOfWeek Gun { get; set; } = DayOfWeek.Monday;
	public TimeOnly Baslangic { get; set; } = new(9, 0);
	public TimeOnly Bitis { get; set; } = new(17, 0);
}

// admin tek form ile 4 farklı tabloya kayıt atılır. user,vet,vethizmetler,müsaitliksaatleri. bunlar tek istekle toplanır
public class VeterinerFormViewModel
{
	public int Id { get; set; }
	[Required(ErrorMessage = "Ad soyad zorunlu"), StringLength(100)] public string AdSoyad { get; set; } = "";
	[StringLength(200)] public string? UzmanlikAlanlari { get; set; }
	[Range(1, int.MaxValue, ErrorMessage = "Klinik seçin")] public int KlinikId { get; set; }
	[EmailAddress(ErrorMessage = "Geçerli e-posta girin")] public string? Email { get; set; }
	[DataType(DataType.Password)] public string? Password { get; set; }
	public List<int> HizmetIdleri { get; set; } = new();
	public List<MusaitlikSatir> Musaitlikler { get; set; } = new();
}