using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

public class EvcilHayvan
{
	public int Id { get; set; }
	[Required, StringLength(50)] public string Ad { get; set; } = "";
	[Required, StringLength(50)] public string Tur { get; set; } = "";
	[StringLength(50)] public string? Irk { get; set; }
	[DataType(DataType.Date)] public DateOnly DogumTarihi { get; set; }
	[Range(0.01, 500, ErrorMessage = "Kilo 0.01-500 arasında olmalı")] public decimal Kilo { get; set; }
	public string? FotografYolu { get; set; } //kaydetmek yerine dpsya yolunu tutar
	//bir hayvanın bir sahibi, birden fazla aşısı ve randevusu olablir ilişkisi
	public int HayvanSahibiId { get; set; }
	public HayvanSahibi? HayvanSahibi { get; set; }
	public List<AsiKaydi> Asilar { get; set; } = new();
	public List<Randevu> Randevular { get; set; } = new();
}