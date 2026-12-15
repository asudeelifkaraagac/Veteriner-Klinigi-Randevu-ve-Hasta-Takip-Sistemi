# Veteriner Kliniği Randevu ve Hasta Takip Sistemi
 
**Öğrenci No:** B251210351
**Ad Soyad:** Asude Elif Karaağaç
**Ders Grubu:** 1B
**GitHub:** https://github.com/asudeelifkaraagac/Veteriner-Klinigi-Randevu-ve-Hasta-Takip-Sistemi
 
---
 
## 1. Proje Tanıtımı
 
Üç uzmanlık kliniğinden (cerrahi ve yatılı tedavi, poliklinik/koruyucu hekimlik, bakım) oluşan bir veteriner kliniği zincirinin randevu ve hasta takibini yöneten web uygulamasıdır. Hayvan sahibi ihtiyacını seçer, sistem bu hizmetleri veren klinikleri önerir, hekimin boş saatlerinden biri seçilerek randevu alınır. Hekim randevuyu onaylar veya reddeder, muayene notu girer. Yönetici klinik, hizmet, hekim ve ciro takibini yapar.
 
**Teknolojiler:** ASP.NET Core MVC (.NET 10), Entity Framework Core (Code First), PostgreSQL, ASP.NET Core Identity, Bootstrap 5, jQuery (+ jQuery Validation), REST API (DTO + LINQ), MCP sunucusu (`ModelContextProtocol.AspNetCore`), isteğe bağlı Gemini sohbet asistanı.
 
### Roller ve açılış sayfaları
 
| Rol | Yetkiler | Girişten sonra |
|---|---|---|
| **Admin** | Klinik, hizmet kataloğu, klinik hizmetleri, hekim yönetimi (pasifleştirme dahil), tüm randevular, ciro paneli | Yönetim Paneli |
| **Veteriner** | Kendi randevularını görme, onaylama/reddetme, muayene notu, randevusu olan hastaların kayıtları | Randevular |
| **Üye** (hayvan sahibi) | Kendi evcil hayvanları, aşı kayıtları, randevu alma/düzenleme/iptal | Ana sayfa |
 
### Öne Çıkan Özellikler
- Hizmete göre klinik önerisi ve hekimin gün içi boş saatlerinin hesaplanması (15 dakikalık adımlar)
- Çakışma kontrolü: hekim ve hayvan için ayrı ayrı; reddedilen randevular çakışma sayılmaz; geçmiş tarih, klinik çalışma saati ve hekim müsaitliği de denetlenir
- Randevu durumları: Bekliyor → Onaylandı / Reddedildi → Tamamlandı (muayene notuyla)
- Aşı takvimi (geçmiş ve yaklaşan aşılar), evcil hayvan fotoğrafı yükleme
- Hekimi silmek yerine pasifleştirme (geçmiş randevular korunur)
- Yönetici için klinik/hizmet/hekim bazlı ciro paneli
- Yetkilendirme: Üye başka bir üyenin hayvan veya randevusunu id değiştirerek göremez (404 döner)
- İstemci (jQuery Validation) ve sunucu taraflı doğrulama, tüm mesajlar Türkçe
- Aynı servis katmanını kullanan MVC sayfaları, REST API, MCP sunucusu ve sohbet asistanı
- Ziyaretçi ana sayfasında otomatik resim slider'ı, kliniklerin tüm hizmetlerinin listesi
 
---
 
## 2. Kurulum
 
### Gereksinimler
.NET 10 SDK, PostgreSQL 16+ (geliştirmede 18), Node.js (yalnızca MCP Inspector için).
 
### Adımlar
 
```bash
git clone https://github.com/asudeelifkaraagac/Veteriner-Klinigi-Randevu-ve-Hasta-Takip-Sistemi
cd Veteriner-Klinigi-Randevu-ve-Hasta-Takip-Sistemi
```
 
1. PostgreSQL'de veritabanı ve kullanıcı oluşturun:
```sql
CREATE USER vetuser WITH PASSWORD '<parola>';
CREATE DATABASE vetklinik OWNER vetuser;
```
 
