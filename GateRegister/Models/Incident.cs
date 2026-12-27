using System.ComponentModel.DataAnnotations;

namespace GateRegister.Models;

public class Incident
{
    public int Id { get; set; }

    /// <summary>INC-2026-0010</summary>
    [MaxLength(20)]
    public string Number { get; set; } = "";

    public DateTime OccurredUtc { get; set; }
    public IncidentType Type { get; set; }
    public Severity Severity { get; set; }

    [MaxLength(150)]
    public string Location { get; set; } = "";

    [MaxLength(500)]
    public string? PeopleInvolved { get; set; }

    [MaxLength(4000)]
    public string Description { get; set; } = "";

    [MaxLength(4000)]
    public string? ActionsTaken { get; set; }

    // [Flags] enums: several services / parties in one int column.
    public EmergencyServices ServicesCalled { get; set; }
    public NotifiedParties Notified { get; set; }

    public IncidentStatus Status { get; set; } = IncidentStatus.Open;

    [MaxLength(100)]
    public string ReportedBy { get; set; } = "";
    public DateTime ReportedUtc { get; set; }

    public DateTime? ClosedUtc { get; set; }

    [MaxLength(100)]
    public string? ClosedBy { get; set; }

    public ICollection<IncidentLogEntry> Log { get; set; } = new List<IncidentLogEntry>();
}

// One follow-up update on an incident ("Fire brigade arrived 19:58").
public class IncidentLogEntry
{
    public int Id { get; set; }
    public int IncidentId { get; set; }
    public Incident? Incident { get; set; }
    public DateTime AtUtc { get; set; }

    [MaxLength(1000)]
    public string Text { get; set; } = "";

    [MaxLength(100)]
    public string By { get; set; } = "";
}
