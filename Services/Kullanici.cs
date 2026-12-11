using System.Security.Claims;
namespace VetKlinik.Services;

// MCP isteğindeki token'dan çözülen kullanıcı, MCP isteğindeki doğrulanmış token sahibinin Id ve Rol bilgisini okur
public class Kullanici(IHttpContextAccessor accessor)
{
	ClaimsPrincipal P => accessor.HttpContext!.User;
	public string Id => P.FindFirstValue(ClaimTypes.NameIdentifier)!;
	public string Rol => P.IsInRole(Roller.Admin) ? Roller.Admin
					   : P.IsInRole(Roller.Veteriner) ? Roller.Veteriner : Roller.Uye;
}