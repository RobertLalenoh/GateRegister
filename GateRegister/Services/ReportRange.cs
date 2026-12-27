using System.Globalization;
using GateRegister.Models;
using Microsoft.Extensions.Localization;

namespace GateRegister.Services;

/// <summary>Local calendar range for a report period. Weeks run Monday to Sunday (ISO 8601).</summary>
// Positional record: the parameters (Period, From, ToExclusive) become read-only properties.
// ToExclusive is the first day AFTER the period, so a query can use "date >= From && date < ToExclusive".
public record ReportRange(ReportPeriod Period, DateOnly From, DateOnly ToExclusive)
{
    public static ReportRange For(ReportPeriod period, DateOnly date) => period switch
    {
        ReportPeriod.Day => new(period, date, date.AddDays(1)),
        ReportPeriod.Week => FromMonday(date),
        ReportPeriod.Month => new(period, new DateOnly(date.Year, date.Month, 1), new DateOnly(date.Year, date.Month, 1).AddMonths(1)),
        _ => new(period, new DateOnly(date.Year, 1, 1), new DateOnly(date.Year + 1, 1, 1))
    };

    // DayOfWeek: Sunday = 0 ... Saturday = 6. (+6) % 7 turns that into Monday = 0 ... Sunday = 6.
    private static ReportRange FromMonday(DateOnly date)
    {
        var offset = ((int)date.DayOfWeek + 6) % 7;   // Monday = 0
        var monday = date.AddDays(-offset);
        return new(ReportPeriod.Week, monday, monday.AddDays(7));
    }

    public string Label(IStringLocalizer L)
    {
        var c = CultureInfo.CurrentCulture;
        var last = ToExclusive.AddDays(-1);
        return Period switch
        {
            ReportPeriod.Day => From.ToString("dddd d MMMM yyyy", c),
            // ISOWeek: week numbers as used in the Netherlands and Indonesia (week 1 contains the first Thursday).
            ReportPeriod.Week => L["Week {0} {1}", ISOWeek.GetWeekOfYear(From.ToDateTime(TimeOnly.MinValue)), ISOWeek.GetYear(From.ToDateTime(TimeOnly.MinValue))]
                                 + $" ({From.ToString("d MMM", c)} – {last.ToString("d MMM yyyy", c)})",
            ReportPeriod.Month => From.ToString("MMMM yyyy", c),
            _ => From.Year.ToString(c)
        };
    }

    /// <summary>For file names: 2026-11-24, 2026-W48, 2026-11, 2026.</summary>
    public string Tag => Period switch
    {
        ReportPeriod.Day => From.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        ReportPeriod.Week => $"{ISOWeek.GetYear(From.ToDateTime(TimeOnly.MinValue))}-W{ISOWeek.GetWeekOfYear(From.ToDateTime(TimeOnly.MinValue)):00}",
        ReportPeriod.Month => From.ToString("yyyy-MM", CultureInfo.InvariantCulture),
        _ => From.Year.ToString(CultureInfo.InvariantCulture)
    };
}
