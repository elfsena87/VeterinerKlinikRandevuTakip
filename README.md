# Şefkat Vet — Veteriner Klinik Randevu ve Takip Sistemi

- **Öğrenci Numarası / Adı Soyadı:** b241210078 — Elif Sena Sönmez
- **Ders Grubu:** 1-A
- **GitHub Bağlantısı:** https://github.com/elfsena87/VeterinerKlinikRandevuTakip

**Kullandığım Teknolojiler:** .NET 10, ASP.NET Core MVC, Entity Framework Core (Code First), PostgreSQL, ASP.NET Core Identity, Bootstrap 5, REST API v1, Model Context Protocol (MCP / JSON-RPC 2.0)

---

## 1. Projeyi Neden ve Nasıl Tasarladım?

**Şefkat Vet**, bir veteriner kliniğindeki hasta kayıtlarını, aşı takvimlerini, veterinerlerin haftalık çalışma saatlerini ve randevu süreçlerini rol bazlı yetki kontrolüyle yönetmek için geliştirdiğim bir web uygulaması.

Projeyi geliştirirken en çok dikkat ettiğim konu **iş kurallarının tek bir yerde toplanması** oldu. Uygulamada üç farklı giriş noktası var: klasik **MVC web sayfaları**, dış sistemler için **REST API v1** ve yapay zekâ entegrasyonu için **MCP sunucusu**. Çakışma kontrolü veya vardiya hesabı gibi kuralları her katmanda ayrı ayrı yazmak yerine ortak servis katmanına taşıdım:

- **`IRandevuServisi` / `RandevuServisi`:** Seçilen hizmetin süresine (`SureDakika`), hekimin o hizmeti verip vermediğine (`VeterinerHizmetler`), haftalık çalışma vardiyasına (`Musaitlikler`) ve mevcut randevularla çakışma durumuna bakan tüm mantığı burada topladım. MVC, REST API ve MCP araçları doğrudan bu servisi çağırıyor.
- **`IHayvanServisi` / `HayvanServisi`:** Evcil hayvan kayıtlarının listelenmesi, sahiplik doğrulaması, fotoğraf yükleme ve güncelleme/silme işlemlerini yönetiyor.
- **`IKlinikOturumSaglayici`:** Oturum açan kullanıcının kimliğini ve rolünü (`Admin`, `Veteriner`, `Uye`) hem servis katmanına hem de MCP araçlarına aktarmak için yazdığım yardımcı yapı.

---

## 2. Veritabanı Yapısı ve ER Diyagramı

Veritabanı tarafında PostgreSQL kullandım ve tabloları Entity Framework Core Code First yaklaşımıyla oluşturdum. Veterinerler ile hizmetler arasında çoka-çok ilişki (`VeterinerHizmetler`), hekimlerin gün bazlı çalışma saatleri için ise `Musaitlikler` tablosunu kurguladım.

```mermaid
erDiagram
    Klinikler ||--o{ Veterinerler : "barindirir"
    AspNetUsers ||--o{ Hayvanlar : "sahiptir"
    AspNetUsers ||--o| Veterinerler : "hesabi_olabilir"
    Veterinerler ||--o{ Musaitlikler : "calisma_saati"
    Veterinerler ||--o{ VeterinerHizmetler : "verebilir"
    Hizmetler ||--o{ VeterinerHizmetler : "kapsanir"
    Hayvanlar ||--o{ Randevular : "randevu_alir"
    Veterinerler ||--o{ Randevular : "muayene_eder"
    Hizmetler ||--o{ Randevular : "uygulanir"
    Hayvanlar ||--o{ Asilar : "asi_gecmisi"
    Veterinerler ||--o{ Asilar : "uygular"

    Klinikler {
        int Id PK
        string KlinikAdi
        string Adres
        string Telefon
    }
    AspNetUsers {
        string Id PK
        string Ad
        string Soyad
        string Email
    }
    Veterinerler {
        int Id PK
        int KlinikId FK
        string UserId FK
        string AdSoyad
        string UzmanlikAlani
        bool AktifMi
    }
    Hizmetler {
        int Id PK
        string HizmetAdi
        int SureDakika
        decimal Ucret
    }
    Musaitlikler {
        int Id PK
        int VeterinerId FK
        DayOfWeek Gun
        TimeSpan BaslangicSaati
        TimeSpan BitisSaati
    }
    Hayvanlar {
        int Id PK
        string SahipId FK
        string Ad
        string Tur
        string Irk
        decimal Kilo
    }
    Randevular {
        int Id PK
        int HayvanId FK
        int VeterinerId FK
        int HizmetId FK
        DateTime RandevuTarihi
        DateTime BitisTarihi
        int SureDakika
        decimal ToplamUcret
        RandevuDurumu Durum
    }
    Asilar {
        int Id PK
        int HayvanId FK
        int VeterinerId FK
        string AsiAdi
        DateTime YapildigiTarih
        DateTime SonrakiDozTarihi
    }
```

