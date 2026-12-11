using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using ModelContextProtocol.Server;
using VetKlinik.Services;

namespace VetKlinik.Mcp;
//metotları MCP Inspector a Tools olarak sunar
//tüm araçlar MVC ve REST API ile aynı servis katmanını kullandı
[McpServerToolType]
public class VetTools(Kullanici k, KlinikOneriService oneri, IRandevuService rs,
	IAsiService asi, IEvcilHayvanService hs)
{
	static readonly JsonSerializerOptions Js = new()
	{
		Converters = { new JsonStringEnumConverter() },
		Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
	};
	static string J(object o) => JsonSerializer.Serialize(o, Js);
	static string Hata(string m) => J(new { basarili = false, hata = m });

	//yz hizmetid ve ücret bilgisi için
	[McpServerTool(Name = "hizmetleri_listele"),
	 Description("Tüm kliniklerin sunduğu hizmetleri hizmetId, klinik, süre ve ücretle listeler. Diğer araçlar için hizmetId buradan alınır.")]
	public async Task<string> HizmetleriListele() => J(await oneri.TumHizmetlerAsync());

	//birden çok hizmet için tek klinik önerisi
	[McpServerTool(Name = "klinik_oner"),
	 Description("Virgülle ayrılmış hizmet adları için (örn. 'aşı, mikroçip') hepsini veren klinikleri önerir.")]
	public async Task<string> KlinikOner(
		[Description("Virgülle ayrılmış hizmet adları")] string hizmetAdlari)
	{
		var ids = await oneri.TanimIdleriAsync(hizmetAdlari.Split(','));
		if (ids.Count == 0) return Hata("Eşleşen hizmet bulunamadı.");
		return J(await oneri.OnerAsync(ids));
	}

	[McpServerTool(Name = "uygun_saatler"),
	 Description("Seçilen hizmet için belirli bir günde boş olan hekim ve saatleri listeler.")]
	public async Task<string> UygunSaatler(
		[Description("hizmetleri_listele'den gelen hizmetId")] int hizmetId,
		[Description("Tarih, yyyy-MM-dd")] string tarih)
	{
		if (!DateOnly.TryParseExact(tarih, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var t))
			return Hata("tarih biçimi yyyy-MM-dd olmalı.");
		if (t < DateOnly.FromDateTime(DateTime.Today)) return Hata("Geçmiş tarih seçilemez.");
		var liste = await rs.UygunSaatlerAsync(hizmetId, t);
		return liste.Count == 0 ? Hata("Bu tarihte uygun saat yok.") : J(liste);
	}

	[McpServerTool(Name = "asi_takvimi"),
	 Description("Evcil hayvanın geçmiş ve yaklaşan aşılarını döner. Yalnızca giriş yapan kullanıcının erişebildiği hayvanlar için çalışır.")]
	public async Task<string> AsiTakvimi(
		[Description("Evcil hayvanın adı, örn. Pamuk")] string hayvanAdi)
	{
		var t = await asi.TakvimAdlaAsync(hayvanAdi, k.Id, k.Rol); //başkasının hayvanının bilgilerini fönmesini önler
		return t == null ? Hata($"'{hayvanAdi}' adlı hayvan bulunamadı.") : J(t);
	}

	//veri yazan araç , uygun girdilere göre bekliyor durumunda randevu oluşturur
	[McpServerTool(Name = "randevu_olustur"),
	 Description("'Bekliyor' durumunda randevu oluşturur. Çakışma veya uygunsuzluk varsa nedenini açıklar. Yalnızca Üye rolü kullanabilir.")]
	public async Task<string> RandevuOlustur(
		[Description("Kullanıcının evcil hayvanının adı")] string hayvanAdi,
		[Description("hizmetId")] int hizmetId,
		[Description("uygun_saatler'den gelen veterinerId")] int veterinerId,
		[Description("Başlangıç, yyyy-MM-ddTHH:mm (saat dilimsiz)")] string baslangic)
	{
		if (k.Rol != Roller.Uye) return Hata("Randevuyu yalnızca hayvan sahibi (Üye) oluşturabilir.");
		if (!DateTime.TryParse(baslangic, CultureInfo.InvariantCulture, DateTimeStyles.None, out var b))
			return Hata("baslangic biçimi yyyy-MM-ddTHH:mm olmalı.");

		var h = await hs.AdlaBulAsync(hayvanAdi, k.Id, k.Rol); //hayvan gerçekten bu kullanıcııya ait
		if (h == null) return Hata($"'{hayvanAdi}' adlı hayvan bulunamadı.");

		var s = await rs.OlusturAsync(k.Id, new RandevuOlusturDto(h.Id, hizmetId, veterinerId, b));
		if (!s.Basarili) return Hata(s.Hata!);
		return J(new { basarili = true, randevu = await rs.GetirAsync(s.Veri, k.Id, k.Rol) });
	}
}