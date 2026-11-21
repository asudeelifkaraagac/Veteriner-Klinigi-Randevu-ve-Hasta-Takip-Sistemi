using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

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
	public DateTime Baslangic { get; set; }
	public DateTime Bitis { get; set; }            // Baslangic + SureDakika
	public int SureDakika { get; set; }            // randevu anındaki değerler saklanır
	public decimal Ucret { get; set; }
	public RandevuDurum Durum { get; set; } = RandevuDurum.Bekliyor;
	[StringLength(1000)] public string? MuayeneNotu { get; set; }
	[StringLength(250)] public string? RedNedeni { get; set; }
	public DateTime OlusturmaZamani { get; set; } = DateTime.Now;
}