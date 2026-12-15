using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//her hayvanın geçmiş ve gelecek aşılarını ilişkisel tutan tablo
public class AsiKaydi
{
	public int Id { get; set; }
	[Required, StringLength(100)] public string AsiAdi { get; set; } = "";
	[DataType(DataType.Date)] public DateOnly YapilmaTarihi { get; set; }
	[DataType(DataType.Date)] public DateOnly? SonrakiDozTarihi { get; set; } //boş bırakılabilir
	
	// Foreign Key & Navigation Property
	public int EvcilHayvanId { get; set; }
	public EvcilHayvan? EvcilHayvan { get; set; }
}