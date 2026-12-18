# WEB PROGRAMLAMA 2026 - 2027 PROJE ÖDEVİ 
# Veteriner Kliniği Randevu ve Hasta Takip Sistemi - minik-patiler-vet-klinik

## Proje Künyesi
* **Geliştiriciler:**
  * Evra Durmaz - B241200072
  * Khadra Khoder - B231200576
* **Ders Grubu**
 1. Öğretim A Grubu Bilişim Sistemleri Mühendisliği
* **GitHub Deposu:** https://github.com/evra-is-coding/minik-patiler-vet-klinik

## Proje Tanımı
Bu proje, **ASP.NET Core MVC (.NET 10 LTS)** kullanılarak geliştirilen web tabanlı bir **Veteriner Kliniği Randevu ve Hasta Takip Sistemi**dir. Uygulama; veteriner kliniklerinin sunduğu hizmetleri, veteriner hekimlerin uzmanlık alanlarını ve müsaitlik saatlerini, hayvan sahiplerinin evcil hayvan ve aşı kayıtlarını ile randevu süreçlerini uçtan uca yönetmeyi amaçlamaktadır.

## Temel Özellikler 
* **Klinik ve Hizmet Yönetimi:** Klinik çalışma saatleri, sunulan hizmetler, süre ve ücret tanımlamaları.
* **Veteriner Hekim Yönetimi:** Hekim uzmanlık alanları, verebildikleri hizmetler ve çalışma/müsaitlik saatleri.
* **Hayvan Sahibi ve Evcil Hayvan Takibi:** Üye kaydı, evcil hayvan profilleri, aşı takvimi kayıtları ve hekim muayene notları.
* **Randevu Sistemi:** Hekim müsaitliği ve hizmet süresine göre çakışma kontrollü randevu oluşturma ve onay/red mekanizması.
* **REST API & Raporlama:** LINQ sorguları ile filtrelenmiş hekim, aşı geçmişi ve ciro raporlama uçları.
* **Yapay Zekâ (MCP) Entegrasyonu:** uygun_saatler, asi_takvimi ve randevu_olustur araçlarını sunan yetkilendirilmiş MCP sunucusu.

