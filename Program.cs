using System.Globalization;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Localization;
using Microsoft.EntityFrameworkCore;
using VetKlinik.Data;
using VetKlinik.Services;

var builder = WebApplication.CreateBuilder(args);
//enitiy framwork ile Postgresql bağnatısı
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
	.AddErrorDescriber<TurkceIdentityErrorDescriber>()
	.AddDefaultTokenProviders();

// ÇİFT ŞEMALI KİMLİK DOĞRULAMA (Dual Authentication):
// Web arayüzü için standart Cookie oturumu kullanılırken, dış MCP istemcileri için özel Bearer Token şeması eklenir.
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<Kullanici>();
builder.Services.AddAuthentication()
	.AddScheme<AuthenticationSchemeOptions, ApiTokenHandler>(ApiTokenHandler.Sema, null);

//mcp sunucu sınıflarını otomatik tarar ve
// HTTP üzerinden Stateless (durumsuz) MCP protokolüyle dış yapay zekâ istemcilerine açar.
builder.Services.AddMcpServer()
	.WithHttpTransport(o => o.Stateless = true)
	.WithToolsFromAssembly();

//İş mantığı servisleri Scoped yaşam döngüsüyle, Gemini API istemcisi ise Typed HttpClient olarak kaydedilir
builder.Services.AddScoped<KlinikOneriService>();
builder.Services.AddScoped<IEvcilHayvanService, EvcilHayvanService>();
builder.Services.AddScoped<IAsiService, AsiService>();
builder.Services.AddScoped<IRandevuService, RandevuService>();
builder.Services.AddScoped<RaporService>();
builder.Services.AddHttpClient<SohbetServisi>(c => c.Timeout = TimeSpan.FromSeconds(30));

//yetkisiz erişim 302 döner, yetkisiz isteklere ise 401/403 döner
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

//tüm alan etiketlerini türkçeleştirme
builder.Services.AddControllersWithViews(o =>
{
	o.ModelMetadataDetailsProviders.Add(new TurkceDogrulama());
	o.ModelMetadataDetailsProviders.Add(new TurkceAlanAdlari());
	var m = o.ModelBindingMessageProvider;
	m.SetValueMustNotBeNullAccessor(_ => "Bu alan zorunludur.");
	m.SetMissingBindRequiredValueAccessor(n => $"{n} değeri eksik.");
	m.SetMissingKeyOrValueAccessor(() => "Bir değer gerekli.");
	m.SetAttemptedValueIsInvalidAccessor((v, n) => $"'{v}' değeri {n} alanı için geçersiz.");
	m.SetUnknownValueIsInvalidAccessor(n => $"{n} alanı için girilen değer geçersiz.");
	m.SetNonPropertyAttemptedValueIsInvalidAccessor(v => $"'{v}' değeri geçersiz.");
	m.SetNonPropertyUnknownValueIsInvalidAccessor(() => "Girilen değer geçersiz.");
	m.SetValueIsInvalidAccessor(v => $"'{v}' değeri geçersiz.");
	m.SetValueMustBeANumberAccessor(n => $"{n} alanı sayı olmalıdır.");
	m.SetNonPropertyValueMustBeANumberAccessor(() => "Geçerli bir sayı girin.");

})
	.AddJsonOptions(o => o.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

var app = builder.Build();

//bölgesel ayarlar
var tr = new CultureInfo("tr-TR");
app.UseRequestLocalization(new RequestLocalizationOptions
{
	DefaultRequestCulture = new RequestCulture(tr),
	SupportedCultures = [tr],
	SupportedUICultures = [tr]
});

//başlangıç verilerini yükler
using (var scope = app.Services.CreateScope())
{
	await scope.ServiceProvider.GetRequiredService<ApplicationDbContext>().Database.MigrateAsync();
	await DbSeeder.SeedAsync(scope.ServiceProvider);
}

if (!app.Environment.IsDevelopment())
{
	app.UseExceptionHandler("/Home/Error");
	app.UseHsts();
	app.UseHttpsRedirection();
}

app.UseStaticFiles(); // yüklenen fotoğraflar için
app.UseRouting();

app.UseAuthentication(); //kimlik doğrulaması
app.UseAuthorization(); //yetkilendirme

//tüm yapay zekâ istemci isteklerini yalnızca geçerli Bearer ApiToken ile yetkilendirir
app.MapMcp("/mcp").RequireAuthorization(p => p
	.AddAuthenticationSchemes(ApiTokenHandler.Sema)
	.RequireAuthenticatedUser());

app.MapStaticAssets();

app.MapControllerRoute(
	name: "default",
	pattern: "{controller=Home}/{action=Index}/{id?}")
	.WithStaticAssets();

app.Run();