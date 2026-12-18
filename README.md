# VetTakip – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci Numarası / Adı Soyadı:** b221200389 – Elyesa Ömer Çelik
- **Ders Grubu:** A
- **GitHub Deposu:** https://github.com/elyesaomer/veteriner-klinik-sistemi

## 1. Proje Tanıtımı

Bu proje, Sakarya Üniversitesi 2026-2027 Güz Dönemi Web Programlama dersi için ASP.NET Core MVC (.NET 10) ile geliştirilmiş bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama tek bir veteriner kliniği senaryosu üzerinden çalışır. Kliniğin çalışma saatleri, sunduğu hizmetler (süre ve ücret bilgileriyle), veteriner hekimlerin uzmanlık alanları, verebildikleri hizmetler ve haftalık müsaitlik saatleri yönetici tarafından tanımlanır. Hayvan sahipleri sisteme üye olup birden fazla evcil hayvan ekleyebilir, aşı kayıtlarını takip edebilir ve hekimlerin boş saatlerine göre randevu alabilir.

Projenin raporlama ekranı doğrudan veritabanına bağlanmak yerine proje içindeki **REST API** uçlarından veri çeker. Ayrıca yapay zekâ asistanlarının (örneğin MCP Inspector, Claude Desktop veya VS Code) kullanıcı adına sorgu yapıp randevu oluşturabilmesi için yetkilendirme ile korunan bir **MCP (Model Context Protocol)** sunucusu eklenmiştir.

### Kullanılan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS) ve C#
- Entity Framework Core (Code First, Migration) ve LINQ
- SQLite (yerel veritabanı; bağlantı dizesinde şifre gerektirmez)
- ASP.NET Core Identity (rol bazlı yetkilendirme)
- `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript ve jQuery Validation

### Roller ve Temel İş Kuralları

Sistemde üç rol bulunur:

- **Admin (`b221200389@sakarya.edu.tr`):** Klinik bilgilerini düzenler; hizmet, veteriner ve müsaitlik saatlerini yönetir; tüm hayvanları, aşıları, randevuları ve raporları görür.
- **Veteriner:** Kendisine atanan randevuları onaylar veya reddeder; onaylanmış randevuları tamamlayıp muayene notu girer; hastaların aşı kayıtlarını ve raporları görüntüler.
- **Üye (Hayvan Sahibi):** Yeni kayıt olan herkes otomatik olarak bu rolü alır. Yalnızca kendi evcil hayvanlarını, onların aşı kayıtlarını ve kendi randevularını yönetebilir.

Uygulanan başlıca kurallar:

- **Tek servis katmanı:** Randevu oluşturma, çakışma hesabı, uygun saat listeleme, aşı takvimi ve ciro raporu gibi iş kuralları `Services/RandevuServisi.cs` ve `Services/RaporVeSorguServisi.cs` içinde tek yerde yazılmıştır. MVC sayfaları, REST API ve MCP araçları aynı servisleri çağırır.
- **Süre dahil çakışma kontrolü:** Randevu alınırken seçilen hizmetin süresi bitiş saatine eklenir (`yeniBaslangic < mevcutBitis && mevcutBaslangic < yeniBitis`). Hem hekimin müsaitlik penceresi hem klinik saatleri hem de aynı hekim/hayvandaki mevcut randevular kontrol edilir. Reddedilen randevular saat tutmaz.
- **Ücret ve süre sabitleme:** Randevu oluşturulduğu andaki hizmet süresi ve ücreti `Randevular` tablosuna ayrıca yazılır; ileride hizmet tarifesi değişse bile eski randevular bozulmaz.
- **Yetkilendirme (IDOR koruması):** Bir üye adres çubuğundaki `id` değerini değiştirerek başka bir üyenin hayvanını, aşısını veya randevusunu görüntülemeye/düzenlemeye çalışırsa `403` (Erişim Engellendi) yanıtı alır. Benzer şekilde bir veteriner başka bir veterinerin randevusunu onaylayamaz.
- **Çift taraflı doğrulama:** Tüm formlarda hem istemci tarafında (jQuery Validation + Türkçe hata mesajları) hem de sunucu tarafında (`DataAnnotations` ve `ModelState`) doğrulama yapılır.

---

## 2. Kurulum ve Çalıştırma

Projeyi yerel bilgisayarda çalıştırmak için **.NET 10 SDK** yeterlidir. Uygulama ilk açıldığında `DbSeeder` sınıfı bekleyen EF Core migration'larını otomatik uygular, SQLite veritabanını (`vettakip.db`) oluşturur ve başlangıç verilerini ekler.

```bash
git clone https://github.com/elyesaomer/veteriner-klinik-sistemi.git
cd veteriner-klinik-sistemi
dotnet run --project VetTakip
```

Uygulama varsayılan olarak `http://localhost:5003` adresinde açılır.