2. Bağlantı dizesini **depoya koymadan** user-secrets ile tanımlayın:
```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=vetklinik;Username=vetuser;Password=<parola>"
```
 
3. (İsteğe bağlı) Sohbet asistanı için Gemini anahtarı. Tanımlanmazsa asistan "yapılandırılmamış" der, uygulamanın geri kalanı etkilenmez:
```bash
dotnet user-secrets set "Gemini:ApiKey" "<anahtar>"
dotnet user-secrets set "Gemini:Model" "<model adı>"
```
 
4. Çalıştırın. Migration ve örnek veriler uygulama açılışında otomatik uygulanır:
```bash
dotnet run --launch-profile http
```
Adres: <http://localhost:5226>
 
(İsteğe bağlı) Ana sayfa slider'ı `wwwroot/img/slider/` klasöründeki `.jpg`/`.png`/`.webp` resimleri gösterir; klasör boşsa slider görünmez.
 
### Hazır Hesaplar (örnek veri)
 
| Rol | E-posta | Parola |
|---|---|---|
| Admin | `251210351@sakarya.edu.tr` | `sau` |
| Veteriner (Cerrahi) | `cerrah1@vetklinik.com`, `cerrah2@vetklinik.com` | `vet123` |
| Veteriner (Poliklinik) | `poli1@vetklinik.com`, `poli2@vetklinik.com` | `vet123` |
| Veteriner (Bakım) | `kuafor1@vetklinik.com`, `kuafor2@vetklinik.com` | `vet123` |
| Üye | `uye1@vetklinik.com`, `uye2@vetklinik.com` | `uye123` |
 
Yeni üyeler **Kayıt Ol** sayfasından kayıt olur (rol: Üye).
 
---
 
## 3. Veritabanı Şeması (ER Diyagramı)
 
```mermaid
erDiagram
    KLINIK ||--o{ HIZMET : sunar
    HIZMET_TANIMI ||--o{ HIZMET : tanimlar
    KLINIK ||--o{ VETERINER : calisir
    VETERINER ||--o{ VETERINER_HIZMET : yapar
    HIZMET ||--o{ VETERINER_HIZMET : "yapilir"
    VETERINER ||--o{ MUSAITLIK_SAATI : "calisma saati"
    APPLICATION_USER ||--o| HAYVAN_SAHIBI : "uye profili"
    APPLICATION_USER ||--o| VETERINER : "hekim hesabi"
    APPLICATION_USER ||--o| API_TOKEN : "MCP anahtari"
    HAYVAN_SAHIBI ||--o{ EVCIL_HAYVAN : sahiptir
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : asilanir
    EVCIL_HAYVAN ||--o{ RANDEVU : icin
    VETERINER ||--o{ RANDEVU : bakar
    HIZMET ||--o{ RANDEVU : konusu
 
    APPLICATION_USER {
        string Id PK
        string Email
        string AdSoyad
    }
    KLINIK {
        int Id PK
        string Ad
        string Adres
        string Telefon
        time AcilisSaati
        time KapanisSaati
    }
    HIZMET_TANIMI {
        int Id PK
        string Ad
    }
    HIZMET {
        int Id PK
        int KlinikId FK
        int HizmetTanimiId FK
        int SureDakika
        decimal Ucret
    }
    VETERINER {
        int Id PK
        string AdSoyad
        string UzmanlikAlanlari
        int KlinikId FK
        string UserId FK
        bool Aktif
    }
    VETERINER_HIZMET {
        int VeterinerId PK
        int HizmetId PK
    }
    MUSAITLIK_SAATI {
        int Id PK
        int VeterinerId FK
        string Gun
        time Baslangic
        time Bitis
    }
    HAYVAN_SAHIBI {
        int Id PK
        string AdSoyad
        string UserId FK
    }
    EVCIL_HAYVAN {
        int Id PK
        string Ad
        string Tur
        string Irk
        date DogumTarihi
        decimal Kilo
        string FotografYolu
        int HayvanSahibiId FK
    }
    ASI_KAYDI {
        int Id PK
        int EvcilHayvanId FK
    }
    RANDEVU {
        int Id PK
        int EvcilHayvanId FK
        int HizmetId FK
        int VeterinerId FK
        datetime Baslangic
        datetime Bitis
        int SureDakika
        decimal Ucret
        string Durum
        string MuayeneNotu
        string RedNedeni
    }
    API_TOKEN {
        int Id PK
        string UserId FK
        string TokenHash
        datetime OlusturmaZamani
    }
```
 
