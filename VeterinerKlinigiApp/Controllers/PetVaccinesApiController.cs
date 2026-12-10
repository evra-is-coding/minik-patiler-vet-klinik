using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using VeterinerKlinigiApp.Data;
using VeterinerKlinigiApp.DTOs;

namespace VeterinerKlinigiApp.Controllers;

[Route("api/pets")]
[ApiController]
public class PetVaccinesApiController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public PetVaccinesApiController(ApplicationDbContext context)
    {
        _context = context;
    }

    // GET: api/pets/{petId}/vaccines
    [HttpGet("{petId:int}/vaccines")]
    [ProducesResponseType(typeof(PetVaccineHistoryResponseDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<PetVaccineHistoryResponseDto>> GetPetVaccineHistory(int petId)
    {
        if (petId <= 0)
        {
            return BadRequest(new { message = "Geçerli bir 'petId' değeri (0'dan büyük) gönderilmelidir." });
        }

        var pet = await _context.Pets
            .AsNoTracking()
            .FirstOrDefaultAsync(p => p.Id == petId);

        if (pet == null)
        {
            return NotFound(new { message = $"{petId} ID'li evcil hayvan bulunamadı." });
        }

        var today = DateTime.Today;

        var records = await _context.VaccineRecords
            .AsNoTracking()
            .Where(v => v.PetId == petId)
            .OrderByDescending(v => v.AdministeredDate)
            .ToListAsync();

        var pastVaccines = records
            .Where(v => v.AdministeredDate.Date <= today)
            .OrderByDescending(v => v.AdministeredDate)
            .Select(v => new VaccineRecordItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDueDate = v.NextDueDate,
                DaysUntilNextDue = v.NextDueDate.HasValue
                    ? (v.NextDueDate.Value.Date - today).Days
                    : null,
                Status = "Uygulandı"
            })
            .ToList();

        var upcomingVaccines = records
            .Where(v => v.NextDueDate.HasValue && v.NextDueDate.Value.Date >= today)
            .OrderBy(v => v.NextDueDate)
            .Select(v => new VaccineRecordItemDto
            {
                Id = v.Id,
                VaccineName = v.VaccineName,
                AdministeredDate = v.AdministeredDate,
                NextDueDate = v.NextDueDate,
                DaysUntilNextDue = (v.NextDueDate!.Value.Date - today).Days,
                Status = v.NextDueDate.Value.Date == today ? "Bugün" : "Yaklaşan Doz"
            })
            .ToList();

        var response = new PetVaccineHistoryResponseDto
        {
            PetId = pet.Id,
            PetName = pet.Name,
            Species = pet.Species,
            Breed = pet.Breed,
            TotalVaccineCount = records.Count,
            PastVaccineCount = pastVaccines.Count,
            UpcomingVaccineCount = upcomingVaccines.Count,
            PastVaccines = pastVaccines,
            UpcomingVaccines = upcomingVaccines
        };

        return Ok(response);
    }
}
