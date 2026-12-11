using System.ComponentModel;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Server;
using VetKlinik.Models;
using VetKlinik.Services;

namespace VetKlinik.Mcp;

[McpServerToolType]
public class VetYonetimTools(Kullanici k, IRandevuService rs, RaporService rapor, IEvcilHayvanService hs)
{
	static readonly JsonSerializerOptions J = new()
	{
		Converters = { new JsonStringEnumConverter() },
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
	};

	static string Hata(string m) => JsonSerializer.Serialize(new { basarili = false, hata = m }, J);

	//6.mcp aracı role göre randevu durum ve tarihlistelernir. en fazla 20 kayıt
	[McpServerTool(Name = "randevularim"),
	 Description("Kullanıcının randevularını listeler (üye: kendi hayvanlarının, hekim: kendisine ait, yönetici: tümü). En fazla 20 kayıt döner.")]
	public async Task<string> Randevularim(
		[Description("Durum filtresi: Bekliyor, Onaylandi, Reddedildi veya Tamamlandi. Boşsa hepsi.")] string? durum = null,
		[Description("true ise yalnızca bugünden sonraki randevular (varsayılan), false ise geçmiş dahil.")] bool yalnizcaGelecek = true)
	{
		RandevuDurum? d = null;
		if (!string.IsNullOrWhiteSpace(durum))
		{
			if (!Enum.TryParse<RandevuDurum>(durum, true, out var p) || !Enum.IsDefined(p))
				return Hata("Geçersiz durum. Bekliyor, Onaylandi, Reddedildi veya Tamamlandi olmalı.");
			d = p;
		}
		var liste = await rs.ListeAsync(k.Id, k.Rol, d, yalnizcaGelecek);
		return JsonSerializer.Serialize(new { basarili = true, adet = liste.Count, randevular = liste }, J);
	}

	//7.mcp rol kısıtlı raporlama, istatistikleri sorgular
	[McpServerTool(Name = "ciro_ozeti"),
	 Description("Yalnızca yönetici: tamamlanan randevulardan elde edilen ciroyu klinik, hizmet ve hekim bazında; beklenen ciroyu ve durum sayılarını döner.")]
	public async Task<string> CiroOzeti(
		[Description("Başlangıç tarihi (YYYY-AA-GG). Boşsa sınırsız.")] string? baslangic = null,
		[Description("Bitiş tarihi (YYYY-AA-GG). Boşsa sınırsız.")] string? bitis = null)
	{
		if (k.Rol != Roller.Admin) return Hata("Bu araç yalnızca yöneticiler içindir.");
		DateOnly? b = null, s = null;
		if (!string.IsNullOrWhiteSpace(baslangic))
		{
			if (!DateOnly.TryParse(baslangic, out var x)) return Hata("Başlangıç tarihi geçersiz (YYYY-AA-GG).");
			b = x;
		}
		if (!string.IsNullOrWhiteSpace(bitis))
		{
			if (!DateOnly.TryParse(bitis, out var y)) return Hata("Bitiş tarihi geçersiz (YYYY-AA-GG).");
			s = y;
		}
		return JsonSerializer.Serialize(new { basarili = true, panel = await rapor.PanelAsync(b, s) }, J);
	}

	//8.mcp aracı, yetkiyegöre hayvan bilgilerine erişir
	[McpServerTool(Name = "hayvanlarim"),
 Description("Evcil hayvanları listeler (üye: kendi hayvanları, hekim: randevusu olanlar, yönetici: tümü): ad, tür, ırk, doğum tarihi ve kilo (kg). Ad verilirse yalnızca o hayvan.")]
	public async Task<string> Hayvanlarim(
	[Description("Hayvanın adı (isteğe bağlı).")] string? ad = null)
	{
		if (!string.IsNullOrWhiteSpace(ad))
		{
			var h = await hs.AdlaBulAsync(ad.Trim(), k.Id, k.Rol);
			return h == null
				? Hata("Bu adla bir evcil hayvan bulunamadı.")
				: JsonSerializer.Serialize(new
				{
					basarili = true,
					hayvanlar = new[] { new { h.Id, h.Ad, h.Tur, h.Irk, h.DogumTarihi, h.Kilo } }
				}, J);
		}
		var liste = await hs.ListeAsync(k.Id, k.Rol);
		return JsonSerializer.Serialize(new { basarili = true, adet = liste.Count, hayvanlar = liste }, J);
	}
}