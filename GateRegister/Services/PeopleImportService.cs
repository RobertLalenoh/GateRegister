using System.Globalization;
using System.Text;
using GateRegister.Data;
using GateRegister.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;

namespace GateRegister.Services;

/// <summary>Outcome of a CSV import: how many people were added and updated, or the list of errors.</summary>
public class ImportResult
{
    public int Created { get; set; }
    public int Updated { get; set; }
    public List<string> Errors { get; } = [];
    public bool Success => Errors.Count == 0;
}

/// <summary>
/// Bulk import of employees and contractors from a CSV file (Settings page).
///
/// How it works:
///  1. Read the file (UTF-8, separator ";" or "," or tab, detected from the header line).
///  2. Check EVERY row first, using the same rules as the Registrations form.
///  3. Only when no row has an error, save all of them in one go. One wrong row = nothing imported,
///     so a half-imported file can never happen.
///
/// Existing people are updated instead of added twice:
///  - contractors are matched by badge number (or by name + company when the badge column is empty),
///  - employees by full name + company.
/// </summary>
public class PeopleImportService(AppDbContext db, IStringLocalizer<SharedResource> L)
{
    /// <summary>The columns of the template, in order. Header names are matched without regard to case or spaces.</summary>
    public static readonly string[] Columns =
        ["Type", "FullName", "Company", "Department", "BadgeNo", "ContactPerson", "Phone", "ValidFrom", "ValidUntil", "Active", "Note"];

    private const int MaxRows = 5000;
    private static readonly string[] DateFormats = ["yyyy-MM-dd", "dd-MM-yyyy", "d-M-yyyy", "dd/MM/yyyy", "d/M/yyyy", "yyyy/MM/dd"];

    /// <summary>The template file: the header plus one example employee and one example contractor.</summary>
    public static string Template() =>
        string.Join(";", Columns) + "\r\n" +
        "Employee;Budi Santoso;Eagle's Nest;Finance;;;0812-3456-7890;;;Yes;\r\n" +
        "Contractor;Rudi Hartono;PT Bersih Jaya;;C2001;Budi Santoso;0813-1111-2222;2026-01-01;2027-06-30;Yes;Cleaning crew, weekdays 06:00-14:00\r\n";

    // One checked row, ready to be saved.
    private sealed class Row
    {
        public int Line;
        public PersonType Type;
        public string Name = "", Company = "";
        public string? Department, Badge, ContactName, Phone, Note;
        public DateOnly? From, Until;
        public bool Active = true;
        public Person? Existing;          // matched person to update; null = new person
    }

