using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Models;

namespace VeterinerKlinigiApp.Data;

public static class DbSeeder
{
    public static async Task SeedRolesAndUsersAsync(IServiceProvider serviceProvider)
    {
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var userManager = serviceProvider.GetRequiredService<UserManager<IdentityUser>>();
        var context = serviceProvider.GetRequiredService<ApplicationDbContext>();

        string[] roles = { "Admin", "Veteriner", "Üye" };
        foreach (var role in roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                await roleManager.CreateAsync(new IdentityRole(role));
            }
        }

        // 1. Zorunlu Admin Hesapları
        await CreateUserWithRoleAsync(userManager, "b241200072@sakarya.edu.tr", "sau", "Admin");
        await CreateUserWithRoleAsync(userManager, "b231200576@sakarya.edu.tr", "sau", "Admin");

        // 2. Test için Örnek Veteriner Hesabı
        await CreateUserWithRoleAsync(userManager, "veteriner@minikpatiler.com", "sau", "Veteriner");

        // 3. Test için Örnek Üye Hesabı
        await CreateUserWithRoleAsync(userManager, "uye@minikpatiler.com", "sau", "Üye");

        // 4. Klinik ve Hizmet Verileri
        await SeedClinicDataAsync(context, userManager);
    }

    private static async Task CreateUserWithRoleAsync(
        UserManager<IdentityUser> userManager,
        string email,
        string password,
        string role)
    {
        var user = await userManager.FindByEmailAsync(email);
        if (user == null)
        {
            user = new IdentityUser
            {
                UserName = email,
                Email = email,
                EmailConfirmed = true
            };
            var result = await userManager.CreateAsync(user, password);
            if (result.Succeeded)
            {
                await userManager.AddToRoleAsync(user, role);
            }
        }
    }

    private static async Task SeedClinicDataAsync(
        ApplicationDbContext context,
        UserManager<IdentityUser> userManager)
    {
        // Ana Klinik
        var mainClinic = await context.Clinics.FirstOrDefaultAsync();
        if (mainClinic == null)
        {
            mainClinic = new Clinic
            {
                Name = "Minik Patiler",
                Address = "Kemalpaşa Mah. Üniversite Cad. No: 42, Serdivan / Sakarya",
                Phone = "+90 264 211 45 60",
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(19, 0, 0)
            };
            context.Clinics.Add(mainClinic);
            await context.SaveChangesAsync();
        }

        // İkinci Şube Kliniği
        var branchClinic = await context.Clinics.FirstOrDefaultAsync(c => c.Name == "Minik Patiler Adapazarı Şubesi");
        if (branchClinic == null)
        {
            branchClinic = new Clinic
            {
                Name = "Minik Patiler Adapazarı Şubesi",
                Address = "Semerciler Mah. Atatürk Bulvarı No: 88, Adapazarı / Sakarya",
                Phone = "+90 264 277 80 90",
                OpeningTime = new TimeSpan(9, 0, 0),
                ClosingTime = new TimeSpan(18, 30, 0)
            };
            context.Clinics.Add(branchClinic);
            await context.SaveChangesAsync();
        }

        // Hizmetler
        var genelMuayene = await EnsureServiceAsync(context, mainClinic.Id, "Genel Muayene", "Kapsamlı fiziksel muayene ve genel sağlık değerlendirmesi.", 30, 650m);
        var asiUygulama = await EnsureServiceAsync(context, mainClinic.Id, "Karma ve Kuduz Aşı Uygulaması", "Yıllık koruyucu aşı takvimi ve dijital aşı karnesi kaydı.", 20, 850m);
        var cerrahiOperasyon = await EnsureServiceAsync(context, mainClinic.Id, "Cerrahi Operasyon ve Kısırlaştırma", "Steril ameliyathane koşullarında yumuşak doku ve kısırlaştırma operasyonları.", 90, 4500m);
        var kardiyoloji = await EnsureServiceAsync(context, mainClinic.Id, "Kardiyoloji ve Ultrasonografi", "Ekokardiyografi, EKG ve detaylı iç organ ultrason görüntülemesi.", 40, 1500m);
        var ortopedi = await EnsureServiceAsync(context, mainClinic.Id, "Ortopedi ve Röntgen Görüntüleme", "Dijital röntgen ile kırık, çıkık ve eklem rahatsızlıkları tanısı.", 45, 1750m);
        var egzotikDermatoloji = await EnsureServiceAsync(context, mainClinic.Id, "Egzotik Hayvan ve Dermatoloji Muayenesi", "Kuş, tavşan, kemirgen bakımı ve alerjik cilt hastalıkları tedavisi.", 35, 950m);
        var disSagligi = await EnsureServiceAsync(context, branchClinic.Id, "Diş Taşı Temizliği ve Ağız Sağlığı", "Ultrasonik diş taşı temizliği ve periodontal bakım.", 45, 1800m);
        var subeMuayene = await EnsureServiceAsync(context, branchClinic.Id, "Şube Genel Kontrol ve Parazit Uygulaması", "İç-dış parazit koruması ve rutin kontrol.", 25, 750m);

        // Veteriner Hesabı Eşleştirmesi ve Hekimler
        var vetUser = await userManager.FindByEmailAsync("veteriner@minikpatiler.com");

        var ahmet = await context.Veterinarians.FirstOrDefaultAsync(v => v.FullName == "Ahmet Gün");
        if (ahmet == null)
        {
            ahmet = new Veterinarian
            {
                ClinicId = mainClinic.Id,
                UserId = vetUser?.Id,
                FullName = "Ahmet Gün",
                Specialty = "Genel Cerrahi ve Dahiliye"
            };
            context.Veterinarians.Add(ahmet);
        }
        else
        {
            if (vetUser != null && ahmet.UserId != vetUser.Id)
                ahmet.UserId = vetUser.Id;
            if (string.IsNullOrWhiteSpace(ahmet.Specialty) || ahmet.Specialty == "Genel")
                ahmet.Specialty = "Genel Cerrahi ve Dahiliye";
        }

        var zeynep = await EnsureVeterinarianAsync(context, mainClinic.Id, "Dr. Zeynep Karahan", "Kardiyoloji ve İç Hastalıkları");
        var kerem = await EnsureVeterinarianAsync(context, mainClinic.Id, "Dr. Kerem Soylu", "Ortopedi ve Travmatoloji");
        var selin = await EnsureVeterinarianAsync(context, mainClinic.Id, "Dr. Selin Aydın", "Egzotik Hayvanlar ve Dermatoloji");
        var burak = await EnsureVeterinarianAsync(context, branchClinic.Id, "Dr. Burak Yılmaz", "Ağız, Diş Sağlığı ve Koruyucu Hekimlik");

        await context.SaveChangesAsync();

        // Hekim - Hizmet Eşleşmeleri
        await EnsureVetServiceAsync(context, ahmet.Id, genelMuayene.Id);
        await EnsureVetServiceAsync(context, ahmet.Id, asiUygulama.Id);
        await EnsureVetServiceAsync(context, ahmet.Id, cerrahiOperasyon.Id);

        await EnsureVetServiceAsync(context, zeynep.Id, genelMuayene.Id);
        await EnsureVetServiceAsync(context, zeynep.Id, kardiyoloji.Id);
        await EnsureVetServiceAsync(context, zeynep.Id, asiUygulama.Id);

        await EnsureVetServiceAsync(context, kerem.Id, genelMuayene.Id);
        await EnsureVetServiceAsync(context, kerem.Id, ortopedi.Id);
        await EnsureVetServiceAsync(context, kerem.Id, cerrahiOperasyon.Id);

        await EnsureVetServiceAsync(context, selin.Id, genelMuayene.Id);
        await EnsureVetServiceAsync(context, selin.Id, egzotikDermatoloji.Id);
        await EnsureVetServiceAsync(context, selin.Id, asiUygulama.Id);

        await EnsureVetServiceAsync(context, burak.Id, disSagligi.Id);
        await EnsureVetServiceAsync(context, burak.Id, subeMuayene.Id);

        // Gelecek Günler İçin Müsaitlik Saatleri
        await EnsureUpcomingAvailabilitiesAsync(context, ahmet.Id, 9, 17);
        await EnsureUpcomingAvailabilitiesAsync(context, zeynep.Id, 10, 18);
        await EnsureUpcomingAvailabilitiesAsync(context, kerem.Id, 9, 16);
        await EnsureUpcomingAvailabilitiesAsync(context, selin.Id, 11, 18);
        await EnsureUpcomingAvailabilitiesAsync(context, burak.Id, 9, 17);

        await context.SaveChangesAsync();
    }

    private static async Task<ClinicService> EnsureServiceAsync(
        ApplicationDbContext context,
        int clinicId,
        string name,
        string description,
        int durationMinutes,
        decimal price)
    {
        var existing = await context.ClinicServices
            .FirstOrDefaultAsync(s => s.ClinicId == clinicId && s.Name == name);
        if (existing != null) return existing;

        var service = new ClinicService
        {
            ClinicId = clinicId,
            Name = name,
            Description = description,
            DurationMinutes = durationMinutes,
            Price = price
        };
        context.ClinicServices.Add(service);
        await context.SaveChangesAsync();
        return service;
    }

    private static async Task<Veterinarian> EnsureVeterinarianAsync(
        ApplicationDbContext context,
        int clinicId,
        string fullName,
        string specialty)
    {
        var existing = await context.Veterinarians
            .FirstOrDefaultAsync(v => v.FullName == fullName);
        if (existing != null) return existing;

        var vet = new Veterinarian
        {
            ClinicId = clinicId,
            FullName = fullName,
            Specialty = specialty
        };
        context.Veterinarians.Add(vet);
        await context.SaveChangesAsync();
        return vet;
    }

    private static async Task EnsureVetServiceAsync(
        ApplicationDbContext context,
        int veterinarianId,
        int clinicServiceId)
    {
        var exists = await context.VeterinarianServices
            .AnyAsync(vs => vs.VeterinarianId == veterinarianId && vs.ClinicServiceId == clinicServiceId);
        if (!exists)
        {
            context.VeterinarianServices.Add(new VeterinarianService
            {
                VeterinarianId = veterinarianId,
                ClinicServiceId = clinicServiceId
            });
        }
    }

    private static async Task EnsureUpcomingAvailabilitiesAsync(
        ApplicationDbContext context,
        int veterinarianId,
        int startHour,
        int endHour)
    {
        var hasFutureSlots = await context.VeterinarianAvailabilities
            .AnyAsync(a => a.VeterinarianId == veterinarianId && a.EndTime > DateTime.Now);
        if (hasFutureSlots) return;

        var baseDate = DateTime.Today.AddDays(1);
        for (int i = 0; i < 7; i++)
        {
            var day = baseDate.AddDays(i);
            if (day.DayOfWeek == DayOfWeek.Sunday) continue;

            // Sabah vardiyası
            context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = veterinarianId,
                StartTime = day.AddHours(startHour),
                EndTime = day.AddHours(12).AddMinutes(30)
            });

            // Öğleden sonra vardiyası
            context.VeterinarianAvailabilities.Add(new VeterinarianAvailability
            {
                VeterinarianId = veterinarianId,
                StartTime = day.AddHours(13).AddMinutes(30),
                EndTime = day.AddHours(endHour)
            });
        }
    }
}
