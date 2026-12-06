using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authentication;
using VetKlinik.Data;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ApplicationDbContext>(o =>
	o.UseNpgsql(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddIdentity<ApplicationUser, IdentityRole>(o =>
{
	o.SignIn.RequireConfirmedAccount = false;
	o.User.RequireUniqueEmail = true;
	o.Password.RequiredLength = 3;
	o.Password.RequireDigit = false;
	o.Password.RequireNonAlphanumeric = false;
	o.Password.RequireUppercase = false;
	o.Password.RequireLowercase = false;
})
	.AddEntityFrameworkStores<ApplicationDbContext>()
	.AddDefaultTokenProviders();

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Kullanici>();
builder.Services.AddAuthentication()
	.AddScheme<AuthenticationSchemeOptions, ApiTokenHandler>(ApiTokenHandler.Sema, null);

builder.Services.AddMcpServer()
	.WithHttpTransport(o => o.Stateless = true)
	.WithToolsFromAssembly();

builder.Services.AddScoped<KlinikOneriService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<RaporService>();

builder.Services.ConfigureApplicationCookie(o =>
{
	o.LoginPath = "/Account/Login";
	o.AccessDeniedPath = "/Account/AccessDenied";
	o.Events.OnRedirectToLogin = ctx =>
	{
		if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = 401;
		else ctx.Response.Redirect(ctx.RedirectUri);
		return Task.CompletedTask;
	};
	o.Events.OnRedirectToAccessDenied = ctx =>
	{
		if (ctx.Request.Path.StartsWithSegments("/api")) ctx.Response.StatusCode = 403;
		else ctx.Response.Redirect(ctx.RedirectUri);
		return Task.CompletedTask;
	};
});

builder.Services.AddControllersWithViews()
	.AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));
var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
	await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
	await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
}

if (!app.Environment.IsDevelopment()) app.UseHttpsRedirection();
app.UseStaticFiles(); //yğklenen fotolar için
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapMcp("/mcp").RequireAuthorization(p => p
	.AddAuthenticationSchemes(ApiTokenHandler.Sema)
	.RequireAuthenticatedUser());

app.MapStaticAssets();

app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}")
	.WithStaticAssets();


app.Run();