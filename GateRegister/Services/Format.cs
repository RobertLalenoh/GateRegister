using System.Globalization;
using GateRegister.Models;
using Microsoft.Extensions.Localization;

namespace GateRegister.Services;

// Small static helpers for display text, used by views and the PDF service.
public static class Format
{
    // "45 min" or "2 h 10 m", translated via L.
    public static string Duration(TimeSpan ts, IStringLocalizer L)
    {
        var minutes = Math.Max(0, (int)Math.Round(ts.TotalMinutes));
        return minutes < 60 ? L["{0} min", minutes] : L["{0} h {1} m", minutes / 60, minutes % 60];
    }

    /// <summary>Hours:minutes, e.g. 6:34 (used in reports).</summary>
    public static string HoursMinutes(TimeSpan ts)
    {
        var minutes = Math.Max(0, (int)Math.Round(ts.TotalMinutes));
        return $"{minutes / 60}:{minutes % 60:00}";
    }

    public static string Date(DateOnly d) => d.ToString("d MMM yyyy", CultureInfo.CurrentCulture);

    // "Budi Santoso" -> "BS" for the round avatar.
    public static string Initials(string name) =>
        string.Concat(name.Split(' ', StringSplitOptions.RemoveEmptyEntries).Take(2).Select(w => char.ToUpperInvariant(w[0])));

    /// <summary>"Bank Mandiri · visiting Budi Santoso"</summary>
    public static string OrgLine(string? organisation, string? host, IStringLocalizer L) =>
        string.Join(" · ", new[] { organisation, host is null ? null : L["visiting {0}", host].Value }
            .Where(s => !string.IsNullOrWhiteSpace(s)));
}
