# Manga Kütüphanesi

## Proje Adı ve Amacı

**MangaKutuphane**, ASP.NET Core 8 MVC tabanlı, bir manga kataloğunu yöneten ve
kullanıcıların kendi okuma takibini tutabildiği bir web uygulamasıdır. Manga kataloğu
sistem genelinde ortaktır ve sadece Admin yetkisine sahip kullanıcılar tarafından
düzenlenebilir; normal kullanıcılar katalogu görüntüleyebilir, arama yapabilir,
istedikleri mangaları kendi listelerine ekleyebilir ve okuma ilerlemelerini
(okunan bölüm, durum, puan) güncelleyebilir.

Proje, EF Core 8 + SQL Server (LocalDB) üzerine kuruludur. Identity altyapısı rol
desteğiyle birlikte kullanılır; kapak görselleri veritabanında `VARBINARY(MAX)` BLOB
olarak saklanır ve liste sorgularında bellekte taşınmaması için projection (DTO) ile
sadece var/yok bilgisi alınır.

## Mimari Özet

```
Controllers/                # KatalogController, KullaniciMangaController, AccountController, HomeController, SettingsController
Areas/Admin/
  Controllers/              # AdminMangaController, DashboardController
  Views/                    # AdminLayout + AdminManga/* + Dashboard/*
  ViewModels/               # MangaAdminCreateViewModel
Services/                   # IMangaService + MangaService (iş kuralı + logging)
Data/
  ApplicationDbContext.cs
  DbSeeder.cs               # Admin/User rolleri + admin kullanıcısı seed
  Repositories/             # IMangaRepository + MangaRepository (FilterPagedAsync + projection)
Models/                     # Manga, KullaniciMangaKaydi, ApplicationUser, MangaListeDto, OkumaDurumu
ViewModels/                 # LoginViewModel, RegisterViewModel, MangaFilterViewModel, KullaniciListemViewModel
Views/                      # Katalog/, KullaniciManga/, Account/, Home/, Shared/
Migrations/                 # InitialCreate (SQL Server)
```

İstek akışı: **Controller → Service → Repository → DbContext → SQL Server**. View'lar
yalnızca ViewModel/Entity üzerinden veri okur; iş kuralı kontrolleri (yetki, sahiplik,
duplicate ad, dosya boyutu/MIME) Controller ve Service katmanında yapılır.

## Kullanılan Teknolojiler

- .NET 8 / C# 12
- ASP.NET Core MVC + Razor View Engine
- Entity Framework Core 8 (SQL Server provider)
- ASP.NET Core Identity (rol desteği + lockout)
- Bootstrap 5.3 + Bootstrap Icons
- jQuery Validation Unobtrusive (client-side validation)

## Kurulum Adımları

1. Proje dizinine girin:
   ```
   cd C:\path\to\Web_2
   ```
2. Bağımlılıkları geri yükleyin:
   ```
   dotnet restore
   ```
3. LocalDB'nin çalıştığından emin olun:
   ```
   sqllocaldb start MSSQLLocalDB
   ```
   > LocalDB kurulu değilse Visual Studio Installer üzerinden veya
   > `SqlLocalDB.exe create MSSQLLocalDB` ile yükleyebilirsiniz.
4. Uygulamayı başlatın:
   ```
   dotnet run
   ```
   - HTTPS için: `dotnet run --launch-profile https` (https://localhost:7178)
   - HTTP için : `dotnet run --launch-profile http`  (http://localhost:5178)

İlk açılışta uygulama bekleyen migration'ları otomatik olarak uygular
(`Database.MigrateAsync()`); ardından `DbSeeder` `Admin` ve `User` rollerini
oluşturur ve varsayılan admin kullanıcısını veritabanına ekler. Yani ayrıca
`dotnet ef database update` çalıştırmanıza gerek yoktur.

## Varsayılan Admin Hesabı

| Alan      | Değer                |
|-----------|----------------------|
| E-posta   | `admin@manga.local`  |
| Şifre     | `Admin123!`          |
| Tam Ad    | `Sistem Yöneticisi`  |

> **Güvenlik uyarısı:** Üretim ortamına geçmeden önce `appsettings.json` içindeki
> `AdminUser` bölümünden bu bilgileri **mutlaka değiştirin**. İlk giriş sonrası
> şifrenin değiştirilmesi şiddetle önerilir.

## Rol Sistemi

| İşlem                                  | Anonim | User | Admin |
|---------------------------------------|:------:|:----:|:-----:|
| Ana sayfa görüntüleme                  |   ✅   |  ✅  |   ✅   |
| Kayıt / Giriş                          |   ✅   |  ✅  |   ✅   |
| Katalog görüntüleme (`/Katalog`)       |   ❌   |  ✅  |   ✅   |
| Manga detayı (`/Katalog/Details/{id}`) |   ❌   |  ✅  |   ✅   |
| Kişisel listeye manga ekleme           |   ❌   |  ✅  |   ✅   |
| Kişisel listeyi güncelleme             |   ❌   |  ✅  |   ✅   |
| Manga ekleme (`/Admin/AdminManga/Create`) | ❌  |  ❌  |   ✅   |
| Manga düzenleme / silme                |   ❌   |  ❌  |   ✅   |
| Admin Dashboard (`/Admin/Dashboard`)   |   ❌   |  ❌  |   ✅   |

## Klasör Yapısı

```
Web_2/
├─ Areas/
│  └─ Admin/
│     ├─ Controllers/
│     │  ├─ AdminMangaController.cs
│     │  └─ DashboardController.cs
│     ├─ ViewModels/
│     │  └─ MangaAdminCreateViewModel.cs
│     └─ Views/
│        ├─ _ViewImports.cshtml
│        ├─ _ViewStart.cshtml
│        ├─ AdminManga/
│        │  ├─ Index.cshtml
│        │  ├─ Create.cshtml
│        │  ├─ Edit.cshtml
│        │  ├─ Delete.cshtml
│        │  └─ Details.cshtml
│        ├─ Dashboard/
│        │  └─ Index.cshtml
│        └─ Shared/
│           └─ _AdminLayout.cshtml
├─ Controllers/
│  ├─ AccountController.cs
│  ├─ HomeController.cs
│  ├─ KatalogController.cs
│  ├─ KullaniciMangaController.cs
│  └─ SettingsController.cs
├─ Data/
│  ├─ ApplicationDbContext.cs
│  ├─ DbSeeder.cs
│  └─ Repositories/
│     ├─ IMangaRepository.cs
│     └─ MangaRepository.cs
├─ Models/
│  ├─ ApplicationUser.cs
│  ├─ ErrorViewModel.cs
│  ├─ KullaniciMangaKaydi.cs
│  ├─ Manga.cs
│  ├─ MangaListeDto.cs
│  └─ OkumaDurumu.cs
├─ Services/
│  ├─ IMangaService.cs
│  └─ MangaService.cs
├─ ViewModels/
│  ├─ KullaniciListemViewModel.cs
│  ├─ LoginViewModel.cs
│  ├─ MangaFilterViewModel.cs
│  └─ RegisterViewModel.cs
├─ Views/
│  ├─ Account/      (Login, Register)
│  ├─ Home/         (Index, Privacy)
│  ├─ Katalog/      (Index, Details)
│  ├─ KullaniciManga/  (Listem)
│  └─ Shared/       (_Layout, _LoginPartial, Error, _ValidationScriptsPartial)
├─ Migrations/      (InitialCreate)
├─ wwwroot/         (css, js, lib, images)
├─ Program.cs
├─ MangaKutuphane.csproj
└─ appsettings.json
```
