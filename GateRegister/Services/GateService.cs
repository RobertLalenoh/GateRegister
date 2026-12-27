using GateRegister.Data;
using GateRegister.Models;
using GateRegister.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace GateRegister.Services;

// What happened when the guard tapped a button; the controller turns this into a message.
public enum GateResult { CheckedIn, CheckedOut, NotFound, Refused, AlreadyInside, AlreadyOutside }

// A record is a small immutable class with value equality; here it bundles result, name and refusal reason.
public record GateOutcome(GateResult Result, string? Name = null, Refusal Refusal = Refusal.None);

/// <summary>Check-in / check-out rules for the guard screen.</summary>
// Business rules for the gate, kept out of the controllers so they can be reused and tested.
// Primary constructor: db, clock and config are injected by ASP.NET Core and usable in all methods.
public class GateService(AppDbContext db, SiteClock clock, SettingsStore settings)
{
    // The overstay limit from the Settings page (default from appsettings.json).
    public int OverstayHours => settings.Current.OverstayHours;

    // Checks in order: blocked, pass expired, pass not yet valid. The first match wins.
    // "p.ValidUntil is { } until" is a pattern: true when not null, and puts the value in "until".
    public static Refusal GetRefusal(Person p, DateOnly today) =>
        !p.IsActive ? Refusal.Blocked
        : p.ValidUntil is { } until && until < today ? Refusal.Expired
        : p.ValidFrom is { } from && from > today ? Refusal.NotYetValid
        : Refusal.None;

    /// <summary>Contractors and visitors still inside after the overstay limit.</summary>
    public bool IsOverstay(Visit v) =>
        v.PersonType != PersonType.Employee && v.CheckOutUtc is null &&
        (clock.UtcNow - v.CheckInUtc).TotalHours > OverstayHours;

    // async/await: the database calls do not block the server thread while waiting.
    public async Task<GateOutcome> CheckInAsync(int personId, string guard)
    {
        var p = await db.People.FindAsync(personId);
        if (p is null) return new(GateResult.NotFound);

        var refusal = GetRefusal(p, clock.Today);
        if (refusal != Refusal.None) return new(GateResult.Refused, p.Name, refusal);

        // Prevent double check-in, e.g. when two gates tap the same person at the same time.
        if (await db.Visits.AnyAsync(v => v.PersonId == personId && v.CheckOutUtc == null))
            return new(GateResult.AlreadyInside, p.Name);

        // Copy name/organisation/badge into the visit, so reports stay correct if the person changes later.
        // Add() only marks the new row; SaveChangesAsync() actually writes it (INSERT) to the database.
        db.Visits.Add(new Visit
        {
            PersonId = p.Id, PersonType = p.Type, Name = p.Name, Organisation = p.OrganisationLine, BadgeNo = p.BadgeNo,
            CheckInUtc = clock.UtcNow, Method = RegistrationMethod.Manual, CheckedInBy = guard
        });
        await db.SaveChangesAsync();
        return new(GateResult.CheckedIn, p.Name);
    }

    public async Task<GateOutcome> CheckOutAsync(int visitId, string guard)
    {
        var v = await db.Visits.FindAsync(visitId);
        if (v is null) return new(GateResult.NotFound);
        if (v.CheckOutUtc is not null) return new(GateResult.AlreadyOutside, v.Name);

        // EF tracks the loaded object: changing a property and saving produces an UPDATE.
        v.CheckOutUtc = clock.UtcNow;
        v.CheckedOutBy = guard;
        await db.SaveChangesAsync();
        return new(GateResult.CheckedOut, v.Name);
    }

    public async Task<Visit> RegisterWalkInAsync(WalkInViewModel m, string guard)
    {
        // Look up the employee being visited to store their name with the visit.
        var host = m.HostId is int hostId ? await db.People.FindAsync(hostId) : null;
        var visit = new Visit
        {
            PersonType = PersonType.Visitor,
            Name = m.Name.Trim(),
            Organisation = m.Organisation?.Trim(),
            HostId = host?.Id,
            HostName = host?.Name,
            IdDocument = m.IdDocument?.Trim(),
            VisitorBadgeNo = m.VisitorBadgeNo?.Trim(),
            Purpose = m.Purpose?.Trim(),
            CheckInUtc = clock.UtcNow,
            Method = RegistrationMethod.WalkIn,
            CheckedInBy = guard
        };
        db.Visits.Add(visit);
        await db.SaveChangesAsync();
        return visit;
    }

    /// <summary>Next free contractor badge number, e.g. C2004. (Employees have no badge number.)</summary>
    public async Task<string> NextBadgeNoAsync()
    {
        const string prefix = "C";
        const int start = 2000;
        // Load existing numbers with this prefix, parse the digits after the letter, take the highest + 1.
        var numbers = await db.People.Where(p => p.BadgeNo != null && p.BadgeNo.StartsWith(prefix)).Select(p => p.BadgeNo!).ToListAsync();
        var max = numbers.Select(n => int.TryParse(n.AsSpan(1), out var x) ? x : 0).DefaultIfEmpty(start).Max();
        return $"{prefix}{Math.Max(max, start) + 1}";
    }

    // INC-{year}-{0001}: numbering restarts each year.
    public async Task<string> NextIncidentNumberAsync()
    {
        var year = clock.Now.Year;
        var prefix = $"INC-{year}-";
        var numbers = await db.Incidents.Where(i => i.Number.StartsWith(prefix)).Select(i => i.Number).ToListAsync();
        var max = numbers.Select(n => int.TryParse(n.AsSpan(prefix.Length), out var x) ? x : 0).DefaultIfEmpty(0).Max();
        return $"{prefix}{max + 1:0000}";
    }
}
