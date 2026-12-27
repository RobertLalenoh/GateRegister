using System.ComponentModel.DataAnnotations;
using GateRegister.Models;

namespace GateRegister.ViewModels;

public class IncidentListViewModel
{
    public string? Q { get; set; }
    public IncidentStatus? Status { get; set; }
    public IncidentType? Type { get; set; }
    public int OpenCount { get; set; }
    public int TotalCount { get; set; }
    public List<Incident> Items { get; set; } = [];
}

public class IncidentEditViewModel
{
    public int? Id { get; set; }
    public string? Number { get; set; }

    [Display(Name = "Type")]
    public IncidentType Type { get; set; } = IncidentType.Medical;

    [Display(Name = "Severity")]
    public Severity Severity { get; set; } = Severity.Medium;

    [Display(Name = "Date and time")]
    [Required(ErrorMessage = "Enter the date and time.")]
    [DataType(DataType.DateTime)]
    public DateTime? OccurredLocal { get; set; }

    [Display(Name = "Location")]
    [Required(ErrorMessage = "Enter the location.")]
    [MaxLength(150)]
    public string Location { get; set; } = "";

    [Display(Name = "People involved")]
    [MaxLength(500)]
    public string? PeopleInvolved { get; set; }

    [Display(Name = "What happened?")]
    [Required(ErrorMessage = "Describe what happened.")]
    [MaxLength(4000)]
    public string Description { get; set; } = "";

    [Display(Name = "Actions taken")]
    [MaxLength(4000)]
    public string? ActionsTaken { get; set; }

    // Each checkbox on the form binds to its own bool; ServicesFlags / NotifiedFlags below combine them.
    public bool Ambulance { get; set; }
    public bool FireBrigade { get; set; }
    public bool Police { get; set; }

    public bool SecurityManager { get; set; }
    public bool HeadOfMission { get; set; }
    public bool Host { get; set; }
    public bool Facilities { get; set; }

    [Display(Name = "Status")]
    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    // Read-only, for display when editing
    public string? ReportedBy { get; set; }
    public DateTime? ReportedUtc { get; set; }
    public DateTime? ClosedUtc { get; set; }
    public List<IncidentLogEntry> Log { get; set; } = [];

    // Combine the ticked checkboxes into one [Flags] value with the bitwise OR operator |.
    public EmergencyServices ServicesFlags =>
        (Ambulance ? EmergencyServices.Ambulance : 0) | (FireBrigade ? EmergencyServices.FireBrigade : 0) | (Police ? EmergencyServices.Police : 0);

    public NotifiedParties NotifiedFlags =>
        (SecurityManager ? NotifiedParties.SecurityManager : 0) | (HeadOfMission ? NotifiedParties.HeadOfMission : 0) |
        (Host ? NotifiedParties.Host : 0) | (Facilities ? NotifiedParties.Facilities : 0);
}

// The report screen: chosen period, date and people filter, plus the preview text.
public class ReportViewModel
{
    public ReportPeriod Period { get; set; } = ReportPeriod.Day;

    [DataType(DataType.Date)]
    public DateTime Date { get; set; }

    public PersonType? Type { get; set; }
    public string PeriodLabel { get; set; } = "";
    public int VisitCount { get; set; }
    public int IncidentCount { get; set; }
}
