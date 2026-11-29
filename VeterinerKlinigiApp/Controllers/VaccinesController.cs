using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.Models;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Controllers;

[Authorize]
public class VaccinesController : Controller
{
    private readonly IPetManagementService _petService;
    private readonly ApplicationDbContext _context;

    public VaccinesController(IPetManagementService petService, ApplicationDbContext context)
    {
        _petService = petService;
        _context = context;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Create(int petId)
    {
        var pet = await _petService.GetPetByIdAsync(petId);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        ViewBag.PetName = pet.Name;
        return View(new VaccineRecord
        {
            PetId = petId,
            AdministeredDate = DateTime.Today
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(VaccineRecord record)
    {
        var pet = await _petService.GetPetByIdAsync(record.PetId);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        if (!ModelState.IsValid)
        {
            ViewBag.PetName = pet.Name;
            return View(record);
        }

        await _petService.AddVaccineRecordAsync(record);
        TempData["SuccessMessage"] = $"{pet.Name} için '{record.VaccineName}' aşısı kaydedildi.";
        return RedirectToAction("Details", "Pets", new { id = record.PetId });
    }

    public async Task<IActionResult> Edit(int id)
    {
        var record = await _context.VaccineRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (record == null || record.Pet == null) return NotFound();
        if (record.Pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        ViewBag.PetName = record.Pet.Name;
        return View(record);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, VaccineRecord record)
    {
        if (id != record.Id) return BadRequest();

        var existing = await _context.VaccineRecords
            .Include(v => v.Pet)
            .FirstOrDefaultAsync(v => v.Id == id);

        if (existing == null || existing.Pet == null) return NotFound();
        if (existing.Pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        if (!ModelState.IsValid)
        {
            ViewBag.PetName = existing.Pet.Name;
            return View(record);
        }

        existing.VaccineName = record.VaccineName;
        existing.AdministeredDate = record.AdministeredDate;
        existing.NextDueDate = record.NextDueDate;

        await _context.SaveChangesAsync();
        TempData["SuccessMessage"] = "Aşı kaydı güncellendi.";
        return RedirectToAction("Details", "Pets", new { id = existing.PetId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id, int petId)
    {
        var pet = await _petService.GetPetByIdAsync(petId);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        await _petService.DeleteVaccineRecordAsync(id);
        TempData["SuccessMessage"] = "Aşı kaydı silindi.";
        return RedirectToAction("Details", "Pets", new { id = petId });
    }
}
