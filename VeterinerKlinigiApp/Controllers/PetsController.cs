using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiApp.Models;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Controllers;

[Authorize]
public class PetsController : Controller
{
    private readonly IPetManagementService _petService;
    private readonly IWebHostEnvironment _env;

    public PetsController(IPetManagementService petService, IWebHostEnvironment env)
    {
        _petService = petService;
        _env = env;
    }

    private string CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

    public async Task<IActionResult> Index()
    {
        var pets = await _petService.GetPetsByOwnerIdAsync(CurrentUserId);
        return View(pets);
    }

    public async Task<IActionResult> Details(int id)
    {
        var pet = await _petService.GetPetByIdAsync(id);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        return View(pet);
    }

    public IActionResult Create()
    {
        return View(new Pet());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(Pet pet, IFormFile? photoFile)
    {
        pet.OwnerId = CurrentUserId;
        ModelState.Remove(nameof(Pet.OwnerId));

        if (!ModelState.IsValid)
            return View(pet);

        if (photoFile != null && photoFile.Length > 0)
        {
            var uploadedUrl = await SavePhotoAsync(photoFile);
            if (uploadedUrl == null)
            {
                ModelState.AddModelError("photoFile", "Yalnızca .jpg, .jpeg, .png veya .webp formatında en fazla 5 MB fotoğraf yükleyebilirsiniz.");
                return View(pet);
            }
            pet.PhotoUrl = uploadedUrl;
        }

        await _petService.AddPetAsync(pet);
        TempData["SuccessMessage"] = $"{pet.Name} başarıyla kaydedildi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Edit(int id)
    {
        var pet = await _petService.GetPetByIdAsync(id);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        return View(pet);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, Pet pet, IFormFile? photoFile)
    {
        if (id != pet.Id) return BadRequest();

        var existingPet = await _petService.GetPetByIdAsync(id);
        if (existingPet == null) return NotFound();
        if (existingPet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        ModelState.Remove(nameof(Pet.OwnerId));
        if (!ModelState.IsValid)
        {
            pet.PhotoUrl = existingPet.PhotoUrl;
            return View(pet);
        }

        if (photoFile != null && photoFile.Length > 0)
        {
            var uploadedUrl = await SavePhotoAsync(photoFile);
            if (uploadedUrl == null)
            {
                ModelState.AddModelError("photoFile", "Yalnızca .jpg, .jpeg, .png veya .webp formatında en fazla 5 MB fotoğraf yükleyebilirsiniz.");
                pet.PhotoUrl = existingPet.PhotoUrl;
                return View(pet);
            }
            existingPet.PhotoUrl = uploadedUrl;
        }

        existingPet.Name = pet.Name;
        existingPet.Species = pet.Species;
        existingPet.Breed = pet.Breed;
        existingPet.BirthDate = pet.BirthDate;
        existingPet.Weight = pet.Weight;

        await _petService.UpdatePetAsync(existingPet);
        TempData["SuccessMessage"] = $"{existingPet.Name} bilgileri güncellendi.";
        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> Delete(int id)
    {
        var pet = await _petService.GetPetByIdAsync(id);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        return View(pet);
    }

    [HttpPost, ActionName("Delete")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var pet = await _petService.GetPetByIdAsync(id);
        if (pet == null) return NotFound();
        if (pet.OwnerId != CurrentUserId && !User.IsInRole("Admin")) return Forbid();

        await _petService.DeletePetAsync(id);
        TempData["SuccessMessage"] = $"{pet.Name} kaydı silindi.";
        return RedirectToAction(nameof(Index));
    }

    private async Task<string?> SavePhotoAsync(IFormFile file)
    {
        var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!allowedExtensions.Contains(ext) || file.Length > 5 * 1024 * 1024)
            return null;

        var uploadsFolder = Path.Combine(_env.WebRootPath, "uploads", "pets");
        Directory.CreateDirectory(uploadsFolder);

        var fileName = $"{Guid.NewGuid()}{ext}";
        var filePath = Path.Combine(uploadsFolder, fileName);

        await using var stream = new FileStream(filePath, FileMode.Create);
        await file.CopyToAsync(stream);

        return $"/uploads/pets/{fileName}";
    }
}
