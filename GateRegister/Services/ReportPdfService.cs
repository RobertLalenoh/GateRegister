using System.Globalization;
using GateRegister.Models;
using Microsoft.Extensions.Localization;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GateRegister.Services;

/// <summary>PDF reports in Rijkshuisstijl colours, generated on the server with QuestPDF.</summary>
// Fonts: Verdana on Windows; in the Linux container DejaVu Sans (installed by the Dockerfile) is the fallback.
public class ReportPdfService(SiteClock clock, IConfiguration config, IStringLocalizer<SharedResource> L)
{
    private const string DarkBlue = "#01689B";   // donkerblauw
    private const string Ribbon = "#154273";     // lintblauw
    private const string Red = "#D52B1E";        // rood
    private const string Green = "#39870C";      // groen
    private const string Grey1 = "#F3F3F3";
    private const string Grey7 = "#535353";

    private string Organisation => config["Site:Organisation"] ?? "";
    private string PostName => config["Site:PostName"] ?? "";

    /// <summary>
    /// Everything in a period: summary blocks, time on premises per person, one row per visit,
    /// then one row per incident.
    /// </summary>
    // Returns the PDF as a byte array; the controller sends it to the browser as a file download.
    public byte[] VisitsReport(string periodLabel, string peopleLabel, IReadOnlyList<Visit> visits,
        IReadOnlyList<Incident> incidents, string generatedBy)
    {
        var c = CultureInfo.CurrentCulture;
        var stats = new (string Label, int Value)[]
        {
            (L["Visits"].Value, visits.Count),
            (L["Different people"].Value, visits.Select(v => v.PersonId?.ToString() ?? v.Name).Distinct().Count()),
            (L["Employees"].Value, visits.Count(v => v.PersonType == PersonType.Employee)),
            (L["Contractors"].Value, visits.Count(v => v.PersonType == PersonType.Contractor)),
            (L["Visitors"].Value, visits.Count(v => v.PersonType == PersonType.Visitor)),
            (L["Still inside"].Value, visits.Count(v => v.CheckOutUtc is null)),
            (L["Incidents"].Value, incidents.Count)
        };
        string[] heads = [L["Date"].Value, L["In"].Value, L["Out"].Value, L["Duration"].Value, L["Name"].Value, L["Type"].Value, L["Company / host"].Value, L["Registered"].Value];

        // QuestPDF builds a document with a fluent API: a page has a Header, Content and Footer;
        // containers are nested (Column, Row, Table) and styled by chaining (.Background().Padding().Text()).
        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4.Landscape());
            page.Margin(12, Unit.Millimetre);
            page.DefaultTextStyle(t => t.FontSize(8.5f).FontFamily("Verdana", "DejaVu Sans"));

            page.Header().Element(h => Header(h, DarkBlue, $"{L["Gate Register"]} · {L["Entry and exit report"]}"));

