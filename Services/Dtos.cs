using VetKlinik.Models;
namespace VetKlinik.Services;

// C# 'record' tipleri kullanılarak değiştirilemez, hafif ve JSON serileştirmeye uygun DTO'lar tanımlanır ve vt dışa karşı korunur
public record UygunSaatDto(int VeterinerId, string VeterinerAd, string KlinikAd, List<DateTime> Saatler);
public record RandevuOlusturDto(int EvcilHayvanId, int HizmetId, int VeterinerId, DateTime Baslangic);
public record RandevuDto(int Id, string HayvanAd, string HizmetAd, string VeterinerAd, string KlinikAd,
	DateTime Baslangic, DateTime Bitis, int SureDakika, decimal Ucret, RandevuDurum Durum,
	string? MuayeneNotu, string? RedNedeni);
public record AsiDto(string AsiAdi, DateOnly YapilmaTarihi, DateOnly? SonrakiDozTarihi);
public record YaklasanAsiDto(string AsiAdi, DateOnly SonrakiDozTarihi, int KalanGun);
public record AsiTakvimDto(int HayvanId, string HayvanAd, List<AsiDto> Gecmis, List<YaklasanAsiDto> Yaklasan);
public record HayvanDto(int Id, string Ad, string Tur, string? Irk, DateOnly DogumTarihi, decimal Kilo);

public record VeterinerDto(int Id, string AdSoyad, string? UzmanlikAlanlari, int KlinikId, string KlinikAd, List<string> Hizmetler);
public record HizmetOzetDto(string Hizmet, int ToplamRandevu, int TamamlananRandevu, decimal Ciro);