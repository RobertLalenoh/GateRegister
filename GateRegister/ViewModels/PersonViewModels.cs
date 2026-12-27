using System.ComponentModel.DataAnnotations;
using GateRegister.Models;

namespace GateRegister.ViewModels;

public class PersonListViewModel
{
    public string? Q { get; set; }
    public PersonType? Type { get; set; }
    public string Status { get; set; } = "all";   // all | valid | attention
    // A list of tuples: each person together with their current status.
    public List<(Person Person, Refusal Refusal)> Items { get; set; } = [];
}

public class PersonEditViewModel
{
    public int? Id { get; set; }

    public PersonType Type { get; set; }

    [Display(Name = "Full name")]
    [Required(ErrorMessage = "Enter the full name.")]
    [MaxLength(150)]
    public string Name { get; set; } = "";

    [Display(Name = "Company")]
    [MaxLength(150)]
    public string? Company { get; set; }

    // Employees only.
    [Display(Name = "Department")]
    [MaxLength(150)]
    public string? Department { get; set; }

    [Display(Name = "Contact person (internal)")]
    public int? ContactPersonId { get; set; }

    [Display(Name = "Badge no.")]
    [MaxLength(20)]
    public string? BadgeNo { get; set; }

    [Display(Name = "Phone")]
    [MaxLength(40)]
    public string? Phone { get; set; }

    [Display(Name = "Valid from")]
    // DateTime? with DataType.Date renders <input type="date"> with the yyyy-MM-dd format the browser
    // expects. The controller converts it to DateOnly for the database.
    [DataType(DataType.Date)]
    public DateTime? ValidFrom { get; set; }

    [Display(Name = "Valid until")]
    [DataType(DataType.Date)]
    public DateTime? ValidUntil { get; set; }

    [Display(Name = "Status")]
    public bool IsActive { get; set; } = true;

    [Display(Name = "Note for guards")]
    [MaxLength(300)]
    public string? Note { get; set; }
}
