using System.ComponentModel.DataAnnotations;

namespace GateRegister.Models;

/// <summary>A registered employee or contractor (managed in the back office).</summary>
// Entity class: EF Core maps it to the People table. Each property becomes a column;
// "Id" is recognised as the primary key automatically.
// [MaxLength] sets the column size (nvarchar(150)) and is also checked on input.
public class Person
{
    public int Id { get; set; }

    /// <summary>Badge / card number for contractors (C2001), unique. Employees have none (null).</summary>
    // string? = may be empty. The unique index allows several NULLs (SQLite treats each NULL as different).
    [MaxLength(20)]
    public string? BadgeNo { get; set; }

    public PersonType Type { get; set; }

    [MaxLength(150)]
    public string Name { get; set; } = "";

    /// <summary>Company: the employer of an employee, or the contractor company (PT ...).</summary>
    [MaxLength(150)]
    public string? Company { get; set; }

    /// <summary>Department within the company (employees only).</summary>
    [MaxLength(150)]
    public string? Department { get; set; }

    /// <summary>"Company · Department" for display. Not a database column: a property with only a getter
    /// is ignored by EF Core.</summary>
    public string OrganisationLine =>
        string.Join(" · ", new[] { Company, Department }.Where(s => !string.IsNullOrWhiteSpace(s)));

    /// <summary>Internal contact person for a contractor.</summary>
    // int? = nullable: the column may be empty (employees have no contact person).
    // ContactPersonId is the foreign-key column; ContactPerson is the navigation property
    // EF fills when you .Include(p => p.ContactPerson).
    public int? ContactPersonId { get; set; }
    public Person? ContactPerson { get; set; }

    [MaxLength(40)]
    public string? Phone { get; set; }

    // DateOnly: a calendar date without time, stored as SQL "date".
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>Shown to the guards under the person's name.</summary>
    [MaxLength(300)]
    public string? Note { get; set; }

    // Navigation to all visits of this person (one-to-many).
    public ICollection<Visit> Visits { get; set; } = new List<Visit>();
}
