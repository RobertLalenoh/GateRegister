using System.Collections.Concurrent;
using System.Net;
using System.Reflection;
using System.Text.RegularExpressions;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace GateRegister.Services;

// ---- The manual as a list of blocks, used for both the Help page and the PDF ----
public abstract record ManualBlock;
public record HeadingBlock(int Level, string Text, string Anchor) : ManualBlock;
public record ParagraphBlock(string Text) : ManualBlock;
public record ListBlock(bool Ordered, bool Checklist, List<ManualListItem> Items) : ManualBlock;
public record ManualListItem(string Number, string Text, List<string> SubItems);
public record TableBlock(List<string> Header, List<List<string>> Rows) : ManualBlock;

/// <summary>
/// The user manual (Help page). The text lives in Help/manual-en.md and Help/manual-id.md, embedded in the
/// app (see the .csproj), and is a copy of the "Eagle's Nest Gate Register – User manual" document.
/// To update the manual: export each tab of that document as Markdown and replace these two files.
///
/// Only the Markdown the manual uses is supported: # headings, paragraphs, - bullets, - [ ] checklists,
/// 1. numbered lists with indented - sub-bullets, | tables |, **bold** and `code`.
/// </summary>
public partial class ManualService(IConfiguration config)
{
    private static readonly ConcurrentDictionary<string, List<ManualBlock>> Cache = new();

    /// <summary>"id" for Bahasa Indonesia, otherwise English.</summary>
    public static string Language(string twoLetterCulture) => twoLetterCulture == "id" ? "id" : "en";

    public List<ManualBlock> Get(string lang) => Cache.GetOrAdd(lang, l => Parse(ReadEmbedded($"Help.manual-{l}.md")));

