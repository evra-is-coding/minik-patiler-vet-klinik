using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.DTOs;

namespace VeterinerKlinigiApp.Controllers;

[Route("api/reports")]
[ApiController]
public class ReportsApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public ReportsApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/reports/available-veterinarians?serviceId=1&date=2026-12-15
    [HttpGet("available-veterinarians")]
    public async Task<ActionResult<IEnumerable<AvailableVeterinarianDto>>> GetAvailableVeterinarians(
        [FromQuery] int serviceId,
        [FromQuery] DateTime? date)
    {
        if (serviceId <= 0 || date == null)
        {
            return BadRequest(new { message = "Geçerli bir 'serviceId' ve 'date' parametresi zorunludur." });
        }

        var service = await _context.ClinicServices
            .Include(s => s.Clinic)
            .FirstOrDefaultAsync(s => s.Id == serviceId);

        if (service == null)
        {
            return NotFound(new { message = $"{serviceId} ID'li hizmet bulunamadı." });
        }

        var targetDate = date.Value.Date;
        var dayStart = targetDate;
        var dayEnd = targetDate.AddDays(1);
        var duration = service.DurationMinutes > 0 ? service.DurationMinutes : 30;

        var candidateVets = await _context.Veterinarians
            .Include(v => v.Clinic)
            .Include(v => v.VeterinarianServices)
            .Include(v => v.Availabilities)
            .Where(v => v.ClinicId == service.ClinicId &&
                        v.VeterinarianServices.Any(vs => vs.ClinicServiceId == serviceId))
            .OrderBy(v => v.FullName)
            .ToListAsync();

        var vetIds = candidateVets.Select(v => v.Id).ToList();

        var dayAppointments = await _context.Appointments
            .Include(a => a.ClinicService)
            .Where(a => vetIds.Contains(a.VeterinarianId) &&
                        a.Status != "Reddedildi" &&
                        a.AppointmentDate >= dayStart &&
                        a.AppointmentDate < dayEnd)
            .ToListAsync();

        var result = new List<AvailableVeterinarianDto>();

        foreach (var vet in candidateVets)
        {
            var vetAvailabilities = vet.Availabilities
                .Where(a => a.StartTime < dayEnd && a.EndTime > dayStart)
                .OrderBy(a => a.StartTime)
                .ToList();

            var vetAppointments = dayAppointments
                .Where(a => a.VeterinarianId == vet.Id)
                .ToList();

            var freeSlots = new List<TimeSlotDto>();

            foreach (var avail in vetAvailabilities)
            {
                var windowStart = avail.StartTime < dayStart ? dayStart : avail.StartTime;
                var windowEnd = avail.EndTime > dayEnd ? dayEnd : avail.EndTime;

                var cursor = windowStart;
                while (cursor.AddMinutes(duration) <= windowEnd)
                {
                    var slotStart = cursor;
                    var slotEnd = cursor.AddMinutes(duration);

                    var hasConflict = vetAppointments.Any(app =>
                    {
                        var appStart = app.AppointmentDate;
                        var appDuration = app.ClinicService?.DurationMinutes > 0 ? app.ClinicService.DurationMinutes : 30;
                        var appEnd = appStart.AddMinutes(appDuration);
                        return slotStart < appEnd && slotEnd > appStart;
                    });

                    if (!hasConflict)
                    {
                        freeSlots.Add(new TimeSlotDto
                        {
                            StartTime = slotStart,
                            EndTime = slotEnd
                        });
                    }

                    cursor = cursor.AddMinutes(duration);
                }
            }

            if (freeSlots.Any())
            {
                result.Add(new AvailableVeterinarianDto
                {
                    VeterinarianId = vet.Id,
                    FullName = vet.FullName,
                    Specialty = vet.Specialty,
                    ClinicId = vet.ClinicId,
                    ClinicName = vet.Clinic?.Name ?? string.Empty,
                    ServiceId = service.Id,
                    ServiceName = service.Name,
                    DurationMinutes = duration,
                    ServicePrice = service.Price,
                    QueryDate = targetDate,
                    AvailableSlots = freeSlots
                });
            }
        }

        return Ok(result);
    }

    // GET: api/reports/service-revenue?serviceId=1 (serviceId verilmezse tüm hizmetler için rapor döner)
    [HttpGet("service-revenue")]
    public async Task<ActionResult<IEnumerable<ServiceRevenueReportDto>>> GetServiceRevenueReport(
        [FromQuery] int? serviceId)
    {
        if (serviceId.HasValue && serviceId.Value <= 0)
        {
            return BadRequest(new { message = "'serviceId' pozitif bir tam sayı olmalıdır." });
        }

        var servicesQuery = _context.ClinicServices
            .Include(s => s.Clinic)
            .Include(s => s.Appointments)
            .AsQueryable();

        if (serviceId.HasValue)
        {
            var exists = await servicesQuery.AnyAsync(s => s.Id == serviceId.Value);
            if (!exists)
            {
                return NotFound(new { message = $"{serviceId.Value} ID'li hizmet bulunamadı." });
            }

            servicesQuery = servicesQuery.Where(s => s.Id == serviceId.Value);
        }

        var services = await servicesQuery
            .OrderBy(s => s.Name)
            .ToListAsync();

        var report = services.Select(s =>
        {
            var activeAppointments = s.Appointments.Where(a => a.Status != "Reddedildi").ToList();
            var realizedAppointments = s.Appointments
                .Where(a => a.Status == "Onaylandı" || a.Status == "Tamamlandı")
                .ToList();

            return new ServiceRevenueReportDto
            {
                ServiceId = s.Id,
                ServiceName = s.Name,
                ClinicId = s.ClinicId,
                ClinicName = s.Clinic?.Name ?? string.Empty,
                UnitPrice = s.Price,
                TotalAppointments = activeAppointments.Count,
                PendingCount = s.Appointments.Count(a => a.Status == "Bekliyor"),
                ApprovedCount = s.Appointments.Count(a => a.Status == "Onaylandı"),
                CompletedCount = s.Appointments.Count(a => a.Status == "Tamamlandı"),
                RejectedCount = s.Appointments.Count(a => a.Status == "Reddedildi"),
                TotalRevenue = activeAppointments.Count * s.Price,
                RealizedRevenue = realizedAppointments.Count * s.Price
            };
        }).ToList();

        return Ok(report);
    }
}   