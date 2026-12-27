using System.Text;
using GateRegister.Services;
using GateRegister.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Settings page: the overstay limit (hours), and the CSV import of employees and contractors.</summary>
public class SettingsController(SettingsStore settings, PeopleImportService importer, IStringLocalizer<SharedResource> L) : AppController
{
    // GET /Settings: the form, filled in with the current value (the default until someone saves).
    public IActionResult Index() => View(new SettingsViewModel
    {
        OverstayHours = settings.Current.OverstayHours,
        DefaultOverstayHours = settings.Defaults.OverstayHours
    });

    // POST: save. reset=true (the "Restore default" button) puts back the value from appsettings.json.
    [HttpPost]
    public IActionResult Index(SettingsViewModel m, bool reset = false)
    {
        if (reset)
        {
            settings.Save(settings.Current with { OverstayHours = settings.Defaults.OverstayHours });
            Flash(L["Settings saved."]);
            return RedirectToAction(nameof(Index));
        }

        if (!ModelState.IsValid)
        {
            m.DefaultOverstayHours = settings.Defaults.OverstayHours;
            return View(m);
        }

        settings.Save(settings.Current with { OverstayHours = m.OverstayHours!.Value });
        Flash(L["Settings saved."]);
        return RedirectToAction(nameof(Index));
    }

    // GET /Settings/ImportTemplate: download the CSV template (header + two example rows).
    // The UTF-8 "byte order mark" at the start makes Excel show characters like é and ’ correctly.
    public IActionResult ImportTemplate()
    {
        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(PeopleImportService.Template())).ToArray();
        return File(bytes, "text/csv", "eagles-nest-people-template.csv");
    }

    // POST /Settings/Import: upload a CSV file (form with enctype="multipart/form-data").
    // IFormFile is the uploaded file. Max 2 MB, which is far more than 5,000 rows need.
    [HttpPost]
    [RequestSizeLimit(2_000_000)]
    public async Task<IActionResult> Import(IFormFile? file)
    {
        var vm = new SettingsViewModel
        {
            OverstayHours = settings.Current.OverstayHours,
            DefaultOverstayHours = settings.Defaults.OverstayHours
        };

        if (file is null || file.Length == 0)
        {
            vm.ImportErrors.Add(L["Choose a CSV file first."]);
            return View(nameof(Index), vm);
        }
        if (!file.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
        {
            vm.ImportErrors.Add(L["The file must be a .csv file. In Excel use File > Save As > CSV."]);
            return View(nameof(Index), vm);
        }

        await using var stream = file.OpenReadStream();
        var result = await importer.ImportAsync(stream);
        if (!result.Success)
        {
            // Nothing was saved: show what to fix.
            vm.ImportErrors = result.Errors;
            return View(nameof(Index), vm);
        }

        Flash(L["Import complete: {0} added, {1} updated.", result.Created, result.Updated]);
        return RedirectToAction(nameof(Index));
    }
}
