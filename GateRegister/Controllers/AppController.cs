using Microsoft.AspNetCore.Mvc;

namespace GateRegister.Controllers;

/// <summary>Shared helpers for all controllers.</summary>
public abstract class AppController : Controller
{
    // Who registered a check-in, check-out or incident. Without logins (for now) this is the
    // guard post from appsettings.json (Site:PostName); with accounts it would be the guard's name.
    protected string CurrentUser =>
        HttpContext.RequestServices.GetRequiredService<IConfiguration>()["Site:PostName"] ?? "Guard post";

    /// <summary>One-time message shown at the top of the next page.</summary>
    // TempData survives exactly one redirect: we set it in a POST action, redirect, and the
    // layout shows it on the next page (Post-Redirect-Get pattern, so F5 does not resubmit the form).
    // type = Bootstrap alert colour: success, warning or danger.
    protected void Flash(string message, string type = "success")
    {
        TempData["Message"] = message;
        TempData["MessageType"] = type;
    }
}
