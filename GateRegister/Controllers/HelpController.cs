using System.Globalization;
using GateRegister.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Localization;

namespace GateRegister.Controllers;

/// <summary>Help: the user manual in the current language (EN/ID), and the same manual as a PDF.</summary>
public class HelpController(ManualService manual, SiteClock clock, IStringLocalizer<SharedResource> L) : AppController
{
    // The language chosen with the EN / ID buttons.
    private static string Lang => ManualService.Language(CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);

    // GET /Help
    public IActionResult Index() => View(manual.Get(Lang));

    // GET /Help/Pdf: download the manual as PDF, e.g. eagles-nest-manual-id.pdf.
    public IActionResult Pdf()
    {
        var footer = $"{L["Gate Register"]} · {clock.Now.ToString("d MMM yyyy", CultureInfo.CurrentCulture)}";
        return File(manual.Pdf(Lang, footer), "application/pdf", $"eagles-nest-manual-{Lang}.pdf");
    }
}
