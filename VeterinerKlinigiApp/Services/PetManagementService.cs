using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.Models;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Services;

public class PetManagementService : IPetManagementService
{
    private readonly ApplicationDbContext _context;

    public PetManagementService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<List<Pet>> GetPetsByOwnerIdAsync(string ownerId)
    {
        return await _context.Pets
            .Where(p => p.OwnerId == ownerId)
            .Include(p => p.VaccineRecords)
            .OrderBy(p => p.Name)
            .ToListAsync();
    }

    public async Task<Pet?> GetPetByIdAsync(int id)
    {
        return await _context.Pets
            .Include(p => p.VaccineRecords.OrderByDescending(v => v.AdministeredDate))
            .Include(p => p.Appointments)
                .ThenInclude(a => a.ClinicService)
            .Include(p => p.Appointments)
                .ThenInclude(a => a.Veterinarian)
            .FirstOrDefaultAsync(p => p.Id == id);
    }

    public async Task AddPetAsync(Pet pet)
    {
        _context.Pets.Add(pet);
        await _context.SaveChangesAsync();
    }

    public async Task UpdatePetAsync(Pet pet)
    {
        _context.Pets.Update(pet);
        await _context.SaveChangesAsync();
    }

    public async Task DeletePetAsync(int id)
    {
        var pet = await _context.Pets.FindAsync(id);
        if (pet != null)
        {
            _context.Pets.Remove(pet);
            await _context.SaveChangesAsync();
        }
    }

    public async Task<List<VaccineRecord>> GetVaccinesByPetIdAsync(int petId)
    {
        return await _context.VaccineRecords
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();
    }

    public async Task AddVaccineRecordAsync(VaccineRecord record)
    {
        _context.VaccineRecords.Add(record);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteVaccineRecordAsync(int recordId)
    {
        var record = await _context.VaccineRecords.FindAsync(recordId);
        if (record != null)
        {
            _context.VaccineRecords.Remove(record);
            await _context.SaveChangesAsync();
        }
    }
}