### Test Hesapları

İlk çalıştırmada `DbSeeder.cs` tarafından oluşturulan zorunlu yönetici hesabı ve test amaçlı örnek hesaplar (tüm hesaplarda şifre `sau`):

| Rol | E-posta | Şifre | Açıklama |
| :--- | :--- | :--- | :--- |
| Admin | `b221200389@sakarya.edu.tr` | `sau` | Ödevde istenen zorunlu yönetici hesabı |
| Veteriner | `elif@vettakip.com` | `sau` | Elif Çelik – Küçük Hayvan ve İç Hastalıkları |
| Veteriner | `burak@vettakip.com` | `sau` | Burak Aksoy – Cerrahi |
| Veteriner | `yasin@vettakip.com` | `sau` | Yasin Çevik – Dermatoloji ve Egzotik Hayvan |
| Üye | `ayse@ornek.com` | `sau` | Ayşe Kaya (Pamuk ve Karabaş'ın sahibi) |
| Üye | `mehmet@ornek.com` | `sau` | Mehmet Demir (Maviş'in sahibi) |

> Not: `vettakip.db` dosyası `.gitignore` içinde olduğu için repoya eklenmez. Veritabanı bağlantı dizesinde şifre yoktur ve depoda hiçbir API anahtarı saklanmaz.

---

## 3. Veritabanı Modeli (ER Diyagramı)

Veritabanı Entity Framework Core Code First yaklaşımıyla tasarlanmıştır. `AppDbContext`, `IdentityDbContext<ApplicationUser>` sınıfından türediği için ASP.NET Core Identity tabloları (`AspNetUsers`, `AspNetRoles` vb.) uygulama tablolarıyla aynı şemada yer alır.

```mermaid
erDiagram
    ApplicationUser ||--o{ EvcilHayvan : "sahip olur"
    ApplicationUser ||--o| Veteriner : "giris hesabi"
    Veteriner ||--o{ VeterinerHizmet : "verebilir"
    Hizmet ||--o{ VeterinerHizmet : "eslesir"
    Veteriner ||--o{ VeterinerMusaitlik : "calisma saatleri"
    EvcilHayvan ||--o{ AsiKaydi : "asi kayitlari"
    EvcilHayvan ||--o{ Randevu : "randevulari"
    Veteriner ||--o{ Randevu : "ilgili hekim"
    Hizmet ||--o{ Randevu : "hizmeti"

    Klinik {
        int Id PK
        string Ad
        string Adres
        string Telefon
        string CalismaGunleri
        timespan AcilisSaati
        timespan KapanisSaati
    }

    ApplicationUser {
        string Id PK
        string Email
        string AdSoyad
        string PhoneNumber
        string McpTokenHash
        datetime McpTokenOlusturmaTarihi
    }

    Hizmet {
        int Id PK
        string Ad
        string Aciklama
        int SureDakika
        decimal Ucret
        bool AktifMi
    }

    Veteriner {
        int Id PK
        string AdSoyad
        string UzmanlikAlani
        string Telefon
        string Biyografi
        bool AktifMi
        string KullaniciId FK
    }

    VeterinerHizmet {
        int VeterinerId PK, FK
        int HizmetId PK, FK
    }

    VeterinerMusaitlik {
        int Id PK
        int VeterinerId FK
        int Gun
        timespan BaslangicSaati
        timespan BitisSaati
    }

    EvcilHayvan {
        int Id PK
        string Ad
        string Tur
        string Irk
        datetime DogumTarihi
        decimal Kilo
        string SahipId FK
    }

    AsiKaydi {
        int Id PK
        int EvcilHayvanId FK
        string AsiAdi
        datetime YapildigiTarih
        datetime SonrakiDozTarihi
        string Not
    }

    Randevu {
        int Id PK
        int EvcilHayvanId FK
        int VeterinerId FK
        int HizmetId FK
        datetime BaslangicZamani
        int SureDakika
        decimal Ucret
        int Durum
        string SikayetNotu
        string MuayeneNotu
        datetime OlusturmaTarihi
    }
```

### Tablo İlişkileri Özeti

- **Klinikler:** Tek klinik kaydını ve genel açılış/kapanış saatlerini tutar.
- **Veterinerler ve Hizmetler (N-N):** Bir hekim birden fazla hizmet verebildiği ve bir hizmeti birden fazla hekim verebildiği için araya `VeterinerHizmetler` tablosu konmuştur. `(VeterinerId, HizmetId)` birleşik birincil anahtardır.
- **Veterinerler ve ApplicationUser (1-0..1):** Hekimin `Veteriner` rolüyle giriş yapıp kendi randevularını yönetebilmesi için kullanıcı hesabına `KullaniciId` üzerinden bağlanır.
- **VeterinerMusaitlikler (1-N):** Her hekimin haftanın günlerine göre başlangıç ve bitiş saatlerini tutar.
- **EvcilHayvanlar ve AsiKayitlari (1-N):** Her hayvan `SahipId` ile bir üyeye, aşı kayıtları ise ilgili hayvana bağlıdır.
- **Randevular:** `Veteriner` ve `Hizmet` bağlantılarında `DeleteBehavior.Restrict` kullanılmıştır; böylece geçmiş randevusu bulunan bir hizmet veya hekim yanlışlıkla silinip kayıt geçmişini bozamaz (bunun yerine pasife alınabilir).

---

## 4. Ekran Görüntüleri

### Ana Sayfa (Klinik Bilgileri, Hizmetler ve Veteriner Kadrosu)
![Ana Sayfa](docs/images/01-anasayfa.png)

### Admin Paneli
![Admin Paneli](docs/images/02-admin-panel.png)

### Evcil Hayvan Detayı, Aşı ve Randevu Geçmişi (Üye Görünümü)
![Evcil Hayvan Detayı](docs/images/03-pamuk-detay.png)

### Randevu Alma ve Dinamik Uygun Saat Seçimi
![Randevu Alma](docs/images/04-randevu-al.png)

### Randevu Detayı ve Muayene Notu (Veteriner Görünümü)
![Randevu Detayı ve Muayene Notu](docs/images/05-randevu-detay-muayene.png)

### Raporlama Sayfası (REST API ile Beslenen Ekran)
![Raporlama Sayfası](docs/images/06-raporlar-api.png)

---

## 5. REST API Uçları ve Örnek İstek/Cevaplar

REST API uçları `Controllers/Api/KlinikApiController.cs` altında toplanmıştır. Entity sınıflarını doğrudan döndürmek yerine `Dtos/ApiDtos.cs` içindeki DTO sınıfları kullanılır. `/api` altındaki korumalı uçlara oturum açılmadan istek atıldığında giriş sayfasına yönlendirmek (`302`) yerine doğrudan `401 Unauthorized`, yetkisiz rollerde ise `403 Forbidden` döndürülür.

| Metot | Uç Adresi | Yetki | Açıklama | Durum Kodları |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/api/klinik/hizmetler` | Herkes | Aktif hizmetleri listeler | `200` |
| `GET` | `/api/klinik/veterinerler?uzmanlik=...&hizmetId=...` | Herkes | Veterinerleri uzmanlık veya hizmete göre LINQ ile filtreler | `200`, `400` |
| `GET` | `/api/klinik/veterinerler/{id}` | Herkes | Tek bir veterinerin bilgilerini döner | `200`, `404` |
| `GET` | `/api/klinik/veterinerler/uygun?hizmetId=1&tarih=2026-12-21` | Herkes | Seçilen tarih ve hizmet için boş saati olan hekimleri listeler | `200`, `400`, `404` |
| `GET` | `/api/klinik/hayvanlar/{evcilHayvanId}/asilar` | Giriş gerekli | Hayvanın geçmiş ve yaklaşan aşılarını döner (üye sadece kendi hayvanını görür) | `200`, `401`, `403`, `404` |
| `GET` | `/api/klinik/rapor/ciro` | Admin, Veteriner | Hizmet bazlı randevu sayısı ve ciro raporu | `200`, `401`, `403` |
| `GET` | `/api/klinik/randevular/{id}` | Giriş gerekli | Tek randevunun DTO bilgilerini döner | `200`, `401`, `403`, `404` |
| `POST` | `/api/klinik/randevular` | Giriş gerekli | Ortak servis kurallarıyla yeni randevu oluşturur | `201`, `400`, `401`, `403`, `404`, `409` |

### Örnek 1 – LINQ ile Veteriner Filtreleme (`200 OK`)

**İstek:**
```http
GET /api/klinik/veterinerler?uzmanlik=Cerrahi HTTP/1.1
Host: localhost:5003
```

**Cevap (`200 OK`):**
```json
[
  {
    "id": 2,
    "adSoyad": "Burak Aksoy",
    "uzmanlikAlani": "Cerrahi",
    "telefon": "0532 100 10 02",
    "biyografi": "Yumuşak doku cerrahisi, kısırlaştırma ve diş sağlığı uygulamalarında uzman.",
    "aktifMi": true,
    "hizmetler": [
      "Diş Temizliği",
      "Genel Muayene",
      "Kısırlaştırma"
    ],
    "musaitlikler": [
      { "id": 6, "gun": 1, "gunAdi": "Pazartesi", "baslangicSaati": "10:00", "bitisSaati": "18:00" },
      { "id": 7, "gun": 3, "gunAdi": "Çarşamba", "baslangicSaati": "10:00", "bitisSaati": "18:00" },
      { "id": 8, "gun": 4, "gunAdi": "Perşembe", "baslangicSaati": "10:00", "bitisSaati": "18:00" },
      { "id": 9, "gun": 5, "gunAdi": "Cuma", "baslangicSaati": "10:00", "bitisSaati": "18:00" },
      { "id": 10, "gun": 6, "gunAdi": "Cumartesi", "baslangicSaati": "09:00", "bitisSaati": "14:00" }
    ]
  }
]
```

### Örnek 2 – Yeni Randevu Oluşturma (`201 Created`)

**İstek:**
```http
POST /api/klinik/randevular HTTP/1.1
Host: localhost:5003
Content-Type: application/json

{
  "evcilHayvanId": 1,
  "hizmetId": 1,
  "veterinerId": 1,
  "baslangicZamani": "2026-12-21T12:00:00",
  "sikayetNotu": "Rutin kontrol"
}
```

**Cevap (`201 Created`):**
```json
{
  "id": 4,
  "evcilHayvanId": 1,
  "evcilHayvanAdi": "Pamuk",
  "sahipAdSoyad": "Ayşe Kaya",
  "veterinerId": 1,
  "veterinerAdSoyad": "Elif Çelik",
  "hizmetId": 1,
  "hizmetAdi": "Genel Muayene",
  "baslangicZamani": "2026-12-21T12:00:00",
  "bitisZamani": "2026-12-21T12:30:00",
  "sureDakika": 30,
  "ucret": 500,
  "durum": "Bekliyor",
  "sikayetNotu": "Rutin kontrol",
  "muayeneNotu": null
}
```

Aynı hekimde çakışan bir saate (örneğin `11:00 - 11:45` arasında başka randevu varken `11:30` için) istek gönderilirse API **`409 Conflict`** döner:

```json
{
  "mesaj": "Saat çakışması: Elif Çelik 11:00 - 11:45 arasında başka bir randevuya sahip (istediğiniz hizmet süresi: 30 dk)."
}
```

---

## 6. Yapay Zekâ Entegrasyonu – MCP Sunucusu

Projede resmi `ModelContextProtocol.AspNetCore` paketi kullanılarak `/mcp` adresinde Streamable HTTP tabanlı bir MCP sunucusu oluşturulmuştur.

### Yetkilendirme Mekanizması

- `/mcp` ucu `McpPolicy` ile korunur; `Authorization: Bearer <anahtar>` başlığı olmayan veya geçersiz olan tüm istekler `401 Unauthorized` ile reddedilir.
- Kullanıcılar web arayüzündeki **Profilim (`/Account/Profile`)** sayfasından kendilerine özel bir MCP erişim anahtarı (`vt_...`) üretebilir veya diledikleri zaman iptal edebilir.
- Anahtar kullanıcıya yalnızca oluşturulduğu anda bir kez gösterilir; veritabanında sadece **SHA-256 özeti (`McpTokenHash`)** tutulur.
- `McpBearerAuthenticationHandler` gelen anahtarın özetini veritabanıyla eşleştirip kullanıcı kimliğini oluşturur. Tüm MCP araçları bu kimliğe göre yalnızca ilgili kullanıcının kendi evcil hayvanlarına erişir (bir üye başkasının hayvanının aşısını sorgulayamaz veya onun adına randevu oluşturamaz).

### Sunulan MCP Araçları

Araçlar `Mcp/VetTakipMcpTools.cs` içinde tanımlıdır ve MVC/API ile aynı `IRandevuServisi` ve `IRaporVeSorguServisi` katmanlarını kullanır:

| Araç Adı | Tür | Parametreler | Açıklama |
| :--- | :--- | :--- | :--- |
| `uygun_saatler` | Okuma | `hizmetId`, `tarih` (`YYYY-AA-GG`) | Seçilen gün ve hizmet için boş olan hekim ve saat aralıklarını döner |
| `asi_takvimi` | Okuma | `hayvanAdi` | Yalnızca giriş yapan kullanıcının belirtilen hayvanına ait geçmiş ve yaklaşan aşıları döner |
| `randevu_olustur` | Yazma | `hayvanAdi`, `hizmetId`, `veterinerId`, `tarih`, `saat`, `sikayetNotu?` | `"Bekliyor"` durumunda randevu oluşturur; saat çakışması veya müsaitlik sorunu varsa nedenini açıklar |
| `hayvanlarim_ve_hizmetler` | Okuma | *(yok)* | Kullanıcının kendi kayıtlı hayvanlarını, aktif hizmetleri ve veteriner ID'lerini listeler |

### MCP Inspector ile Test Adımları

1. Uygulamayı çalıştırın (`dotnet run --project VetTakip`) ve bir üye hesabıyla (ör. `ayse@ornek.com` / `sau`) giriş yapıp `/Account/Profile` sayfasından **MCP Anahtarı Üret** butonuna basın.
2. Yeni bir terminalde MCP Inspector'ı başlatın:
   ```bash
   npx @modelcontextprotocol/inspector
   ```
3. Transport olarak **Streamable HTTP**, URL olarak `http://localhost:5003/mcp` girin ve özel başlık olarak `Authorization: Bearer <KISISEL_MCP_ANAHTARI>` ekledikten sonra **Connect** butonuna basın.

### MCP Inspector Ekran Görüntüleri

`asi_takvimi` aracının `hayvanAdi: "Pamuk"` parametresiyle çağrılması:

![MCP Inspector – asi_takvimi](docs/images/07-mcp-asi-takvimi.png)

Veri yazan `randevu_olustur` aracının çağrılması ve `"Bekliyor"` durumunda randevu oluşturulması:

![MCP Inspector – randevu_olustur](docs/images/08-mcp-randevu-olustur.png)
