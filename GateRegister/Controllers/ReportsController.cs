using GateRegister.Data;
using GateRegister.Models;
using GateRegister.Services;
using GateRegister.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Reports per day, week, month or year, as PDF: all visits plus all incidents in the period.</summary>
public class ReportsController(AppDbContext db, SiteClock clock, ReportPdfService pdf, IStringLocalizer<SharedResource> L) : AppController
{
    // GET /Reports: choose period + date; shows how many visits and incidents the report would contain.
    public async Task<IActionResult> Index(ReportPeriod period = ReportPeriod.Day, DateTime? date = null, PersonType? type = null)
    {
        var d = date ?? clock.Today.ToDateTime(TimeOnly.MinValue);
        var range = ReportRange.For(period, DateOnly.FromDateTime(d));
        return View(new ReportViewModel
        {
            Period = period, Date = d, Type = type,
            PeriodLabel = range.Label(L),
            VisitCount = await Query(range, type).CountAsync(),
            IncidentCount = await IncidentQuery(range).CountAsync()
        });
    }

    // GET /Reports/Pdf?period=Week&date=2026-11-24: generate and download the PDF.
    public async Task<IActionResult> Pdf(ReportPeriod period = ReportPeriod.Day, DateTime? date = null, PersonType? type = null)
    {
        var d = date ?? clock.Today.ToDateTime(TimeOnly.MinValue);
        var range = ReportRange.For(period, DateOnly.FromDateTime(d));
        var visits = await Query(range, type).OrderBy(v => v.CheckInUtc).ToListAsync();
        var people = type is null ? L["All"].Value : L[type switch
        {
            PersonType.Employee => "Employees",
            PersonType.Contractor => "Contractors",
            _ => "Visitors"
        }].Value;
        // Incidents are always included in full (the "People" filter applies to visits only).
        var incidents = await IncidentQuery(range).OrderBy(i => i.OccurredUtc).ToListAsync();
        var bytes = pdf.VisitsReport(range.Label(L), people, visits, incidents, CurrentUser);
        return File(bytes, "application/pdf", $"gate-register_{period.ToString().ToLowerInvariant()}_{range.Tag}.pdf");
    }

    // Shared query: visits that started inside the period. Local day boundaries are converted to UTC first.
    // Returns IQueryable, so Count or ToList on it still runs as one SQL query.
    private IQueryable<Visit> Query(ReportRange range, PersonType? type)
    {
        var fromUtc = clock.StartOfDayUtc(range.From);
        var toUtc = clock.StartOfDayUtc(range.ToExclusive);
        var q = db.Visits.AsNoTracking().Where(v => v.CheckInUtc >= fromUtc && v.CheckInUtc < toUtc);
        return type is null ? q : q.Where(v => v.PersonType == type);
    }

    // Incidents that happened inside the period.
    private IQueryable<Incident> IncidentQuery(ReportRange range)
    {
        var fromUtc = clock.StartOfDayUtc(range.From);
        var toUtc = clock.StartOfDayUtc(range.ToExclusive);
        return db.Incidents.AsNoTracking().Where(i => i.OccurredUtc >= fromUtc && i.OccurredUtc < toUtc);
    }
}
