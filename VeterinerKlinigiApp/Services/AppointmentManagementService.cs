using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.Models;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Services;

public class AppointmentManagementService : IAppointmentManagementService
{
    private readonly ApplicationDbContext _context;

    public AppointmentManagementService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Appointment>> GetAllAppointmentsAsync()
    {
        return await _context.Appointments
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .Include(a => a.ClinicService)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetAppointmentsByOwnerIdAsync(string ownerId)
    {
        return await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .Include(a => a.ClinicService)
            .Where(a => a.Pet != null && a.Pet.OwnerId == ownerId)
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();
    }

    public async Task<List<Appointment>> GetAppointmentsByVeterinarianIdAsync(int veterinarianId)
    {
        return await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Where(a => a.VeterinarianId == veterinarianId)
            .OrderBy(a => a.AppointmentDate)
            .ToListAsync();
    }

    public async Task<Appointment?> GetAppointmentByIdAsync(int id)
    {
        return await _context.Appointments
            .Include(a => a.Pet)
                .ThenInclude(p => p!.Owner)
            .Include(a => a.Veterinarian)
                .ThenInclude(v => v!.Clinic)
            .Include(a => a.ClinicService)
            .FirstOrDefaultAsync(a => a.Id == id);
    }

    public async Task<(bool Success, string Message)> CreateAppointmentAsync(Appointment appointment)
    {
        if (appointment.AppointmentDate <= DateTime.Now)
        {
            return (false, "Randevu tarihi geçmiş bir zaman olamaz.");
        }

        var pet = await _context.Pets.FirstOrDefaultAsync(p => p.Id == appointment.PetId);
        if (pet == null)
        {
            return (false, "Seçilen evcil hayvan bulunamadı.");
        }

        var service = await _context.ClinicServices.FirstOrDefaultAsync(s => s.Id == appointment.ClinicServiceId);
        if (service == null)
        {
            return (false, "Seçilen hizmet bulunamadı.");
        }

        var veterinarian = await _context.Veterinarians
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .FirstOrDefaultAsync(v => v.Id == appointment.VeterinarianId);

        if (veterinarian == null)
        {
            return (false, "Seçilen veteriner hekim bulunamadı.");
        }

        if (service.ClinicId != veterinarian.ClinicId)
        {
            return (false, "Seçilen hizmet ve hekim aynı kliniğe ait olmalıdır.");
        }

        var canPerformService = veterinarian.VeterinarianServices
            .Any(vs => vs.ClinicServiceId == appointment.ClinicServiceId);

        if (!canPerformService)
        {
            return (false, "Seçilen veteriner hekim bu hizmeti verememektedir.");
        }

        var duration = service.DurationMinutes > 0 ? service.DurationMinutes : 30;
        var start = appointment.AppointmentDate;
        var end = start.AddMinutes(duration);

        // Hekimin bu zaman aralığını tamamen kapsayan bir müsaitlik kaydı var mı?
        var isWithinAvailability = veterinarian.Availabilities
            .Any(a => a.StartTime <= start && a.EndTime >= end);

        if (!isWithinAvailability)
        {
            return (false, $"Seçilen {start:dd.MM.yyyy HH:mm} - {end:HH:mm} aralığı hekimin müsaitlik saatleri dışındadır.");
        }

        // Aynı hekimin mevcut (Reddedildi olmayan) randevularıyla çakışma var mı?
        var existingAppointments = await _context.Appointments
            .Include(a => a.ClinicService)
            .Where(a => a.VeterinarianId == appointment.VeterinarianId && a.Status != "Reddedildi")
            .ToListAsync();

        var hasOverlap = existingAppointments.Any(a =>
        {
            var existingStart = a.AppointmentDate;
            var existingDuration = a.ClinicService?.DurationMinutes > 0 ? a.ClinicService.DurationMinutes : 30;
            var existingEnd = existingStart.AddMinutes(existingDuration);

            return start < existingEnd && end > existingStart;
        });

        if (hasOverlap)
        {
            return (false, $"Seçilen {start:dd.MM.yyyy HH:mm} - {end:HH:mm} saat aralığında hekimin başka bir randevusu bulunmaktadır.");
        }

        appointment.Status = "Bekliyor";
        appointment.ExaminationNote = null;

        _context.Appointments.Add(appointment);
        await _context.SaveChangesAsync();

        return (true, "Randevunuz başarıyla oluşturuldu (Durum: Bekliyor).");
    }

    public async Task UpdateStatusAsync(int appointmentId, string newStatus)
    {
        var appointment = await _context.Appointments.FindAsync(appointmentId);
        if (appointment != null)
        {
            appointment.Status = newStatus;
            await _context.SaveChangesAsync();
        }
    }

    public async Task AddExaminationNoteAsync(int appointmentId, string note)
    {
        var appointment = await _context.Appointments.FindAsync(appointmentId);
        if (appointment != null)
        {
            appointment.ExaminationNote = note;
            await _context.SaveChangesAsync();
        }
    }
} 