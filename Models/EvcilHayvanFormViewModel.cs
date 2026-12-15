using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//manipülelere karşı, form işlemleri bu ViewModel üzerinden yürütülür
public class EvcilHayvanFormViewModel
{
	public int Id { get; set; }
	[Required(ErrorMessage = "Ad zorunlu"), StringLength(50)] public string Ad { get; set; } = "";
	[Required(ErrorMessage = "Tür zorunlu"), StringLength(50)] public string Tur { get; set; } = "";
	[StringLength(50)] public string? Irk { get; set; }
	[Required(ErrorMessage = "Doğum tarihi zorunlu"), DataType(DataType.Date)] public DateOnly? DogumTarihi { get; set; }
	[Range(0.01, 500, ErrorMessage = "Kilo 0.01-500 arasında olmalı")] public decimal Kilo { get; set; }
	public IFormFile? Foto { get; set; } //ham görsel dosyasını yakalar
	public string? FotografYolu { get; set; }//düzenleme modunda önizleme
}