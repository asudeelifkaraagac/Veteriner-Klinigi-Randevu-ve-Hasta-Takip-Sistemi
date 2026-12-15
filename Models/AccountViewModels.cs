using System.ComponentModel.DataAnnotations;
namespace VetKlinik.Models;

//güvenlik için sadece gerekli olanları taşır
public class RegisterViewModel
{
	[Required(ErrorMessage = "Ad soyad zorunlu"), StringLength(100)] public string AdSoyad { get; set; } = "";
	[Required, EmailAddress(ErrorMessage = "Geçerli e-posta girin")] public string Email { get; set; } = "";
	[Phone] public string? Telefon { get; set; }
	//View tarafında üretilerek gizlenmesini sağlar
	[Required, StringLength(100, MinimumLength = 3, ErrorMessage = "Parola en az 3 karakter")]
	[DataType(DataType.Password)] public string Password { get; set; } = "";
	//2 parola alanının istemci sunucu taraflı eşleşmesini sağlar
	[Compare(nameof(Password), ErrorMessage = "Parolalar eşleşmiyor")]
	[DataType(DataType.Password)] public string ConfirmPassword { get; set; } = "";
}

public class LoginViewModel
{
	[Required, EmailAddress] public string Email { get; set; } = "";
	[Required, DataType(DataType.Password)] public string Password { get; set; } = "";
	public bool BeniHatirla { get; set; }
	//kullanıcının yetkisiz erişim sonrası yön. önceki sf adr tutar
	public string? ReturnUrl { get; set; }
}