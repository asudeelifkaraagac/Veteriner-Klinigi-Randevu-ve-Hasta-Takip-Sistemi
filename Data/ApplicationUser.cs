using Microsoft.AspNetCore.Identity;

namespace VetKlinik.Data;

public class ApplicationUser : IdentityUser
{
	public string? AdSoyad { get; set; }
}