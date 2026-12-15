using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VetKlinik.Services;

// sık kullanılan alan adlarını merkezi bir sözlükten otomatik Türkçeleştirir
public class TurkceAlanAdlari : IDisplayMetadataProvider
{
	static readonly Dictionary<string, string> Adlar = new()
	{
		["Email"] = "E-posta",
		["Password"] = "Parola",
		["ConfirmPassword"] = "Parola tekrarı",
		["RememberMe"] = "Beni hatırla",
		["AdSoyad"] = "Ad soyad",
		["Ad"] = "Ad",
		["Tur"] = "Tür",
		["Irk"] = "Irk",
		["DogumTarihi"] = "Doğum tarihi",
		["Kilo"] = "Kilo",
		["Telefon"] = "Telefon",
		["Adres"] = "Adres",
		["Ucret"] = "Ücret",
		["SureDakika"] = "Süre (dk)"
	};

	public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
	{
		var ad = context.Key.Name;
		// Eğer özellik üzerinde özel bir [Display] niteliği yoksa sözlükteki Türkçe karşılığı atanır.
		if (ad != null && Adlar.TryGetValue(ad, out var tr)
			&& !context.Attributes.OfType<DisplayAttribute>().Any())
			context.DisplayMetadata.DisplayName = () => tr;
	}
}