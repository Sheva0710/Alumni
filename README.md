# 🎓 Alumni Tracking System (Mezun Takip Sistemi)

[![.NET](https://img.shields.io/badge/.NET-10.0-512BD4?logo=dotnet&logoColor=white)](https://dotnet.microsoft.com/)
[![C#](https://img.shields.io/badge/C%23-239120?logo=csharp&logoColor=white)](https://learn.microsoft.com/dotnet/csharp/)
[![PostgreSQL](https://img.shields.io/badge/PostgreSQL-316192?logo=postgresql&logoColor=white)](https://www.postgresql.org/)
[![Live on Render](https://img.shields.io/badge/Live-Render.com-46E3B7?logo=render&logoColor=black)](https://alumni-tracking-system-dtbg.onrender.com/)
[![CI Gate](https://github.com/Sheva0710/Alumni/actions/workflows/ci.yml/badge.svg)](https://github.com/Sheva0710/Alumni/actions/workflows/ci.yml)
[![IDE](https://img.shields.io/badge/IDE-Google%20Antigravity-4285F4?logo=google&logoColor=white)](https://antigravity.google)
[![Methodology](https://img.shields.io/badge/Methodology-Vibe%20Coding-FF6F61)](https://github.com)

Üniversite mezunlarının kariyer yolculuklarını, çalıştıkları sektör ve şirketleri, edindikleri yetenekleri ve mezunlar arası iletişim ağını tek bir kurumsal çatı altında ilişkisel olarak takip eden modern web platformu.

---

## 📌 İçindekiler
- [Live (Canlı Ortam ve CI/CD Pipeline)](#live)
- [Proje Kapsamı ve Temel Modüller](#-proje-kapsamı-ve-temel-modüller)
- [Kritik İş Kuralları (Business Rules)](#-kritik-iş-kuralları-business-rules)
- [Kapsam Dışı (Out of Scope)](#-kapsam-dışı-out-of-scope)
- [Teknoloji Yığını ve Tercih Nedenleri](#-teknoloji-yığını-ve-tercih-nedenleri)
- [Zayıf Yönler ve Risk Analizi](#-zayıf-yönler-ve-risk-analizi)
- [Geliştirme Metodolojisi](#-geliştirme-metodolojisi)
- [Sistem Mimarisi ve Katmanlar (Layers)](#-sistem-mimarisi-ve-katmanlar-layers)
- [Dış Servisler (Out Services)](#-dış-servisler-out-services)
- [Proje Dizin Yapısı ve Dağıtılmış MVC Mimarisi](#-proje-dizin-yapısı-ve-dağıtılmış-mvc-mimarisi)
- [HTTP Boru Hattı ve Middleware Mimarisi (The Bouncer & Guardians)](#-http-boru-hattı-ve-middleware-mimarisi-the-bouncer--guardians)
- [Auth (Kimlik Doğrulama, Roller ve Yetkilendirme)](#auth)
- [Veritabanı ve Veri Tasarımı (Data Design)](#-veritabanı-ve-veri-tasarımı-data-design)
- [Marka Kimliği ve Tasarım Sistemi (Brand & Design)](#-marka-kimliği-ve-tasarım-sistemi-brand--design)
- [Mevcut Uç Noktalar (Aktif Rotalar)](#-mevcut-uç-noktalar-aktif-rotalar)
- [Kurulum ve Başlangıç](#-kurulum-ve-başlangıç)
- [Geliştirme Süreci (Changelog)](#-geliştirme-süreci-changelog)

---

## Live

Sistem **Render.com** (Frankfurt bölgesi, Docker + yönetilen PostgreSQL) üzerinde canlı olarak yayındadır ve **GitHub Actions** tabanlı otomatik CI/CD kapısı (*The Gate*) ile korunmaktadır.

### 🌐 Canlı Bağlantılar

| Kaynak | Adres | Açıklama |
| :--- | :--- | :--- |
| **Canlı Uygulama (Web & MVC)** | https://alumni-tracking-system-dtbg.onrender.com/ | Ana sayfa, iş ilanları, mezun profilleri, admin paneli ve AI kariyer asistanı |
| **Sağlık Kontrolü (Health Check)** | https://alumni-tracking-system-dtbg.onrender.com/api/health | API ve PostgreSQL veritabanı bağlantı doğrulaması (`200 OK` / `503`) |
| **API Dokümantasyonu (Swagger / Scalar)** | https://alumni-tracking-system-dtbg.onrender.com/api/swagger | Canlı OpenAPI uç nokta dokümantasyonu |
| **CI/CD Pipeline (GitHub Actions)** | https://github.com/Sheva0710/Alumni/actions | Her push için çalışan otomatik Docker & `/api/health` doğrulama geçmişi |

> **Ücretsiz Plan (Cold Start) Notu:** Render ücretsiz planı 15 dakika trafik almadığında servisi uyku moduna alır. Uzun süre sonra gelen ilk istekte uygulama ~30–50 saniye içinde otomatik olarak uyanır ve normal hızında yanıt vermeye devam eder.

### ⚙️ CI/CD Boru Hattı (*Going Live: A Machine Tries It First*)

```mermaid
flowchart LR
    A["git push (main)"] --> B["GitHub Actions (ci.yml) - Docker Build + DB + /api/health"]
    B -->|"Green Tick"| C["Render Auto-Deploy (checksPass)"]
    C --> D["Live: alumni-tracking-system-dtbg.onrender.com"]
    B -->|"Red Cross"| E["Deploy Engellendi (Eski Surum Ayakta Kalir)"]
```

* **CI Kapısı ([`.github/workflows/ci.yml`](./.github/workflows/ci.yml)):** Her push ve pull request'te (`timeout-minutes: 10`) çok aşamalı `.NET 10` [Dockerfile](./src/Presentation/Alumni.API/Dockerfile) imajını derler, izole bir PostgreSQL 16 konteyneri ayağa kaldırır, API konteynerini Render ortamına özdeş değişkenlerle (`PORT=10000`, `DATABASE_URL`, `JWT_SECRET`, `ADMIN_EMAIL`) başlatır ve sırasıyla `GET /api/health` (`200 OK` + `"Connected"`), `GET /`, `GET /api/jobs`, yetkisiz `GET /api/users` (`401`) ile `POST /api/login` (`200` + JWT) smoke testlerini doğrular.
* **Altyapı Dosyası — Blueprint ([`render.yaml`](./render.yaml)):** Web servisi (`alumni-tracking-system`) ve yönetilen PostgreSQL veritabanı (`alumni-db`) tek bir Blueprint dosyasında tanımlıdır. `DATABASE_URL` veritabanından otomatik bağlanır, `JWT_SECRET` Render tarafından güvenli biçimde üretilir (`generateValue: true`), dış servis sırları (`Mailtrap`, `Gemini`, `ADMIN_EMAIL`) ise `sync: false` ile güvenli ortam değişkeni olarak tanımlanır.
* **Red Stays Out (CD Koruması):** `autoDeployTrigger: checksPass` kuralı sayesinde yalnızca CI kapısından yeşil tik (`✅`) alan sürümler otomatik olarak canlıya geçer. Testi geçemeyen hatalı sürümler (`❌`) dağıtılmaz; önceki çalışan sürüm kesintisiz hizmet vermeye devam eder.
* **Bulut Uyumluluk Özellikleri:** Uygulama dinamik `0.0.0.0:$PORT` portunu dinler, Render'ın `postgresql://` URI formatındaki `DATABASE_URL` değerini otomatik Npgsql bağlantı dizesine dönüştürür, reverse proxy arkasında `ForwardedHeaders` ile HTTPS çerez ve şifre sıfırlama bağlantılarını doğru üretir ve açılışta EF Core migration ile idempotent seed işlemini otomatik uygular.

---

## 🎯 Proje Kapsamı ve Temel Modüller
Alumni Tracking System, mezunların kariyer süreçlerini, çalıştıkları şirketleri, yeteneklerini (skills) ve iletişim ağlarını takip eden kurumsal bir backend platformudur. Temel modüller:
1. **Mezun Profil ve Özgeçmiş Modülü:** Mezuniyet yılı, fakülte, bölüm, iletişim ve ağ profilleri.
2. **Kariyer ve İstihdam Geçmişi Modülü:** Çalışılan kurumlar, unvanlar, sektör bilgisi ve yetenek eşleştirmeleri.
3. **Doğrulama ve Yetkilendirme Mekanizması:** Yönetici / Kariyer Merkezi onay iş akışı (`Status: Pending, Approved, Rejected`).
4. **İlişkisel Arama ve Filtreleme:** Bölüm, şirket, unvan ve yetenek kriterlerine göre dinamik arama.
5. **İstihdam Analitiği ve İstatistik Raporlama Modülü:** Bölüm bazlı istihdam oranı, ortalama işe giriş süresi ve sektörel dağılım analizleri.

## 📋 Kritik İş Kuralları (Business Rules)
* **Doğrulanmış Profil Kuralı:** Yalnızca yönetici tarafından onaylanmış (`Status = Approved`) profiller istatistiklerde ve genel aramalarda listelenir.
* **Aktif İstihdam Bütünlüğü:** Bir mezunun birden fazla geçmiş iş deneyimi olabilir ancak aynı anda sadece bir adet güncel/aktif (`IsCurrent = true`) iş kaydı tutulabilir.
* **İlişkisel Normalizasyon:** Şirket, bölüm ve sektör tanımları serbest metin değil, veri bütünlüğü için ilişkisel tablolar üzerinden yönetilir.

## 🚫 Kapsam Dışı (Out of Scope)
* Canlı anlık mesajlaşma (Real-time Chat), üçüncü parti ödeme altyapıları ve mobil bildirim mekanizmaları ilk faz kapsamı dışındadır.

---

## 🛠 Teknoloji Yığını ve Tercih Nedenleri

| Katman | Teknoloji | Temel Tercih Nedenleri |
| :--- | :--- | :--- |
| **Backend** | **C# (ASP.NET Core)** | • **Katı Tip Güvenliği:** Derleme zamanı hata denetimi ve güçlü tip sistemi.<br>• **Kurumsal Mimari Standartları:** Clean Architecture, Repository Pattern ve Dependency Injection desteği.<br>• **Entity Framework Core:** Güçlü ORM yetenekleri, LINQ sorgu desteği ve gelişmiş migration yönetimi.<br>• **Yüksek API Performansı:** Kestrel web sunucusu ile yüksek eşzamanlı istek işleme kapasitesi. |
| **Veritabanı** | **PostgreSQL** | • **ACID Uyumluluğu:** Mezun, şirket, yetenek ve iletişim kayıtlarında tam veri güvenilirliği ve işlem tutarlılığı.<br>• **İlişkisel Bütünlük:** Foreign Key kısıtlamaları ile karmaşık kurumsal veri modellerinin hatasız yönetimi.<br>• **JSONB Desteği:** Mezunların dinamik profil alanları, sosyal medya linkleri veya ek özgeçmiş detayları için esnek doküman saklama imkânı. |
| **Dış Servisler (Mailing)** | **Mailtrap (`mailtrap.io`)** | • **Güvenli E-posta Testi (Sandbox):** Geliştirme ve test ortamlarında gerçek e-posta adreslerine yanlışlıkla ileti gitmesini önleyerek tüm e-postaları izole gelen kutusunda yakalar.<br>• **SMTP & API Desteği:** Standart SMTP veya HTTP API üzerinden kolay entegrasyon ve üretim (Email Sending) geçişine hazır mimari.<br>• **Soyutlanmış Altyapı:** `Alumni.Application` arayüzleri üzerinden `Alumni.Infrastructure` katmanında izole edilir. |
| **Dış Servisler (AI Asistan)** | **Google Gemini REST API** | • **Bağlam Farkındalıklı Kariyer Asistanı:** Platformdaki güncel iş ilanları, aktif duyurular ve mezun profiliyle zenginleştirilmiş Türkçe kariyer & mülakat desteği.<br>• **Standart REST API (`gemini-3.5-flash-lite`):** `x-goog-api-key` başlığı ile doğrudan .NET `HttpClient` üzerinden hafif ve hızlı entegrasyon.<br>• **Soyutlanmış Altyapı:** `IAiAssistantService` kontratı arkasında `Alumni.Infrastructure` katmanında izole edilir. |

---

## ⚠️ Zayıf Yönler ve Risk Analizi

Her mimari kararın beraberinde getirdiği ödünleşimler (trade-offs) bulunur. Proje sürecinde dikkat edilmesi gereken başlıca riskler:

### 1. C# / ASP.NET Core
- **Yüksek Boilerplate (Hazır Kod) İhtiyacı:** Katı mimari katmanları (Controllers, DTOs, Entities, Repositories, Mappings) başlangıçta geliştirme hızını yavaşlatabilir.
- **Katı Mimari ve Öğrenme Eğrisi:** Hızlı prototiplemeye kıyasla kurumsal kalıplara bağlı kalma zorunluluğu esnekliği sınırlayabilir.

### 2. PostgreSQL
- **Katı Migration Bağımlılığı:** Veri tabanı şemasındaki değişiklikler Entity Framework Core migration'ları üzerinden titizlikle yönetilmelidir. Uyumsuz şema güncellemeleri canlı ortamlarda veri tutarsızlığı veya kesinti riski doğurabilir.
- **İlişkisel Karmaşıklık:** Çoktan-çoğa (Many-to-Many) mezun-yetenek ve mezun-şirket ilişkilerinin indeksleme ve sorgu optimizasyonu (N+1 query problemi vb.) dikkatle ele alınmalıdır.

---

## 🚀 Geliştirme Metodolojisi

Proje, modern yazılım geliştirme pratiklerini yapay zekâ destekli araçlarla birleştiren **Vibe Coding** felsefesiyle yürütülmektedir:

- **Google Antigravity IDE ile Vibe Coding:**
  - Akıllı kod asistanı, test senaryosu üretimi ve anlık mimari doğrulama.
  - Hızlı prototipleme, refactoring ve temiz kod standartlarının sürekli denetimi.
- **Haftalık Git Commit ve Branch Takibi:**
  - `main` dalı daima kararlı ve test edilmiş sürümleri barındırır.
  - Özellik geliştirmeleri için `feature/<ozellik-adi>` veya `feat/<ozellik-adi>` dalları kullanılır.
  - Commit mesajları **Conventional Commits** (`feat:`, `fix:`, `docs:`, `refactor:`, `test:`) standardına uygun yazılır.

---

## 📐 Sistem Mimarisi ve Katmanlar (Layers)

Proje, sorumlulukların net biçimde ayrılması (*Separation of Concerns*) ve dış sistemlerden bağımsızlık (*Dependency Inversion*) hedefleriyle **Clean Architecture** temelli **5 projeli katmanlı mimari** üzerine kurulmuştur.

```mermaid
flowchart TB
    Client["İstemci (Tarayıcı / Postman / API)"] --> API

    subgraph Presentation["Presentation Layer"]
        API["Alumni.API - Middlewares, MVC & REST Controllers, Razor Views, Program.cs"]
    end

    subgraph Core["Core Layer (İç Çekirdek)"]
        App["Alumni.Application - DTOs, Servis & Dış Servis Arayüzleri"]
        Domain["Alumni.Domain - Entities, Domain Kuralları"]
    end

    subgraph Infrastructure["Infrastructure Layer (Dış Adaptörler)"]
        Persist["Alumni.Persistence - EF Core, AlumniDbContext, Migrations, Seed, DB Servisleri"]
        Infra["Alumni.Infrastructure - Out Services: Mailtrap E-posta, Harici Adaptörler"]
    end

    DB[("PostgreSQL 16")]
    Mail["Mailtrap.io (HTTP API)"]
    Gemini["Google Gemini (REST API)"]

    API --> App
    API -.->|"DI Kayıtları"| Persist
    API -.->|"DI Kayıtları"| Infra
    App --> Domain
    Persist --> App
    Persist --> Domain
    Infra --> App
    Persist --> DB
    Infra --> Mail
    Infra --> Gemini
```

### Katman Sorumlulukları ve Bağımlılık Matrisi

| Katman | Proje | Temel Sorumluluklar | İçerdiği Bileşenler | Bağımlı Olduğu Projeler |
| :--- | :--- | :--- | :--- | :--- |
| **Domain** | `src/Core/Alumni.Domain` | Sistemin çekirdek iş varlıklarını ve veri kurallarını tanımlar. Hiçbir framework, veritabanı veya dış servis bağımlılığı taşımaz. | `User`, `AlumniProfile`, `JobPost`, `Application`, `Announcement` | **Yok** *(Tamamen bağımsız)* |
| **Application** | `src/Core/Alumni.Application` | Kullanım senaryoları için veri sözleşmelerini (DTO) ve iç/dış servis arayüzlerini (Interfaces) tanımlar; somut implementasyon bilmez. | `DTOs/*` (Auth, Users, Jobs, Applications, Announcements, Email, Ai), `Interfaces/*` (`IUserService`, `IJobPostService`, `IApplicationService`, `IAnnouncementService`, `IJwtTokenService`, `IEmailService`, `IAiAssistantService`) | `Alumni.Domain` |
| **Persistence** | `src/Infrastructure/Alumni.Persistence` | Veritabanı erişimi, ORM eşleştirmeleri, şema göçleri, başlangıç verileri ve veritabanı destekli servis implementasyonlarını barındırır. | `AlumniDbContext`, Fluent API `Configurations/*`, `Migrations/*`, `Seed/*` (`DatabaseSeeder`, Factories), `Services/*` (`UserService`, `JobPostService`, `ApplicationService`, `AnnouncementService`), `DependencyInjection.cs` | `Alumni.Domain`, `Alumni.Application` |
| **Infrastructure** | `src/Infrastructure/Alumni.Infrastructure` | Veritabanı dışındaki tüm çıkış servislerini (*Out Services*) ve üçüncü parti entegrasyon adaptörlerini uygular. | Mailtrap e-posta adaptörü (`MailtrapEmailService`, `MailtrapOptions`), Google Gemini AI adaptörü (`GeminiAssistantService`, `GeminiOptions`), `DependencyInjection.cs` | `Alumni.Application` |
| **Presentation** | `src/Presentation/Alumni.API` | HTTP isteklerini karşılar, middleware güvenlik/loglama zincirini çalıştırır, yanıtları JSON veya Razor HTML olarak sunar ve DI kayıtlarını birleştirir (*Composition Root*). | `Controllers/*` (MVC & REST API), `Middlewares/*` (`RequestLogging`, `5xxGuardian`, `404Guardian`, `Bouncer`, `AuthMiddleware`), `Views/*`, `Common/*` (`JwtTokenService`, `NavigationMenuBuilder`, `DotEnvLoader`, `FileErrorLogger`, `StaticHtmlPages`), `Program.cs` | `Alumni.Application`, `Alumni.Persistence`, `Alumni.Infrastructure` |

### İstek Yaşam Döngüsü (Request Lifecycle)
1. **HTTP Giriş & Middleware Boru Hattı (`Alumni.API`):** İstek sırasıyla `RequestLogging` → `5xxGuardian` → `404Guardian` → `Bouncer` → `Authentication` → `AuthMiddleware` → `Authorization` katmanlarından geçer.
2. **Controller (`Alumni.API`):** İnce (*thin*) katmandır; rota/girdi verisini alır, oturum kimliğini (`ClaimsPrincipal`) çözümler ve ilgili `Alumni.Application` arayüzünü çağırır.
3. **Veri & İş Akışı (`Alumni.Application` ↔ `Alumni.Persistence`):** Veri okuma/yazma ve ilişkisel kurallar EF Core ve PostgreSQL üzerinden uygulanır.
4. **Dış Servis Tetikleme (`Alumni.Application` ↔ `Alumni.Infrastructure`):** Gerekli iş olaylarında (örn. kayıt, iş başvurusu, statü değişimi) soyut arayüz üzerinden çıkış servisi (örn. Mailtrap e-posta gönderimi) çalıştırılır.
5. **HTTP Yanıt (`Alumni.API`):** API uç noktalarında JSON DTO, MVC uç noktalarında Razor View / yönlendirme yanıtı döndürülür.

### Katman Sınır Kuralları (Layer Boundaries)
> 🏗️ **Mimari Disiplin Kuralları:**
> * **Bağımlılık Yönü İçe Doğrudur:** `Alumni.Domain` hiçbir projeye bağımlı olamaz; `Alumni.Application` yalnızca `Alumni.Domain`'e bağımlıdır. EF Core, Npgsql, Mailtrap/SMTP veya ASP.NET Core detayları `Core` katmanına sızdırılmaz.
> * **Controller'lar Veri ve Dış Servis Detayı Bilmez:** Controller'lar doğrudan `AlumniDbContext` sorgusu yazmaz veya doğrudan SMTP/HTTP istemcisi oluşturmaz; tüm işlemler `Alumni.Application/Interfaces` kontratları ve Dependency Injection üzerinden çağrılır.
> * **Tek Sorumluluklu Altyapı Ayrımı:** Veritabanı operasyonları `Alumni.Persistence` altında, harici/çıkış servisleri (`Out Services`) `Alumni.Infrastructure` altında konumlandırılır.

---

## 📬 Dış Servisler (Out Services)

Uygulamanın kendi veritabanı dışındaki harici sistemlerle (e-posta sağlayıcıları, dosya depolama, üçüncü parti API'ler vb.) kurduğu tüm çıkış iletişimleri **Out Services** kapsamında ele alınır ve **`src/Infrastructure/Alumni.Infrastructure`** katmanında izole edilir.

### 1. Soyutlama ve Dependency Inversion Deseni
* **Kontrat (`Core`):** Her dış servisin arayüzü `src/Core/Alumni.Application/Interfaces/` altında tanımlanır (ör. `IEmailService`).
* **Adaptör (`Infrastructure`):** Somut sağlayıcı kodu `src/Infrastructure/Alumni.Infrastructure/` altında yazılır ve `AddInfrastructureServices(builder.Configuration)` uzantı metoduyla `Program.cs` içinde DI konteynerine kaydedilir.
* **Kazanım:** Controller ve iş servisleri gönderimin arkasında Mailtrap, başka bir SMTP sunucusu ya da test mock'u olduğunu bilmez; sağlayıcı değişikliği yalnızca `Alumni.Infrastructure` içinde tek noktadan yapılır.

### 2. Mailing Servisi (`mailtrap.io`)

Sistemin e-posta gönderim ve test altyapısı için **[Mailtrap (`mailtrap.io`)](https://mailtrap.io/)** kullanılmaktadır.

* **Neden Mailtrap?**
  * **İzole Test Ortamı (Email Testing Sandbox):** Geliştirme ve değerlendirme süreçlerinde gerçek mezun adreslerine yanlışlıkla e-posta gitmesini önler; gönderilen tüm iletiler Mailtrap'in güvenli sanal gelen kutusunda (Inbox) başlık, HTML/metin içeriği ve ekleriyle incelenebilir.
  * **Üretime Hazır Geçiş (Email Sending):** Aynı arayüz korunarak yalnızca ortam yapılandırması (SMTP host / API token) değiştirilerek canlı gönderime geçilebilir.
* **Aktif E-posta Tetikleyici Senaryolar (Use Cases):**

| İş Olayı (Trigger) | Alıcı (Recipient) | Gönderim Amacı |
| :--- | :--- | :--- |
| **Yeni Kullanıcı Kaydı** (`/register`, `POST /api/register`) | Yeni kayıt olan mezun | Hoş geldin e-postası ve hesap açılış bilgilendirmesi |
| **Şifre Sıfırlama Talebi & Onayı** (`/forgot-password`, `/reset-password`, `POST /api/forgot-password`, `POST /api/reset-password`, `/settings/password`) | İlgili kullanıcı | Tek kullanımlık 30 dk geçerli sıfırlama bağlantısı + kodu ve şifre güncellendi güvenlik onayı |
| **İş İlanına Başvuru** (`/jobs/{id}/apply`, `POST /api/jobs/{id}/applications`) | Başvuran aday & ilan sahibi | Adaya başvuru alındı onayı; ilan sahibine yeni aday bildirimi |
| **Başvuru Durumu Güncellemesi** (`PATCH /api/applications/{id}/status`, `/applications/{id}/status`) | Başvuran aday | Statü değişikliği (`Reviewing`, `Interview`, `Accepted`, `Rejected`) bildirimi |
| **Admin Panel E-posta Testi** (`/admin#email-test`, `POST /admin/email/test`, `POST /api/email/test`) | Seçilen test alıcısı | Mailtrap Sandbox HTTP API canlı doğrulama testi |

* **Hata Toleransı (Fail-Safe / Non-Blocking İlkesi):**
  * E-posta gönderimi yardımcı bir çıkış servisidir; Mailtrap bağlantısı zaman aşımına uğrasa veya yapılandırılmamış olsa dahi ana iş akışı (kullanıcı kaydı, iş başvurusu kaydı, statü güncelleme) **kesintiye uğramamalı ve HTTP 500 döndürmemelidir**.
  * E-posta gönderim hataları yakalanarak `logs/error.logs` dosyasına ve uygulama loglarına kaydedilir.
* **Yapılandırma ve Gizli Bilgi Yönetimi (Configuration & Secrets):**
  * Mailtrap HTTP API erişim bilgileri (`Enabled`, `BaseUrl`, `InboxId`, `ApiToken`, `FromEmail`, `FromName`) **asla kaynak koda gömülmez**.
  * Tüm hassas ayarlar `.env` (şablon: [`.example.env`](./.example.env)) ve `appsettings.json` (`Mailtrap` bölümü) üzerinden okunur; yerel geliştirmede (`dotnet run`) [`DotEnvLoader`](./src/Presentation/Alumni.API/Common/DotEnvLoader.cs) `.env` dosyasını otomatik yükler.
  * Mailtrap Sandbox HTTP API uç noktası: `POST https://sandbox.api.mailtrap.io/api/send/{InboxId}` (`Authorization: Bearer <ApiToken>` — dokümantasyon: [api-docs.mailtrap.io](https://api-docs.mailtrap.io/)).
  * Örnek Mailtrap Sandbox HTTP API yapılandırma anahtarları:
    ```env
    Mailtrap__Enabled=true
    Mailtrap__BaseUrl=https://sandbox.api.mailtrap.io
    Mailtrap__InboxId=your_mailtrap_sandbox_id
    Mailtrap__ApiToken=your_mailtrap_api_token
    Mailtrap__FromEmail=noreply@alumni.edu.tr
    Mailtrap__FromName=Alumni Tracking System
    ```

### 3. AI Kariyer Asistanı (`Google Gemini REST API`)

İkinci dış servis (Out Service) olarak **[Google Gemini REST API](https://ai.google.dev/api)** (`gemini-3.5-flash-lite`) entegre edilmiştir.

* **Soyutlama:** `Alumni.Application/Interfaces/IAiAssistantService.cs` kontratı + `Alumni.Infrastructure/Services/GeminiAssistantService.cs` adaptörü.
* **API Çağrısı:** `POST https://generativelanguage.googleapis.com/v1beta/models/{Model}:generateContent` (`x-goog-api-key: <ApiKey>` başlığı ile).
* **Platform Bağlamı (Context Grounding):** `POST /api/assistant/chat` uç noktası, veritabanındaki güncel iş ilanlarını, aktif duyuruları ve oturum açmış kullanıcının mezun profilini (`AlumniProfile` — şifre/token hariç) `system_instruction` olarak Gemini'ye aktarır.
* **Kullanıcı Arayüzü & API:**
  * Web Sohbet Sayfası: `/assistant` (hazır soru çipleri ve çok turlu sohbet desteği)
  * Durum & Sohbet API: `GET /api/assistant/status`, `POST /api/assistant/chat`
* **Yapılandırma (`.env`):**
  ```env
  Gemini__Enabled=true
  Gemini__BaseUrl=https://generativelanguage.googleapis.com
  Gemini__Model=gemini-3.5-flash-lite
  Gemini__ApiKey=your_gemini_api_key
  ```

### 4. Diğer Dış Servisler için Genişleme Standardı
İlerleyen aşamalarda eklenecek tüm harici çıkış servisleri aynı mimari deseni izler:
* **Dosya / Özgeçmiş (CV) Depolama** (Local Disk / S3 / Azure Blob) → `Alumni.Application/Interfaces/IFileStorageService.cs` + `Alumni.Infrastructure` adaptörü.
* **Harici Bildirimler / Webhook'lar** → `Alumni.Application/Interfaces/INotificationService.cs` + `Alumni.Infrastructure` adaptörü.

---

## 🏗 Proje Dizin Yapısı ve Dağıtılmış MVC Mimarisi

Projemiz tek bir projeye sıkıştırılmış basit bir MVC (Model-View-Controller) mimarisi değildir. Kurumsal ihtiyaçlara cevap verebilmesi adına **Clean Architecture** standartlarına göre katmanlara ayrılmış bir MVC (**Distributed MVC**) modeli benimsemiştir. Geleneksel MVC bileşenleri, sorumlulukların ayrılığı (Separation of Concerns) prensibi gereği farklı katmanlara dağıtılmıştır.

```text
Alumni/
├── logs/
│   └── error.logs                   -> [GÜVENLİK & İZLEME] Kalıcı hata, 404 ve güvenlik kayıtları
├── src/
│   ├── Core/
│   │   ├── Alumni.Domain/           -> [MODEL] Ana iş varlıkları (Entities - User.cs, AlumniProfile.cs, JobPost.cs, Application.cs, Announcement.cs)
│   │   └── Alumni.Application/      -> [MODEL] DTOs, Validations, CRUD Servis Arayüzleri
│   ├── Infrastructure/
│   │   ├── Alumni.Infrastructure/   -> [ALTYAPI] Dış servisler (Out Services: Mailtrap e-posta & Google Gemini AI adaptörleri)
│   │   └── Alumni.Persistence/      -> [ALTYAPI] Veritabanı (PostgreSQL, DbContext, Migrations, Seed & Factories, CRUD Servisleri)
│   └── Presentation/
│       └── Alumni.API/
│           ├── Controllers/         -> [CONTROLLER] MVC ve REST API controller'ları (Auth, Account, Admin, Assistant, Email, User, JobPost, Application, Announcement)
│           ├── Middlewares/         -> [MIDDLEWARE] RequestLogging, 5xxGuardian, 404Guardian, Bouncer, AuthMiddleware
│           ├── Common/              -> [YARDIMCI] JwtTokenService, NavigationMenuBuilder, DotEnvLoader, ClaimsPrincipalExtensions, StaticHtmlPages, FileErrorLogger
│           ├── Views/               -> [VIEW] Razor View arayüzleri (Shared, Auth, Account, Admin, Assistant, User, JobPost, Application, Announcement)
│           ├── Program.cs           -> Boru hattı (Pipeline), DI, Middleware ve Rota kayıtları
│           └── Dockerfile           -> API Konteyner inşası
├── docker-compose.yml               -> Proje orkestrasyonu
├── DATA_DESIGN.md                   -> Veri modeli şartnamesi (Single Source of Truth)
├── brand.md                         -> Marka kimliği ve çekirdek renk paleti
├── design.md                        -> Tipografi, boşluk ve bileşen tasarım sistemi
└── README.md
```

- **Model (M):** Monolitik bir yapı yerine ikiye ayrılmıştır. `Alumni.Domain` veritabanı şemasını ve iş varlıklarını (Entity - `User.cs`, `AlumniProfile.cs`, `JobPost.cs`, `Announcement.cs`) tutarken, `Alumni.Application` veri transfer objelerini (DTO) ve CRUD servis arayüzlerini (`IUserService`, `IAnnouncementService`) yönetir. Veritabanı işlemleri `Alumni.Persistence` altındaki DbContext ve servisler üzerinden yürütülür.
- **View (V):** İki farklı sunum katmanından oluşur:
  1. **Razor HTML Views (`Views/`):** Sunucu taraflı (SSR) çalışan kullanıcı yönetim arayüzleri (`Views/User/`), duyuru arayüzleri (`Views/Announcement/`), iş ilanları (`Views/JobPost/`), başvurular (`Views/Application/`) ve genel hata arayüzü (`Views/Shared/NotFound.cshtml`).
  2. **API & Dokümantasyon Arayüzü:** JSON veri çıktıları ve `/api/swagger` (Scalar) arayüzü.
- **Controller (C):** `src/Presentation/Alumni.API/Controllers/` dizini altında hem MVC hem de API controller'ları ile yönetilir.

---

## 🛡️ HTTP Boru Hattı ve Middleware Mimarisi (The Bouncer & Guardians)

7. Hafta (Ders rehberindeki 9. Hafta konusu: *Middleware — the bouncer*) kapsamında sisteme uçtan uca koruma, loglama ve hata denetimi sağlayan katmanlı middleware mimarisi kazandırılmıştır. İstekler controller'a varmadan önce ve yanıtlarken şu sırayla boru hattından (pipeline) geçer:

```mermaid
flowchart LR
    A["HTTP İsteği"] --> B["1. RequestLoggingMiddleware"]
    B --> C["2. ServerErrorGuardianMiddleware (5xx)"]
    C --> D["3. NotFoundGuardianMiddleware (404)"]
    D --> E["4. BouncerMiddleware (Auth/Header)"]
    E --> F["Controllers & Endpoints"]
    F --> E
    E --> D
    D --> C
    C --> B
    B --> G["HTTP Yanıtı"]
```

1. **`RequestLoggingMiddleware` (Giriş/Çıkış Zaman Sayacı & Terminal Logger):**
   - Her gelen isteğin başlama ve bitiş anını `Stopwatch` ile milisaniye cinsinden ölçer.
   - Terminale anlık şu formatta ham log düşer:  
     `time method route response type duration` (Örn: `10:20:30 POST /users 201 18ms`).
2. **`ServerErrorGuardianMiddleware` (5xx Hata Koruyucusu):**
   - Boru hattında yakalanmayan tüm beklenmeyen istisnaları (`Unhandled Exceptions`) ve 500-599 arası sunucu hatalarını yakalar.
   - Hassas stack trace sızıntısını önler; istemciye gerekçeli (`reason`) standart JSON döner.
   - Hatanın tam detaylarını ve StackTrace dökümünü `logs/error.logs` dosyasına kaydeder.
   - Kolay test için `GET /api/test-500` simülasyon rotası mevcuttur.
3. **`NotFoundGuardianMiddleware` (404 Rota & Kaynak Koruyucusu):**
   - Sistemde bulunamayan tüm rota veya kayıt hatalarında devreye girer.
   - Hatanın sebebini (`reason`) dinamik üretir (Tanımsız rota veya veri bulunamadı).
   - **Akıllı Yönlendirme (Redirect Invalid Request):** Eğer istek bir tarayıcıdan (`text/html`) geliyorsa istemciyi otomatik olarak `/404` genel hata sayfasına yönlendirir (`HTTP 302 Redirect`). API isteklerinde ise yapılandırılmış JSON döner.
   - 404 uyarılarını `logs/error.logs` dosyasına kalıcı olarak işler.
4. **`BouncerMiddleware` (The Bouncer / Kapıdaki Güvenlik Fedaisi):**
   - Korumalı API rotalarına yönelik veri değiştirme işlemlerini (`POST`, `PUT`, `PATCH`, `DELETE`) denetler.
   - Geçerli bir güvenlik başlığı (`X-Api-Key`) taşımayan yetkisiz istekleri controller'a sokmadan doğrudan kapıdan çevirir (`HTTP 401 Unauthorized / Short-circuit`). Postman ve otomatik testlerin kesintiye uğramaması adına `appsettings.json` içinde varsayılan olarak kapalıdır (`Enabled: false`), istendiğinde aktif edilebilir.
5. **`FileErrorLogger` & `logs/error.logs` (Kalıcı Dosya Kaydı):**
   - Eşzamanlı (concurrent) isteklerde dosya çakışmasını önlemek adına `SemaphoreSlim` ile thread-safe tasarlanmıştır.
   - Tüm 5xx hatalarını, 404 uyarılarını ve güvenlik ihlallerini tarih/saat, IP, metot, rota ve gerekçesiyle saklar.

---

## Auth

9. Hafta (*ID Cards: Who Are You, and What May You Do*) kapsamında sisteme uçtan uca **BCrypt şifre güvenliği**, **JWT tabanlı kimlik doğrulama**, **merkezi RBAC `AuthMiddleware`**, **Admin Paneli**, **rol tabanlı dinamik navigasyon** ve **kullanıcıya özel sayfalar** (`/profile`, `/settings`) kazandırılmıştır.

> **Temel Prensip:** *"The rule is written once · the button is not the rule."*  
> Menü veya buton gizlemek yalnızca arayüz kolaylığıdır; tüm rol ve sahiplik kuralları sunucu tarafında tek merkezden (`AuthMiddleware` + controller/service denetimleri) zorunlu olarak uygulanır.

### 1. Roller ve Yetki Matrisi (*Who May Do What*)

Sistemde 3 temel aktör bulunur: **`guest`** (oturumsuz ziyaretçi), **`Alumni` / `graduate`** (varsayılan kayıtlı mezun) ve **`Admin`** (sistem yöneticisi).

| Eylem (Action) | `guest` | `Alumni` (`graduate`) | `Admin` | Açıklama |
| :--- | :---: | :---: | :---: | :--- |
| **see job postings** *(İş ilanlarını görüntüleme)* | **yes** | **yes** | **yes** | `GET /api/jobs*`, `GET /jobs*` |
| **see users** *(Kullanıcıları görüntüleme)* | **no** | **yes** | **yes** | `GET /api/users*`, `GET /users*` (`passwordHash` asla dönmez) |
| **sign up** *(Kayıt olma)* | **yes** | **no** | **yes** | `POST /api/register`, `/register` (herkese açık kayıtta rol daima `Alumni`) |
| **change a profile** *(Profil güncelleme)* | **no** | **own** | **yes** | `PUT/PATCH /api/users/{id}`, `/profile`, `/settings` |
| **delete a user** *(Kullanıcı silme)* | **no** | **no** | **yes** | `DELETE /api/users/{id}`, `/admin/users/{id}/delete` (`Restrict` kuralı) |
| **post a job** *(İş ilanı yayınlama)* | **no** | **own** | **yes** | `POST /api/users/{id}/jobs`, `POST /jobs/create` |
| **apply to a job** *(İş ilanına başvurma)* | **no** | **self** | **no** | `POST /api/jobs/{id}/applications` (gövdedeki `userId` yok sayılır) |
| **admin panel** *(Yönetim paneli)* | **no** | **no** | **yes** | `/admin`, `/api/admin/overview`, `PATCH /api/admin/users/{id}/role` |
| **personal pages** *(Profilim & Ayarlar)* | **no** | **self** | **self** | `/profile`, `/settings` |

### 2. Şifre Güvenliği (*Passwords Nobody Can Read*)
* Şifreler **`BCrypt.Net-Next`** (`workFactor: 12`) ile her kullanıcı için benzersiz tuz (`salt`) üretilerek `users.password_hash` sütununda saklanır (`AddPasswordHashToUsers` migration'ı).
* Aynı şifreyi kullanan iki kullanıcı veritabanında tamamen farklı BCrypt özetlerine sahiptir; girişte doğrulama daima `BCrypt.Verify` ile yapılır (asla `==` kullanılmaz).
* `User.PasswordHash` alanı `[JsonIgnore]` ve `UserResponseDto` ile izole edilmiştir; `GET /api/users` veya herhangi bir API yanıtında **asla** dışarıya döndürülmez.

### 3. JWT Kimlik Kartı, Giriş ve Çıkış Akışı
* **Kayıt (`POST /api/register` & `GET/POST /register`):** Ad, soyad, e-posta, şifre ve isteğe bağlı mezun profil bilgileriyle hesap açar (`201 Created`; mükerrer e-posta `409 Conflict`). İstemci `"role": "Admin"` gönderse dahi açık kayıtta rol her zaman **`Alumni`** olarak kilitlenir.
* **Giriş (`POST /api/login` & `GET/POST /login`):**
  * `{ "email", "password" }` doğrulandığında HS256 imzalı JWT üretir: `200 OK { "token": "eyJhbGci..." }`.
  * JWT payload'ı gizli bilgi (şifre/hash) içermez; yalnızca `sub`, `id`, `name`, `email`, `role` claim'lerini taşır.
  * Bilinmeyen e-posta ve hatalı şifre için aynı yanıt döner: **`401 Unauthorized { "error": "invalid email or password" }`**.
  * Tarayıcı girişinde aynı JWT, `HttpOnly` + `SameSite=Lax` özellikli `alumni_auth_token` çerezine yazılır.
* **Aktif Kimlik (`GET /api/me`):** `Authorization: Bearer <token>` başlığıyla (veya tarayıcı çereziyle) `200 OK { "id", "name", "role" }` döner.
* **Çıkış (`POST /api/logout` & `GET/POST /logout`):** Oturum çerezini siler ve tarayıcıyı `/login?loggedOut=true` sayfasına yönlendirir.

### 4. Merkezi `AuthMiddleware` ve `401` / `403` Ayrımı
[`AuthMiddleware`](./src/Presentation/Alumni.API/Middlewares/AuthMiddleware.cs), `UseAuthentication()` sonrasında ve MVC/API model doğrulamasından **önce** çalışır:
* **Card Before Validation:** Korumalı bir uç noktaya tokensız ve boş gövdeyle (`{}`) istek atıldığında `400 Bad Request` değil **`401 Unauthorized`** döner.
* **`401 Unauthorized`** (`{ "error": "login required" }`) — *"I do not know who you are"*: Kart eksik, geçersiz veya süresi dolmuş (tarayıcı sayfalarında `/login?returnUrl=...` yönlendirmesi yapar).
* **`403 Forbidden`** (`{ "error": "not allowed" }`) — *"I know who you are, and the answer is no"*: Geçerli kart var ancak rol veya sahiplik (`own` / `self`) yetersiz (ör. mezun kullanıcının başkasının adına ilan açması, kullanıcı silmeye çalışması, `/admin` paneline erişmesi veya `Admin`'in ilana başvurması).
* **Sahiplik (`Yours, Not Someone Else's`):** `POST /api/jobs/{id}/applications` isteğinde gövdede farklı bir `"userId"` gönderilse bile yok sayılır; başvuran daima JWT'deki oturum açmış kullanıcıdır.

### 5. Dinamik Navigasyon, Admin Paneli ve Kullanıcıya Özel Sayfalar
* **Rol Tabanlı Dinamik Navigasyon ([`NavigationMenuBuilder.cs`](./src/Presentation/Alumni.API/Common/NavigationMenuBuilder.cs)):** Masaüstü, mobil ve footer menüleri kullanıcının rolüne göre dinamik üretilir (`Guest` yalnızca herkese açık sayfaları ve Giriş/Kayıt butonlarını; `Alumni` Mezunlar, Başvurularım, Profilim ve Ayarlar'ı; `Admin` ek olarak altın vurgulu **Admin Panel** sekmesini görür).
* **Admin Paneli (`/admin` & `/api/admin/*`):** Yalnızca `Admin` rolüne açıktır. KPI özet kartlarıyla kullanıcı ekleme/silme, rol atama (`Alumni` ↔ `Admin`), iş ilanı ekleme/silme, başvuru statüsü güncelleme ve duyuru yönetimi sunar.
* **Kullanıcıya Özel Sayfalar (`/profile` & `/settings`):** Oturum açmış kullanıcının kendi akademik/kariyer profilini (`AlumniProfile`), yayınladığı ilanları, iş başvurularını, temel hesap bilgilerini (JWT çerezini otomatik yenileyerek) ve BCrypt şifresini yönettiği kişisel sayfalardır.

### 6. Postman ve Yerel Test Bilgileri
* **Hazır Seed Hesapları (Varsayılan şifre: `secret123`):**
  * **Admin:** `admin@alumni.edu.tr` / `secret123`
  * **Mezun (Alumni):** `ahmet.yilmaz@example.com` / `secret123`
* **Postman Authorization Başlığı:** `POST /api/login` yanıtından alınan token'ı korumalı isteklerde `Authorization: Bearer {{token}}` olarak ekleyin.
* **Kendi Hesabına Veritabanından Admin Atama:**
  ```bash
  docker exec -it alumni-db psql -U postgres -d alumnidb -c "UPDATE users SET role = 'Admin' WHERE email = 'kullanici@example.com';"
  ```
  *(Rol güncellemesinin JWT kartına yansıması için çıkış yapıp yeniden giriş yapın.)*

---

## 📊 Veritabanı ve Veri Tasarımı (Data Design)

Mezun Takip Sistemi'nin ilişkisel veri mimarisi, PostgreSQL 16 veritabanı motoru ve Entity Framework Core ORM altyapısı temel alınarak modellenmiştir. Sistemdeki tüm tablolar, varlık modelleri (Entities), kardinaliteler, kısıtlamalar, indeksler ve silme davranışları [DATA_DESIGN.md](./DATA_DESIGN.md) dokümanında detaylandırılmıştır.

> 🤖 **AI / Antigravity Assistant Directive (Data Single Source of Truth):**
> All entity models, DTOs, migrations, and database schema modifications MUST strictly reference and adhere to [DATA_DESIGN.md](./DATA_DESIGN.md). Whenever a database table, entity, property, or relationship is added, updated, or deleted in the codebase, the AI assistant MUST keep `DATA_DESIGN.md` synchronized and updated as the single source of truth.

---

## 🎨 Marka Kimliği ve Tasarım Sistemi (Brand & Design)

Platformun görsel dili, kurumsal renk paleti ve arayüz standartları aşağıdaki temel dokümanlar üzerinden yönetilir:

* **Marka Kimliği ve Renk Paleti:** [brand.md](./brand.md) — Akademik Lacivert (`#1E3A8A`), Altın (`#D97706`), Kırık Beyaz (`#F8FAFC`) ve Koyu Arduvaz (`#1E293B`) çekirdek paletini ve marka konumlandırmasını tanımlar.
* **Tasarım Sistemi ve Bileşen Kuralları:** [design.md](./design.md) — `brand.md` paletiyle uyumlu tipografi (`Plus Jakarta Sans` & `Inter`), 4px tabanlı boşluk ölçeği, kart/buton/navigasyon kuralları, gölge hiyerarşisi ve duyarlı davranış standartlarını içerir.

> 🎨 **AI / Antigravity Assistant Directive (UI & Design Single Source of Truth):**
> All web pages, Razor views, HTML templates, and UI components MUST strictly adhere to the brand palette in [brand.md](./brand.md) and the typography, spacing, layout, and component specifications in [design.md](./design.md).

---

## 🌐 Dokümantasyon / API Uç Noktaları

* **API Swagger / OpenAPI dokümantasyonuna `/api/swagger` üzerinden erişilebilir.**
* **Dinamik Dokümantasyon İlkesi:** Projeye eklenen tüm API rotaları, `EndpointsApiExplorer` ve Swagger altyapısı sayesinde herhangi bir manuel müdahaleye gerek kalmadan `/api/swagger` arayüzüne otomatik olarak yansıtılmaktadır.

Sistemde halihazırda çalışan HTTP uç noktaları:
| HTTP Metodu | Uç Nokta (Route) | Açıklama |
|---|---|---|
| `GET` | `/` | Web Vitrini / Ana Sayfa Prototipi |
| `GET` | `/about` | Platform Misyonu ve Hakkında Sayfası |
| `GET` | `/404` | Genel 404 Sayfa Arayüzü (HTML & Razor View) |
| `GET` | `/hello` | Temel Çalışma Doğrulama Testi |
| `GET` | `/hello/{name}` | Dinamik Route Parametresi Testi |
| `GET` | `/sum/{n1}/{n2}` | Sayısal Hesaplama ve Parametre Doğrulama Testi |
| `GET` | `/api/health` | API Sağlık Durumu |
| `GET` | `/api/test-500` | 5xx Guardian Middleware Test Uç Noktası (Simüle İstisna) |
| `GET/POST` | `/register` | Mezun Kayıt Sayfası ve Formu (MVC Razor View — `Guest` & `Admin`) |
| `GET/POST` | `/login` | Giriş Sayfası ve HttpOnly JWT Oturum Başlatma (MVC Razor View) |
| `GET/POST` | `/forgot-password` | Şifremi Unuttum Sayfası — Mailtrap Tek Kullanımlık Sıfırlama E-postası (MVC) |
| `GET/POST` | `/reset-password` | Şifre Sıfırlama Sayfası — Token Doğrulama & BCrypt Güncelleme (MVC) |
| `GET/POST` | `/logout` | Oturumu Kapatma ve Çerez Temizleme |
| `GET/POST` | `/profile` | Kişisel Profil Sayfası (`AlumniProfile`, İlanlarım, Başvurularım) |
| `GET` | `/settings` | Kişisel Hesap Ayarları Sayfası (Bilgi & Şifre Değiştirme) |
| `POST` | `/settings/account` | Kendi Ad, Soyad ve E-posta Güncelleme (JWT Yenilemeli) |
| `POST` | `/settings/password` | Mevcut Şifre Doğrulamalı BCrypt Şifre Değiştirme |
| `GET` | `/admin` | Admin Paneli Dashboard (Yalnızca `Admin` — `Alumni` için `403`) |
| `POST` | `/admin/*` | Admin Veri Yönetimi (Kullanıcı/Rol, İlan, Başvuru, Duyuru) |
| `POST` | `/admin/email/test` | Admin Paneli Mailtrap Test E-postası Gönderimi (Yalnızca `Admin`) |
| `POST` | `/api/register` | Yeni Mezun Kaydı + Hoş Geldin E-postası (JSON API — `201 Created`, rol daima `Alumni`) |
| `POST` | `/api/login` | JWT Kimlik Kartı Alma (`200 { token }` / `401 invalid email or password`) |
| `POST` | `/api/forgot-password` | Şifre Sıfırlama Talebi & Mailtrap Sıfırlama E-postası (JSON API) |
| `POST` | `/api/reset-password` | Token Doğrulamalı Şifre Sıfırlama & Onay E-postası (JSON API) |
| `POST` | `/api/logout` | API Oturum Çerezi Temizleme (`200 { message }`) |
| `GET` | `/api/me` | Aktif JWT Kimlik Bilgisi (`200 { id, name, role }` / `401`) |
| `GET` | `/api/admin/overview` | Admin Sistem Özeti & İstatistikler (Yalnızca `Admin`) |
| `PATCH` | `/api/admin/users/{id}/role` | Kullanıcı Rolü Atama (`Alumni` / `Admin` — Yalnızca `Admin`) |
| `GET` | `/api/email/status` | Mailtrap HTTP API Yapılandırma Durumu (Yalnızca `Admin` — Token gizli) |
| `POST` | `/api/email/test` | Mailtrap Sandbox API Test E-postası Gönderimi (Yalnızca `Admin`) |
| `GET` | `/assistant` | AI Kariyer & Mezun Asistanı Sohbet Sayfası (MVC Razor View — Gemini) |
| `GET` | `/api/assistant/status` | Google Gemini REST API Yapılandırma Durumu (API Key gizli) |
| `POST` | `/api/assistant/chat` | Platform Verileriyle Zenginleştirilmiş Gemini AI Sohbeti (JSON API) |
| `GET` | `/users` | Kullanıcı Listeleme ve Ekleme Formu (MVC Razor View) |
| `POST` | `/users` | Yeni Kullanıcı Ekleme (MVC Form POST) |
| `GET` | `/users/details/{id}` | Kullanıcı Detay Görüntüleme (MVC View) |
| `GET` | `/users/edit/{id}` | Kullanıcı Düzenleme Formu (MVC View) |
| `POST` | `/users/edit/{id}` | Kullanıcı Bilgilerini Güncelleme (MVC Form POST) |
| `POST` | `/users/delete/{id}` | Kullanıcı Kaydını Silme (MVC Form POST) |
| `GET` | `/announcements` | Duyuru Listeleme ve Ekleme Formu (MVC Razor View) |
| `POST` | `/announcements` | Yeni Duyuru Ekleme (MVC Form POST) |
| `GET` | `/announcements/details/{id}` | Duyuru Detay Görüntüleme (MVC View) |
| `GET` | `/announcements/edit/{id}` | Duyuru Düzenleme Formu (MVC View) |
| `POST` | `/announcements/edit/{id}` | Duyuru Güncelleme (MVC Form POST) |
| `POST` | `/announcements/delete/{id}` | Duyuru Silme (MVC Form POST) |
| `GET` | `/jobs` | İş ve Staj İlanları Listeleme & Ekleme Formu (MVC Razor View) |
| `POST` | `/jobs/create` | Yeni İş İlanı Ekleme (MVC Form POST) |
| `GET` | `/jobs/details/{id}` | İlan Detayı, Başvuru Formu ve Başvuranlar Listesi (MVC View) |
| `POST` | `/jobs/{id}/apply` | İlana Başvuru Yapma (MVC Form POST) |
| `POST` | `/jobs/delete/{id}` | İş İlanı Silme (Cascade - MVC Form POST) |
| `GET` | `/applications` | Tüm Başvuruları Listeleme & Durum Yönetimi (MVC Razor View) |
| `POST` | `/applications/create` | Doğrudan Başvuru Ekleme (MVC Form POST) |
| `POST` | `/applications/{id}/status` | Başvuru Statüsü Güncelleme (MVC Form POST) |
| `POST` | `/applications/delete/{id}` | Başvuru İptal Etme / Silme (MVC Form POST) |
| `GET` | `/api/users` | Tüm Kullanıcıları Listeleme (JSON API) |
| `GET` | `/api/users/{id}` | ID'ye Göre Tekil Kullanıcı & İlanları (Include / LEFT JOIN - JSON API) |
| `POST` | `/api/users` | Yeni Kullanıcı Ekleme (JSON API) |
| `PUT` | `/api/users/{id}` | Kullanıcı Tam Güncelleme (JSON API) |
| `PATCH`| `/api/users/{id}` | Kullanıcı Kısmi Güncelleme (JSON API) |
| `DELETE`| `/api/users/{id}`| Kullanıcı Silme (Restrict Kuralı - Aktif ilanı varsa 409 Conflict) |
| `POST` | `/api/users/{id}/jobs` | Kullanıcı Adına İlan Açma (Nested Route - JSON API) |
| `GET` | `/api/users/{id}/jobs` | Kullanıcının Açtığı İlanları Listeleme (Nested Route - JSON API) |
| `GET` | `/api/users/{id}/applications` | Kullanıcının Başvurduğu İlanları Listeleme (Nested Route - JSON API) |
| `GET` | `/api/jobs` | Tüm İş İlanlarını Listeleme (JSON API) |
| `GET` | `/api/jobs/{id}` | Tekil İş İlanı Detayı (JSON API) |
| `DELETE`| `/api/jobs/{id}` | İş İlanı Silme (Cascade Delete - JSON API) |
| `POST` | `/api/jobs/{id}/applications` | İlana Başvuru Yapma (Unique Pair / Nested Route - JSON API) |
| `GET` | `/api/jobs/{id}/applications` | Bir İlana Başvuran Adayların Listesi (Nested Route - JSON API) |
| `GET` | `/api/applications` | Tüm Başvuruları Listeleme (JSON API) |
| `GET` | `/api/applications/{id}` | Tekil Başvuru Detayı (JSON API) |
| `POST` | `/api/applications` | Doğrudan Başvuru Kaydı (JSON API) |
| `PATCH`| `/api/applications/{id}/status` | Başvuru Durumunu Güncelleme (JSON API) |
| `DELETE`| `/api/applications/{id}` | Başvuru İptal Etme / Silme (JSON API) |
| `GET` | `/api/announcements` | Tüm Duyuruları Listeleme (JSON API) |
| `GET` | `/api/announcements/{id}` | ID'ye Göre Tekil Duyuru Getirme (JSON API) |
| `POST` | `/api/announcements` | Yeni Duyuru Ekleme (JSON API) |
| `PUT` | `/api/announcements/{id}` | Duyuru Tam Güncelleme (JSON API) |
| `PATCH`| `/api/announcements/{id}` | Duyuru Kısmi Güncelleme (JSON API) |
| `DELETE`| `/api/announcements/{id}` | Duyuru Silme (JSON API) |

---

## 🚀 Kurulum ve Başlangıç

### 1. Ortam Değişkenleri (Environment Variables)
Proje kök dizinindeki şablon dosyayı kopyalayarak `.env` dosyasını oluşturun (`.env` hassas verileri korumak adına `.gitignore` ile korunmaktadır):
```bash
# Linux / macOS:
cp .example.env .env

# Windows PowerShell:
Copy-Item .example.env .env
```

### 2. Yerel Ortamda Çalıştırma (.NET CLI)
1. API projesinin dizinine gidin:
   `cd src/Presentation/Alumni.API`
2. Uygulamayı başlatın (Migration ve seed verileri otomatik uygulanır):
   `dotnet run`

### 3. Docker Compose ile Çalıştırma
Veritabanı (PostgreSQL 16) ve adlandırılmış kalıcı volume (`postgres_data`) ile sistemi tek komutla ayağa kaldırmak için kök dizinde çalıştırın:
```bash
docker compose up -d
```
> **Volume Yönetimi:**
> * `docker compose down`: Konteynerleri durdurur, veriler adlandırılmış volume (`postgres_data`) içinde korunur.
> * `docker compose down -v`: Volume dahil tüm tabloları ve verileri sıfırlar.

---

## 📅 Geliştirme Süreci (Changelog)
### Hafta 1: Altyapı ve Planlama
* Proje vizyonu, teknoloji tercihleri (C# & PostgreSQL) ve zayıf yön/kısıt analizleri belirlendi.
* Clean Architecture katmanlı proje iskeleti kuruldu ve mimari altyapı dokümante edildi.
### Hafta 2: Minimal API ve Temel Yönlendirmeler
* Minimal API altyapısı üzerinde temel HTTP GET yönlendirmeleri yapılandırıldı.
* Dinamik route parametresi alımı (`/hello/{name}`) ve hesaplama mekanizması (`/sum/{n1}/{n2}`) geliştirildi.
* Sistemin erken aşama vitrinini sunan **Ana Sayfa (`/`)** ve **Hakkında (`/about`)** arayüzleri yayına alındı.
### Hafta 03: In-Memory User CRUD ve API Dokümantasyonu
* In-memory User CRUD mimarisi kuruldu (GET, POST, PUT, PATCH, DELETE `/api/users` rotaları).
* PUT (tam güncelleme) ile PATCH (kısmi güncelleme) uç noktaları standartlara uygun ayrıldı.
* Sistem sağlık kontrolü için `GET /api/health` uç noktası eklendi.
* API dokümantasyonu Scalar ile `/api/swagger` adresinde yapılandırıldı.
* API isteklerinin testi için Postman çalışma alanı ve koleksiyonu projeye dahil edildi.
### Hafta 04: MVC Mimarisi, İkili Controller Yapısı ve Razor Views
* **Dağıtılmış MVC (Distributed MVC) Mimarisi:** Clean Architecture katmanları MVC sorumluluklarıyla eşleştirildi ve dokümante edildi.
* **Veritabanı Bağımsız User Modeli ve In-Memory CRUD:** `User` varlığı ile `UserStore` veri havuzu üzerinde thread-safe `GetAll`, `GetById`, `Add`, `Update`, `Patch`, `Delete` operasyonları kuruldu.
* **İkili Controller Mimarisi:**
  * `UserController`: `/users` rotası üzerinden Razor View sayfalarını ve form işlemlerini yöneten MVC controller'ı.
  * `ApiUserController`: `/api/users` rotası üzerinden JSON tabanlı RESTful CRUD işlemlerini yürüten API controller'ı.
* **Razor View Katmanı (`Views/User`):**
  * `Index.cshtml`: Kayıtlı kullanıcıların listesi ve yeni kullanıcı ekleme formu (`GET /users`, `POST /users`).
  * `Details.cshtml`: Seçilen kullanıcının ayrıntılarını görüntüleme sayfası (`GET /users/details/{id}`).
  * `Edit.cshtml`: Kullanıcı bilgilerini güncelleme formu (`GET /users/edit/{id}`, `POST /users/edit/{id}`).
  * Kullanıcı silme iş akışı (`POST /users/delete/{id}`).
* **Hafta 04 Ödevi (Announcement Modülü):**
  * `Announcement` varlığı oluşturuldu (`Title`, `Content`, `Author`, `CreatedAt`, `IsActive`).
  * Yönetim için `IAnnouncementService` interface'i ve in-memory `AnnouncementService` tanımlandı (veritabanı henüz bağlanmadı).
  * `AnnouncementController` (MVC - `/announcements`) ve `ApiAnnouncementController` (API - `/api/announcements`) controller'ları kuruldu.
  * `Views/Announcement` altında `Index.cshtml`, `Details.cshtml`, `Edit.cshtml` sayfaları ile tam CRUD arayüzü sağlandı.
  * Scalar/OpenAPI dokümantasyonuna "Announcements" grubu eklendi.
### Hafta 05: Database & ORM — Veri Tasarımı ve Migrations
* PostgreSQL 16 (`docker-compose` persistent volume: `postgres_data`) ve Entity Framework Core uyumlu veri mimarisi şartnamesi hazırlandı.
* `Users`, `AlumniProfiles` (1-to-1) ve `JobPosts` (1-to-N) varlık modelleri, ilişkileri, kısıtları ve silme davranışları (Cascade / Set Null) [DATA_DESIGN.md](./DATA_DESIGN.md) dosyasında eksiksiz dokümante edildi.
* Antigravity AI asistanı için veri modelini tek ve bağlayıcı kaynak (Single Source of Truth) kabul eden kural direktifi README.md ve DATA_DESIGN.md içerisine entegre edildi.
* Güvenli ortam değişkenleri yönetimi için `.example.env` şablonu oluşturuldu; yerel geliştirme için `.env` dosyası hazırlanarak `.gitignore` ile korumaya alındı ve `docker-compose.yml` entegrasyonu sağlandı.
* EF Core Code-First altyapısı `Alumni.Persistence` katmanında kuruldu; `InitialDataDesign` migration'ı oluşturularak PostgreSQL veritabanına uygulandı (`users`, `alumni_profiles`, `job_posts` ve `announcements` tabloları üretildi).
* Varlık oluşturma süreçlerini standardize eden **Factory sınıfları** (`UserFactory`, `AlumniProfileFactory`, `JobPostFactory`, `AnnouncementFactory`) ve ilk açılışta veritabanını otomatik tohumlayan **Idempotent DatabaseSeeder** mimarisi entegre edildi.
* CRUD servis arayüzleri (`IUserService`, `IAnnouncementService`) üzerinden in-memory yapılardan PostgreSQL veritabanı destekli servislere (`UserService`, `AnnouncementService`) geçiş yapıldı; MVC (`UserController`, `AnnouncementController`) ve REST API (`ApiUserController`, `ApiAnnouncementController`) controller'ları Dependency Injection ile veritabanına bağlandı.
### Hafta 06: İlişkisel Veri, İleri Seviye Yönlendirme (Nested Routes) ve İş İlanları & Başvurular UI (Ödev)
* **İlişkisel Veri Mimarisi ve Join Table:**
  * [DATA_DESIGN.md](./DATA_DESIGN.md) şartnamesi `job_posts` (1-to-N) ve `applications` (kullanıcılar ile ilanlar arasında Many-to-Many çözümleyici ara tablo) modelleriyle güncellendi.
  * **Tekil Çift Kuralı (Unique Pair):** `applications` tablosunda `UNIQUE (user_id, job_post_id)` kısıtı kurularak aynı kullanıcının bir ilana yalnızca bir kez başvurabilmesi sağlandı (`409 Conflict`).
  * **Silme Kuralı Kararı (Delete Rule):** İlanı olan kullanıcıların doğrudan silinmesini engelleyen ve veri bütünlüğünü koruyan **`Restrict`** kuralı seçildi (kullanıcı silinmek istendiğinde `409 Conflict` döner). İlan silindiğinde ise bağlı başvurular `Cascade` ile temizlenir.
* **Yeni Migration:**
  * Eski migration dosyalarına dokunulmadan `20261021063930_AddApplicationsAndJobPostingRelations.cs` migration dosyası üretildi.
* **Model, Fabrika ve Sıralı Tohumlama (Seed):**
  * `Application` domain varlığı, Fluent API konfigürasyonu, `JobPostFactory` ve `ApplicationFactory` sınıfları oluşturuldu.
  * Tabloları ters bağımlılık sırasıyla (`applications` → `job_posts` → `alumni_profiles` → `users` → `announcements`) temizleyip PostgreSQL kimlik sayaçlarını sıfırlayan (`RESTART IDENTITY CASCADE`) ve çifte çalıştırmayı (`run twice`) destekleyen `DatabaseSeeder.ResetAndSeedAsync` altyapısı geliştirildi.
* **Gelişmiş ve İç İçe Yönlendirmeler (Advanced & Nested Routes):**
  * `POST /api/users/{id}/jobs`: İlan sahibinin ID'si URL parametresinden alınır; kullanıcı yoksa 404, başarılıysa 201 Created döner.
  * `GET /api/users/{id}/jobs`: Kullanıcının açtığı iş ilanlarını listeler (Nested route).
  * `GET /api/users/{id}`: `Include(u => u.JobPosts)` ile Eager Loading yapılarak kullanıcı detayı ve açtığı ilanlar (`jobs: [...]`) tek yanıtta (`LEFT JOIN` mantığıyla) döner.
  * `POST /api/jobs/{id}/applications`: İlana başvuru oluşturur (`201 Created`, mükerrer başvuruda `409 Conflict`, kayıt yoksa `404 Not Found`).
  * `GET /api/jobs/{id}/applications`: Bir ilana başvuran tüm adayların listesi (`ApplicantDto`).
  * `GET /api/users/{id}/applications`: Kullanıcının başvurduğu tüm iş ilanlarının listesi (`UserApplicationDto`).
  * Doğrudan `/api/jobs` ve `/api/applications` CRUD rotaları tamamlandı.
* **Hafta 06 Ödevi ("Prepare basic UIs for job posting and applications"):**
  * **İş İlanları Yönetimi Arayüzü (`/jobs`):** `JobPostController` ve `Views/JobPost/Index.cshtml`, `Views/JobPost/Details.cshtml` sayfaları geliştirildi. İlanları listeleme, ilan oluşturma formu, ilan detayı ve o ilana başvuran adayların listesi sağlandı.
  * **İş Başvuruları Yönetimi Arayüzü (`/applications`):** `ApplicationController` ve `Views/Application/Index.cshtml` geliştirildi. Tüm başvuruların statüleriyle (Applied, Reviewing, Interview, Accepted, Rejected) görüntülenmesi, durum güncelleme ve başvuru iptal formu sunuldu.
  * **Kullanıcı Detay Sayfası (`/users/details/{id}`):** Sayfa güncellenerek seçilen kullanıcının yayınladığı tüm iş ilanları (`Model.JobPosts`) listelendi (Ders notları Madde 8 şartı).
  * Ana sayfa (`/`) başlığına modüller arası hızlı geçiş sağlayan gezinme çubuğu (Navigation bar) eklendi.
### Hafta 07 (Ders Rehberi 9. Hafta: Middleware — The Bouncer, Hata Koruyucuları ve Dosya Loglama)
* **Postman ile Sınır Durum ve Geçersiz İsteklerin Sınanması:**
  - Güvenlik ve hata middleware'leri devreye alınmadan önce Postman çalışma alanında var olmayan rotalar (`/api/users/9999`), hatalı veri yükleri ve geçersiz metotlar test edilerek sistemin ham yanıt davranışları analiz edildi.
* **`DATA_DESIGN.md` ve C# Kodlarında `JobPosting` Kural Güncellemesi:**
  - `JobPosting` şartnamesi güncellendi: `title` zorunlu ve en fazla 120 karakter, `company` zorunlu, `city` opsiyonel (maks. 100 karakter), `description` opsiyonel olarak belirlendi.
  - `JobPost` domain entity'si, `CreateJobPostRequest` DTO'su, `IJobPostService` / `JobPostService` ve Fluent API (`JobPostConfiguration`) tanımları güncel kurallarla tam senkronize edildi.
* **Logger Middleware (Giriş/Çıkış Zaman Sayacı & Terminal Logger):**
  - Gelen her HTTP isteğini `Stopwatch` ile milisaniye hassasiyetinde ölçen [`RequestLoggingMiddleware`](./src/Presentation/Alumni.API/Middlewares/RequestLoggingMiddleware.cs) geliştirildi.
  - İstenen formatta terminale anlık ham çıktı yazdırıldı:  
    `time method route response type duration` (Örn: `10:20:30 POST /users 201 18ms`).
* **404 Guardian Middleware ("return 404 errors with a reason"):**
  - Tanımsız rotalar veya veri tabanında bulunamayan kayıtlar için hatanın gerekçesini (`reason`) dinamik olarak üreten [`NotFoundGuardianMiddleware`](./src/Presentation/Alumni.API/Middlewares/NotFoundGuardianMiddleware.cs) yazıldı.
* **5xx Guardian Middleware ("return 500/5xx errors with a reason"):**
  - Uygulama içinde fırlatılan yakalanmamış tüm istisnaları (`Unhandled Exceptions`) ve 5xx durum kodlarını yakalayan [`ServerErrorGuardianMiddleware`](./src/Presentation/Alumni.API/Middlewares/ServerErrorGuardianMiddleware.cs) geliştirildi.
  - Hassas stack trace sızıntısını engelleyerek kullanıcıya gerekçeli (`reason`) standart JSON hata gövdesi dönmesi sağlandı. Test için `GET /api/test-500` simülasyon rotası eklendi.
* **Kalıcı Dosya Loglama Altyapısı (`logs/error.logs`):**
  - Eşzamanlı (concurrent) isteklerde işletim sistemi dosya kilitlenme (`IOException`) hatasını önlemek için `SemaphoreSlim` tabanlı thread-safe ve asenkron [`FileErrorLogger`](./src/Presentation/Alumni.API/Common/FileErrorLogger.cs) servisi yazıldı.
  - Tüm 5xx hataları, 404 uyarıları ve 401 yetki engellemeleri [`logs/error.logs`](./logs/error.logs) dosyasına tarih, IP, rota ve hata detaylarıyla kalıcı olarak kaydedildi.
* **Genel 404 Sayfası ve Geçersiz İsteklerin Yönlendirilmesi ("define generic 404 page and redirect invalid request"):**
  - Kullanıcı dostu, modern ve responsive genel 404 HTML şablonu ([`StaticHtmlPages.cs`](./src/Presentation/Alumni.API/Common/StaticHtmlPages.cs)) ve Razor View ([`Views/Shared/NotFound.cshtml`](./src/Presentation/Alumni.API/Views/Shared/NotFound.cshtml)) tanımlandı; `GET /404` rotasına bağlandı.
  - `NotFoundGuardianMiddleware` üzerinde akıllı yönlendirme yapıldı: Tarayıcıdan (`text/html`) gelen geçersiz istekler otomatik olarak `HTTP 302 Redirect` ile `/404` sayfasına yönlendirilirken, API/Postman isteklerine doğrudan JSON hata yanıtı dönülmektedir.
* **The Bouncer Middleware (Kapıdaki Güvenlik ve Yetki Fedaisi):**
  - Dersin ana başlığı olan bouncer mantığıyla çalışan [`BouncerMiddleware`](./src/Presentation/Alumni.API/Middlewares/BouncerMiddleware.cs) geliştirildi.
  - API üzerindeki veri değiştirme işlemlerini (`POST`, `PUT`, `PATCH`, `DELETE`) denetleyerek geçerli `X-Api-Key` başlığı taşımayan yetkisiz istekleri controller'a sokmadan doğrudan kapıdan çevirir (`HTTP 401 Unauthorized / Short-circuit`). Test senaryolarının engellenmemesi adına varsayılan olarak kapalıdır (`Enabled: false`).
### Hafta 08: Marka Kimliği, Tasarım Sistemi (`brand.md` & `design.md`) ve Sayfa Sayfa UI Yenilemesi
* **Tasarım Sistemi Öncesi Deneysel Prototip (Geçici Branch):**
  - `temp-random-homepage` geçici dalı üzerinde, marka ve tasarım kılavuzu olmadan tek prompt ile rastgele bir ana sayfa prototipi oluşturuldu; ardından `main` dalına geri dönüldü.
* **Marka Kimliği ve Renk Paleti ([`brand.md`](./brand.md)):**
  - Platform için **Akademik Lacivert & Altın** çekirdek paleti (`#1E3A8A` Navy Blue, `#D97706` Amber Gold, `#F8FAFC` Off-White, `#1E293B` Dark Slate) ve marka tonu tanımlanarak `README.md` içine anchorlandı.
* **Tasarım Sistemi ve Bileşen Standartları ([`design.md`](./design.md)):**
  - `VoltAgent/awesome-design-md` standart yapısından (YAML tasarım tokenları + 9 bölümlü sistem çerçevesi) ilham alınarak `brand.md` paletiyle uyumlu tipografi (`Plus Jakarta Sans`, `Inter`, `JetBrains Mono`), `4px` boşluk ölçeği, `72px` sticky navbar, lacivert başlıklı mezun profil kartları, gölge katmanları ve duyarlı davranış kuralları dokümante edilip `README.md` içine anchorlandı.
* **Statik Sayfaların Yeniden Tasarlanması ([`StaticHtmlPages.cs`](./src/Presentation/Alumni.API/Common/StaticHtmlPages.cs)):**
  - Ortak sayfa kabuğu (`RenderPageShell`) çıkarılarak **Ana Sayfa (`/`)**, **Hakkında (`/about`)** ve **Genel 404 Sayfası (`/404` & [`NotFound.cshtml`](./src/Presentation/Alumni.API/Views/Shared/NotFound.cshtml))** sıfırdan yeni tasarım sistemine geçirildi.
* **Ortak Razor Layout ve Tüm MVC Alt Sayfalarının Sayfa Sayfa Yenilenmesi:**
  - Tüm Razor görünümleri için ortak [`Views/Shared/_Layout.cshtml`](./src/Presentation/Alumni.API/Views/Shared/_Layout.cshtml) ve [`Views/_ViewStart.cshtml`](./src/Presentation/Alumni.API/Views/_ViewStart.cshtml) altyapısı kuruldu.
  - **Mezunlar / Kullanıcılar (`/users`):** `Index.cshtml` (ana sayfadan gelen `?q=` arama desteği dahil), `Details.cshtml` ve `Edit.cshtml` yenilendi.
  - **İş İlanları (`/jobs`):** `Index.cshtml` (`city` ve `120` karakter kuralı desteği dahil) ve `Details.cshtml` (başvuru formu ve aday tablosu) yenilendi.
  - **Başvurular (`/applications`):** `Index.cshtml` (aday adı ve ilan başlığı çözümlemesi, satır içi durum güncelleme ve doğrudan başvuru oluşturma kartı) yenilendi.
  - **Duyurular (`/announcements`):** `Index.cshtml`, `Details.cshtml` ve `Edit.cshtml` yenilendi.
### Hafta 09: Kimlik Doğrulama (JWT & BCrypt), Merkezi `AuthMiddleware`, Admin Paneli, Dinamik Menü ve Kişisel Sayfalar
* **Rol & Yetki Şartnamesi ([`DATA_DESIGN.md`](./DATA_DESIGN.md) v1.4):** `guest`, `Alumni` (`graduate`) ve `Admin` aktörleri için *Who May Do What* yetki matrisi, `password_hash` sütunu, `401`/`403` ayrımı ve `own`/`self` sahiplik kuralları belgelendi.
* **Kayıt Ol ve BCrypt Şifre Güvenliği:** `BCrypt.Net-Next` entegre edildi; `AddPasswordHashToUsers` migration'ı üretildi; `/register` ve `POST /api/register` ile güvenli kayıt sağlandı; `UserResponseDto` ile `passwordHash` tüm API yanıtlarından izole edildi.
* **JWT Login, Logout ve `/api/me`:** `JwtTokenService` ve `Microsoft.AspNetCore.Authentication.JwtBearer` ile `POST /api/login`, `POST /api/logout`, `GET /api/me` ve tarayıcı `/login` & `/logout` akışları kuruldu.
* **Merkezi `AuthMiddleware` ve Sahiplik Denetimi:** Validasyondan önce çalışan `AuthMiddleware` tüm yetki matrisini ve `401`/`403` yanıtlarını tek merkezden zorunlu kıldı; başvurularda gövdedeki `userId` yok sayılarak oturumdaki kullanıcı esas alındı ve rol yükseltme engellendi.
* **Admin Paneli (`/admin` & `/api/admin/*`):** Yalnızca `Admin` rolüne açık yönetim dashboard'u (kullanıcı/rol, iş ilanı, başvuru durumu ve duyuru manipülasyonu) oluşturuldu.
* **Dinamik Navigasyon (`NavigationMenuBuilder`):** Masaüstü, mobil ve footer menü öğeleri `Guest`, `Alumni` ve `Admin` rollerine göre dinamik filtrelendi.
* **Kullanıcıya Özel Sayfalar (`/profile` & `/settings`):** Oturum açmış kullanıcıya özel kişisel profil, ilan/başvuru özeti, hesap bilgileri ve BCrypt şifre değiştirme sayfaları geliştirildi.
* **Dokümantasyon:** `README.md` içine kapsamlı `## Auth` bölümü ve güncel uç nokta tablosu eklendi.
### Hafta 10: Katmanlı Mimari (Layers) ve Dış Servisler (Out Services — Mailtrap & Google Gemini)
* **Mimari Dokümantasyon Güncellemesi (`README.md`):** 5 projeli katmanlı mimari (`Alumni.Domain`, `Alumni.Application`, `Alumni.Persistence`, `Alumni.Infrastructure`, `Alumni.API`), katman sorumlulukları, bağımlılık yönü (Dependency Inversion), istek yaşam döngüsü ve sınır kuralları detaylandırıldı.
* **Mailtrap HTTP API Entegrasyonu (`mailtrap.io` — Out Service):**
  * `Alumni.Application` katmanında `IEmailService` arayüzü ve `EmailMessage` / `EmailSendResult` DTO'ları tanımlandı.
  * `Alumni.Infrastructure` katmanında Mailtrap Sandbox HTTP API (`POST https://sandbox.api.mailtrap.io/api/send/{InboxId}`, `Authorization: Bearer <ApiToken>`) kullanan, marka paletli HTML şablonlu ve fail-safe hata yönetimli `MailtrapEmailService` ile `AddInfrastructureServices` DI kaydı geliştirildi.
  * Yeni kullanıcı kaydı (`UserService.RegisterAsync`), iş başvurusu (`ApplicationService.ApplyAsync`) ve başvuru statü güncellemesi (`ApplicationService.UpdateStatusAsync`) olaylarına otomatik e-posta bildirimleri bağlandı.
  * Yerel geliştirmede `.env` yükleyici (`DotEnvLoader`), Admin'e özel `GET /api/email/status` & `POST /api/email/test` uç noktaları (`ApiEmailController`) ve `.example.env` / `docker-compose.yml` / `appsettings.json` yapılandırmaları eklendi.
* **Admin Paneli E-posta Testi (`/admin#email-test`):** Admin Paneli arayüzüne Mailtrap durum özeti ve anlık test e-postası gönderim formu (`POST /admin/email/test`) eklendi.
* **Şifre Sıfırlama (`Forgot & Reset Password`) + Mailtrap Akışı:**
  * [`DATA_DESIGN.md`](./DATA_DESIGN.md) v1.5 ve `User` varlığına `password_reset_token_hash` (SHA-256) ve `password_reset_token_expires_at` sütunları eklenerek `AddPasswordResetTokenToUsers` EF Core migration'ı üretildi.
  * `/forgot-password`, `/reset-password` (MVC Razor Views + `/login` bağlantısı) ve `POST /api/forgot-password`, `POST /api/reset-password` (REST API) uç noktaları geliştirildi; tek kullanımlık 30 dk geçerli sıfırlama linki/kodu ve şifre güncellendi güvenlik onayı Mailtrap üzerinden gönderildi.
* **İkinci Dış Servis — Google Gemini REST API (AI Kariyer Asistanı):**
  * `Alumni.Application` katmanında `IAiAssistantService` ve `AiChatRequest`/`AiChatResult` DTO'ları; `Alumni.Infrastructure` katmanında `GeminiOptions` ve `GeminiAssistantService` (`POST .../v1beta/models/gemini-3.5-flash-lite:generateContent`, `x-goog-api-key`) geliştirildi.
  * Platformdaki gerçek iş ilanları, aktif duyurular ve oturum açmış kullanıcının profiliyle bağlam oluşturan `ApiAssistantController` (`/api/assistant/status`, `/api/assistant/chat`), `AssistantController` (`/assistant`), `Views/Assistant/Index.cshtml` ve navigasyon menü bağlantısı eklendi.
### Hafta 11: Canlıya Alma (Render Blueprint) ve Otomatik CI/CD Pipeline
* **Bulut ve Sunucu Hazırlığı:**
  * Dinamik `0.0.0.0:$PORT` dinleme, reverse proxy arkasında `ForwardedHeaders` (`X-Forwarded-Proto` / `X-Forwarded-For`), URI formatındaki `DATABASE_URL` çözümleyicisi, `JWT_SECRET` & `ADMIN_EMAIL` ortam değişkeni desteği ve açılışta yeniden denemeli otomatik migration/seed akışı eklendi.
  * `GET /api/health` uç noktası PostgreSQL veritabanı bağlantı doğrulamasını (`CanConnectAsync`) içerecek şekilde güçlendirildi; `.dockerignore` ile hassas ve geçici dosyalar Docker imajından hariç tutuldu.
* **CI Kapısı (`.github/workflows/ci.yml`):** Her push'ta Docker build + PostgreSQL 16 + API konteyneri + `/api/health` ve temel API/RBAC/JWT smoke testlerini koşturan otomatik GitHub Actions pipeline'ı kuruldu.
* **CD & Blueprint (`render.yaml`):** Render.com üzerinde Frankfurt bölgesinde Docker Web Service (`alumni-tracking-system`) ve PostgreSQL (`alumni-db`) tek Blueprint dosyasıyla canlıya alındı; `autoDeployTrigger: checksPass` ile yalnızca CI'dan geçen sürümlerin otomatik yayınlanması sağlandı.
* **Canlı Dokümantasyon (`README.md`):** `## Live` bölümü, canlı site bağlantısı (https://alumni-tracking-system-dtbg.onrender.com/), CI/CD akış diyagramı ve durum rozetleri eklendi.






