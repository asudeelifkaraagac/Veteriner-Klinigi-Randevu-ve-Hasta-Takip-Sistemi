using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//randevunun yaşam döngüsü
public enum RandevuDurum { Bekliyor, Onaylandi, Reddedildi, Tamamlandi }

public class Randevu
{
	public int Id { get; set; }
	public int EvcilHayvanId { get; set; }
	public EvcilHayvan? EvcilHayvan { get; set; }
	public int HizmetId { get; set; }
	public Hizmet? Hizmet { get; set; }
	public int VeterinerId { get; set; }
	public Veteriner? Veteriner { get; set; }
	//çakışma kontrolü ve takvim gösterimi
	public DateTime Baslangic { get; set; }
	public DateTime Bitis { get; set; }            // Baslangic + SureDakika
	public int SureDakika { get; set; }            // randevu anındaki değerler saklanır, ilerde değişirlerse etkilemeisn diye
	public decimal Ucret { get; set; }
	public RandevuDurum Durum { get; set; } = RandevuDurum.Bekliyor;
	[StringLength(1000)] public string? MuayeneNotu { get; set; } //not ile randevu tamamlandı durumuna geçer
	[StringLength(250)] public string? RedNedeni { get; set; } 
	public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}