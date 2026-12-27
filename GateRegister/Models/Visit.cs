using System.ComponentModel.DataAnnotations;

namespace GateRegister.Models;

/// <summary>
/// One stay on the premises: check-in and (later) check-out.
/// Name, organisation and badge are copied at check-in, so history stays correct
/// when a person's details change later. Walk-in visitors have no PersonId.
/// </summary>
public class Visit
{
    public int Id { get; set; }

    public int? PersonId { get; set; }
    public Person? Person { get; set; }

    public PersonType PersonType { get; set; }

    [MaxLength(150)]
    public string Name { get; set; } = "";

    [MaxLength(150)]
    public string? Organisation { get; set; }

    [MaxLength(20)]
    public string? BadgeNo { get; set; }

    // Walk-in visitor details
    public int? HostId { get; set; }

    [MaxLength(150)]
    public string? HostName { get; set; }

    /// <summary>ID type and last 4 digits only (UU PDP: no full ID numbers).</summary>
    [MaxLength(30)]
    public string? IdDocument { get; set; }

    [MaxLength(20)]
    public string? VisitorBadgeNo { get; set; }

    [MaxLength(200)]
    public string? Purpose { get; set; }

    // Times are stored in UTC; SiteClock converts them to Jakarta time for display.
    // CheckOutUtc is null while the person is still inside.
    public DateTime CheckInUtc { get; set; }
    public DateTime? CheckOutUtc { get; set; }

    public RegistrationMethod Method { get; set; }

    [MaxLength(100)]
    public string CheckedInBy { get; set; } = "";

    [MaxLength(100)]
    public string? CheckedOutBy { get; set; }
}
