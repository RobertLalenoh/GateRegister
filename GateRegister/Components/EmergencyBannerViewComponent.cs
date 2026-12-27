using GateRegister.Data;
using GateRegister.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GateRegister.Components;

/// <summary>Red bar at the top of every page while a high or critical incident is open.</summary>
// A view component is a small, reusable piece of page with its own C# logic.
// The layout calls it with @await Component.InvokeAsync("EmergencyBanner"), so the banner
// appears on every page without each controller having to load incidents.
public class EmergencyBannerViewComponent(AppDbContext db) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        // AsNoTracking: read-only query, EF does not need to watch these objects for changes (faster).
        // Only open incidents with severity High or Critical; newest first.
        var open = await db.Incidents.AsNoTracking()
            .Where(i => i.Status == IncidentStatus.Open && (i.Severity == Severity.High || i.Severity == Severity.Critical))
            .OrderByDescending(i => i.OccurredUtc)
            .ToListAsync();
        // Renders Views/Shared/Components/EmergencyBanner/Default.cshtml with the list as its model.
        return View(open);
    }
}
