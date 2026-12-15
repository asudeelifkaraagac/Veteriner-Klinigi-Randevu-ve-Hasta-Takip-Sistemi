using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//her klinik kendi fiyat ve süre belirler
public class Hizmet
{
	public int Id { get; set; }
	public int HizmetTanimiId { get; set; }
	public HizmetTanimi? HizmetTanimi { get; set; }
	//çakışma hesabında kullanılacak hizmet süresi
	[Range(5, 480, ErrorMessage = "Süre 5-480 dk arasında olmalı")] public int SureDakika { get; set; }
	[Range(0, 100000)] public decimal Ucret { get; set; }
	public int KlinikId { get; set; }
	public Klinik? Klinik { get; set; }
	public List<VeterinerHizmet> VeterinerHizmetler { get; set; } = new();
}