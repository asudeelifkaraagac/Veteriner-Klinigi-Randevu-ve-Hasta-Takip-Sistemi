using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

public class AsiKaydi
{
	public int Id { get; set; }
	[Required, StringLength(100)] public string AsiAdi { get; set; } = "";
	[DataType(DataType.Date)] public DateOnly YapilmaTarihi { get; set; }
	[DataType(DataType.Date)] public DateOnly? SonrakiDozTarihi { get; set; }
	public int EvcilHayvanId { get; set; }
	public EvcilHayvan? EvcilHayvan { get; set; }
}