            page.Content().PaddingTop(6).Column(col =>
            {
                col.Spacing(6);
                col.Item().Text($"{L["Period"]}: {periodLabel}").FontSize(11).Bold();
                col.Item().Text($"{L["People"]}: {peopleLabel}   ·   {Generated(generatedBy)}").FontColor(Grey7);

                // Seven summary blocks next to each other, equal width (RelativeItem).
                col.Item().Row(row =>
                {
                    row.Spacing(4);
                    foreach (var (label, value) in stats)
                        row.RelativeItem().Background(Grey1).BorderLeft(3).BorderColor(Ribbon).Padding(6).Column(s =>
                        {
                            s.Item().Text(value.ToString(c)).FontSize(14).Bold();
                            s.Item().Text(label).FontSize(8);
                        });
                });

                // ---- Time on premises per person ----
                col.Item().PaddingTop(6).Text(L["Time on premises per person"].Value).FontSize(12).Bold();
                if (visits.Count == 0)
                    col.Item().Text(L["No visits in this period."].Value);
                else
                    col.Item().Element(c => TimeOverview(c, visits));

                // ---- Visits ----
                col.Item().PaddingTop(10).Text(L["Visits"].Value).FontSize(12).Bold();
                if (visits.Count == 0)
                    col.Item().Text(L["No visits in this period."].Value);
                else
                    col.Item().Table(table =>
                    {
                        // Column widths: ConstantColumn = fixed points, RelativeColumn = share of the remaining width.
                        table.ColumnsDefinition(cd =>
                        {
                            cd.ConstantColumn(62); cd.ConstantColumn(38); cd.ConstantColumn(52); cd.ConstantColumn(44);
                            cd.RelativeColumn(3); cd.RelativeColumn(2); cd.RelativeColumn(4); cd.RelativeColumn(2);
                        });
                        // The header row is repeated automatically on every page.
                        table.Header(header =>
                        {
                            foreach (var h in heads)
                                header.Cell().Background(DarkBlue).Padding(3).Text(h).FontColor("#FFFFFF").Bold();
                        });

                        var n = 0;
                        foreach (var v in visits)
                        {
                            // Alternate white / light grey rows for readability.
                            var bg = n++ % 2 == 0 ? "#FFFFFF" : Grey1;
                            var inLocal = clock.ToLocal(v.CheckInUtc);
                            var outText = v.CheckOutUtc is { } o ? clock.ToLocal(o).ToString("HH:mm", c) : L["still inside"].Value;
                            var duration = Format.HoursMinutes((v.CheckOutUtc ?? clock.UtcNow) - v.CheckInUtc);

                            table.Cell().Background(bg).Padding(3).Text(inLocal.ToString("d", c));
                            table.Cell().Background(bg).Padding(3).AlignRight().Text(inLocal.ToString("HH:mm", c));
                            table.Cell().Background(bg).Padding(3).AlignRight().Text(outText).FontColor(v.CheckOutUtc is null ? Green : "#000000");
                            table.Cell().Background(bg).Padding(3).AlignRight().Text(duration);
                            table.Cell().Background(bg).Padding(3).Text(v.Name);
                            table.Cell().Background(bg).Padding(3).Text(L[Labels.Of(v.PersonType)].Value);
                            table.Cell().Background(bg).Padding(3).Text(Format.OrgLine(v.Organisation, v.HostName, L));
                            table.Cell().Background(bg).Padding(3).Text(L[Labels.Of(v.Method)].Value);
                        }
                    });

                // ---- Incidents ----
                col.Item().PaddingTop(10).Text(L["Incidents"].Value).FontSize(12).Bold();
                if (incidents.Count == 0)
                    col.Item().Text(L["No incidents in this period."].Value);
                else
                    col.Item().Element(c => IncidentTable(c, incidents));
            });

