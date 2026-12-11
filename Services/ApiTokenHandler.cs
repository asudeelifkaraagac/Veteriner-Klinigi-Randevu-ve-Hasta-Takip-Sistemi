using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using VetKlinik.Data;

namespace VetKlinik.Services;

public class ApiTokenHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger,
	UrlEncoder encoder, ApplicationDbContext db, UserManager<ApplicationUser> um)
	: AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
	public const string Sema = "ApiToken";
	public static string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token)));

	protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
	{
		//bearer ile başlayan yetki başlığı yoksakarışmaz, cookie otumları devam eder
		var h = Request.Headers.Authorization.ToString();
		if (!h.StartsWith("Bearer ", StringComparison.OrdinalIgnoreCase)) return AuthenticateResult.NoResult();

		//tıken hash ve vt eşleşen kayıtlar aranır
		var hash = Hash(h["Bearer ".Length..].Trim());
		var t = await db.ApiTokenlari.AsNoTracking().FirstOrDefaultAsync(x => x.TokenHash == hash);
		if (t == null) return AuthenticateResult.Fail("Geçersiz anahtar.");

		var user = await um.FindByIdAsync(t.UserId);
		if (user == null || await um.IsLockedOutAsync(user)) return AuthenticateResult.Fail("Hesap pasif.");

		//kullanıcı id ve ve roller nesneye yüklenir, authorize ve rol kontol
		var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, user.Id), new(ClaimTypes.Name, user.UserName!) };
		foreach (var r in await um.GetRolesAsync(user)) claims.Add(new Claim(ClaimTypes.Role, r));

		var principal = new ClaimsPrincipal(new ClaimsIdentity(claims, Sema));
		return AuthenticateResult.Success(new AuthenticationTicket(principal, Sema));
	}
}