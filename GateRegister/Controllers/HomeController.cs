using GateRegister.Data;
using GateRegister.Models;
using GateRegister.Services;
using GateRegister.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Guard screen: who is outside / inside, one-tap check-in and check-out.</summary>
// Controllers handle HTTP requests. Each public method is an "action" reachable by URL:
// GET /Home/Index (or just /), POST /Home/CheckIn, POST /Home/CheckOut, GET /Home/Evacuation.
// Dependencies (database, services, translations) arrive through the primary constructor.
public class HomeController(AppDbContext db, GateService gate, SiteClock clock, IStringLocalizer<SharedResource> L) : AppController
{
    // GET: the guard screen. tab and type come from the query string (?tab=in&type=Contractor);
    // model binding converts the text to the right C# types.
    public async Task<IActionResult> Index(string tab = "out", PersonType? type = null)
    {
        tab = tab == "in" ? "in" : "out";
        var today = clock.Today;

        // Everyone inside = visits without check-out. ToHashSet gives fast "is this person inside?" lookups.
        var openVisits = await db.Visits.AsNoTracking()
            .Where(v => v.CheckOutUtc == null).OrderBy(v => v.CheckInUtc).ToListAsync();
        var insideIds = openVisits.Where(v => v.PersonId != null).Select(v => v.PersonId!.Value).ToHashSet();

        // All registered employees and contractors; the notes dictionary lets inside rows show the guard note too.
        var register = await db.People.AsNoTracking()
            .Where(p => p.Type != PersonType.Visitor).OrderBy(p => p.Name).ToListAsync();
        var notes = register.ToDictionary(p => p.Id, p => p.Note);

        // Build the rows for the "Outside" tab: registered people without an open visit, with their refusal status.
        // Blocked people (IsActive = false in Registrations) are left out of the check-in list entirely;
        // expired or not-yet-valid passes are still shown, with a red "refused" button.
        var outside = register.Where(p => p.IsActive && !insideIds.Contains(p.Id)).Select(p => new GuardRow
        {
            PersonId = p.Id, Name = p.Name, Type = p.Type, Organisation = p.OrganisationLine, BadgeNo = p.BadgeNo,
            Note = p.Note, ValidFrom = p.ValidFrom, ValidUntil = p.ValidUntil, Refusal = GateService.GetRefusal(p, today)
        }).ToList();

        // Rows for the "Inside" tab, including walk-in visitors (they have no PersonId).
        var inside = openVisits.Select(v => new GuardRow
        {
            VisitId = v.Id, PersonId = v.PersonId, Name = v.Name, Type = v.PersonType, Organisation = v.Organisation,
            Host = v.HostName, BadgeNo = v.BadgeNo ?? v.VisitorBadgeNo, InSinceUtc = v.CheckInUtc, Overstay = gate.IsOverstay(v),
            Note = v.PersonId is int id && notes.TryGetValue(id, out var n) ? n : null
        }).ToList();

        // Recent activity (last 24 hours)
        // Recent activity: check-ins, check-outs and incidents of the last 24 hours, merged and sorted, newest 8.
        var since = clock.UtcNow.AddHours(-24);
        var recent = await db.Visits.AsNoTracking()
            .Where(v => v.CheckInUtc >= since || v.CheckOutUtc >= since).ToListAsync();
        var incidents = await db.Incidents.AsNoTracking().Where(i => i.ReportedUtc >= since).ToListAsync();
        var feed = recent.Where(v => v.CheckInUtc >= since)
                .Select(v => new FeedItem(v.CheckInUtc, "IN", v.Name, Labels.Of(v.Method)))
            .Concat(recent.Where(v => v.CheckOutUtc >= since)
                .Select(v => new FeedItem(v.CheckOutUtc!.Value, "OUT", v.Name, Labels.Of(v.Method))))
            .Concat(incidents.Select(i => new FeedItem(i.ReportedUtc, "INCIDENT", $"{i.Number} · {L[Labels.Of(i.Type)]}", Labels.Of(i.Severity))))
            .OrderByDescending(f => f.AtUtc).Take(8).ToList();

        var employeesInside = inside.Count(r => r.Type == PersonType.Employee);
        // Fill the view model and render Views/Home/Index.cshtml with it.
        var vm = new GuardViewModel
        {
            Tab = tab,
            Type = type,
            Rows = (tab == "in" ? inside : outside).Where(r => type == null || r.Type == type).ToList(),
            OutsideCount = outside.Count,
            InsideCount = inside.Count,
            EmployeesInside = employeesInside,
            OthersInside = inside.Count - employeesInside,
            Alerts = outside.Count(r => r.Refusal == Refusal.Expired) + inside.Count(r => r.Overstay),
            Feed = feed
        };
        return View(vm);
    }

    // POST: the green "Check in" button. [HttpPost] = only reachable by submitting a form
    // (with the anti-forgery token), never by just opening a link.
    [HttpPost]
    public async Task<IActionResult> CheckIn(int personId, string tab = "out", PersonType? type = null)
    {
        var r = await gate.CheckInAsync(personId, CurrentUser);
        // Turn the outcome into a translated message for the next page.
        switch (r.Result)
        {
            case GateResult.CheckedIn: Flash(L["{0} checked in.", r.Name!]); break;
            case GateResult.AlreadyInside: Flash(L["{0} is already inside.", r.Name!], "warning"); break;
            case GateResult.Refused: Flash(L["{0}: {1}. Do not admit; call the supervisor.", r.Name!, L[Labels.Of(r.Refusal)]], "danger"); break;
            default: Flash(L["Person not found."], "danger"); break;
        }
        // Redirect back to the guard screen with the same tab and filter (Post-Redirect-Get).
        return RedirectToAction(nameof(Index), new { tab, type });
    }

    // POST: the "Check out" button; identifies the open visit, not the person.
    [HttpPost]
    public async Task<IActionResult> CheckOut(int visitId, string tab = "in", PersonType? type = null)
    {
        var r = await gate.CheckOutAsync(visitId, CurrentUser);
        switch (r.Result)
        {
            case GateResult.CheckedOut: Flash(L["{0} checked out.", r.Name!]); break;
            case GateResult.AlreadyOutside: Flash(L["{0} was already checked out.", r.Name!], "warning"); break;
            default: Flash(L["Visit not found."], "danger"); break;
        }
        return RedirectToAction(nameof(Index), new { tab, type });
    }

    /// <summary>Everyone on the premises now, for an evacuation headcount. Printable.</summary>
    public async Task<IActionResult> Evacuation()
    {
        var inside = await db.Visits.AsNoTracking().Where(v => v.CheckOutUtc == null)
            .OrderBy(v => v.PersonType).ThenBy(v => v.Name).ToListAsync();
        return View(inside);
    }

    // Error page used by UseExceptionHandler in production.
    public IActionResult Error() => View();
}