## Kullanılan Teknolojiler
* **Backend:** ASP.NET Core MVC (.NET 10 LTS), C#, Entity Framework Core (Code First, Migration), LINQ
* **Veritabanı:** SQL Server 
* **Kimlik Doğrulama & Yetkilendirme:** ASP.NET Core Identity (Admin , Veteriner , Üye rolleri)
* **Yapay Zekâ Entegrasyonu:** ModelContextProtocol.AspNetCore (MCP C# SDK)
* **Frontend:** Bootstrap 5, HTML5, CSS3, JavaScript, jQuery

## Veritabanı Modeli (ER Diyagramı) 
<img width="5927" height="5960" alt="Veterinary Clinic Management Model-2026-11-25-093321" src="https://github.com/user-attachments/assets/8f5ea8cf-abb9-4001-8b5e-738fb2fc68ba" /> 
Sistemin veritabanı modeli; klinik yönetimi, hekim müsaitlik ve hizmet eşleştirmeleri, evcil hayvan/aşı takibi ve randevu süreçlerini ilişkisel olarak kurgulayacak şekilde tasarlanmıştır.

**Temel Varlıklar (Entities)**

* **IdentityUser (ASP.NET Core Identity):** Kullanıcı hesaplarını ve rol (`Admin`, `Veteriner`, `Üye`) bilgilerini saklar. `ApplicationDbContext` doğrudan `IdentityDbContext` sınıfından türer (`Models/ApplicationUser.cs` içi boş olarak yer alır, aktif olarak kullanılmamaktadır).
* **Clinic:** Veteriner kliniğinin adı (`Name`, en fazla 100 karakter), adresi (`Address`, en fazla 250 karakter), telefonu (`Phone`) ve günlük çalışma saatleri (`OpeningTime`, `ClosingTime`) bilgilerini tutar.
* **ClinicService:** Kliniğin sunduğu hizmetleri (`Name`, en fazla 100 karakter), açıklamasını (`Description`, en fazla 500 karakter, opsiyonel), hizmet süresini (`DurationMinutes`, 5–480 dk) ve ücretini (`Price`, `decimal(18,2)`, 0–100000 aralığı) saklar.
* **Veterinarian:** Hekim adı soyadı (`FullName`, en fazla 100 karakter), uzmanlık alanı (`Specialty`, en fazla 100 karakter), bağlı olduğu klinik (`ClinicId`) ve opsiyonel sistem hesabı (`UserId` → `IdentityUser`) bilgilerini ilişkilendirir.
* **VeterinarianService:** Veteriner hekim ile verebildiği hizmetler arasındaki çoktan çoka ilişkiyi kuran bağlantı tablosudur (`VeterinarianId`, `ClinicServiceId` bileşik anahtar).
* **VeterinarianAvailability:** Hekimin randevu verilebilecek uygun zaman aralıklarını (`StartTime`, `EndTime` - `DateTime`) tanımlar.
* **Pet:** Üyeye (`OwnerId` → `IdentityUser`) ait evcil hayvanın adı (`Name`, en fazla 80), türü (`Species`, en fazla 50), ırkı (`Breed`, en fazla 80, opsiyonel), doğum tarihi (`BirthDate`, opsiyonel), kilosu (`Weight`, `decimal(5,2)`, opsiyonel) ve fotoğraf yolunu (`PhotoUrl`, en fazla 300, opsiyonel) tutar.
* **VaccineRecord:** Evcil hayvanın uygulanan aşılarını (`VaccineName`, en fazla 100), uygulama tarihini (`AdministeredDate`) ve bir sonraki doz tarihini (`NextDueDate`, opsiyonel) kaydeder.
* **Appointment:** Evcil hayvan (`PetId`), hekim (`VeterinarianId`) ve hizmet (`ClinicServiceId`) bazında oluşturulan randevu tarihini (`AppointmentDate`), durumunu (`Status`, en fazla 30 karakter; varsayılan `Bekliyor`, diğer durumlar `Onaylandı`, `Reddedildi`, `Tamamlandı`) ve muayene notunu (`ExaminationNote`, en fazla 1000 karakter, opsiyonel) saklar.

**Başlıca İlişkiler ve Silme Kuralları**

* Bir klinik (`Clinic`) birden fazla hizmet (`ClinicService`) sunabilir ve birden fazla veteriner hekim (`Veterinarian`) çalıştırabilir.
* Veteriner hekimler ve hizmetler `VeterinarianService` ara tablosu üzerinden çoktan çoka eşleşir; her hekimin kendi `VeterinarianAvailability` kayıtları bulunur.
* Bir kullanıcı (`IdentityUser`) birden fazla evcil hayvana (`Pet`) sahip olabilir ve opsiyonel olarak bir `Veterinarian` kaydıyla eşleşebilir; her evcil hayvanın birden fazla aşı kaydı (`VaccineRecord`) ve randevusu (`Appointment`) olabilir.
* Her randevu (`Appointment`) bir evcil hayvan (`Pet`), bir hekim (`Veterinarian`) ve bir hizmet (`ClinicService`) ile ilişkilidir.
* Cascade silme çakışmalarını önlemek için `VeterinarianService` (`Veterinarian`, `ClinicService`) ve `Appointment` (`Veterinarian`, `ClinicService`) ilişkilerinde `OnDelete(DeleteBehavior.Restrict)` kuralı uygulanmıştır.



## Ekip İçi İş Bölümü Bazlı Geliştirme Raporu

### 1. Ortak Kurulum ve Veritabanı Mimarisi *(Sorumlu: Evra Durmaz & Khadra Khoder - Ortak)*
- GitHub deposu oluşturularak ekip çalışması başlatıldı ve `.NET 10` MVC projesi yapılandırıldı.
- Entity Framework Core Code First yaklaşımıyla ilişkisel veritabanı modeli (`ApplicationDbContext`, Entity sınıfları, migration'lar) oluşturuldu; `Clinics`, `ClinicServices`, `Veterinarians`, `VeterinarianServices`, `VeterinarianAvailabilities`, `Pets`, `VaccineRecords` ve `Appointments` tabloları tanımlandı. `VeterinarianService` ara tablosunda bileşik anahtar (`VeterinarianId`, `ClinicServiceId`) kurgulandı ve `VeterinarianService` ile `Appointment` ilişkilerinde `OnDelete(DeleteBehavior.Restrict)` uygulanarak cascade silme çakışmaları önlendi.
- `DbSeeder` ile `Admin` (`b241200072@sakarya.edu.tr` ve `b231200576@sakarya.edu.tr` / şifre: `sau`), `Veteriner` (`veteriner@minikpatiler.com` / `sau`) ve `Üye` (`uye@minikpatiler.com` / `sau`) rolleri/hesapları tanımlandı; başlangıç verisi olarak 2 şube klinik (`Minik Patiler` ve `Minik Patiler Adapazarı Şubesi`), 8 klinik hizmeti, 5 veteriner hekim (`veteriner@minikpatiler.com` hesabı `Ahmet Gün` ile eşleştirilerek), hekim-hizmet eşleşmeleri ve gelecek günlere ait müsaitlik dilimleri idempotent biçimde eklendi.
- Uygulama iş mantığını düzenli tutmak amacıyla ortak `Service` arayüzleri ve sınıfları (`IPetManagementService`, `IAppointmentManagementService` / `AppointmentManagementService` vb.) ile katmanlı temel oluşturuldu.

### 2. Klinik ve Hizmet Yönetimi *(Sorumlu: Khadra Khoder)*
- Klinik bilgilerinin, çalışma saatlerinin ve sunulan hizmetlerin (muayene, aşı, kısırlaştırma vb. süre ve ücret bilgileriyle birlikte) `Admin` panelinden eklenmesi, listelenmesi, güncellenmesi ve silinmesi (CRUD) sağlandı.
- Hizmet süreleri ve ücretleri gibi alanlar istemci ve sunucu tarafı doğrulama kurallarıyla (client-side ve server-side validation) desteklendi.

### 3. Veteriner Hekim ve Müsaitlik Yönetimi *(Sorumlu: Khadra Khoder)*
- Veteriner hekimlerin uzmanlık alanları ve bağlı oldukları kliniklerle tanımlanması ve CRUD işlemleri gerçekleştirildi.
- Hekimlerin verebildiği hizmetlerle eşleştirilmesi yapıldı ve hekim çalışma/müsaitlik saat aralıklarının CRUD işlemleri tamamlandı.
 
### 4. Hayvan Sahibi, Evcil Hayvan ve Aşı/Muayene *(Sorumlu: Evra Durmaz)*
* **`PetsController` (`[Authorize]`):**
  * Üyenin yalnızca kendi evcil hayvanlarını görüntüleyip yönetebilmesi sağlandı (`Index` metodunda `_petService.GetPetsByOwnerIdAsync(CurrentUserId)` kullanılır).
  * `Details`, `Edit` ve `Delete` / `DeleteConfirmed` işlemlerinde sahiplik ve rol kontrolü (`pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")`) uygulanarak yetkisiz erişimlerde `Forbid()` döndürülür.
  * `Create` ve `Edit` (`[HttpPost]`, `[ValidateAntiForgeryToken]`) işlemlerinde `IFormFile? photoFile` ile fotoğraf yükleme desteklenir; `Create` sırasında `pet.OwnerId` sunucu tarafında `CurrentUserId` olarak atanır ve `ModelState.Remove(nameof(Pet.OwnerId))` ile doğrulama uyarısı önlenir.
  * Ayrıca ondalık ayırıcı kültür ayarı ve evcil hayvan fotoğraf yükleme doğrulaması düzeltildi (`f350757`).
* **`VaccinesController` (`[Authorize]`):**
  * Aşı kayıtlarının ekleme (`Create`), düzenleme (`Edit`) ve silme (`Delete`) adımlarının tamamında hem GET hem POST (`[ValidateAntiForgeryToken]`) metotlarında sahiplik/Admin doğrulaması (`OwnerId != CurrentUserId && !User.IsInRole("Admin")`) ile `Forbid()` kontrolü uygulandı.
* **`ExaminationNotesController` (`[Authorize(Roles = "Veteriner,Admin")]`):**
  * `Veteriner` rolündeki kullanıcıların `Index` ve `Edit` işlemlerinde yalnızca kendilerine atanmış randevulara erişebilmesi sağlandı (`a.Veterinarian.UserId == CurrentUserId`; `Admin` tüm kayıtlara erişebilir).
  * `Edit` (`[HttpPost]`, `[ValidateAntiForgeryToken]`) işleminde boş muayene notu engellenir (`"Muayene notu boş bırakılamaz."`), not kırpılarak (`Trim()`) `ExaminationNote` alanına kaydedilir ve `markCompleted` (varsayılan `true`) parametresine bağlı olarak randevu durumu `"Tamamlandı"` olarak güncellenir.

### 5. Randevu Oluşturma ve Çakışma Kontrolü *(Sorumlu: Khadra Khoder)*
- Üye/hayvan sahibinin evcil hayvan, hizmet ve uygun veteriner hekimi seçerek `"Bekliyor"` durumunda randevu oluşturabilmesi sağlandı.
- JavaScript/jQuery ve AJAX ile dinamik saat/hekim seçimi desteklendi; seçilen hizmet süresi ve hekimin müsaitlik saatleri dikkate alınarak saat çakışması kontrolü uygulandı.
  
### 6. Randevu Onay/Red ve Yetki Güvenliği *(Sorumlu: Evra)*
* **`AppointmentsController` (`[Authorize]`):**
  * Tüm durum değiştiren POST aksiyonları (`Approve`, `Reject`, `Create`) `[ValidateAntiForgeryToken]` ile CSRF saldırılarına karşı korundu.
  * **`Index` ve `Details`:** Üyeler `_appointmentService.GetAppointmentsByOwnerIdAsync(userId)` üzerinden kendi randevularını görür; detay görüntülemede hayvan sahibi (`appointment.Pet.OwnerId == userId`) ve sorumlu veteriner (`appointment.Veterinarian.UserId == userId`) doğrulaması yapılır.
  * **`Approve` ve `Reject` (`[HttpPost]`, `[Authorize(Roles = "Admin,Veteriner")]`):** Randevu onay/red işlemleri yalnızca `Admin` ve `Veteriner` rollerine açıldı; `Reject` aksiyonunda `"Tamamlandı"` durumundaki randevular için durum kontrolü ve sorumlu hekim eşleşmesi (`appointment.Veterinarian.UserId == userId`) uygulandı.
  * **`Create` (`[Authorize(Roles = "Üye,Admin")]`):** Yeni randevu oluşturmada `PopulateDropdownsAsync` ile üyenin seçim listeleri `p.OwnerId == userId` filtresiyle sınırlandırıldı; POST sırasında sahiplik kontrolü (`pet.OwnerId != userId && !User.IsInRole("Admin")`) uygulanarak randevu durumu sunucu tarafında `"Bekliyor"` olarak sabitlendi.
  * Dinamik seçim desteği için `GetAvailableVeterinarians(int serviceId)` ve `GetAvailableTimeSlots(int veterinarianId, int serviceId, DateTime date)` (`[HttpGet]`) uçları kullanıldı.

### 7. REST API: Hekim ve Ciro Raporlama *(Sorumlu: Khadra Khoder)*
- Belirli bir tarih ve hizmet için uygun hekimleri listeleyen ve hizmet türüne göre randevu sayısı ile ciro raporu sunan REST API uçları (`service-revenue`, `available-veterinarians`) DTO yapılarıyla geliştirildi.
- Geçerli ve geçersiz senaryolar için uygun HTTP durum kodları (`200 OK`, `400 Bad Request`, `404 Not Found`) döndürüldü.
- **`ReportsApiController` (`[Route("api/reports")]`, `[ApiController]`):**
  - **`GET /api/reports/available-veterinarians?serviceId={id}&date={yyyy-MM-dd}`** *(ör. `GET /api/reports/available-veterinarians?serviceId=1&date=2026-12-15`)*: Seçilen hizmetin bağlı olduğu klinikte bu hizmeti verebilen hekimlerin müsaitlik dilimlerinden `"Reddedildi"` dışındaki randevuları çıkararak boş zaman aralığı olan hekimleri listeler (hizmet süresi `<= 0` ise varsayılan 30 dk).
    - `400 Bad Request`: `serviceId <= 0` veya `date` parametresi boş gönderildiğinde.
    - `404 Not Found`: İlgili `serviceId` ile hizmet bulunamadığında.
    - **Dönen DTO (`AvailableVeterinarianDto`):** `VeterinarianId`, `FullName`, `Specialty`, `ClinicId`, `ClinicName`, `ServiceId`, `ServiceName`, `DurationMinutes`, `ServicePrice`, `QueryDate`, `AvailableSlots` (`TimeSlotDto`: `StartTime`, `EndTime`).
  - **`GET /api/reports/service-revenue`** *(opsiyonel `?serviceId={id}`; verilmezse tüm hizmetler için rapor döner)*: Hizmet adına göre sıralı randevu sayısı ve ciro raporunu döndürür.
    - `400 Bad Request`: `serviceId` gönderildiğinde pozitif bir tam sayı değilse (`<= 0`).
    - `404 Not Found`: Belirtilen `serviceId` ile hizmet bulunamadığında.
    - **Dönen DTO (`ServiceRevenueReportDto`):** `ServiceId`, `ServiceName`, `ClinicId`, `ClinicName`, `UnitPrice`, `TotalAppointments` (`Status != "Reddedildi"`), `PendingCount` (`"Bekliyor"`), `ApprovedCount` (`"Onaylandı"`), `CompletedCount` (`"Tamamlandı"`), `RejectedCount` (`"Reddedildi"`), `TotalRevenue` (aktif randevu sayısı × birim ücret), `RealizedRevenue` (`"Onaylandı"` veya `"Tamamlandı"` randevu sayısı × birim ücret).

**Örnek İstek ve Yanıt:**

```http
GET /api/reports/service-revenue?serviceId=1
```

```json
[
  "PowerShell çıktısını buraya yapıştırın"
]
```

### 8. REST API: Evcil Hayvan Aşı Geçmişi *(Sorumlu: Evra)*

* `PetVaccinesApiController` (`GET /api/pets/{petId}/vaccines`) ucu geliştirildi; Entity nesneleri doğrudan dışarı açılmadan `PetVaccineHistoryResponseDto` ve `VaccineRecordItemDto` sınıflarıyla özet JSON yanıtı döndürüldü.
* Veritabanı okumalarında performans için `.AsNoTracking()` kullanıldı ve aşı kayıtları bugünün tarihine göre iki ayrı listede sunuldu:
  * `pastVaccines`: Uygulama tarihi bugün ve öncesi olan kayıtlar (en güncelden eskiye, `status: "Uygulandı"`, sonraki doz tarihi varsa kalan/geçen gün bilgisiyle).
  * `upcomingVaccines`: Sonraki doz tarihi bugün ve sonrası olan planlı kayıtlar (en yakın tarihten itibaren, `status: "Bugün"` veya `"Yaklaşan Doz"`).
* **Hata ve Durum Kodu Kontrolleri (PowerShell `Invoke-WebRequest` ile test edildi):**
  * `200 OK`: `/api/pets/3/vaccines` -> Geçerli kayıt ve DTO JSON çıktısı.
  * `400 Bad Request`: `/api/pets/0/vaccines` -> `petId <= 0` olduğunda doğrulama hatası mesajı.
  * `404 Not Found`: `/api/pets/9999/vaccines` -> Kayıt bulunamadığında hata mesajı.

**Örnek İstek ve Yanıt:**

```http
GET /api/pets/3/vaccines

{
  "petId": 3,
  "petName": "tiramisu",
  "species": "Kedi",
  "breed": "siyam",
  "totalVaccineCount": 1,
  "pastVaccineCount": 1,
  "upcomingVaccineCount": 0,
  "pastVaccines": [
    {
      "id": 1,
      "vaccineName": "Karma Aşı",
      "administeredDate": "2026-11-22T00:00:00",
      "nextDueDate": "2026-12-10T00:00:00",
      "daysUntilNextDue": -1,
      "status": "Uygulandı"
    }
  ],
  "upcomingVaccines": []
}

```

### 9. Yapay Zeka (MCP) Sunucusu Entegrasyonu *(Sorumlu: Evra Durmaz)*
* **Sunucu Yapılandırması (`Program.cs`):**
  * `ModelContextProtocol.Server` altyapısıyla `builder.Services.AddMcpServer().WithHttpTransport().WithToolsFromAssembly()` kaydı yapıldı ve `app.MapMcp("/mcp")` üzerinden HTTP tabanlı MCP uç noktası yayınlandı.
  * Ortak servis katmanı `AddScoped<IAppointmentManagementService, AppointmentManagementService>()` ve `IPetManagementService` üzerinden MCP araçlarına bağlandı.
* **Araç Sınıfı (`Mcp/MinikPatilerMcpTools.cs`):**
  * `[McpServerToolType]` ile işaretlenen sınıf; `ApplicationDbContext`, `IPetManagementService`, `IAppointmentManagementService`, `UserManager<IdentityUser>` ve `IHttpContextAccessor` bağımlılıklarını kullanır.
  * Türkçe karakterlerin bozulmaması için JSON yanıtları `WriteIndented = true` ve `JavaScriptEncoder.UnsafeRelaxedJsonEscaping` ayarlarıyla üretilir.
  * **Kimlik Doğrulama (`ResolveAuthenticatedUserAsync`):** Aktif oturum varsa `_userManager.GetUserAsync`, yoksa `userEmail` parametresi veya `X-User-Email` HTTP başlığı üzerinden `_userManager.FindByEmailAsync` ve `GetRolesAsync` ile kullanıcı/rol çözümü yapılır; doğrulanamayan isteklerde `401` hata mesajlı JSON döndürülür.
* **Tanımlı MCP Araçları:**
  * **`uygun_saatler` (`GetAvailableSlotsAsync`):** `serviceId`, `date` (`yyyy-MM-dd`, `yyyy-M-d`, `dd.MM.yyyy`, `d.M.yyyy`) ve opsiyonel `userEmail` alır. Hizmeti verebilen klinikte görevli hekimlerin müsaitlik aralıklarından `"Reddedildi"` dışındaki randevuları çıkararak (süre `<= 0` ise varsayılan 30 dk) boş `"HH:mm - HH:mm"` dilimlerini ve hizmet/hekim özetini JSON döndürür.
  * **`asi_takvimi` (`GetVaccineScheduleAsync`):** `petId` ve opsiyonel `userEmail` alır; ortak `_petService` üzerinden çalışır. Yalnızca `Admin`, hayvan sahibi (`pet.OwnerId == user.Id`) veya o hayvanda randevusu bulunan `Veteriner` (`a.Veterinarian.UserId == user.Id`) erişebilir (aksi halde `403`). Geçmiş (`pastVaccines`) ve yaklaşan (`upcomingVaccines`, `daysRemaining` alanıyla) aşıları ayırarak döndürür.
  * **`randevu_olustur` (`CreateAppointmentToolAsync`):** `petId`, `clinicServiceId`, `veterinarianId`, `appointmentDateTime` (`yyyy-MM-dd HH:mm` ve `yyyy-M-d HH:mm`, `yyyy-MM-dd H:mm`, `yyyy-M-d H:mm`, `dd.MM.yyyy HH:mm` formatları) ve opsiyonel `userEmail` alır. Yalnızca `Admin` veya `Üye` rolü oluşturabilir (`403`) ve `Admin` dışındakiler sadece kendi evcil hayvanı adına işlem yapabilir (`403`). Kaydı `"Bekliyor"` durumunda `_appointmentService.CreateAppointmentAsync` ile çakışma/müsaitlik kontrollerinden geçirerek oluşturur ve sonucu (`success`, `message`, `createdBy`, `appointment`) JSON döndürür.
* **MCP İstemci Çağrı Ekran Görüntüleri:**

**`uygun_saatler` Aracı Çağrısı:**

  ![MCP uygun_saatler Araç Çağrısı](uygun_saatler.png)

  *`uygun_saatler` aracının MCP Inspector üzerinden çalıştırılması ve dönen JSON çıktısı.*

  **`asi_takvimi` Aracı Çağrısı:**

  ![MCP asi_takvimi Araç Çağrısı](asi_takvimi.png)

  *`asi_takvimi` aracının MCP Inspector üzerinden çalıştırılması ve dönen JSON çıktısı.*

  **`randevu_olustur` Aracı Çağrısı:**

  ![MCP randevu_olustur Araç Çağrısı](randevu_olustur.png)

  *`randevu_olustur` aracının MCP Inspector üzerinden çalıştırılması ve dönen JSON çıktısı.*


### 10. Entegrasyon, GitHub ve Raporlama *(Sorumlu: Evra & Khadra - Ortak)*

* Tüm modüller en baştan `main` dalında birleştirilerek uçtan uca test edildi; rol bazlı üst menü (`_Layout.cshtml`, `2007fa8`), ek uzman hekim/hizmet/müsaitlik seed verileri (`345e2fe`) ve sohbet asistanı (`05b7b66`) projeye entegre edildi.
* **Arayüz Tasarımı ve Kurumsal Kimlik (`715afaa`):**
Uygulamanın ön yüzü **ASP.NET Core MVC (Razor Views)**, **Bootstrap 5**, **HTML5**, **CSS3**, **JavaScript**, **jQuery** ve **Bootstrap Icons** kullanılarak duyarlı (responsive) ve sade bir yapıda geliştirilmiştir. Tasarım süreci, tüm sayfalarda görsel bütünlük sağlamak amacıyla merkezi stil yönetimi (`wwwroot/css/site.css`) ve ortak şablon (`Views/Shared/_Layout.cshtml`) üzerinden yürütülmüştür.

### Görsel Kimlik, Renk Paleti ve Marka Öğeleri
Klinik güvenini ve evcil dost sıcaklığını bir araya getirmek amacıyla **Safir & Altın** renk paleti tercih edilmiş, renkler CSS değişkenleri (`:root`) ile merkezi olarak tanımlanmıştır:

| Kullanım Alanı | Renk Adı | Hex Kodu |
| :--- | :--- | :--- |
| Üst menü (navbar), başlıklar, tablo başlıkları ve birincil butonlar | Ana Mavi | `#1E4E79` |
| Üzerine gelme (hover), odaklanma ve alt bilgi (footer) alanı | Koyu Mavi | `#144173` |
| Vurgu rozetleri, ikonlar, aktif sekme göstergesi ve ana eylem butonları | Ana Sarı | `#FFC107` |
| Sayfa arka planı ve yumuşak kart yüzey geçişleri | Açık Zemin Tonu | `#F2F6FC` |

Projeye özgü olarak **Canva** üzerinde iki ayrı görsel varlık hazırlanarak `wwwroot/images/` dizinine eklenmiştir:
- **`minikpatiler-logo.png`:** Çoklu pati izi ve yuvarlak hatlı klinik adından oluşan ana logo; ana sayfadaki karşılama alanında beyaz çerçeveli rozet içinde sergilenmektedir.
- **`minikpatiler-favicon.png`:** Küçük boyutlarda okunabilirliği korumak amacıyla yazısız pati izi olarak tasarlanan simge; hem tarayıcı sekmesinde (`favicon`) hem de üst menüdeki marka rozetinde kullanılmaktadır.

### Merkezi Tema ve Alt Sayfa Tutarlılığı
`wwwroot/css/site.css` dosyasında tanımlanan `.navbar-safir`, `.btn-safir`, `.btn-altin`, `.card`, `.table` ve `.footer-safir` kuralları sayesinde; ana sayfa dışındaki tüm yönetim ve listeleme sayfaları (**Randevular**, **Veteriner Hekimler**, **Çalışma Saatleri**, **Klinikler**, **Hizmetler**, **Muayene Notları** ve **Evcil Hayvanlarım**) tek bir tasarım dilinde otomatik olarak şekillenmektedir. Ortak şablon içerisinde kullanıcı oturum bileşeni (`_LoginPartial`) ve sağ alt köşede yer alan akıllı klinik asistanı (`_AiAssistantPartial`) tüm sayfalarda erişilebilir tutulmuştur.

### Rol Bazlı Üst Menü (Navigation) Akışı
Üst menü, kullanıcının giriş durumuna ve sahip olduğu role göre dinamik olarak şekillenmektedir:

- **Ziyaretçi (Giriş Yapmamış):** Ana Sayfa, Veteriner Hekimler, Klinikler, Hizmetler
- **Üye (Hayvan Sahibi):** Ana Sayfa, Evcil Hayvanlarım, Randevular, Veteriner Hekimler, Klinikler, Hizmetler
- **Veteriner Hekim:** Ana Sayfa, Randevular, Çalışma Saatleri, Muayene Notları, Veteriner Hekimler
- **Admin:** Ana Sayfa, Randevular, Veteriner Hekimler, Çalışma Saatleri, Klinikler, Hizmetler, Muayene Notları, Evcil Hayvanlarım

### Giriş Durumuna Duyarlı Ana Sayfa (`Views/Home/Index.cshtml`)
Ana sayfa hem oturum açmamış ziyaretçiler hem de giriş yapmış kullanıcılar için ortak bir iskelet üzerine kurulmuş, ancak yalnızca ilk kez gelen ziyaretçilere yönelik yönlendirme bloklarıyla zenginleştirilmiştir:

- **Ortak Karşılama (Hero) Alanı:** Klinik tanıtım metni, *Hizmetlerimizi İncele*, *Veteriner Hekimler* ve *Kliniklerimiz* hızlı geçiş butonları ile `minikpatiler-logo.png` görselini içerir.
- **Ziyaretçilere Özel Rehber Akışı (`!isAuthenticated`):** Oturum açmamış kullanıcılara uygulamanın kullanım mantığını anlatan 3 adımlı yatay akış (*1. Ücretsiz Üye Ol → 2. Evcil Hayvanını Kaydet → 3. Hekim & Saat Seçip Randevu Al*) ve hemen altında **"Başlamak için hesabınızı oluşturun"** çağrısıyla *Hemen Kayıt Ol* / *Giriş Yap* butonları yer alır. Giriş yapıldığında bu blok gizlenerek sade bir kullanım alanı sunulur.
- **Ortak Özellik Kartları:** *Aşı & Muayene Takibi*, *Çakışmasız Randevu Planlama* ve *Akıllı Klinik Asistanı* başlıklarıyla sistemin temel yeteneklerini özetler.

**Uygulama Ekran Görüntüleri:**

* **Ana Sayfa:**
![Ana Sayfa Ziyaretçi Görünümü](01-anasayfa-ziyaretci.png)
*log in yapılmamış ana sayfa görünümü*
![Ana Sayfa Giriş Yapılmış Görünümü](02-anasayfa-uye-veya-admin.png)
*Log in yapılmış ana sayfa görünümü*
* **Veteriner Hekimler / Klinikler / Hizmetler:**
![Hekimler ve Hizmetler](hekimler_ve_hizmetleri.png)
* **Evcil Hayvanlarım ve Aşı Geçmişi:**
![Evcil Hayvanlarım](mypets.png)
* **Randevu Oluşturma ve Onay/Red Paneli:**
![Randevu ve Yetkili Onayı](randevu_ve_yetkiliOnay.png)


### EK ÖZELLİK: Minik Patiler Yapay Zeka Asistanı *(Geliştiren: Khadra Khoder)*
## Ek Özellikler

### Minik Patiler — Kural Tabanlı Akıllı Klinik Asistanı *(Geliştiren: Khadra Khoder)*

* `Views/Shared/_AiAssistantPartial.cshtml` sohbet penceresi (`_Layout.cshtml` içine partial view olarak entegre) ve `AssistantController` (`[Authorize]`, `[Route("Assistant")]`) eklendi.
* Sohbet istekleri `AssistantQueryRequest` (`Message`) modeliyle `Ask` aksiyonuna gönderilir; oturum açan kullanıcının kimliği `ClaimTypes.NameIdentifier` üzerinden doğrulanır (giriş yapılmamışsa `401 Unauthorized`, boş mesajda `400 Bad Request` döner). Yalnızca ilgili üyeye ait evcil hayvan ve randevu verileri `_petService.GetPetsByOwnerIdAsync` ile `_appointmentService.GetAppointmentsByOwnerIdAsync` servislerinden çekilir.
* Asistan, harici bir LLM API'si yerine yerel ve **anahtar kelime/kural tabanlı** çalışır: gelen mesaj `tr-TR` kültürüyle küçük harfe dönüştürülür, mesajda kullanıcının kayıtlı bir evcil hayvanının adı geçiyorsa yanıt o hayvana filtrelenir ve şu 4 başlıkta cevap üretilir:
  * **Aşı geçmişi ve yaklaşan aşılar** (`aşı`, `asi`, `doz`, `takvim`): Yaklaşan planlı aşılar ve kalan gün sayısı ile son 3 uygulanan aşı listelenir.
  * **Muayene notları** (`muayene`, `not`, `teşhis`, `teshis`, `sonuç`, `sonuc`): `ExaminationNote` alanı dolu olan son 5 randevu; hayvan, hizmet ve hekim bilgisiyle gösterilir.
  * **Randevu durumu** (`randevu`, `onay`, `saat`, `tarih`): Son/yaklaşan 5 randevu tarih, hizmet, hekim ve `Status` bilgisiyle listelenir.
  * **Genel özet** (diğer sorular): Kayıtlı her evcil hayvan için sıradaki aşı ve son/yaklaşan randevu özeti döndürülür.

