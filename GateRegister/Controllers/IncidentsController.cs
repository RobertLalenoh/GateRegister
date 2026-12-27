using GateRegister.Data;
using GateRegister.Models;
using GateRegister.Services;
using GateRegister.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Emergencies and accidents: report, follow up, close, print.</summary>
public class IncidentsController(AppDbContext db, GateService gate, SiteClock clock, ReportPdfService pdf,
    IConfiguration config, IStringLocalizer<SharedResource> L) : AppController
{
    // GET /Incidents: list with optional search text, status and type filters (from the query string).
    public async Task<IActionResult> Index(string? q, IncidentStatus? status, IncidentType? type)
    {
        var query = db.Incidents.AsNoTracking();
        if (status is not null) query = query.Where(i => i.Status == status);
        if (type is not null) query = query.Where(i => i.Type == type);
        if (!string.IsNullOrWhiteSpace(q))
        {
            // EF.Functions.Like = SQL LIKE, case-insensitive in SQLite.
            var pattern = $"%{q.Trim()}%";
            query = query.Where(i => EF.Functions.Like(i.Number, pattern) || EF.Functions.Like(i.Location, pattern) ||
                                     EF.Functions.Like(i.Description, pattern) ||
                                     (i.PeopleInvolved != null && EF.Functions.Like(i.PeopleInvolved, pattern)));
        }
        return View(new IncidentListViewModel
        {
            Q = q, Status = status, Type = type,
            Items = await query.OrderByDescending(i => i.OccurredUtc).ToListAsync(),
            OpenCount = await db.Incidents.CountAsync(i => i.Status == IncidentStatus.Open),
            TotalCount = await db.Incidents.CountAsync()
        });
    }

    // GET: new incident form, time pre-filled with "now" (local time, seconds dropped).
    public IActionResult Create()
    {
        LoadLists();
        var now = clock.Now;
        return View("Edit", new IncidentEditViewModel { OccurredLocal = now.AddSeconds(-now.Second).AddMilliseconds(-now.Millisecond) });
    }

    // GET /Incidents/Edit/5: existing incident with its follow-up log.
    public async Task<IActionResult> Edit(int id)
    {
        var i = await db.Incidents.Include(x => x.Log).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (i is null) return NotFound();
        LoadLists();
        return View(ToViewModel(i));
    }

    // POST for new and existing incidents.
    [HttpPost]
    public async Task<IActionResult> Save(IncidentEditViewModel m)
    {
        Incident? i = null;
        if (m.Id is int id)
        {
            i = await db.Incidents.Include(x => x.Log).FirstOrDefaultAsync(x => x.Id == id);
            if (i is null) return NotFound();
        }
        if (!ModelState.IsValid)
        {
            LoadLists();
            if (i is not null) { m.Number = i.Number; m.Log = i.Log.OrderBy(l => l.AtUtc).ToList(); m.ReportedBy = i.ReportedBy; m.ReportedUtc = i.ReportedUtc; }
            return View("Edit", m);
        }

        // New incident: assign the next number and record who reported it and when.
        var isNew = i is null;
        if (i is null)
        {
            i = new Incident { Number = await gate.NextIncidentNumberAsync(), ReportedBy = CurrentUser, ReportedUtc = clock.UtcNow };
            db.Incidents.Add(i);
        }
        i.Type = m.Type;
        i.Severity = m.Severity;
        // The form works in Jakarta time; the database stores UTC.
        i.OccurredUtc = clock.ToUtc(m.OccurredLocal!.Value);
        i.Location = m.Location.Trim();
        i.PeopleInvolved = m.PeopleInvolved?.Trim();
        i.Description = m.Description.Trim();
        i.ActionsTaken = m.ActionsTaken?.Trim();
        i.ServicesCalled = m.ServicesFlags;
        i.Notified = m.NotifiedFlags;

        // Closing records when and by whom; reopening clears that again.
        if (!isNew)
        {
            if (m.Status == IncidentStatus.Closed && i.Status == IncidentStatus.Open) { i.ClosedUtc = clock.UtcNow; i.ClosedBy = CurrentUser; }
            if (m.Status == IncidentStatus.Open) { i.ClosedUtc = null; i.ClosedBy = null; }
            i.Status = m.Status;
        }
        await db.SaveChangesAsync();

        // Serious new incident: a red message reminding the guard to inform the security manager.
        if (isNew && m.Severity >= Severity.High)
            Flash(L["Incident {0} registered. Inform the security manager now.", i.Number], "danger");
        else
            Flash(L["Incident {0} saved.", i.Number]);
        return RedirectToAction(nameof(Edit), new { id = i.Id });
    }

    // POST: add one follow-up update to the log.
    [HttpPost]
    public async Task<IActionResult> AddLog(int id, string text)
    {
        var i = await db.Incidents.FindAsync(id);
        if (i is null) return NotFound();
        if (!string.IsNullOrWhiteSpace(text))
        {
            db.IncidentLog.Add(new IncidentLogEntry { IncidentId = id, AtUtc = clock.UtcNow, Text = text.Trim(), By = CurrentUser });
            await db.SaveChangesAsync();
        }
        return RedirectToAction(nameof(Edit), new { id });
    }

    // GET: the incident as PDF. File(bytes, contentType, fileName) makes the browser download it.
    public async Task<IActionResult> Pdf(int id)
    {
        var i = await db.Incidents.Include(x => x.Log).AsNoTracking().FirstOrDefaultAsync(x => x.Id == id);
        if (i is null) return NotFound();
        return File(pdf.IncidentReport(i, CurrentUser), "application/pdf", $"{i.Number}.pdf");
    }

    private void LoadLists() =>
        ViewBag.Locations = config.GetSection("Site:Locations").Get<string[]>() ?? [];

    // Copy an incident entity into the form model; [Flags] values are split into separate checkboxes.
    private IncidentEditViewModel ToViewModel(Incident i) => new()
    {
        Id = i.Id, Number = i.Number, Type = i.Type, Severity = i.Severity,
        OccurredLocal = clock.ToLocal(i.OccurredUtc), Location = i.Location, PeopleInvolved = i.PeopleInvolved,
        Description = i.Description, ActionsTaken = i.ActionsTaken,
        Ambulance = i.ServicesCalled.HasFlag(EmergencyServices.Ambulance),
        FireBrigade = i.ServicesCalled.HasFlag(EmergencyServices.FireBrigade),
        Police = i.ServicesCalled.HasFlag(EmergencyServices.Police),
        SecurityManager = i.Notified.HasFlag(NotifiedParties.SecurityManager),
        HeadOfMission = i.Notified.HasFlag(NotifiedParties.HeadOfMission),
        Host = i.Notified.HasFlag(NotifiedParties.Host),
        Facilities = i.Notified.HasFlag(NotifiedParties.Facilities),
        Status = i.Status, ReportedBy = i.ReportedBy, ReportedUtc = i.ReportedUtc, ClosedUtc = i.ClosedUtc,
        Log = i.Log.OrderBy(l => l.AtUtc).ToList()
    };
}
