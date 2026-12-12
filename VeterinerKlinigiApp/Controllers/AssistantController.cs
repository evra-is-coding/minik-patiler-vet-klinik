using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using VeterinerKlinigiApp.Services.Interfaces;

namespace VeterinerKlinigiApp.Controllers;

[Authorize]
[Route("Assistant")]
public class AssistantController : Controller
{
    private readonly IPetManagementService _petService;
    private readonly IAppointmentManagementService _appointmentService;

    public AssistantController(
        IPetManagementService petService,
        IAppointmentManagementService appointmentService)
    {
        _petService = petService;
        _appointmentService = appointmentService;
    }

    public class AssistantQueryRequest
    {
        public string Message { get; set; } = string.Empty;
    }

    [HttpPost("Ask")]
    public async Task<IActionResult> Ask([FromBody] AssistantQueryRequest request)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrEmpty(userId))
        {
            return Unauthorized(new { reply = "Oturum bilginiz doğrulanamadı. Lütfen tekrar giriş yapın." });
        }

        var message = (request?.Message ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(message))
        {
            return BadRequest(new { reply = "Lütfen sormak istediğiniz soruyu yazın." });
        }

        var pets = await _petService.GetPetsByOwnerIdAsync(userId);
        var appointments = await _appointmentService.GetAppointmentsByOwnerIdAsync(userId);

        if (pets.Count == 0 && appointments.Count == 0)
        {
            return Ok(new
            {
                reply = "Sistemde kayıtlı bir evcil hayvanınız veya randevunuz bulunmuyor. 'Evcil Hayvanlarım' sekmesinden dostunuzu ekleyerek aşı ve randevu takibine başlayabilirsiniz."
            });
        }

        var q = message.ToLower(new System.Globalization.CultureInfo("tr-TR"));

        // Belirli bir hayvan adı soruda geçiyorsa ona odaklan
        var matchedPet = pets.FirstOrDefault(p => !string.IsNullOrWhiteSpace(p.Name) && q.Contains(p.Name.ToLower(new System.Globalization.CultureInfo("tr-TR"))));
        var targetPets = matchedPet != null ? new List<Models.Pet> { matchedPet } : pets;
        var targetAppointments = matchedPet != null
            ? appointments.Where(a => a.PetId == matchedPet.Id).ToList()
            : appointments;

        // 1. Aşı geçmişi ve yaklaşan aşılar
        if (q.Contains("aşı") || q.Contains("asi") || q.Contains("doz") || q.Contains("takvim"))
        {
            var lines = new List<string>();
            var today = DateTime.Today;

            foreach (var pet in targetPets)
            {
                var records = pet.VaccineRecords.OrderByDescending(v => v.AdministeredDate).ToList();
                if (records.Count == 0)
                {
                    lines.Add($"• {pet.Name}: Henüz kayıtlı aşı geçmişi bulunmuyor.");
                    continue;
                }

                var upcoming = records
                    .Where(r => r.NextDueDate.HasValue && r.NextDueDate.Value.Date >= today)
                    .OrderBy(r => r.NextDueDate)
                    .ToList();

                var past = records.Take(3).ToList();

                lines.Add($"🐾 {pet.Name} ({pet.Species}):");
                if (upcoming.Count > 0)
                {
                    foreach (var u in upcoming)
                    {
                        var daysLeft = (u.NextDueDate!.Value.Date - today).Days;
                        lines.Add($"  - Yaklaşan Aşı: {u.VaccineName} → {u.NextDueDate:dd.MM.yyyy} ({daysLeft} gün kaldı)");
                    }
                }
                else
                {
                    lines.Add("  - Yaklaşan planlı aşı tarihi bulunmuyor.");
                }

                foreach (var p in past)
                {
                    lines.Add($"  - Yapılan Aşı: {p.VaccineName} ({p.AdministeredDate:dd.MM.yyyy})");
                }
            }

            return Ok(new { reply = string.Join("\n", lines) });
        }

        // 2. Muayene notları
        if (q.Contains("muayene") || q.Contains("not") || q.Contains("teşhis") || q.Contains("teshis") || q.Contains("sonuç") || q.Contains("sonuc"))
        {
            var notedAppointments = targetAppointments
                .Where(a => !string.IsNullOrWhiteSpace(a.ExaminationNote))
                .OrderByDescending(a => a.AppointmentDate)
                .ToList();

            if (notedAppointments.Count == 0)
            {
                return Ok(new { reply = "Seçili evcil hayvanlarınız için henüz girilmiş bir veteriner muayene notu bulunmuyor." });
            }

            var lines = new List<string> { "📋 Veteriner Muayene Notları:" };
            foreach (var app in notedAppointments.Take(5))
            {
                var petName = app.Pet?.Name ?? "Evcil Hayvan";
                var serviceName = app.ClinicService?.Name ?? "Muayene";
                var vetName = app.Veterinarian?.FullName ?? "Veteriner Hekim";
                lines.Add($"• {app.AppointmentDate:dd.MM.yyyy} - {petName} ({serviceName} / {vetName}):\n  \"{app.ExaminationNote}\"");
            }

            return Ok(new { reply = string.Join("\n", lines) });
        }

        // 3. Randevu durumu
        if (q.Contains("randevu") || q.Contains("onay") || q.Contains("saat") || q.Contains("tarih"))
        {
            if (targetAppointments.Count == 0)
            {
                return Ok(new { reply = "Kayıtlı bir randevunuz bulunmuyor. 'Randevular' sekmesinden yeni randevu oluşturabilirsiniz." });
            }

            var lines = new List<string> { "📅 Randevu Bilgileriniz:" };
            foreach (var app in targetAppointments.OrderByDescending(a => a.AppointmentDate).Take(5))
            {
                var petName = app.Pet?.Name ?? "Evcil Hayvan";
                var serviceName = app.ClinicService?.Name ?? "Hizmet";
                var vetName = app.Veterinarian?.FullName ?? "Hekim";
                lines.Add($"• {app.AppointmentDate:dd.MM.yyyy HH:mm} | {petName} - {serviceName} ({vetName}) → Durum: {app.Status}");
            }

            return Ok(new { reply = string.Join("\n", lines) });
        }

        // 4. Genel özet / Hayvan durumu
        var summary = new List<string> { "🐾 Evcil Hayvanlarınızın Güncel Özeti:" };
        foreach (var pet in targetPets)
        {
            var nextVaccine = pet.VaccineRecords
                .Where(r => r.NextDueDate.HasValue && r.NextDueDate.Value.Date >= DateTime.Today)
                .OrderBy(r => r.NextDueDate)
                .FirstOrDefault();

            var petApps = appointments.Where(a => a.PetId == pet.Id).OrderByDescending(a => a.AppointmentDate).ToList();
            var lastApp = petApps.FirstOrDefault();

            var vaccineText = nextVaccine != null
                ? $"{nextVaccine.VaccineName} ({nextVaccine.NextDueDate:dd.MM.yyyy})"
                : "Yaklaşan aşı yok";

            var appText = lastApp != null
                ? $"{lastApp.AppointmentDate:dd.MM.yyyy HH:mm} ({lastApp.Status})"
                : "Randevu kaydı yok";

            summary.Add($"• {pet.Name} ({pet.Species}{(string.IsNullOrWhiteSpace(pet.Breed) ? "" : $" - {pet.Breed}")}):\n  - Sıradaki Aşı: {vaccineText}\n  - Son/Yaklaşan Randevu: {appText}");
        }

        summary.Add("\nDetay için 'yaklaşan aşılar', 'randevu durumum' veya 'muayene notları' şeklinde sorabilirsiniz.");
        return Ok(new { reply = string.Join("\n", summary) });
    }
}