using System.ComponentModel.DataAnnotations;
using GateRegister.Models;

namespace GateRegister.ViewModels;

// View models carry exactly what one screen needs, separate from the database entities.
// GuardRow = one line on the guard screen: either a registered person outside (PersonId set),
// or someone inside (VisitId set).
public class GuardRow
{
    public int? PersonId { get; set; }
    public int? VisitId { get; set; }          // set when the person is inside
    public string Name { get; set; } = "";
    public PersonType Type { get; set; }
    public string? Organisation { get; set; }
    public string? Host { get; set; }
    public string? BadgeNo { get; set; }
    public string? Note { get; set; }
    public DateOnly? ValidFrom { get; set; }
    public DateOnly? ValidUntil { get; set; }
    public Refusal Refusal { get; set; }
    public DateTime? InSinceUtc { get; set; }
    public bool Overstay { get; set; }
}

// One line in "Recent activity": time, kind (IN/OUT/INCIDENT), text and detail.
public record FeedItem(DateTime AtUtc, string Kind, string Text, string Detail);

public class GuardViewModel
{
    public string Tab { get; set; } = "out";       // "out" or "in"
    public PersonType? Type { get; set; }
    public List<GuardRow> Rows { get; set; } = [];
    public int OutsideCount { get; set; }
    public int InsideCount { get; set; }
    public int EmployeesInside { get; set; }
    public int OthersInside { get; set; }
    public int Alerts { get; set; }
    public List<FeedItem> Feed { get; set; } = [];
}

// The walk-in visitor form. Data annotations drive both the label text ([Display]) and validation:
// [Required] = must be filled in, [MaxLength] = maximum characters. Messages are translated.
public class WalkInViewModel
{
    [Display(Name = "Full name")]
    [Required(ErrorMessage = "Enter the full name.")]
    [MaxLength(150)]
    public string Name { get; set; } = "";

    [Display(Name = "Organisation")]
    [MaxLength(150)]
    public string? Organisation { get; set; }

    [Display(Name = "ID type & last 4 digits")]
    [MaxLength(30)]
    public string? IdDocument { get; set; }

    [Display(Name = "Visiting")]
    [Required(ErrorMessage = "Choose who is being visited.")]
    public int? HostId { get; set; }

    [Display(Name = "Visitor badge no.")]
    [MaxLength(20)]
    public string? VisitorBadgeNo { get; set; }

    [Display(Name = "Purpose")]
    [MaxLength(200)]
    public string? Purpose { get; set; }
}