    // Reads a manual file built into the app (resource name set by LogicalName in the .csproj).
    private static string ReadEmbedded(string resourceName)
    {
        var asm = Assembly.GetExecutingAssembly();
        using var stream = asm.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Manual '{resourceName}' is not built into the app. Found: {string.Join(", ", asm.GetManifestResourceNames())}");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    // ---------- Markdown (subset) to blocks ----------
    [GeneratedRegex(@"^(\d+)\.\s+(.*)$")] private static partial Regex OrderedItem();
    [GeneratedRegex(@"^\s{2,}[-*]\s+(.*)$")] private static partial Regex SubItem();
    [GeneratedRegex(@"^[-*]\s+\[[ xX]\]\s+(.*)$")] private static partial Regex CheckItem();
    [GeneratedRegex(@"^[-*]\s+(.*)$")] private static partial Regex BulletItem();
    [GeneratedRegex(@"^\|?\s*:?-{3,}")] private static partial Regex TableSeparator();

    public static List<ManualBlock> Parse(string markdown)
    {
        var blocks = new List<ManualBlock>();
        var lines = markdown.Replace("\r", "").Split('\n');
        var paragraph = new List<string>();
        var headingNo = 0;

        void FlushParagraph()
        {
            if (paragraph.Count > 0) blocks.Add(new ParagraphBlock(string.Join(" ", paragraph)));
            paragraph.Clear();
        }

        for (var i = 0; i < lines.Length; i++)
        {
            var line = lines[i].TrimEnd();
            if (line.Length == 0) { FlushParagraph(); continue; }

            if (line.StartsWith('#'))
            {
                FlushParagraph();
                var level = line.TakeWhile(c => c == '#').Count();
                blocks.Add(new HeadingBlock(level, line[level..].Trim(), $"s{++headingNo}"));
            }
            else if (line.StartsWith('|'))
            {
                FlushParagraph();
                var rows = new List<List<string>>();
                for (; i < lines.Length && lines[i].TrimStart().StartsWith('|'); i++)
                    if (!TableSeparator().IsMatch(lines[i].Trim()))
                        rows.Add(lines[i].Trim().Trim('|').Split('|').Select(c => c.Trim()).ToList());
                i--;
                if (rows.Count > 0) blocks.Add(new TableBlock(rows[0], rows.Skip(1).ToList()));
            }
            else if (OrderedItem().IsMatch(line) || CheckItem().IsMatch(line) || BulletItem().IsMatch(line))
            {
                FlushParagraph();
                var ordered = OrderedItem().IsMatch(line);
                var check = !ordered && CheckItem().IsMatch(line);
                var items = new List<ManualListItem>();
                for (; i < lines.Length; i++)
                {
                    var l = lines[i].TrimEnd();
                    Match m;
                    if (items.Count > 0 && (m = SubItem().Match(l)).Success) items[^1].SubItems.Add(m.Groups[1].Value);
                    else if (ordered && (m = OrderedItem().Match(l)).Success) items.Add(new(m.Groups[1].Value, m.Groups[2].Value, []));
                    else if (check && (m = CheckItem().Match(l)).Success) items.Add(new("", m.Groups[1].Value, []));
                    else if (!ordered && !check && (m = BulletItem().Match(l)).Success) items.Add(new("", m.Groups[1].Value, []));
                    else break;
                }
                i--;
                blocks.Add(new ListBlock(ordered, check, items));
            }
            else paragraph.Add(line.Trim());
        }
        FlushParagraph();
        return blocks;
    }

    // ---------- Inline text: **bold** and `code` ----------
    public record Run(string Text, bool Bold, bool Code);

    [GeneratedRegex(@"\*\*(.+?)\*\*|`(.+?)`")] private static partial Regex InlineMarks();

    public static List<Run> Runs(string text)
    {
        var runs = new List<Run>();
        var pos = 0;
        foreach (Match m in InlineMarks().Matches(text))
        {
            if (m.Index > pos) runs.Add(new(text[pos..m.Index], false, false));
            runs.Add(m.Groups[1].Success ? new(m.Groups[1].Value, true, false) : new(m.Groups[2].Value, false, true));
            pos = m.Index + m.Length;
        }
        if (pos < text.Length) runs.Add(new(text[pos..], false, false));
        return runs;
    }

    /// <summary>Inline text as safe HTML for the Help page (all text is HTML-encoded first).</summary>
    public static string ToHtml(string text) => string.Concat(Runs(text).Select(r =>
        r.Bold ? $"<strong>{WebUtility.HtmlEncode(r.Text)}</strong>"
        : r.Code ? $"<code>{WebUtility.HtmlEncode(r.Text)}</code>"
        : WebUtility.HtmlEncode(r.Text)));

    // ---------- PDF ----------
    private const string DarkBlue = "#01689B";
    private const string Ribbon = "#154273";
    private const string Grey1 = "#F3F3F3";
    private const string Grey7 = "#535353";

    /// <summary>The manual as an A4 PDF with the same text and tables as the Help page.</summary>
    public byte[] Pdf(string lang, string footerText)
    {
        var blocks = Get(lang);
        var title = blocks.OfType<HeadingBlock>().FirstOrDefault(h => h.Level == 1)?.Text ?? "Manual";
        var organisation = config["Site:Organisation"] ?? "";

        return Document.Create(doc => doc.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(16, Unit.Millimetre);
            // Fallback fonts: Segoe UI Symbol (Windows) and DejaVu Sans (Docker) contain symbols such as ⚠ and •.
            page.DefaultTextStyle(t => t.FontSize(10).FontFamily("Verdana", "Segoe UI Symbol", "DejaVu Sans").LineHeight(1.3f));

            page.Header().Background(DarkBlue).Padding(8).Column(c =>
            {
                c.Item().Text(title).FontSize(15).Bold().FontColor("#FFFFFF");
                c.Item().Text(organisation).FontSize(9).FontColor("#FFFFFF");
            });

            page.Content().PaddingTop(8).Column(col =>
            {
                col.Spacing(6);
                foreach (var block in blocks)
                {
                    switch (block)
                    {
                        case HeadingBlock { Level: 1 }:
                            break;   // already in the page header
                        case HeadingBlock h:
                            col.Item().PaddingTop(h.Level == 2 ? 10 : 4)
                                .Text(h.Text).FontSize(h.Level == 2 ? 14 : 11.5f).Bold().FontColor(h.Level == 2 ? Ribbon : "#000000");
                            break;
                        case ParagraphBlock p:
                            col.Item().Text(t => AddRuns(t, p.Text));
                            break;
                        case ListBlock l:
                            col.Item().Column(list =>
                            {
                                list.Spacing(3);
                                foreach (var item in l.Items)
                                {
                                    list.Item().Row(row =>
                                    {
                                        // Bullet, number or an empty tick box in front of the item.
                                        if (l.Checklist) row.ConstantItem(16).PaddingTop(2).Width(9).Height(9).Border(1).BorderColor(Grey7);
                                        else row.ConstantItem(16).Text(l.Ordered ? $"{item.Number}." : "•");
                                        row.RelativeItem().Column(ic =>
                                        {
                                            ic.Item().Text(t => AddRuns(t, item.Text));
                                            foreach (var sub in item.SubItems)
                                                ic.Item().PaddingLeft(4).Row(sr =>
                                                {
                                                    sr.ConstantItem(12).Text("–");
                                                    sr.RelativeItem().Text(t => AddRuns(t, sub));
                                                });
                                        });
                                    });
                                }
                            });
                            break;
                        case TableBlock tb:
                            col.Item().Table(table =>
                            {
                                table.ColumnsDefinition(cd => { foreach (var _ in tb.Header) cd.RelativeColumn(); });
                                table.Header(header =>
                                {
                                    foreach (var h in tb.Header)
                                        header.Cell().Background(DarkBlue).Padding(4).Text(h).FontColor("#FFFFFF").Bold().FontSize(9);
                                });
                                var n = 0;
                                foreach (var row in tb.Rows)
                                {
                                    var bg = n++ % 2 == 0 ? "#FFFFFF" : Grey1;
                                    for (var c = 0; c < tb.Header.Count; c++)
                                    {
                                        var cell = c < row.Count ? row[c] : "";
                                        table.Cell().Background(bg).Padding(4).Text(t => { t.DefaultTextStyle(s => s.FontSize(9)); AddRuns(t, cell); });
                                    }
                                }
                            });
                            break;
                    }
                }
            });

            page.Footer().Row(row =>
            {
                row.RelativeItem().Text(footerText).FontSize(8).FontColor(Grey7);
                row.RelativeItem().AlignRight().Text(t =>
                {
                    t.DefaultTextStyle(s => s.FontSize(8).FontColor(Grey7));
                    t.CurrentPageNumber();
                    t.Span(" / ");
                    t.TotalPages();
                });
            });
        })).GeneratePdf();
    }

    // Writes **bold** and `code` runs into a QuestPDF text block.
    private static void AddRuns(TextDescriptor t, string text)
    {
        foreach (var r in Runs(text))
        {
            var span = t.Span(r.Text);
            if (r.Bold) span.Bold();
            if (r.Code) span.FontFamily("Consolas", "DejaVu Sans Mono");
        }
    }
}
