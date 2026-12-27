using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace GateRegister.Controllers;

/// <summary>EN / ID language switch, remembered in a cookie for a year.</summary>
public class CultureController : Controller
{
    private static readonly string[] Supported = ["en", "id"];

    // POST from the EN / ID buttons. Stores the choice in the standard ASP.NET Core culture cookie,
    // which UseRequestLocalization reads on every following request.
    [HttpPost]
    public IActionResult Set(string culture, string? returnUrl)
    {
        if (Supported.Contains(culture))
        {
            Response.Cookies.Append(
                CookieRequestCultureProvider.DefaultCookieName,
                CookieRequestCultureProvider.MakeCookieValue(new RequestCulture(culture)),
                new CookieOptions { Expires = DateTimeOffset.UtcNow.AddYears(1), IsEssential = true, HttpOnly = true, SameSite = SameSiteMode.Lax });
        }
        // Back to the page the user was on. IsLocalUrl + LocalRedirect prevent "open redirects"
        // to other websites via a manipulated returnUrl.
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl! : "/");
    }
}
