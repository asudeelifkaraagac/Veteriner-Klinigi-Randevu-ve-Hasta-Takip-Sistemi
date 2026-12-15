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
		[Description("Durum filtresi: Bekliyor, Onaylandi, Reddedildi veya Tamamlandi. Boşsa hepsi.")] string? durum = "",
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

	
}