---

## 3. Roller ve Aldığım Güvenlik Önlemleri

Sistemde **Admin**, **Veteriner** ve **Uye** olmak üzere üç farklı rol bulunuyor:

| Rol | Sistemdeki Yetkileri |
| :--- | :--- |
| **Admin** | Klinik, hekim, hizmet, vardiya, hasta, aşı, randevu, REST API ve MCP araçlarının tamamını yönetebilir. |
| **Veteriner** | Kendi çalışma saatlerini görebilir, kendisine gelen randevuları onaylayıp tamamlayabilir veya reddedebilir, muayene notu ve aşı kaydı girebilir. |
| **Uye** | Sadece kendi adına kayıtlı evcil hayvanları görebilir/düzenleyebilir, uygun saatlerden randevu alabilir ve henüz onay bekleyen randevusunu iptal edebilir. |

**Dikkat ettiğim güvenlik detayları:**
- **IDOR Önlemi:** Bir üyenin adres çubuğundan `id` değiştirerek başka bir kullanıcının hayvanına veya randevusuna erişmesini engellemek için `HayvanController`, `RandevuController`, REST API ve MCP araçlarında kayıt sahipliğini (`SahipId` / `UserId`) sunucu tarafında kontrol ettim.
- **Şifre ve Bağlantı Gizliliği:** PostgreSQL bağlantı dizesini ve şifremi repoya koymadım; geliştirme ortamında `dotnet user-secrets` üzerinden okutuyorum.
- **CSRF ve Oturum Kontrolü:** Form gönderimlerinde `[ValidateAntiForgeryToken]`, giriş gerektiren sayfa ve endpoint'lerde `[Authorize]` ile `.RequireAuthorization()` kullandım.

---

## 4. Projeyi Kendi Bilgisayarınızda Nasıl Çalıştırırsınız?

Projeyi kendi bilgisayarınızda ayağa kaldırmak için **.NET 10 SDK** ve **PostgreSQL** kurulu olması gerekiyor.

1. **Depoyu bilgisayarınıza çekin ve proje klasörüne girin:**
   ```bash
   git clone [https://github.com/elfsena87/VeterinerKlinikRandevuTakip.git](https://github.com/elfsena87/VeterinerKlinikRandevuTakip.git)
   cd VeterinerKlinikRandevuTakip
   ```

2. **Kendi PostgreSQL bağlantı bilginizi `User Secrets` ile tanımlayın:**
   ```bash
   dotnet user-secrets init --project VeterinerKlinikSistemi
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Port=5432;Database=VeterinerKlinikDb;Username=postgres;Password=YOUR_POSTGRES_PASSWORD" --project VeterinerKlinikSistemi
   ```

3. **Migration'ları uygulayıp uygulamayı başlatın:**
   ```bash
   dotnet ef database update --project VeterinerKlinikSistemi
   dotnet run --project VeterinerKlinikSistemi
   ```

### Hazır Test Hesapları (`DbSeeder`)
Uygulama ilk çalıştığında roller ve örnek hesaplar otomatik olarak oluşturuluyor:
- **Admin:** `b241210078@sakarya.edu.tr` — Şifre: `sau`
- **Veteriner:** `dr.selen@sefkatvet.com` — Şifre: `sau`
- **Üye:** Kayıt ekranından (`/hesap/kayit`) yeni bir üye hesabı oluşturabilirsiniz.

---
## 5. REST API v1 Uç Noktaları (`/api/v1/klinik`)

REST API uç noktalarını Minimal API yapısıyla yazdım ve tamamını `.RequireAuthorization()` ile koruma altına aldım. İsteklerin sonucuna göre `200 OK`, `201 Created`, `400 Bad Request`, `403 Forbidden` ve `404 Not Found` durum kodları dönüyor.

| Metot | Endpoint | Ne İş Yapar? |
| :--- | :--- | :--- |
| `GET` | `/api/v1/klinik/analitik` | Kullanıcının rolüne göre klinik özet istatistiklerini getirir. |
| `GET` | `/api/v1/klinik/hastalar` | Sayfalanmış ve filtrelenebilir hasta listesini döner. |
| `GET` | `/api/v1/klinik/hastalar/{id}` | Tek bir hastanın detay bilgilerini getirir (kayıt yoksa `404` döner). |
| `GET` | `/api/v1/klinik/asilar` | Gecikmiş ve yaklaşan aşıları listeler. |
| `POST` | `/api/v1/klinik/asilar` | Yeni aşı kaydı ekler (`201 Created`). |
| `GET` | `/api/v1/klinik/musaitlikler` | Ortak `IRandevuServisi` üzerinden hekimlerin boş saat aralıklarını hesaplar. |
| `GET` | `/api/v1/klinik/randevular` | Tarih ve role göre filtrelenmiş randevuları listeler. |
| `POST` | `/api/v1/klinik/randevular` | Ortak `IRandevuServisi` çakışma kontrolünden geçirerek yeni randevu oluşturur (`201` / `400`). |

