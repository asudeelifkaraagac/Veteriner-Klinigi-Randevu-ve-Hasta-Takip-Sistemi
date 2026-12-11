using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VetKlinik.Services;

namespace VetKlinik.Controllers.Api;

[ApiController, Authorize]
public abstract class ApiBase : ControllerBase
{
	protected string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier)!; //Token/Cookie Claim de id bilgisi okunur
	protected string Rol => User.IsInRole(Roller.Admin) ? Roller.Admin
						  : User.IsInRole(Roller.Veteriner) ? Roller.Veteriner : Roller.Uye; //rolleri servis katmanına iletmek için 
}