> Not: `ASI_KAYDI` ve kimlik tablolarında yalnızca anahtar alanlar gösterilmiştir. Tüm alanlar `Models/` klasöründedir.
 
---
 
## 4. Mimari
 
```
Controllers/        MVC denetleyicileri (+ Controllers/Api: REST API, SohbetApiController)
Services/           Ortak iş mantığı (Randevu, Aşı, Evcil Hayvan, Klinik Öneri, Rapor, Sohbet)
Mcp/                MCP araçları (VetTools, VetYonetimTools)
Models/ Data/       Varlıklar, DbContext, Identity, örnek veri (DbSeeder)
Views/ wwwroot/     Razor görünümleri, CSS/JS
```
 
İş kuralları (çakışma kontrolü, yetki kapsamı, hizmet süresi vb.) **yalnızca servis katmanında** yazılmıştır. MVC denetleyicileri, REST API, MCP araçları ve sohbet asistanı aynı servisleri çağırır.
 
### Yetkilendirme
- Sorgular `Kapsam` sınıfıyla role göre daraltılır: Admin hepsini, Veteriner kendi randevularını ve bu randevulardaki hastaları, Üye yalnızca kendi kayıtlarını görür.
- Başkasına ait bir kaydın id'si girilirse sayfa veya uç nokta **404** döner (kaydın varlığı bile açığa çıkmaz).
- Rol gerektiren sayfalara yetkisiz erişimde "Erişim reddedildi" sayfası; `/api` altında giriş yoksa **401**, yetki yoksa **403**.
- Hassas bilgiler (bağlantı dizesi parolası, Gemini anahtarı) depoda yoktur; `dotnet user-secrets` ile tanımlanır. MCP anahtarları veritabanında yalnızca SHA-256 özetiyle tutulur.
 
---
 
## 5. REST API
 
Kimlik doğrulama: oturum çerezi (giriş yapılmış tarayıcı). Yanıtlar DTO nesneleridir.
 
**Durum kodları:** `200` başarılı, `201` oluşturuldu (`Location` başlığıyla), `400` doğrulama veya iş kuralı hatası (çakışma dahil, gövdede `{ "hata": "..." }`), `401` giriş yok, `403` yetki yok, `404` bulunamadı veya size ait değil.
 
| Yöntem | Adres | Yetki | Açıklama |
|---|---|---|---|
| GET | `/api/evcilhayvanlar` | Giriş yapmış kullanıcı | Rolüne göre görünen evcil hayvanlar (`HayvanDto`) |
| GET | `/api/evcilhayvanlar/{id}/asilar` | Giriş yapmış kullanıcı | Geçmiş ve yaklaşan aşılar (`AsiTakvimDto`); başkasının hayvanı için 404 |
| GET | `/api/klinikler/oneri?hizmetTanimIds=1&hizmetTanimIds=2` | Giriş yapmış kullanıcı | Seçilen hizmetlerin tümünü veren klinikler; parametre yoksa 400 |
| GET | `/api/veterinerler?klinikId=1` | Giriş yapmış kullanıcı | Aktif hekimler, isteğe bağlı kliniğe göre filtre (`VeterinerDto`) |
| GET | `/api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21` | Giriş yapmış kullanıcı | O gün boş hekim ve saatler (`UygunSaatDto`); eksik parametre veya geçmiş tarih 400, hizmet yoksa 404 |
| GET | `/api/randevular` | Giriş yapmış kullanıcı | Rolüne göre görünen randevular (`RandevuDto`) |
| GET | `/api/randevular/{id}` | Giriş yapmış kullanıcı | Randevu detayı; başkasının randevusu için 404 |
| POST | `/api/randevular` | Yalnızca Üye | Yeni randevu oluşturur (Bekliyor durumunda) |
| GET | `/api/raporlar/hizmet-ozet?bas=2026-12-01&bit=2026-12-31` | Yalnızca Admin | Hizmet bazlı randevu sayısı ve ciro (`HizmetOzetDto`); `bas > bit` ise 400 |
 
