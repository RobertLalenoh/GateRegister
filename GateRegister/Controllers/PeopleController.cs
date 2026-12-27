using GateRegister.Data;
using GateRegister.Models;
using GateRegister.Services;
using GateRegister.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Registrations: create and edit registered employees and contractors.</summary>
public class PeopleController(AppDbContext db, GateService gate, SiteClock clock, IStringLocalizer<SharedResource> L) : AppController
{
    public async Task<IActionResult> Index(string? q, PersonType? type, string status = "all")
    {
        // Build the query step by step; nothing runs in the database until ToListAsync().
        // Include(...) loads the contact person in the same SQL query (JOIN).
        var query = db.People.AsNoTracking().Include(p => p.ContactPerson).Where(p => p.Type != PersonType.Visitor);
        if (type is not null) query = query.Where(p => p.Type == type);
        if (!string.IsNullOrWhiteSpace(q))
        {
            // EF.Functions.Like = SQL LIKE, case-insensitive in SQLite ("budi" finds "Budi").
            var pattern = $"%{q.Trim()}%";
            query = query.Where(p => EF.Functions.Like(p.Name, pattern) ||
                                     (p.BadgeNo != null && EF.Functions.Like(p.BadgeNo, pattern)) ||
                                     (p.Company != null && EF.Functions.Like(p.Company, pattern)) ||
                                     (p.Department != null && EF.Functions.Like(p.Department, pattern)));
        }
        var today = clock.Today;
        // The status filter is applied in memory because GetRefusal is C# code that SQL cannot run.
        var items = (await query.OrderBy(p => p.Type).ThenBy(p => p.Name).ToListAsync())
            .Select(p => (Person: p, Refusal: GateService.GetRefusal(p, today)))
            .Where(x => status == "all" || (status == "valid") == (x.Refusal == Refusal.None))
            .ToList();

        return View(new PersonListViewModel { Q = q, Type = type, Status = status, Items = items });
    }

    // GET /People/Create?type=Contractor: empty form with the next free badge number filled in.
    // Create and Edit share one view (Edit.cshtml); Id == null means "new".
    public async Task<IActionResult> Create(PersonType type = PersonType.Employee)
    {
        if (type == PersonType.Visitor) type = PersonType.Employee;
        var model = new PersonEditViewModel
        {
            Type = type,
            BadgeNo = type == PersonType.Contractor ? await gate.NextBadgeNoAsync() : null,   // employees: no badge no.
            ValidFrom = clock.Today.ToDateTime(TimeOnly.MinValue),
            IsActive = true
        };
        await LoadListsAsync(type, null);
        return View("Edit", model);
    }

    public async Task<IActionResult> Edit(int id)
    {
        var p = await db.People.FindAsync(id);
        if (p is null || p.Type == PersonType.Visitor) return NotFound();
        await LoadListsAsync(p.Type, p.Id);
        return View(new PersonEditViewModel
        {
            Id = p.Id, Type = p.Type, Name = p.Name, Company = p.Company, Department = p.Department, ContactPersonId = p.ContactPersonId,
            BadgeNo = p.BadgeNo, Phone = p.Phone, IsActive = p.IsActive, Note = p.Note,
            ValidFrom = p.ValidFrom?.ToDateTime(TimeOnly.MinValue),
            ValidUntil = p.ValidUntil?.ToDateTime(TimeOnly.MinValue)
        });
    }

    // POST for both new and existing people.
    [HttpPost]
    public async Task<IActionResult> Save(PersonEditViewModel m)
    {
        Person? p = null;
        if (m.Id is int id)
        {
            p = await db.People.FindAsync(id);
            if (p is null) return NotFound();
            m.Type = p.Type;                      // the type cannot change once created
        }
        if (m.Type == PersonType.Visitor) return BadRequest();

        // Rules that depend on several fields or on the database are checked here and added to ModelState,
        // so they appear next to the right field just like the attribute checks.
        // Business rules
        var con = m.Type == PersonType.Contractor;
        // Company is required for everyone; department only for employees.
        if (string.IsNullOrWhiteSpace(m.Company))
            ModelState.AddModelError(nameof(m.Company), L["Enter the company."]);
        if (!con && string.IsNullOrWhiteSpace(m.Department))
            ModelState.AddModelError(nameof(m.Department), L["Enter the department."]);
        if (con && m.ContactPersonId is null)
            ModelState.AddModelError(nameof(m.ContactPersonId), L["Choose the internal contact person."]);
        if (con && m.ValidUntil is null)
            ModelState.AddModelError(nameof(m.ValidUntil), L["Contractors need a \"valid until\" date."]);
        if (m.ValidFrom is { } f && m.ValidUntil is { } u && u < f)
            ModelState.AddModelError(nameof(m.ValidUntil), L["\"Valid until\" must be on or after \"valid from\"."]);

        // Badge numbers only for contractors: filled in automatically when empty, and unique
        // (ignoring the person being edited). Employees have no badge number.
        string? badge = null;
        if (con)
        {
            badge = string.IsNullOrWhiteSpace(m.BadgeNo) ? await gate.NextBadgeNoAsync() : m.BadgeNo.Trim().ToUpperInvariant();
            if (await db.People.AnyAsync(x => x.BadgeNo == badge && x.Id != (m.Id ?? 0)))
                ModelState.AddModelError(nameof(m.BadgeNo), L["Badge no. {0} is already used.", badge]);
        }

        if (!ModelState.IsValid)
        {
            await LoadListsAsync(m.Type, m.Id);
            return View("Edit", m);
        }

        // ??= : if p is null (new person), create and add one. Then copy the form values onto the entity.
        p ??= db.People.Add(new Person { Type = m.Type }).Entity;
        p.Name = m.Name.Trim();
        p.Company = m.Company?.Trim();
        p.Department = con ? null : m.Department?.Trim();
        p.ContactPersonId = con ? m.ContactPersonId : null;
        p.BadgeNo = badge;
        p.Phone = m.Phone?.Trim();
        p.ValidFrom = m.ValidFrom is { } vf ? DateOnly.FromDateTime(vf) : null;
        p.ValidUntil = m.ValidUntil is { } vu ? DateOnly.FromDateTime(vu) : null;
        p.IsActive = m.IsActive;
        p.Note = m.Note?.Trim();
        await db.SaveChangesAsync();

        Flash(L["{0} saved.", p.Name]);
        return RedirectToAction(nameof(Index));
    }

    // Dropdown of active employees for "contact person", and existing departments/companies for suggestions.
    private async Task LoadListsAsync(PersonType type, int? selfId)
    {
        var contacts = await db.People.AsNoTracking()
            .Where(p => p.Type == PersonType.Employee && p.IsActive && p.Id != (selfId ?? 0))
            .OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync();
        ViewBag.Contacts = new SelectList(contacts, "Id", "Name");
        // Suggestions for the Company and Department fields (existing values).
        ViewBag.Companies = await db.People.AsNoTracking()
            .Where(p => p.Type == type && p.Company != null)
            .Select(p => p.Company!).Distinct().OrderBy(o => o).ToListAsync();
        ViewBag.Departments = await db.People.AsNoTracking()
            .Where(p => p.Department != null)
            .Select(p => p.Department!).Distinct().OrderBy(o => o).ToListAsync();
    }
}
