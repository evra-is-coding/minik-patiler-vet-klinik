using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.Models;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Controllers;

[Authorize]
public class AppointmentsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly IAppointmentManagementService _appointmentService;

    public AppointmentsController(
        ApplicationDbContext context,
        IAppointmentManagementService appointmentService)
    {
        _context = context;
        _appointmentService = appointmentService;
    }

    private string GetCurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    // GET: Appointments
    public async Task<IActionResult> Index()
    {
        var userId = GetCurrentUserId();

        if (User.IsInRole("Admin"))
        {
            var allAppointments = await _appointmentService.GetAllAppointmentsAsync();
            return View(allAppointments);
        }

        if (User.IsInRole("Veteriner"))
        {
            var veterinarian = await _context.Veterinarians
                .FirstOrDefaultAsync(v => v.UserId == userId);

            if (veterinarian == null)
            {
                return View(new List<Appointment>());
            }

            var vetAppointments = await _appointmentService.GetAppointmentsByVeterinarianIdAsync(veterinarian.Id);
            return View(vetAppointments);
        }

        var myAppointments = await _appointmentService.GetAppointmentsByOwnerIdAsync(userId);
        return View(myAppointments);
    }

    // GET: Appointments/Details/5 (IDOR / Yetki Güvenliği Korumalı)
    public async Task<IActionResult> Details(int? id)
    {
        if (id == null)
        {
            return NotFound();
        }

        var appointment = await _appointmentService.GetAppointmentByIdAsync(id.Value);
        if (appointment == null)
        {
            return NotFound();
        }

        var userId = GetCurrentUserId();
        var isAdmin = User.IsInRole("Admin");
        var isOwner = appointment.Pet != null && appointment.Pet.OwnerId == userId;
        var isAssignedVet = User.IsInRole("Veteriner") &&
                            appointment.Veterinarian != null &&
                            appointment.Veterinarian.UserId == userId;

        if (!isAdmin && !isOwner && !isAssignedVet)
        {
            return Forbid();
        }

        return View(appointment);
    }

    // POST: Appointments/Approve/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Approve(int id)
    {
        var appointment = await _appointmentService.GetAppointmentByIdAsync(id);
        if (appointment == null)
        {
            return NotFound();
        }

        if (!CanManageAppointment(appointment))
        {
            return Forbid();
        }

        if (appointment.Status != "Bekliyor")
        {
            TempData["ErrorMessage"] = "Yalnızca 'Bekliyor' durumundaki randevular onaylanabilir.";
            return RedirectToAction(nameof(Index));
        }

        await _appointmentService.UpdateStatusAsync(id, "Onaylandı");
        TempData["SuccessMessage"] = "Randevu onaylandı.";
        return RedirectToAction(nameof(Index));
    }

    // POST: Appointments/Reject/5
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin,Veteriner")]
    public async Task<IActionResult> Reject(int id)
    {
        var appointment = await _appointmentService.GetAppointmentByIdAsync(id);
        if (appointment == null)
        {
            return NotFound();
        }

        if (!CanManageAppointment(appointment))
        {
            return Forbid();
        }

        if (appointment.Status == "Tamamlandı")
        {
            TempData["ErrorMessage"] = "Tamamlanmış bir randevu reddedilemez.";
            return RedirectToAction(nameof(Index));
        }

        await _appointmentService.UpdateStatusAsync(id, "Reddedildi");
        TempData["SuccessMessage"] = "Randevu reddedildi.";
        return RedirectToAction(nameof(Index));
    }

    private bool CanManageAppointment(Appointment appointment)
    {
        if (User.IsInRole("Admin"))
        {
            return true;
        }

        var userId = GetCurrentUserId();
        return User.IsInRole("Veteriner") &&
               appointment.Veterinarian != null &&
               appointment.Veterinarian.UserId == userId;
    }

    // GET: Appointments/Create
    [Authorize(Roles = "Üye,Admin")]
    public async Task<IActionResult> Create()
    {
        var userId = GetCurrentUserId();
        await PopulateDropdownsAsync(userId);

        var defaultDate = DateTime.Now.Date.AddDays(1).AddHours(10);
        var model = new Appointment
        {
            AppointmentDate = defaultDate,
            Status = "Bekliyor"
        };

        return View(model);
    }

    // POST: Appointments/Create
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Üye,Admin")]
    public async Task<IActionResult> Create(Appointment appointment)
    {
        var userId = GetCurrentUserId();

        // Seçilen evcil hayvan gerçekten giriş yapan kullanıcıya mı ait?
        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == appointment.PetId);
        if (pet == null || (pet.OwnerId != userId && !User.IsInRole("Admin")))
        {
            ModelState.AddModelError(nameof(appointment.PetId), "Geçerli bir evcil hayvan seçmelisiniz.");
        }

        ModelState.Remove(nameof(appointment.Status));
        appointment.Status = "Bekliyor";

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(userId, appointment.PetId, appointment.ClinicServiceId, appointment.VeterinarianId);
            return View(appointment);
        }

        var (success, message) = await _appointmentService.CreateAppointmentAsync(appointment);
        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            await PopulateDropdownsAsync(userId, appointment.PetId, appointment.ClinicServiceId, appointment.VeterinarianId);
            return View(appointment);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    // AJAX: Seçilen hizmete göre uygun hekimleri getir
    [HttpGet]
    public async Task<IActionResult> GetAvailableVeterinarians(int serviceId)
    {
        if (serviceId <= 0)
            return Json(Array.Empty<object>());

        var service = await _context.ClinicServices.FindAsync(serviceId);
        if (service == null)
            return Json(Array.Empty<object>());

        var vets = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Where(v => v.ClinicId == service.ClinicId &&
                        v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                id = v.Id,
                name = v.Clinic != null ? $"{v.FullName} ({v.Clinic.Name})" : v.FullName,
                specialty = v.Specialty
            })
            .ToListAsync();

        return Json(vets);
    }

    // AJAX: Seçilen hekim, hizmet ve tarihe göre müsaitlik saatlerini ve dolu randevuları getir
    [HttpGet]
    public async Task<IActionResult> GetAvailableTimeSlots(int veterinarianId, int serviceId, DateTime date)
    {
        if (veterinarianId <= 0 || serviceId <= 0)
            return Json(new { availabilities = Array.Empty<object>(), bookedSlots = Array.Empty<object>(), durationMinutes = 30 });

        var service = await _context.ClinicServices.FindAsync(serviceId);
        var duration = service?.DurationMinutes > 0 ? service.DurationMinutes : 30;

        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var availabilities = await _context.VeterinarianAvailabilities
            .Where(a => a.VeterinarianId == veterinarianId &&
                        a.StartTime < dayEnd &&
                        a.EndTime > dayStart)
            .OrderBy(a => a.StartTime)
            .Select(a => new
            {
                start = a.StartTime.ToString("yyyy-MM-ddTHH:mm"),
                end = a.EndTime.ToString("yyyy-MM-ddTHH:mm"),
                display = $"{a.StartTime:dd.MM.yyyy HH:mm} - {a.EndTime:HH:mm}"
            })
            .ToListAsync();

        var existingAppointments = await _context.Appointments
            .Include(a => a.ClinicService)
            .Where(a => a.VeterinarianId == veterinarianId &&
                        a.Status != "Reddedildi" &&
                        a.AppointmentDate >= dayStart &&
                        a.AppointmentDate < dayEnd)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();

        var bookedSlots = existingAppointments.Select(a =>
        {
            var slotDuration = a.ClinicService?.DurationMinutes > 0 ? a.ClinicService.DurationMinutes : 30;
            var slotEnd = a.AppointmentDate.AddMinutes(slotDuration);
            return new
            {
                start = a.AppointmentDate.ToString("HH:mm"),
                end = slotEnd.ToString("HH:mm"),
                status = a.Status
            };
        }).ToList();

        return Json(new
        {
            durationMinutes = duration,
            availabilities,
            bookedSlots
        });
    }

    private async Task PopulateDropdownsAsync(
        string userId,
        int? selectedPetId = null,
        int? selectedServiceId = null,
        int? selectedVeterinarianId = null)
    {
        var petsQuery = _context.Pets.AsQueryable();
        if (!User.IsInRole("Admin"))
        {
            petsQuery = petsQuery.Where(p => p.OwnerId == userId);
        }

        var pets = await petsQuery
            .OrderBy(p => p.Name)
            .Select(p => new
            {
                p.Id,
                DisplayText = $"{p.Name} ({p.Species})"
            })
            .ToListAsync();

        var services = await _context.ClinicServices
            .Include(s => s.Clinic)
            .OrderBy(s => s.Name)
            .Select(s => new
            {
                s.Id,
                DisplayText = $"{s.Name} - {(s.Clinic != null ? s.Clinic.Name : "")} ({s.DurationMinutes} dk - {s.Price:N2} ₺)"
            })
            .ToListAsync();

        var vets = await _context.Veterinarians
            .Include(v => v.Clinic)
            .OrderBy(v => v.FullName)
            .Select(v => new
            {
                v.Id,
                DisplayText = v.Clinic != null ? $"{v.FullName} ({v.Clinic.Name})" : v.FullName
            })
            .ToListAsync();

        ViewData["PetId"] = new SelectList(pets, "Id", "DisplayText", selectedPetId);
        ViewData["ClinicServiceId"] = new SelectList(services, "Id", "DisplayText", selectedServiceId);
        ViewData["VeterinarianId"] = new SelectList(vets, "Id", "DisplayText", selectedVeterinarianId);
    }
}