            page.Footer().Element(Footer);
        })).GeneratePdf();
    }

    // One line per person with their total time on the premises in the period.
    // Order: employees, then contractors, then visitors; within each group the longest total time first.
    // Registered people are grouped by their PersonId; walk-in visitors (no PersonId) by name + organisation.
    // Visits that are still open count until now.
    private void TimeOverview(IContainer container, IReadOnlyList<Visit> visits)
    {
        var now = clock.UtcNow;
        var people = visits
            .GroupBy(v => (v.PersonType, Key: v.PersonId?.ToString() ?? $"{v.Name}|{v.Organisation}"))
            .Select(g =>
            {
                var last = g.OrderBy(v => v.CheckInUtc).Last();              // latest name/organisation
                var total = g.Aggregate(TimeSpan.Zero, (sum, v) => sum + ((v.CheckOutUtc ?? now) - v.CheckInUtc));
                return new
                {
                    Type = g.Key.PersonType, last.Name, last.Organisation, Visits = g.Count(), Total = total,
                    StillInside = g.Any(v => v.CheckOutUtc is null)
                };
            })
            .OrderBy(p => p.Type switch { PersonType.Employee => 0, PersonType.Contractor => 1, _ => 2 })
            .ThenByDescending(p => p.Total)
            .ToList();

        string[] heads = [L["Name"].Value, L["Company"].Value, L["Visits"].Value, L["Total time"].Value, L["Average per visit"].Value];

        container.Column(col =>
        {
            col.Spacing(4);
            foreach (var group in people.GroupBy(p => p.Type))
            {
                // Sub-heading per group: "Employees (6)"
                var groupLabel = L[group.Key switch
                {
                    PersonType.Employee => "Employees",
                    PersonType.Contractor => "Contractors",
                    _ => "Visitors"
                }].Value;
                col.Item().PaddingTop(4).Text($"{groupLabel} ({group.Count()})").Bold().FontColor(Ribbon);

                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(cd =>
                    {
                        cd.RelativeColumn(3); cd.RelativeColumn(3); cd.ConstantColumn(50); cd.ConstantColumn(70); cd.ConstantColumn(90);
                    });
                    table.Header(header =>
                    {
                        foreach (var h in heads)
                            header.Cell().Background(DarkBlue).Padding(3).Text(h).FontColor("#FFFFFF").Bold();
                    });
                    var n = 0;
                    foreach (var p in group)
                    {
                        var bg = n++ % 2 == 0 ? "#FFFFFF" : Grey1;
                        table.Cell().Background(bg).Padding(3).Text(p.StillInside ? $"{p.Name} ({L["still inside"]})" : p.Name);
                        table.Cell().Background(bg).Padding(3).Text(string.IsNullOrWhiteSpace(p.Organisation) ? "—" : p.Organisation);
                        table.Cell().Background(bg).Padding(3).AlignRight().Text(p.Visits.ToString(CultureInfo.CurrentCulture));
                        table.Cell().Background(bg).Padding(3).AlignRight().Text(Format.HoursMinutes(p.Total)).Bold();
                        table.Cell().Background(bg).Padding(3).AlignRight().Text(Format.HoursMinutes(p.Total / p.Visits));
                    }
                });
            }
            col.Item().Text(L["Times in hours:minutes. Visits that are still open are counted until now."].Value).FontSize(7.5f).FontColor(Grey7);
        });
    }

    // Incident rows in the period report: number, time, type, severity, location, people, what happened, status.
    private void IncidentTable(IContainer container, IReadOnlyList<Incident> incidents)
    {
        var c = CultureInfo.CurrentCulture;
        string[] heads = [L["No."].Value, L["Date and time"].Value, L["Type"].Value, L["Severity"].Value, L["Location"].Value,
                          L["People involved"].Value, L["What happened?"].Value, L["Status"].Value];
        container.Table(table =>
        {
            table.ColumnsDefinition(cd =>
            {
                cd.ConstantColumn(70); cd.ConstantColumn(78); cd.RelativeColumn(2); cd.ConstantColumn(50);
                cd.RelativeColumn(2); cd.RelativeColumn(2); cd.RelativeColumn(5); cd.ConstantColumn(48);
            });
            table.Header(header =>
            {
                foreach (var h in heads)
                    header.Cell().Background(Red).Padding(3).Text(h).FontColor("#FFFFFF").Bold();
            });
            var n = 0;
            foreach (var i in incidents)
            {
                var bg = n++ % 2 == 0 ? "#FFFFFF" : Grey1;
                // Description plus the actions taken, so the report shows what was done about it.
                var what = string.IsNullOrWhiteSpace(i.ActionsTaken) ? i.Description : $"{i.Description}\n→ {i.ActionsTaken}";
                table.Cell().Background(bg).Padding(3).Text(i.Number);
                table.Cell().Background(bg).Padding(3).Text(clock.ToLocal(i.OccurredUtc).ToString("g", c));
                table.Cell().Background(bg).Padding(3).Text(L[Labels.Of(i.Type)].Value);
                table.Cell().Background(bg).Padding(3).Text(L[Labels.Of(i.Severity)].Value)
                    .FontColor(i.Severity >= Severity.High ? Red : "#000000");
                table.Cell().Background(bg).Padding(3).Text(i.Location);
                table.Cell().Background(bg).Padding(3).Text(string.IsNullOrWhiteSpace(i.PeopleInvolved) ? "—" : i.PeopleInvolved);
                table.Cell().Background(bg).Padding(3).Text(what);
                table.Cell().Background(bg).Padding(3).Text(L[Labels.Of(i.Status)].Value);
            }
        });
    }

    /// <summary>One incident with all details and the follow-up log.</summary>
    public byte[] IncidentReport(Incident i, string generatedBy)
    {
        var c = CultureInfo.CurrentCulture;
        string Dt(DateTime utc) => clock.ToLocal(utc).ToString("g", c);
        // Local function: turns a [Flags] value into "Ambulance, Police" (translated), or "—" when none.
        string Join<T>(T flags, Func<T, string> label) where T : struct, Enum =>
            Labels.Flags(flags).Select(f => L[label(f)].Value).DefaultIfEmpty("—").Aggregate((a, b) => a + ", " + b);

        var status = L[Labels.Of(i.Status)].Value + (i.ClosedUtc is { } closed ? $" · {L["Closed"]} {Dt(closed)} ({i.ClosedBy})" : "");
        var rows = new (string Label, string Value)[]
        {
            (L["Type"].Value, L[Labels.Of(i.Type)].Value),
            (L["Severity"].Value, L[Labels.Of(i.Severity)].Value),
            (L["Date and time"].Value, Dt(i.OccurredUtc)),
            (L["Location"].Value, i.Location),
            (L["People involved"].Value, string.IsNullOrWhiteSpace(i.PeopleInvolved) ? "—" : i.PeopleInvolved),
            (L["What happened?"].Value, i.Description),
            (L["Actions taken"].Value, string.IsNullOrWhiteSpace(i.ActionsTaken) ? "—" : i.ActionsTaken),
            (L["Emergency services called"].Value, Join(i.ServicesCalled, f => Labels.Of(f))),
            (L["Informed"].Value, Join(i.Notified, f => Labels.Of(f))),
            (L["Reported by"].Value, $"{i.ReportedBy} · {Dt(i.ReportedUtc)}"),
            (L["Status"].Value, status)
        };

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(14, Unit.Millimetre);
            page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Verdana", "DejaVu Sans"));

            page.Header().Element(h => Header(h, Red, $"{L["Incident"]} {i.Number}"));

            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(10);
                col.Item().Table(table =>
                {
                    table.ColumnsDefinition(cd => { cd.ConstantColumn(150); cd.RelativeColumn(); });
                    var n = 0;
                    foreach (var (label, value) in rows)
                    {
                        var bg = n++ % 2 == 0 ? Grey1 : "#FFFFFF";
                        table.Cell().Background(bg).Padding(4).Text(label).Bold();
                        table.Cell().Background(bg).Padding(4).Text(value);
                    }
                });

                if (i.Log.Count > 0)
                {
                    col.Item().Text(L["Follow-up log"]).FontSize(12).Bold();
                    col.Item().Table(table =>
                    {
                        table.ColumnsDefinition(cd => { cd.ConstantColumn(110); cd.RelativeColumn(); cd.ConstantColumn(90); });
                        table.Header(h =>
                        {
                            foreach (var t in new[] { L["Date and time"].Value, L["Update"].Value, L["By"].Value })
                                h.Cell().Background(DarkBlue).Padding(3).Text(t).FontColor("#FFFFFF").Bold();
                        });
                        foreach (var l in i.Log.OrderBy(l => l.AtUtc))
                        {
                            table.Cell().BorderBottom(0.5f).BorderColor("#E0E0E0").Padding(3).Text(Dt(l.AtUtc));
                            table.Cell().BorderBottom(0.5f).BorderColor("#E0E0E0").Padding(3).Text(l.Text);
                            table.Cell().BorderBottom(0.5f).BorderColor("#E0E0E0").Padding(3).Text(l.By);
                        }
                    });
                }

                col.Item().PaddingTop(6).Text(Generated(generatedBy)).FontSize(8).FontColor(Grey7);
            });

            page.Footer().Element(Footer);
        })).GeneratePdf();
    }

    private void Header(IContainer container, string colour, string title) =>
        container.Background(colour).Padding(8).Column(col =>
        {
            col.Item().Text(title).FontSize(15).Bold().FontColor("#FFFFFF");
            col.Item().Text($"{Organisation} · {PostName}").FontSize(9).FontColor("#FFFFFF");
        });

    // "Page 2 / 5": QuestPDF fills in the current and total page numbers while rendering.
    private void Footer(IContainer container) =>
        container.PaddingTop(4).Row(row =>
        {
            row.RelativeItem().Text(L["Gate Register"].Value).FontSize(8).FontColor(Grey7);
            row.RelativeItem().AlignRight().Text(t =>
            {
                t.DefaultTextStyle(s => s.FontSize(8).FontColor(Grey7));
                t.Span(L["Page"] + " ");
                t.CurrentPageNumber();
                t.Span(" / ");
                t.TotalPages();
            });
        });

    private string Generated(string by) =>
        L["Generated {0} by {1}", clock.Now.ToString("g", CultureInfo.CurrentCulture), by];
}
