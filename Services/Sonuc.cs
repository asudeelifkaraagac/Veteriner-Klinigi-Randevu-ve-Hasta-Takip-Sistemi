namespace VetKlinik.Services;

public static class Roller { public const string Admin = "Admin", Veteriner = "Veteriner", Uye = "Uye"; }

//iş kuralları ihlallerinde immutable record tipleri
public record Sonuc(bool Basarili, string? Hata = null)
{
	public static Sonuc Ok() => new(true);
	public static Sonuc Fail(string hata) => new(false, hata);
}

// Hem işlem sonucunu hem de başarılıysa üretilen veriyi taşıyan Generic versiyon
public record Sonuc<T>(bool Basarili, T? Veri = default, string? Hata = null)
{
	public static Sonuc<T> Ok(T veri) => new(true, veri);
	public static Sonuc<T> Fail(string hata) => new(false, default, hata);
}