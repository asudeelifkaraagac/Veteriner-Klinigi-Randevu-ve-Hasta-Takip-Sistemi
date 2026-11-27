namespace VetKlinik.Services;

public static class Roller { public const string Admin = "Admin", Veteriner = "Veteriner", Uye = "Uye"; }

public record Sonuc(bool Basarili, string? Hata = null)
{
	public static Sonuc Ok() => new(true);
	public static Sonuc Fail(string hata) => new(false, hata);
}

public record Sonuc<T>(bool Basarili, T? Veri = default, string? Hata = null)
{
	public static Sonuc<T> Ok(T veri) => new(true, veri);
	public static Sonuc<T> Fail(string hata) => new(false, default, hata);
}