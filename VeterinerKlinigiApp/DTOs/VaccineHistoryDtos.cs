namespace VeterinerKlinigiApp.DTOs;

public class VaccineRecordItemDto
{
    public int Id { get; set; }
    public string VaccineName { get; set; } = string.Empty;
    public DateTime AdministeredDate { get; set; }
    public DateTime? NextDueDate { get; set; }
    public int? DaysUntilNextDue { get; set; }
    public string Status { get; set; } = string.Empty;
}

public class PetVaccineHistoryResponseDto
{
    public int PetId { get; set; }
    public string PetName { get; set; } = string.Empty;
    public string Species { get; set; } = string.Empty;
    public string? Breed { get; set; }
    public int TotalVaccineCount { get; set; }
    public int PastVaccineCount { get; set; }
    public int UpcomingVaccineCount { get; set; }
    public List<VaccineRecordItemDto> PastVaccines { get; set; } = new();
    public List<VaccineRecordItemDto> UpcomingVaccines { get; set; } = new();
}
