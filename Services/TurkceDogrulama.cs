using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;

namespace VetKlinik.Services;

//istemci sunucu taraflı doğrulama hatalarını tek merkezden türkçeleştirir
public class TurkceDogrulama : IValidationMetadataProvider
{
	public void CreateValidationMetadata(ValidationMetadataProviderContext context)
	{
		foreach (var a in context.Attributes.OfType<ValidationAttribute>())
		{
			if (a.ErrorMessageResourceName != null) continue;
			// Bu niteliklerde İngilizce varsayılan mesaj yapıcıda atanır, o yüzden ezilir
			var varsayilan = a is EmailAddressAttribute or PhoneAttribute or UrlAttribute;
			if (a.ErrorMessage != null && !varsayilan) continue;
			a.ErrorMessage = a switch
			{
				RequiredAttribute => "{0} alanı zorunludur.",
				StringLengthAttribute s when s.MinimumLength > 0 => "{0} {2} ile {1} karakter arasında olmalıdır.",
				StringLengthAttribute => "{0} en fazla {1} karakter olabilir.",
				MinLengthAttribute => "{0} en az {1} karakter olmalıdır.",
				MaxLengthAttribute => "{0} en fazla {1} karakter olabilir.",
				RangeAttribute => "{0} alanı {1} ile {2} arasında olmalıdır.",
				EmailAddressAttribute => "Geçerli bir e-posta adresi girin.",
				UrlAttribute => "Geçerli bir adres girin.",
				PhoneAttribute => "Geçerli bir telefon numarası girin.",
				CompareAttribute => "{0} ile {1} alanları eşleşmiyor.",
				RegularExpressionAttribute => "{0} alanı geçersiz biçimde.",
				_ => null
			};
		}
	}
}