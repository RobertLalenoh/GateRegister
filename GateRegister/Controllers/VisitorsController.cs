using GateRegister.Data;
using GateRegister.Models;
using GateRegister.Services;
using GateRegister.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Walk-in visitors (no appointment): registered and checked in by the guard in one step.</summary>
public class VisitorsController(AppDbContext db, GateService gate, IStringLocalizer<SharedResource> L) : AppController
{
    // GET /Visitors/Create: show the empty form.
    public async Task<IActionResult> Create()
    {
        await LoadHostsAsync();
        return View(new WalkInViewModel());
    }

    // POST: model binding fills WalkInViewModel from the form fields (matched by name)
    // and runs the [Required]/[MaxLength] checks into ModelState.
    [HttpPost]
    public async Task<IActionResult> Create(WalkInViewModel model)
    {
        // Invalid input: show the same form again with the entered values and error messages.
        if (!ModelState.IsValid)
        {
            await LoadHostsAsync();
            return View(model);
        }
        var visit = await gate.RegisterWalkInAsync(model, CurrentUser);
        Flash(L["{0} checked in.", visit.Name]);
        return RedirectToAction("Index", "Home", new { tab = "in" });
    }

    // Fill the "Visiting" dropdown. SelectList(items, valueField, textField) is what asp-items expects.
    // ViewBag is a simple dynamic bag for extra data the view needs besides its model.
    private async Task LoadHostsAsync()
    {
        var hosts = await db.People.AsNoTracking()
            .Where(p => p.Type == PersonType.Employee && p.IsActive)
            .OrderBy(p => p.Name).Select(p => new { p.Id, p.Name }).ToListAsync();
        ViewBag.Hosts = new SelectList(hosts, "Id", "Name");
    }
}