### Örnek istek ve yanıtlar
 
**1. Klinik önerisi**
```http
GET /api/klinikler/oneri?hizmetTanimIds=1
```
```json
// 200 OK
{
  "tekKlinik": [
    {
      "klinikId": 1,
      "klinikAd": "Cerrahi ve Yatılı Tedavi Kliniği",
      "hizmetIdleri": [ 1 ],
      "toplamUcret": 4500,
      "toplamSureDk": 90
    }
  ],
  "hizmetBazliKlinikler": { "1": [ 1 ] }
}
```
Parametresiz çağrı:
```http
GET /api/klinikler/oneri
```
```json
// 400 Bad Request
{ "hata": "En az bir hizmetTanimIds verin." }
```
 
**2. Uygun saatler**
```http
GET /api/veterinerler/uygun?hizmetId=1&tarih=2026-12-21
```
```json
// 200 OK (saat listesi kısaltılmıştır, 15 dakikalık aralıklarla devam eder)
[
  {
    "veterinerId": 1,
    "veterinerAd": "Dr. Mehmet Kaya",
    "klinikAd": "Cerrahi ve Yatılı Tedavi Kliniği",
    "saatler": [ "2026-12-21T09:00:00", "2026-12-21T09:15:00", "2026-12-21T09:30:00", "..." ]
  },
  {
    "veterinerId": 2,
    "veterinerAd": "Dr. Elif Demir",
    "klinikAd": "Cerrahi ve Yatılı Tedavi Kliniği",
    "saatler": [ "2026-12-21T10:00:00", "2026-12-21T10:15:00", "..." ]
  }
]
```
 
**3. Randevu oluşturma (Üye)**
```http
POST /api/randevular
Content-Type: application/json
 
{ "evcilHayvanId": 2, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-21T13:00:00" }
```
```json
// 201 Created, Location: /api/randevular/5
{
  "id": 5,
  "hayvanAd": "Yumak",
  "hizmetAd": "Kısırlaştırma Operasyonu",
  "veterinerAd": "Dr. Mehmet Kaya",
  "klinikAd": "Cerrahi ve Yatılı Tedavi Kliniği",
  "baslangic": "2026-12-21T13:00:00",
  "bitis": "2026-12-21T14:30:00",
  "sureDakika": 90,
  "ucret": 4500,
  "durum": "Bekliyor",
  "muayeneNotu": null,
  "redNedeni": null
}
```
Hekimin çakışan bir randevusu olan saate istek (hizmet 90 dk sürer):
```json
// 400 Bad Request
{ "hata": "Dr. Mehmet Kaya'in 10:00-11:30 arasında başka randevusu var." }
```
 
**4. Başkasının aşı kaydı**
```http
GET /api/evcilhayvanlar/{başka üyenin hayvan id'si}/asilar
```
```json
// 404 Not Found
{ "hata": "Evcil hayvan bulunamadı." }
```
 
**5. Hizmet özeti (Admin)**
```http
GET /api/raporlar/hizmet-ozet?bas=2026-12-01&bit=2026-12-31
```
```json
// 200 OK
[
  { "hizmet": "Aşı Uygulaması", "toplamRandevu": 1, "tamamlananRandevu": 1, "ciro": 500 },
  { "hizmet": "Kulak Temizliği ve Bakımı", "toplamRandevu": 1, "tamamlananRandevu": 0, "ciro": 0 },
  { "hizmet": "Kısırlaştırma Operasyonu", "toplamRandevu": 1, "tamamlananRandevu": 0, "ciro": 0 }
]
```
`bas` tarihi `bit`'ten büyükse `400` ve `{ "hata": "bas, bit'ten büyük olamaz." }` döner; Üye veya Veteriner ile çağrıda `403`, girişsiz çağrıda `401`.
 