    public async Task<ImportResult> ImportAsync(Stream stream)
    {
        var result = new ImportResult();
        void Error(int line, string message) => result.Errors.Add(L["Line {0}: {1}", line, message]);

        // ---- 1. Read and split the file ----
        string text;
        using (var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
            text = await reader.ReadToEndAsync();

        var records = ParseCsv(text);
        if (records.Count == 0)
        {
            result.Errors.Add(L["The file is empty."]);
            return result;
        }

        // Header: column name -> position. "Full name", "fullname" and "FULLNAME" all match "FullName".
        var header = records[0].Fields.Select(Normalize).ToList();
        int Col(string name) => header.IndexOf(Normalize(name));
        foreach (var required in new[] { "Type", "FullName", "Company" })
            if (Col(required) < 0)
                result.Errors.Add(L["Column {0} is missing. Use the template.", required]);
        if (!result.Success) return result;

        var dataRows = records.Skip(1).Where(r => r.Fields.Any(f => !string.IsNullOrWhiteSpace(f))).ToList();
        if (dataRows.Count == 0) { result.Errors.Add(L["The file has no rows to import."]); return result; }
        if (dataRows.Count > MaxRows) { result.Errors.Add(L["The file has more than {0} rows. Split it into smaller files.", MaxRows]); return result; }

        // Everyone already registered (not walk-in visitors), to match and to find contact persons.
        var existing = await db.People.Where(p => p.Type != PersonType.Visitor).ToListAsync();
        static string Key(string name, string? company) => $"{name.Trim().ToUpperInvariant()}|{company?.Trim().ToUpperInvariant()}";

        // ---- 2. Check every row ----
        var rows = new List<Row>();
        foreach (var rec in dataRows)
        {
            string? Get(string name) { var i = Col(name); return i >= 0 && i < rec.Fields.Length ? Clean(rec.Fields[i]) : null; }
            var r = new Row { Line = rec.Line };
            var errorsBefore = result.Errors.Count;

            switch (Get("Type")?.ToLowerInvariant())
            {
                case "employee" or "karyawan" or "e": r.Type = PersonType.Employee; break;
                case "contractor" or "kontraktor" or "c": r.Type = PersonType.Contractor; break;
                default: Error(r.Line, L["Type must be Employee or Contractor."]); break;
            }
            r.Name = Get("FullName") ?? "";
            r.Company = Get("Company") ?? "";
            r.Department = Get("Department");
            r.Badge = Get("BadgeNo")?.ToUpperInvariant();
            r.ContactName = Get("ContactPerson");
            r.Phone = Get("Phone");
            r.Note = Get("Note");
            var con = r.Type == PersonType.Contractor;

            if (r.Name.Length == 0) Error(r.Line, L["Enter the full name."]);
            if (r.Company.Length == 0) Error(r.Line, L["Enter the company."]);
            if (!con && string.IsNullOrEmpty(r.Department)) Error(r.Line, L["Enter the department."]);
            if (con && string.IsNullOrEmpty(r.ContactName)) Error(r.Line, L["Choose the internal contact person."]);
            if (r.Name.Length > 150 || r.Company.Length > 150 || r.Department?.Length > 150 || r.Badge?.Length > 20 ||
                r.Phone?.Length > 40 || r.Note?.Length > 300 || r.ContactName?.Length > 150)
                Error(r.Line, L["A value is too long."]);

            r.From = ParseDate(Get("ValidFrom"), r.Line, "ValidFrom");
            r.Until = ParseDate(Get("ValidUntil"), r.Line, "ValidUntil");
            if (con && r.Until is null && string.IsNullOrEmpty(Get("ValidUntil")))
                Error(r.Line, L["Contractors need a \"valid until\" date."]);
            if (r.From is { } f && r.Until is { } u && u < f)
                Error(r.Line, L["\"Valid until\" must be on or after \"valid from\"."]);

            switch (Get("Active")?.ToLowerInvariant())
            {
                case null or "" or "yes" or "y" or "ya" or "true" or "1" or "active" or "aktif": r.Active = true; break;
                case "no" or "n" or "tidak" or "false" or "0" or "blocked" or "diblokir": r.Active = false; break;
                default: Error(r.Line, L["Active must be Yes or No."]); break;
            }

            // Find the person to update, if they are already registered.
            if (con && r.Badge is not null)
            {
                var byBadge = existing.FirstOrDefault(p => p.BadgeNo == r.Badge);
                if (byBadge is not null && byBadge.Type != PersonType.Contractor)
                    Error(r.Line, L["Badge no. {0} is already used.", r.Badge]);
                r.Existing = byBadge;
            }
            else
            {
                r.Existing = existing.FirstOrDefault(p => p.Type == r.Type && Key(p.Name, p.Company) == Key(r.Name, r.Company));
                if (con && r.Existing is not null) r.Badge = r.Existing.BadgeNo;   // keep their current badge
            }
            if (!con) r.Badge = null;   // employees have no badge number

            if (result.Errors.Count == errorsBefore) rows.Add(r);
        }

        // The same person twice in one file.
        foreach (var dup in rows.GroupBy(r => r.Type == PersonType.Contractor && r.Badge is not null ? "B|" + r.Badge : "N|" + r.Type + "|" + Key(r.Name, r.Company))
                                .Where(g => g.Count() > 1))
            Error(dup.Skip(1).First().Line, L["This person appears more than once in the file (line {0}).", dup.First().Line]);

        // Contact persons: an active employee already registered, or an employee added by this same file.
        var newEmployees = rows.Where(r => r.Type == PersonType.Employee && r.Existing is null).ToList();
        var contactOf = new Dictionary<Row, object>();   // Person (existing) or Row (new in this file)
        foreach (var r in rows.Where(r => r.Type == PersonType.Contractor))
        {
            var name = r.ContactName!.Trim().ToUpperInvariant();
            var matches = existing.Where(p => p.Type == PersonType.Employee && p.IsActive && p.Name.Trim().ToUpperInvariant() == name)
                                  .Cast<object>()
                                  .Concat(newEmployees.Where(e => e.Active && e.Name.Trim().ToUpperInvariant() == name))
                                  .ToList();
            if (matches.Count == 0) Error(r.Line, L["Contact person {0} is not an active employee.", r.ContactName!]);
            else if (matches.Count > 1) Error(r.Line, L["There is more than one employee called {0}.", r.ContactName!]);
            else contactOf[r] = matches[0];
        }

        if (!result.Success)
        {
            result.Errors.Sort((a, b) => LineOf(a).CompareTo(LineOf(b)));
            return result;
        }

        // ---- 3. Save everything ----
        // Next free contractor numbers for new contractors without a badge (C2001, C2002, ...).
        var used = existing.Select(p => p.BadgeNo).Concat(rows.Select(r => r.Badge)).Where(b => b is not null).ToHashSet()!;
        var next = used.Select(b => b!.StartsWith('C') && int.TryParse(b.AsSpan(1), out var n) ? n : 0).DefaultIfEmpty(2000).Max();
        next = Math.Max(next, 2000);

        var people = new Dictionary<Row, Person>();
        foreach (var r in rows)
        {
            var p = r.Existing;
            if (p is null)
            {
                p = new Person { Type = r.Type };
                db.People.Add(p);
                result.Created++;
            }
            else result.Updated++;

            if (r.Type == PersonType.Contractor && r.Badge is null)
            {
                string candidate;
                do candidate = $"C{++next}"; while (used.Contains(candidate));
                used.Add(candidate);
                r.Badge = candidate;
            }

            p.Name = r.Name;
            p.Company = r.Company;
            p.Department = r.Type == PersonType.Employee ? r.Department : null;
            p.BadgeNo = r.Badge;
            p.Phone = r.Phone;
            p.Note = r.Note;
            p.ValidFrom = r.From;
            p.ValidUntil = r.Until;
            p.IsActive = r.Active;
            people[r] = p;
        }
        // Link contractors to their contact person (navigation property, so new employees work too).
        foreach (var (r, contact) in contactOf)
            people[r].ContactPerson = contact is Row newRow ? people[newRow] : (Person)contact;

        await db.SaveChangesAsync();   // one save = one database transaction: all rows or none
        return result;

        // Local helper: a date in yyyy-mm-dd (also dd-mm-yyyy or d/m/yyyy); empty = no date.
        DateOnly? ParseDate(string? value, int line, string column)
        {
            if (string.IsNullOrEmpty(value)) return null;
            if (DateOnly.TryParseExact(value, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var d)) return d;
            Error(line, L["{0} is not a valid date in column {1}. Use yyyy-mm-dd, e.g. 2026-12-31.", value, column]);
            return null;
        }
    }

    // Line number at the start of an error message, for sorting the error list.
    private static int LineOf(string message) =>
        int.TryParse(new string(message.SkipWhile(c => !char.IsDigit(c)).TakeWhile(char.IsDigit).ToArray()), out var n) ? n : 0;

    private static string Normalize(string header) => new string(header.Where(char.IsLetterOrDigit).ToArray()).ToUpperInvariant();

    private static string? Clean(string value) { var v = value.Trim(); return v.Length == 0 ? null : v; }

    /// <summary>
    /// Minimal CSV reader: detects the separator (";" "," or tab) from the first line, supports values in
    /// "double quotes" (with "" for a quote inside, and separators or line breaks inside quotes).
    /// Returns each record with the line number it starts on.
    /// </summary>
    private static List<(int Line, string[] Fields)> ParseCsv(string text)
    {
        var firstLine = text.Split('\n')[0];
        var separator = new[] { ';', ',', '\t' }.OrderByDescending(c => firstLine.Count(ch => ch == c)).First();

        var records = new List<(int, string[])>();
        var fields = new List<string>();
        var field = new StringBuilder();
        bool inQuotes = false;
        int line = 1, recordLine = 1;

        for (var i = 0; i < text.Length; i++)
        {
            var c = text[i];
            if (inQuotes)
            {
                if (c == '"' && i + 1 < text.Length && text[i + 1] == '"') { field.Append('"'); i++; }
                else if (c == '"') inQuotes = false;
                else { if (c == '\n') line++; field.Append(c); }
            }
            else if (c == '"') inQuotes = true;
            else if (c == separator) { fields.Add(field.ToString()); field.Clear(); }
            else if (c == '\r') { }
            else if (c == '\n')
            {
                fields.Add(field.ToString()); field.Clear();
                records.Add((recordLine, fields.ToArray())); fields.Clear();
                line++; recordLine = line;
            }
            else field.Append(c);
        }
        if (field.Length > 0 || fields.Count > 0)
        {
            fields.Add(field.ToString());
            records.Add((recordLine, fields.ToArray()));
        }
        return records;
    }
}
