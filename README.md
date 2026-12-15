# VetTakip – Veteriner Kliniği Randevu ve Hasta Takip Sistemi

- **Öğrenci:** b221200389 – Elyesa Ömer Çelik
- **Ders Grubu:** A
- **GitHub Deposu:** https://github.com/elyesaomer/veteriner-klinik-sistemi

## Proje Hakkında

Bu proje, Sakarya Üniversitesi **2026-2027 Güz Dönemi Web Programlama** dersi kapsamında geliştirilen **ASP.NET Core MVC** tabanlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir.

Uygulama; tek bir veteriner kliniğinin çalışma saatlerini ve sunduğu hizmetleri (süre ve ücret bilgileriyle), görev yapan veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan sahiplerinin evcil hayvanlarını, aşı geçmişlerini, muayene notlarını ve randevu süreçlerini rol bazlı yetkilendirme (`Admin`, `Veteriner`, `Uye`) ile yönetmeyi amaçlar.

Projede ayrıca raporlama/sorgulama için **LINQ** tabanlı **REST API** uçları ve yapay zekâ asistanlarının (Claude Desktop, VS Code, MCP Inspector vb.) yetkilendirilmiş biçimde çağırabileceği bir **MCP (Model Context Protocol)** sunucusu yer alacaktır.

## Planlanan Teknolojiler

- ASP.NET Core MVC (.NET 10 LTS) & C#
- Entity Framework Core (Code First, Migration) & LINQ
- SQLite
- ASP.NET Core Identity (Rol bazlı yetkilendirme)
- `ModelContextProtocol.AspNetCore` (MCP C# SDK)
- Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

> **Not:** Bu dosya ilk commit kapsamında projenin kısa tanıtımını içermektedir. Veritabanı ER diyagramı, ekran görüntüleri, REST API örnek istek/cevapları ve MCP istemcisi test görüntüleri geliştirme tamamlandıkça bu dosyaya eklenecektir.