---
 
## 6. MCP Sunucusu
 
Adres: `http://localhost:5226/mcp` (Streamable HTTP, durumsuz).
 
**Yetkilendirme:** Giriş yaptıktan sonra sağ üstteki e-posta adresine tıklayıp **MCP Anahtarı** sayfasında kişisel anahtar üretilir (yalnızca bir kez gösterilir; veritabanında SHA-256 özeti saklanır). İstemci her istekte şu başlığı gönderir:
 
```
Authorization: Bearer vk_...
```
 
Anahtarsız veya geçersiz anahtarla çağrı `401` döner. Araçlar anahtarın sahibi olan kullanıcının rolü ve verisiyle çalışır.
 
| Araç | Açıklama | Yazma |
|---|---|---|
| `hizmetleri_listele` | Kliniklerde sunulan hizmetleri ve ücretlerini listeler | Hayır |
| `klinik_oner` | Seçilen hizmetlerin tümünü veren klinikleri önerir | Hayır |
| `uygun_saatler` | Seçilen hizmet ve gün için boş hekim ve saatleri listeler | Hayır |
| `asi_takvimi` | Evcil hayvanın geçmiş ve yaklaşan aşılarını döner (yalnızca kullanıcının hayvanı) | Hayır |
| `randevu_olustur` | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar (yalnızca Üye) | **Evet** |
| `randevularim` | Randevuları listeler (üye: kendi, hekim: kendisine ait, yönetici: tümü), duruma göre filtrelenebilir | Hayır |
 
### MCP Inspector ile test
 
1. Uygulamayı çalıştırın: `dotnet run --launch-profile http`
2. Uygulamada giriş yapıp **MCP Anahtarı** sayfasından anahtarı üretin ve kopyalayın.
3. Yeni bir terminalde Inspector'ı başlatın:
```bash
npx @modelcontextprotocol/inspector
```
Windows PowerShell'de betik çalıştırma engeli varsa `npx.cmd @modelcontextprotocol/inspector` yazın. Terminal, tarayıcıda açılacak adresi (`http://localhost:6274/?...`) yazdırır; adresin tamamını açın.
4. Inspector'da sunucuyu ekleyin: Transport **Streamable HTTP**, URL `http://localhost:5226/mcp`, Custom Headers: `Authorization` = `Bearer vk_...`
5. **Connect**'e basın, ardından **Tools** sekmesinden araçları listeleyip çalıştırın.
 
### Sohbet Asistanı (ek özellik)
Giriş yapmış üyeler ve yöneticiler sayfanın sağ altındaki sohbet penceresinden araçları doğal dille kullanabilir. Gemini, araçları **MCP ile aynı araç sınıfları** üzerinden, oturumdaki kullanıcı adına çalıştırır:
 
- Üye: hizmetler, klinik önerisi, uygun saatler, aşı takvimi, randevularım, randevu oluşturma
- Yönetici: yukarıdakilerin salt okunur bölümü (randevu oluşturamaz)
- Veri yazan işlemler (randevu oluşturma) yalnızca kullanıcı **Onayla** düğmesine bastığında çalışır; modelin isteğiyle doğrudan çalışmaz.
- Araç izinleri rol bazında **sunucuda** zorlanır, model bunları atlayamaz.
- Gemini anahtarı tanımlı değilse asistan devre dışıdır, diğer işlevler etkilenmez.
 
> Gizlilik notu: Sohbet mesajları, kullanıcının adı ve araç sonuçları (örn. hayvan adı, aşı bilgisi, randevular) yanıt üretmek için Google Gemini API'sine gönderilir. API anahtarı depoda tutulmaz (user-secrets).
 
---
 
## 7. Doğrulama
 
