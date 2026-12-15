# Petsis: Veteriner Kliniği Randevu ve Hasta Takip Sistemi

| | |
|---|---|
| **Proje başlığı** | Petsis: Veteriner Kliniği Randevu ve Hasta Takip Sistemi |
| **Öğrenci numarası** | B211200006 |
| **Adı soyadı** | Furkan Aktürk |
| **Ders grubu** | A Şubesi · ISE309 Web Programlama |
| **GitHub bağlantısı** | https://github.com/furkanakturk1-eng/VeterinerKlinigi |

Web Programlama dersi (2026-2027 Güz) proje ödevi.

## İçindekiler

1. [Projenin tanıtımı](#1-projenin-tanıtımı)
2. [Kullanılan teknolojiler](#2-kullanılan-teknolojiler)
3. [Kurulum ve çalıştırma](#3-kurulum-ve-çalıştırma)
4. [Roller ve yetkilendirme](#4-roller-ve-yetkilendirme)
5. [Veritabanı modeli (ER diyagramı)](#5-veritabanı-modeli-er-diyagramı)
6. [Randevu iş kuralları](#6-randevu-iş-kuralları)
7. [REST API](#7-rest-api)
8. [MCP sunucusu (yapay zekâ entegrasyonu)](#8-mcp-sunucusu-yapay-zekâ-entegrasyonu)
9. [Ekran görüntüleri](#9-ekran-görüntüleri)
10. [Proje yapısı](#10-proje-yapısı)

## 1. Projenin tanıtımı

**Petsis**, bir veteriner kliniğinin hizmetlerini, hekimlerini, hekimlerin müsaitlik saatlerini, evcil hayvanların
aşı ve muayene geçmişini ve hayvan sahiplerinin randevularını yöneten bir ASP.NET Core MVC uygulamasıdır.

- **Klinik tanımları:** klinik adı, adresi, çalışma saatleri; her kliniğin hizmetleri (muayene, aşı, kısırlaştırma,
  diş temizliği, tıraş ve bakım...) süre ve ücretleriyle.
- **Veteriner hekim yönetimi:** uzmanlık alanları (küçük hayvan, egzotik hayvan, cerrahi, dermatoloji...),
  verebildiği hizmetler ve haftalık müsaitlik saatleri. Her hekimin kendi giriş hesabı vardır.
- **Hayvan sahibi ve evcil hayvan:** üye olan sahipler birden fazla hayvan kaydedebilir (tür, ırk, doğum tarihi,
  kilo, isteğe bağlı fotoğraf). Her hayvanın aşı kayıtları (aşı adı, yapıldığı tarih, sonraki doz) tutulur;
  geciken ve yaklaşan aşılar vurgulanır.
- **Randevu sistemi:** sahip hayvanını, hizmeti ve hekimi seçer. Sistem hekimin müsaitliğine, klinik saatlerine ve
  **hizmet süresi dahil** önceki randevulara bakarak uygun olmayan saatte kullanıcıyı uyarır, uygun saatleri önerir.
  Randevu "Bekliyor" durumunda oluşur; admin veya ilgili hekim onaylar/reddeder. Tamamlanan randevu için hekim muayene notu girer.
- **Raporlama:** LINQ sorgularıyla çalışan, DTO döndüren REST API (hekim listesi, uygun hekimler, aşı takvimi,
  hizmet bazında randevu sayısı ve ciro raporu).
- **Yapay zekâ entegrasyonu:** uygulamanın işlevlerini Claude Desktop, VS Code veya MCP Inspector gibi istemcilere
  araç olarak sunan, kimlik doğrulamalı bir **MCP sunucusu**. Sahip asistana "Pamuk'un bir sonraki aşısı ne zaman?"
  diye sorduğunda cevap doğrudan uygulamadan gelir.
- **Tasarım:** Bootstrap 5 üzerine koyu temalı, sol menülü bir panel tasarımı (Inter yazı tipi, kart düzeni, Chart.js grafik).

## 2. Kullanılan teknolojiler

| Katman | Teknoloji |
|---|---|
| Uygulama | ASP.NET Core MVC (.NET 10 LTS), C# |
| Veritabanı | SQLite, Entity Framework Core 10 (Code First + Migration), LINQ |
| Kimlik | ASP.NET Core Identity (rol tabanlı) |
| API | ASP.NET Core Web API (`[ApiController]`), DTO, OpenAPI (`/openapi/v1.json`) |
| Yapay zekâ | ModelContextProtocol.AspNetCore (MCP C# SDK), Streamable HTTP |
| Arayüz | Bootstrap 5, Bootstrap Icons, HTML5, CSS3, JavaScript, jQuery, jQuery Validation (istemci doğrulama), Chart.js |

Bağlantı dizesi dosya tabanlı SQLite olduğu için depoda parola veya API anahtarı yoktur (`Data Source=petsis.db`).
MCP anahtarları veritabanında yalnızca SHA-256 özeti olarak tutulur.

## 3. Kurulum ve çalıştırma

Gereksinim: [.NET 10 SDK](https://dotnet.microsoft.com/download)

```bash
git clone https://github.com/furkanakturk1-eng/VeterinerKlinigi.git
cd VeterinerKlinigi/Petsis
dotnet run
```

Uygulama açılırken migration'lar otomatik uygulanır ve örnek veriler (klinik, 5 hizmet, 4 uzmanlık, 3 hekim,
2 üye, 3 hayvan, son 60 güne ait örnek randevular) yüklenir. Adres: `http://localhost:5294` (konsolda yazan adres).

| Rol | E-posta | Şifre |
|---|---|---|
| Admin | b211200006@sakarya.edu.tr | sau |
| Veteriner | elif@petsis.com · mert@petsis.com · zeynep@petsis.com | vet123 |
| Üye | ayse@petsis.com (Pamuk, Boncuk) · can@petsis.com (Karabaş) | uye123 |

## 4. Roller ve yetkilendirme

| Rol | Yapabildikleri |
|---|---|
| **Admin** | Admin paneli (grafik, ciro, iptal oranı), klinik / hizmet / uzmanlık / hekim / müsaitlik CRUD, tüm hayvan ve randevular, randevu onay-red, düzenleme ve silme, hizmet ciro raporu API'si |
| **Veteriner** | Kendi günlük programı, kendisine alınmış randevuları onaylama/reddetme, muayene notu girme, yalnızca kendi hastalarını ve aşı kayıtlarını görme |
| **Üye** (hayvan sahibi) | Kayıt olma, kendi hayvanları ve aşı kayıtları için CRUD, randevu alma ve iptal, MCP anahtarı ile yapay zekâ asistanı bağlama |

**Yetkilendirme nasıl sağlanıyor?** Tüm sorgular `Services/ErisimServisi.cs` üzerinden kullanıcıya göre filtrelenir
(üye → kendi hayvanları, veteriner → kendisine randevu alınmış hayvanlar, admin → tümü). Detay, düzenleme ve silme
işlemleri de bu filtrelenmiş sorgudan kayıt arar. Bu yüzden bir üye adres çubuğunda id değiştirdiğinde
(ör. `/EvcilHayvan/Details/3`) başkasının kaydını göremez, **404** alır. Aynı servis REST API ve MCP araçlarında da kullanılır.
Formlarda `SahipId` gibi alanlar istemciden alınmaz (over-posting koruması), tüm POST işlemleri anti-forgery token ile korunur.

**Doğrulama:** model sınıflarında DataAnnotations (`[Required]`, `[Range]`, `[StringLength]`, `[EmailAddress]`, `[Compare]`...)
ve `IValidatableObject` kuralları (kapanış saati > açılış saati, doğum tarihi gelecekte olamaz, sonraki doz > yapılış tarihi)
sunucu tarafında; jQuery Validation Unobtrusive ile aynı kurallar istemci tarafında çalışır.

## 5. Veritabanı modeli (ER diyagramı)

```mermaid
erDiagram
    KULLANICI ||--o{ EVCIL_HAYVAN : "sahibidir"
    KULLANICI |o--o| VETERINER : "giriş hesabı"
    KLINIK ||--o{ HIZMET : "sunar"
    KLINIK ||--o{ VETERINER : "çalıştırır"
    VETERINER }o--o{ UZMANLIK : "VeterinerUzmanliklari"
    VETERINER }o--o{ HIZMET : "VeterinerHizmetleri"
    VETERINER ||--o{ MUSAITLIK : "haftalık saatleri"
    EVCIL_HAYVAN ||--o{ ASI_KAYDI : "aşıları"
    EVCIL_HAYVAN ||--o{ RANDEVU : "randevuları"
    VETERINER ||--o{ RANDEVU : "yapar"
    HIZMET ||--o{ RANDEVU : "türü"
    RANDEVU ||--o| MUAYENE_NOTU : "sonucu"

    KULLANICI { string Id PK "Identity (AspNetUsers)" string AdSoyad string Email string McpAnahtarOzeti }
    KLINIK { int Id PK string Ad string Adres string Telefon time AcilisSaati time KapanisSaati }
    HIZMET { int Id PK string Ad int SureDakika decimal Ucret int KlinikId FK }
    UZMANLIK { int Id PK string Ad UK }
    VETERINER { int Id PK string AdSoyad string Telefon int KlinikId FK string KullaniciId FK }
    MUSAITLIK { int Id PK int VeterinerId FK int Gun time Baslangic time Bitis }
    EVCIL_HAYVAN { int Id PK string Ad string Tur string Irk date DogumTarihi decimal Kilo string FotografYolu string SahipId FK }
    ASI_KAYDI { int Id PK int EvcilHayvanId FK string AsiAdi date YapilmaTarihi date SonrakiDozTarihi }
    RANDEVU { int Id PK int EvcilHayvanId FK int VeterinerId FK int HizmetId FK datetime Baslangic datetime Bitis int SureDakika decimal Ucret int Durum string RedNedeni }
    MUAYENE_NOTU { int Id PK int RandevuId FK "UK" string Tani string Tedavi string Notlar }
```

Notlar:
- Roller ve kullanıcılar ASP.NET Core Identity tablolarında (`AspNetUsers`, `AspNetRoles`, `AspNetUserRoles`) tutulur.
- `Randevu.SureDakika` ve `Randevu.Ucret` randevu anındaki değerlerin kopyasıdır; hizmetin fiyatı sonradan değişse de eski randevu ve ciro raporu bozulmaz.
- `Randevu.Durum`: Bekliyor (0), Onaylandı (1), Reddedildi (2), Tamamlandı (3), İptal Edildi (4).
- Randevusu olan hekim veya hizmet silinemez (`DeleteBehavior.Restrict`); hayvan silinince aşı ve randevuları da silinir (`Cascade`).
- Migration'lar: `Petsis/Data/Migrations` (`IlkVeritabani`, `McpAnahtari`).

## 6. Randevu iş kuralları

Kurallar tek yerde, `Services/RandevuServisi.cs` içindedir; MVC sayfaları, REST API ve MCP araçları aynı metotları çağırır.

1. Hekim seçilen hizmeti veriyor olmalı.
2. Randevu geçmişte olamaz, saat 5 dakikanın katı olmalı, gün içinde bitmeli.
3. `[başlangıç, başlangıç + hizmet süresi)` aralığı klinik çalışma saatlerine **ve** hekimin o günkü müsaitlik aralıklarından birine tamamen sığmalı.
4. Aynı hekimin "Bekliyor" veya "Onaylandı" durumundaki başka bir randevusuyla **hizmet süresi dahil** kesişmemeli
   (`yeni.Baslangic < eski.Bitis && eski.Baslangic < yeni.Bitis`). Aynı hayvanın da aynı anda iki randevusu olamaz.
5. Kural ihlalinde randevu kaydedilmez, kullanıcıya nedeni gösterilir (ör. *"Dr. Elif Yılmaz 09:00–09:30 arasında başka bir randevuda"*).
6. Randevu "Bekliyor" olarak oluşur. Admin her randevuyu, hekim yalnızca kendi randevusunu onaylar ya da gerekçe yazarak reddeder.
   Onay anında çakışma tekrar kontrol edilir.
7. Saati gelen onaylı randevuya hekim muayene notu girer; randevu "Tamamlandı" olur. Sahip ileri tarihli randevusunu iptal edebilir.

Randevu formunda hizmet ve tarih seçildiğinde jQuery ile `/Randevu/UygunSaatler` çağrılır ve her hekimin boş saatleri listelenir.

## 7. REST API

Tüm uçlar entity yerine DTO (`Models/Dto/ApiDtos.cs`) döndürür. Hata gövdesi: `{"hata": "..."}`.
OpenAPI dokümanı: `GET /openapi/v1.json`. Giriş gerektiren uçlar tarayıcı oturumu (cookie) ile çalışır; oturum yoksa
yönlendirme yerine **401**, yetki yoksa **403** döner.

| Metot | Uç | Yetki | Açıklama | Durum kodları |
|---|---|---|---|---|
| GET | `/api/hizmetler` | herkes | Tüm hizmetler (süre, ücret) | 200 |
| GET | `/api/veterinerler?uzmanlik=&hizmetId=` | herkes | Tüm hekimler, uzmanlığa / hizmete göre LINQ filtresi | 200 |
| GET | `/api/veterinerler/{id}` | herkes | Hekim detayı ve haftalık müsaitlik | 200, 404 |
| GET | `/api/uygun-hekimler?hizmetId=&tarih=` | herkes | Belirli tarihte seçilen hizmet için uygun hekimler ve boş saatler | 200, 400, 404 |
| GET | `/api/hayvanlar/{id}/asilar` | giriş | Hayvanın aşı geçmişi, yaklaşan ve geciken aşıları | 200, 401, 404 |
| GET | `/api/randevular?durum=&baslangic=&bitis=` | giriş | Kullanıcının erişebildiği randevular | 200, 401 |
| GET | `/api/randevular/{id}` | giriş | Tek randevu | 200, 401, 404 |
| POST | `/api/randevular` | Üye, Admin | Randevu talebi oluşturur (çakışma kontrollü) | 201 + `Location`, 400, 401, 403 |
| PATCH | `/api/randevular/{id}/durum?onay=&redNedeni=` | Admin, Veteriner | Onay / red | 200, 400, 401, 403, 404 |
| GET | `/api/raporlar/hizmetler?baslangic=&bitis=` | Admin | Hizmet türüne göre randevu sayısı ve ciro | 200, 400, 401, 403 |

**Örnek 1: belirli bir tarihte aşı hizmeti için uygun hekimler**

```http
GET /api/uygun-hekimler?hizmetId=2&tarih=2026-12-07
```

```json
[
  {
    "veterinerId": 1,
    "adSoyad": "Dr. Elif Yılmaz",
    "bosSaatSayisi": 30,
    "saatler": ["09:30", "09:45", "10:00", "10:15", "..."]
  },
  {
    "veterinerId": 3,
    "adSoyad": "Dr. Zeynep Demir",
    "bosSaatSayisi": 32,
    "saatler": ["09:00", "09:15", "09:30", "..."]
  }
]
```

**Örnek 2: randevu oluşturma (201 Created)**

```http
POST /api/randevular
Content-Type: application/json

{ "evcilHayvanId": 1, "hizmetId": 1, "veterinerId": 1, "baslangic": "2026-12-07T14:00:00", "not": "API test" }
```

```http
HTTP/1.1 201 Created
Location: http://localhost:5294/api/randevular/70

{"id":70,"hayvan":"Pamuk","hizmet":"Genel Muayene","veteriner":"Dr. Elif Yılmaz","baslangic":"2026-12-07T14:00:00",
 "bitis":"2026-12-07T14:30:00","sureDakika":30,"ucret":750,"durum":"Bekliyor","redNedeni":null}
```

Aynı hekime 14:15'e ikinci bir istek gönderildiğinde:

```http
HTTP/1.1 400 Bad Request

{"hata":"Dr. Elif Yılmaz 14:00–14:30 arasında başka bir randevuda. Lütfen başka bir saat seçin."}
```

**Örnek 3: hizmet bazında randevu ve ciro raporu (Admin)**

```http
GET /api/raporlar/hizmetler
```

```json
[
  { "hizmetId": 5, "hizmet": "Diş Temizliği", "randevuSayisi": 10, "tamamlananSayisi": 9, "ciro": 22500 },
  { "hizmetId": 1, "hizmet": "Genel Muayene", "randevuSayisi": 22, "tamamlananSayisi": 20, "ciro": 15000 },
  { "hizmetId": 2, "hizmet": "Aşı Uygulaması", "randevuSayisi": 18, "tamamlananSayisi": 16, "ciro": 8000 },
  { "hizmetId": 3, "hizmet": "Tıraş ve Bakım", "randevuSayisi": 6, "tamamlananSayisi": 6, "ciro": 7200 }
]
```

Başka bir üyenin hayvanı istendiğinde `GET /api/hayvanlar/3/asilar` → `404 {"hata":"Evcil hayvan bulunamadı."}`

## 8. MCP sunucusu (yapay zekâ entegrasyonu)

Sunucu `ModelContextProtocol.AspNetCore` paketiyle aynı uygulama içinde `/mcp` adresinde (Streamable HTTP) çalışır.
Araçlar `Mcp/PetsisAraclari.cs` içindedir ve iş kurallarını yeniden yazmaz; `RandevuServisi` ve `ErisimServisi`'ni çağırır.

**Yetkilendirme:** kullanıcı **Yapay zekâ (MCP)** sayfasından kişisel bir anahtar (`psk_...`) üretir. İstemci her istekte
`Authorization: Bearer psk_...` başlığını gönderir. `Mcp/McpAnahtarDogrulama.cs` anahtarın SHA-256 özetini veritabanında
arar ve isteği o kullanıcının kimliği ve rolleriyle çalıştırır. Anahtarsız veya yanlış anahtarlı istekler **401** alır;
araçlar yalnızca o kullanıcının verisini döndürür.

| Araç | Tür | Açıklama |
|---|---|---|
| `hizmetler` | okuma | Hizmetleri id, süre ve ücretle listeler |
| `hayvanlarim` | okuma | Kullanıcının evcil hayvanları |
| `uygun_saatler(hizmetId, tarih)` | okuma | O gün boş olan hekim ve saatler |
| `asi_takvimi(hayvanAdi)` | okuma | Hayvanın geçmiş, yaklaşan ve geciken aşıları |
| `randevularim()` | okuma | Yaklaşan randevular |
| `randevu_olustur(hayvanAdi, hizmetId, veterinerId, baslangic, not)` | **yazma** | "Bekliyor" durumunda randevu oluşturur; çakışma varsa nedenini açıklar |

**İstemci yapılandırması** (Claude Desktop / VS Code `mcp.json` örneği):

```json
{
  "mcpServers": {
    "petsis": {
      "type": "http",
      "url": "http://localhost:5294/mcp",
      "headers": { "Authorization": "Bearer psk_..." }
    }
  }
}
```

**MCP Inspector ile test:**

```bash
npx @modelcontextprotocol/inspector@0.22.0 --cli http://localhost:5294/mcp --transport http \
  --header "Authorization: Bearer psk_..." --method tools/call --tool-name asi_takvimi --tool-arg hayvanAdi=Pamuk
```

![MCP Inspector: araç listesi ve asi_takvimi](docs/ekran-goruntuleri/14-mcp-inspector-1.png)
![MCP Inspector: uygun_saatler, randevu_olustur ve yetki kontrolü](docs/ekran-goruntuleri/15-mcp-inspector-2.png)

## 9. Ekran görüntüleri

| | |
|---|---|
| Giriş ![](docs/ekran-goruntuleri/01-giris.png) | Üye ol ![](docs/ekran-goruntuleri/02-uye-ol.png) |
| Admin genel bakış (grafik, ciro, onay bekleyenler) ![](docs/ekran-goruntuleri/03-admin-genel-bakis.png) | Hizmetler (süre ve ücret) ![](docs/ekran-goruntuleri/04-hizmetler.png) |
| Hekim detayı ve müsaitlik saatleri ![](docs/ekran-goruntuleri/05-veteriner-musaitlik.png) | Tüm randevular (durum filtresi) ![](docs/ekran-goruntuleri/06-admin-randevular.png) |
| Üye genel bakış ve aşı takvimi ![](docs/ekran-goruntuleri/07-uye-genel-bakis.png) | Evcil hayvan, aşı kayıtları, muayene geçmişi ![](docs/ekran-goruntuleri/08-hayvan-asi-kayitlari.png) |
| Randevu alma ve uygun saat önerileri ![](docs/ekran-goruntuleri/09-randevu-al.png) | Çakışan saat uyarısı ![](docs/ekran-goruntuleri/10-cakisma-uyarisi.png) |
| Başka üyenin kaydı: 404 ![](docs/ekran-goruntuleri/11-yetkisiz-erisim-404.png) | Veteriner paneli ![](docs/ekran-goruntuleri/12-veteriner-paneli.png) |
| Onay bekleyen randevular ![](docs/ekran-goruntuleri/13-onay-bekleyenler.png) | MCP anahtarı sayfası ![](docs/ekran-goruntuleri/16-mcp-anahtar-sayfasi.png) |

## 10. Proje yapısı

```
Petsis/
├── Controllers/          MVC controller'ları (Hesap, Klinik, Hizmet, Uzmanlik, Veteriner, EvcilHayvan, Asi, Randevu, Profil, Home)
│   └── Api/              REST API (KatalogApiController, HastaApiController)
├── Data/                 PetsisDbContext, SeedData, Migrations
├── Mcp/                  MCP araçları ve Bearer anahtar doğrulaması
├── Models/
│   ├── Entities/         EF Core varlıkları
│   ├── Dto/              API DTO'ları
│   └── ViewModels/       Form ve panel modelleri
├── Services/             ErisimServisi (veri erişim yetkisi), RandevuServisi (iş kuralları)
├── Views/                Razor görünümleri (koyu tema panel)
└── wwwroot/              CSS, JS (randevu.js), Bootstrap, jQuery, ikonlar, yazı tipi, Chart.js
```
