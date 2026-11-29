using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;

namespace VeterinerKlinigiApp.Controllers;

[Authorize(Roles = "Veteriner,Admin")]
public class ExaminationNotesController : Controller
{
    private readonly ApplicationDbContext _context;

    public ExaminationNotesController(ApplicationDbContext context)
    {
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index()
    {
        var query = _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Include(a => a.Veterinarian)
            .AsQueryable();

        if (!User.IsInRole("Admin"))
        {
            query = query.Where(a => a.Veterinarian != null && a.Veterinarian.UserId == CurrentUserId);
        }

        var appointments = await query
            .OrderByDescending(a => a.AppointmentDate)
            .ToListAsync();

        return View(appointments);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Pet)
            .Include(a => a.ClinicService)
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();
        if (!User.IsInRole("Admin") && appointment.Veterinarian?.UserId != CurrentUserId)
            return Forbid();

        return View(appointment);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, string? examinationNote, bool markCompleted = true)
    {
        var appointment = await _context.Appointments
            .Include(a => a.Veterinarian)
            .FirstOrDefaultAsync(a => a.Id == id);

        if (appointment == null) return NotFound();
        if (!User.IsInRole("Admin") && appointment.Veterinarian?.UserId != CurrentUserId)
            return Forbid();

        if (string.IsNullOrWhiteSpace(examinationNote))
        {
            ModelState.AddModelError("examinationNote", "Muayene notu boş bırakılamaz.");
            return View(await _context.Appointments
                .Include(a => a.Pet)
                .Include(a => a.ClinicService)
                .Include(a => a.Veterinarian)
                .FirstAsync(a => a.Id == id));
        }

        appointment.ExaminationNote = examinationNote.Trim();
        if (markCompleted)
        {
            appointment.Status = "Tamamlandı";
        }

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Muayene notu kaydedildi.";
        return RedirectToAction(nameof(Index));
    }
}