- **İstemci:** jQuery Validation + Unobtrusive (Türkçe mesajlar, virgüllü ondalık desteği).
- **Sunucu:** Data Annotations + `ModelState`, iş kuralı doğrulamaları servis katmanında (geçmiş tarih, kapalı saat, çakışma, pasif hekim vb.). JavaScript kapalıyken de aynı hatalar döner.
- Identity, model bağlama ve doğrulama mesajları Türkçedir; kültür `tr-TR`.
 
---
 
## 8. Test Senaryoları
 
| Senaryo | Beklenen sonuç |
|---|---|
| `uye2` ile `uye1`'in hayvan veya randevu id'sine gitmek | 404 |
| Üye ile yönetim sayfalarına gitmek | Erişim reddedildi |
| Giriş yapmadan `/api/randevular` çağırmak | 401 |
| Üye ile `/api/raporlar/hizmet-ozet` çağırmak | 403 |
| Aynı hekim ve saate ikinci randevu | 400 + çakışma nedeni, kayıt oluşmaz |
| Boş veya geçersiz form (JavaScript kapalı) | Sunucu tarafı Türkçe hata mesajları |
| MCP'ye anahtarsız istek | 401 |
| MCP `randevularim` aracını üye anahtarıyla çağırmak | Yalnızca kendi randevuları |
| MCP `asi_takvimi` aracına başkasının hayvan adı | "Bulunamadı" (yalnızca kendi verisi) |
| Hekimle girişte sohbet düğmesi | Görünmez, `/api/sohbet` 403 döner |
 
---
 
## 9. Ekran Görüntüleri
 
### Uygulama
 
| | |
|---|---|
| ![Ana sayfa ve slider](docs/01-anasayfa.png) | ![Ana sayfa: nedenler](docs/01-anasayfa2.png) |
| ![Ana sayfa: klinikler ve hizmetler](docs/01-anasayfa3.png) | ![Kayıt: Türkçe doğrulama](docs/02-kayit-dogrulama.png) |
| ![Kayıt: doğrulama mesajları](docs/02-kayit-dogrulama2.png) | ![Evcil hayvanlar](docs/03-hayvanlar.png) |
| ![Aşı kayıtları](docs/04-asi-kayitlari.png) | ![Randevu alma: klinik önerisi ve saat](docs/05-randevu-al.png) |
| ![Üye randevuları](docs/06-uye-randevular.png) | ![Hekim: onay ve muayene notu](docs/07-hekim-randevular.png) |
| ![Admin ciro paneli](docs/08-admin-panel.png) | ![Admin: veteriner yönetimi](docs/09-admin-veterinerler.png) |
 
### Doğrulama ve yetki
 
| | |
|---|---|
| ![Sunucu taraflı doğrulama](docs/10-sunucu-dogrulama.png) | ![Başka üyenin kaydı: 404](docs/11-yetki-404.png) |
 
### REST API (tarayıcı konsolu)
 
| | |
|---|---|
| ![API yanıtları 1](docs/api-yanitlari1.png) | ![API yanıtları 2](docs/api-yanitlari2.png) |
| ![API yanıtları 3](docs/api-yanitlari3.png) | |
 
### MCP istemcisi (MCP Inspector)
 
| | |
|---|---|
| ![MCP anahtarı oluşturma](docs/mcp-anahtar-olusturma.png) | ![hizmetleri_listele](docs/mcp-01-hizmetleri_listele.png) |
| ![uygun_saatler](docs/mcp-02-uygun-saatler.png) | ![asi_takvimi](docs/mcp-03-asi-takvimi.png) |
| ![klinik_oner](docs/mcp-04-klinik-oner.png) | ![randevu_olustur: çakışma](docs/mcp-05-randevu-cakisma.png) |
| ![randevu_olustur: başarılı](docs/mcp-06-randevu-basarili.png) | ![randevularim](docs/mcp-07-randevularim.png) |
 
### Sohbet asistanı
 
| | |
|---|---|
| ![Üye sohbeti](docs/chat-01-uye.png) | ![Randevu onay kutusu](docs/chat-02-onay.png) |
 