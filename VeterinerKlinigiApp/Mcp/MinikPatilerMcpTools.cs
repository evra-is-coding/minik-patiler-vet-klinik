using System.ComponentModel;
using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using ModelContextProtocol.Server;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.Models;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Mcp;

[McpServerToolType]
public class MinikPatilerMcpTools
{
    private readonly ApplicationDbContext _context;
    private readonly IPetManagementService _petService;
    private readonly IAppointmentManagementService _appointmentService;
    private readonly UserManager<IdentityUser> _userManager;
    private readonly IHttpContextAccessor _httpContextAccessor;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping
    };

    public MinikPatilerMcpTools(
        ApplicationDbContext context,
        IPetManagementService petService,
        IAppointmentManagementService appointmentService,
        UserManager<IdentityUser> userManager,
        IHttpContextAccessor httpContextAccessor)
    {
        _context = context;
        _petService = petService;
        _appointmentService = appointmentService;
        _userManager = userManager;
        _httpContextAccessor = httpContextAccessor;
    }

    private async Task<(IdentityUser? User, IList<string> Roles, string? ErrorMessage)> ResolveAuthenticatedUserAsync(string? userEmail)
    {
        var httpContext = _httpContextAccessor.HttpContext;
        IdentityUser? user = null;

        if (httpContext?.User?.Identity?.IsAuthenticated == true)
        {
            user = await _userManager.GetUserAsync(httpContext.User);
        }

        if (user == null)
        {
            var headerEmail = httpContext?.Request.Headers["X-User-Email"].FirstOrDefault();
            var effectiveEmail = !string.IsNullOrWhiteSpace(userEmail) ? userEmail.Trim() : headerEmail?.Trim();

            if (!string.IsNullOrWhiteSpace(effectiveEmail))
            {
                user = await _userManager.FindByEmailAsync(effectiveEmail);
            }
        }

        if (user == null)
        {
            return (null, Array.Empty<string>(),
                "Yetkisiz erişim (401): İşlem yapmak için giriş yapmış bir kullanıcı oturumu veya kayıtlı 'userEmail' / 'X-User-Email' bilgisi gereklidir.");
        }

        var roles = await _userManager.GetRolesAsync(user);
        return (user, roles, null);
    }

    [McpServerTool(Name = "uygun_saatler")]
    [Description("Belirtilen hizmet ID'si ve tarih (yyyy-MM-dd) için uygun veteriner hekimlerin çalışma saatlerini ve boş randevu aralıklarını listeler.")]
    public async Task<string> GetAvailableSlotsAsync(
        [Description("Klinik hizmet ID değeri (ör. 1)")] int serviceId,
        [Description("Sorgulanacak tarih (yyyy-MM-dd formatında, ör. 2026-12-06)")] string date,
        [Description("Yetkilendirme için kullanıcı e-posta adresi (ör. uye@minikpatiler.com)")] string? userEmail = null)
    {
        var (user, roles, authError) = await ResolveAuthenticatedUserAsync(userEmail);
        if (user == null)
        {
            return JsonSerializer.Serialize(new { success = false, error = authError }, JsonOptions);
        }

        if (serviceId <= 0)
        {
            return JsonSerializer.Serialize(new { success = false, error = "Geçerli bir 'serviceId' (0'dan büyük) girilmelidir." }, JsonOptions);
        }

        string[] dateFormats = ["yyyy-MM-dd", "yyyy-M-d", "dd.MM.yyyy", "d.M.yyyy"];
        if (string.IsNullOrWhiteSpace(date) ||
            !DateTime.TryParseExact(date.Trim(), dateFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var parsedDate))
        {
            return JsonSerializer.Serialize(new { success = false, error = "Tarih 'yyyy-MM-dd' formatında olmalıdır (ör. 2026-12-06)." }, JsonOptions);
        }

        var service = await _context.ClinicServices
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service == null)
        {
            return JsonSerializer.Serialize(new { success = false, error = $"{serviceId} ID'li klinik hizmeti bulunamadı." }, JsonOptions);
        }

        var duration = service.DurationMinutes > 0 ? service.DurationMinutes : 30;
        var dayStart = parsedDate.Date;
        var dayEnd = dayStart.AddDays(1);

        var candidateVets = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .Where(v => v.ClinicId == service.ClinicId &&
                        v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var vetIds = candidateVets.Select(v => v.Id).ToList();
        var existingAppointments = await _context.Appointments
            .Include(a => a.ClinicService)
            .Where(a => vetIds.Contains(a.VeterinarianId) &&
                        a.Status != "Reddedildi" &&
                        a.AppointmentDate >= dayStart &&
                        a.AppointmentDate < dayEnd)
            .ToListAsync();

        var vetResults = new List<object>();

        foreach (var vet in candidateVets)
        {
            var dayAvailabilities = vet.Availabilities
                .Where(a => a.StartTime < dayEnd && a.EndTime > dayStart)
                .OrderBy(a => a.StartTime)
                .ToList();

            var vetAppointments = existingAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var freeSlots = new List<string>();

            foreach (var avail in dayAvailabilities)
            {
                var windowStart = avail.StartTime < dayStart ? dayStart : avail.StartTime;
                var windowEnd = avail.EndTime > dayEnd ? dayEnd : avail.EndTime;

                for (var slotStart = windowStart; slotStart.AddMinutes(duration) <= windowEnd; slotStart = slotStart.AddMinutes(duration))
                {
                    var slotEnd = slotStart.AddMinutes(duration);
                    var isBooked = vetAppointments.Any(a =>
                    {
                        var appDuration = a.ClinicService?.DurationMinutes > 0 ? a.ClinicService.DurationMinutes : 30;
                        var appEnd = a.AppointmentDate.AddMinutes(appDuration);
                        return slotStart < appEnd && slotEnd > a.AppointmentDate;
                    });

                    if (!isBooked)
                    {
                        freeSlots.Add($"{slotStart:HH:mm} - {slotEnd:HH:mm}");
                    }
                }
            }

            vetResults.Add(new
            {
                veterinarianId = vet.Id,
                veterinarianName = vet.FullName,
                specialty = vet.Specialty,
                clinicName = vet.Clinic?.Name ?? "-",
                freeSlots
            });
        }

        return JsonSerializer.Serialize(new
        {
            success = true,
            requestedBy = user.Email,
            roles,
            service = new { service.Id, service.Name, durationMinutes = duration, service.Price },
            date = dayStart.ToString("yyyy-MM-dd"),
            veterinarians = vetResults
        }, JsonOptions);
    }

    [McpServerTool(Name = "asi_takvimi")]
    [Description("Kullanıcının yetkili olduğu evcil hayvanın geçmiş ve yaklaşan aşı takvimini ortak servis katmanı üzerinden getirir.")]
    public async Task<string> GetVaccineScheduleAsync(
        [Description("Evcil hayvan ID değeri (ör. 3)")] int petId,
        [Description("Yetkilendirme için kullanıcı e-posta adresi (ör. uye@minikpatiler.com)")] string? userEmail = null)
    {
        var (user, roles, authError) = await ResolveAuthenticatedUserAsync(userEmail);
        if (user == null)
        {
            return JsonSerializer.Serialize(new { success = false, error = authError }, JsonOptions);
        }

        if (petId <= 0)
        {
            return JsonSerializer.Serialize(new { success = false, error = "Geçerli bir 'petId' değeri girilmelidir." }, JsonOptions);
        }

        var pet = await _petService.GetPetByIdAsync(petId);
        if (pet == null)
        {
            return JsonSerializer.Serialize(new { success = false, error = $"{petId} ID'li evcil hayvan bulunamadı." }, JsonOptions);
        }

        var isAdmin = roles.Contains("Admin");
        var isOwner = pet.OwnerId == user.Id;
        var isAssignedVet = roles.Contains("Veteriner") &&
                            pet.Appointments.Any(a => a.Veterinarian != null && a.Veterinarian.UserId == user.Id);

        if (!isAdmin && !isOwner && !isAssignedVet)
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = "Yetki reddedildi (403): Başka bir üyeye ait evcil hayvanın aşı takvimini görüntüleme yetkiniz yok."
            }, JsonOptions);
        }

        var today = DateTime.Today;
        var vaccines = await _petService.GetVaccinesByPetIdAsync(petId);

        var pastVaccines = vaccines
            .Where(v => v.AdministeredDate.Date <= today)
            .Select(v => new
            {
                v.Id,
                v.VaccineName,
                administeredDate = v.AdministeredDate.ToString("yyyy-MM-dd"),
                nextDueDate = v.NextDueDate?.ToString("yyyy-MM-dd")
            })
            .ToList();

        var upcomingVaccines = vaccines
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new
            {
                v.Id,
                v.VaccineName,
                nextDueDate = v.NextDueDate!.Value.ToString("yyyy-MM-dd"),
                daysRemaining = (v.NextDueDate.Value.Date - today).Days
            })
            .ToList();

        return JsonSerializer.Serialize(new
        {
            success = true,
            requestedBy = user.Email,
            pet = new { pet.Id, pet.Name, pet.Species, pet.Breed },
            pastVaccines,
            upcomingVaccines
        }, JsonOptions);
    }

    [McpServerTool(Name = "randevu_olustur")]
    [Description("Kullanıcının kendi evcil hayvanı için çakışma ve müsaitlik kontrollerini uygulayarak veritabanına yeni randevu kaydeder.")]
    public async Task<string> CreateAppointmentToolAsync(
        [Description("Evcil hayvan ID değeri (ör. 3)")] int petId,
        [Description("Klinik hizmet ID değeri (ör. 1)")] int clinicServiceId,
        [Description("Veteriner hekim ID değeri (ör. 1)")] int veterinarianId,
        [Description("Randevu tarih ve saati (yyyy-MM-dd HH:mm formatında, ör. 2026-12-15 10:00)")] string appointmentDateTime,
        [Description("Yetkilendirme için kullanıcı e-posta adresi (ör. uye@minikpatiler.com)")] string? userEmail = null)
    {
        var (user, roles, authError) = await ResolveAuthenticatedUserAsync(userEmail);
        if (user == null)
        {
            return JsonSerializer.Serialize(new { success = false, error = authError }, JsonOptions);
        }

        var isAdmin = roles.Contains("Admin");
        var isMember = roles.Contains("Üye");
        if (!isAdmin && !isMember)
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = "Yetki reddedildi (403): Yalnızca 'Üye' veya 'Admin' rolündeki kullanıcılar randevu oluşturabilir."
            }, JsonOptions);
        }

        var pet = await _petService.GetPetByIdAsync(petId);
        if (pet == null)
        {
            return JsonSerializer.Serialize(new { success = false, error = $"{petId} ID'li evcil hayvan bulunamadı." }, JsonOptions);
        }

        if (!isAdmin && pet.OwnerId != user.Id)
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = "Yetki reddedildi (403): Yalnızca kendi evcil hayvanınız için randevu oluşturabilirsiniz."
            }, JsonOptions);
        }

        string[] dateTimeFormats = ["yyyy-MM-dd HH:mm", "yyyy-M-d HH:mm", "yyyy-MM-dd H:mm", "yyyy-M-d H:mm", "dd.MM.yyyy HH:mm"];
        if (string.IsNullOrWhiteSpace(appointmentDateTime) ||
            !DateTime.TryParseExact(appointmentDateTime.Trim(), dateTimeFormats, CultureInfo.InvariantCulture, DateTimeStyles.AllowWhiteSpaces, out var parsedDateTime))
        {
            return JsonSerializer.Serialize(new
            {
                success = false,
                error = "Tarih ve saat 'yyyy-MM-dd HH:mm' formatında olmalıdır (ör. 2026-12-15 10:00)."
            }, JsonOptions);
        }

        var appointment = new Appointment
        {
            PetId = petId,
            ClinicServiceId = clinicServiceId,
            VeterinarianId = veterinarianId,
            AppointmentDate = parsedDateTime,
            Status = "Bekliyor"
        };

        var (created, message) = await _appointmentService.CreateAppointmentAsync(appointment);

        return JsonSerializer.Serialize(new
        {
            success = created,
            message,
            createdBy = user.Email,
            appointment = created
                ? new
                {
                    appointment.Id,
                    petName = pet.Name,
                    appointment.ClinicServiceId,
                    appointment.VeterinarianId,
                    appointmentDate = appointment.AppointmentDate.ToString("yyyy-MM-dd HH:mm"),
                    appointment.Status
                }
                : null
        }, JsonOptions);
    }
}