### Örnek REST İsteği ve Cevabı (`POST /api/v1/klinik/randevular`)

**İstek (`Request`):**
```json
{
  "hayvanId": 1,
  "veterinerId": 1,
  "hizmetId": 1,
  "tarih": "2026-12-18",
  "saat": "10:30",
  "sikayet": "Genel muayene ve kontrol"
}
```

**Cevap (`201 Created`):**
```json
{
  "randevuId": 104,
  "durum": "Bekliyor",
  "mesaj": "Randevu talebi oluşturuldu ve onay bekliyor."
}
```

---

## 6. Model Context Protocol (MCP) Sunucusu

Projede dış kütüphane kullanmadan, **MCP `2024-11-05`** protokolüne uygun kendi **JSON-RPC 2.0** sunucumu geliştirdim. Yazdığım `[KlinikMcpAraci]` ve `[AracParametre]` attribute'ları sayesinde araçların giriş şemaları (JSON Schema) çalışma zamanında C# Reflection ile otomatik çıkarılıyor.

- **HTTP Üzerinden Kullanım:** `GET /mcp` (araç listesi) ve `POST /mcp` (`initialize`, `ping`, `tools/list`, `tools/call`)
- **STDIO Üzerinden Kullanım:** `dotnet run --project VeterinerKlinikSistemi -- --mcp-stdio`
- **Canlı Test Ekranı:** Uygulama içindeki `/McpKonsol` sayfasından araçları form doldurarak test edebilirsiniz.

### Tanımladığım MCP Araçları (5 Araç)

| Araç Adı | İşlem Tipi | Açıklama |
| :--- | :--- | :--- |
| `hasta_saglik_karnesi_ozetle` | Okuma | Yetki kapsamındaki hastanın temel bilgilerini, aşı geçmişini ve son randevularını özetler. |
| `asi_risk_taramasi_yap` | Okuma | Gecikmiş veya belirlenen gün aralığında yaklaşan aşıları öncelik sırasına göre çıkarır. |
| `hekim_musaitlik_analiz_et` | Okuma | Ortak `IRandevuServisi` üzerinden hekimlerin vardiyalarına ve dolu randevularına göre uygun slotları bulur. |
| `randevu_olustur` | **Yazma** | Ortak `IRandevuServisi` ile mesai ve çakışma kontrolü yapar; uygunsa `Bekliyor` durumunda randevu kaydeder, çakışma varsa sebebini döner. |
| `klinik_durum_panosu_getir` | Okuma | Hasta sayısı, tür dağılımı, ortalama kilolar ve hekim yoğunluğunu anlık raporlar. |

### Örnek JSON-RPC 2.0 Çağrısı (`tools/call`)
```json
{
  "jsonrpc": "2.0",
  "id": 1,
  "method": "tools/call",
  "params": {
    "name": "randevu_olustur",
    "arguments": {
      "hayvanId": 1,
      "veterinerId": 1,
      "hizmetId": 1,
      "tarih": "2026-12-18",
      "saat": "10:00",
      "sikayet": "Rutin kontrol"
    }
  }
}
```

---

## 7. Ekran Görüntüleri

- **Ana Sayfa / Panel:**
  ![Ana Sayfa](VeterinerKlinikSistemi/screenshots/ana_ekran.png)

- **Randevu ve Takvim / Hasta Yönetimi:**
  ![Randevu Ekranı](VeterinerKlinikSistemi/screenshots/randevu_ekran1.png)

 **Randevu ve Takvim / Hasta Yönetimi:**
  ![Randevu Ekranı](VeterinerKlinikSistemi/screenshots/randevu_ekran2.png)

- **REST API v1 Yanıtı:**
  ![REST API](VeterinerKlinikSistemi/screenshots/rest_api1.png)

  - **REST API v1 Yanıtı:**
  ![REST API](VeterinerKlinikSistemi/screenshots/rest_api2.png)

- **REST API v1 Yanıtı:**
  ![REST API](VeterinerKlinikSistemi/screenshots/rest_api3.png)

- **MCP İstemcisinden Araç Çağrısı:**
  ![MCP Çağrısı](VeterinerKlinikSistemi/screenshots/mcp1.png)

  - **MCP İstemcisinden Araç Çağrısı:**
  ![MCP Çağrısı](VeterinerKlinikSistemi/screenshots/mcp2.png)