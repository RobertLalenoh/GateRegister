namespace GateRegister.Models;

/// <summary>
/// English display text for enum values. The text is also the translation key
/// (see Resources/SharedResource.id.resx), so views use L[Labels.Of(value)].
/// </summary>
public static class Labels
{
    // "switch expression": maps each enum value to a text. The _ arm is the default.
    // Overloads (same method name, different parameter type) let views write Labels.Of(anyEnum).
    public static string Of(PersonType t) => t switch
    {
        PersonType.Employee => "Employee",
        PersonType.Contractor => "Contractor",
        _ => "Visitor"
    };

    public static string Of(IncidentType t) => t switch
    {
        IncidentType.Medical => "Medical / injury",
        IncidentType.Fire => "Fire / smoke",
        IncidentType.Security => "Security threat",
        IncidentType.Intrusion => "Unauthorised entry",
        IncidentType.Evacuation => "Evacuation",
        IncidentType.Drill => "Evacuation drill",
        IncidentType.Damage => "Damage / technical failure",
        IncidentType.Traffic => "Vehicle accident",
        _ => "Other"
    };

    public static string Of(Severity s) => s switch
    {
        Severity.Low => "Low",
        Severity.Medium => "Medium",
        Severity.High => "High",
        _ => "Critical"
    };

    public static string Of(IncidentStatus s) => s == IncidentStatus.Open ? "Open" : "Closed";

    public static string Of(RegistrationMethod m) => m switch
    {
        RegistrationMethod.WalkIn => "walk-in",
        RegistrationMethod.Badge => "badge scan",
        _ => "manual"
    };

    public static string Of(Refusal r) => r switch
    {
        Refusal.Blocked => "Blocked",
        Refusal.Expired => "Pass expired",
        Refusal.NotYetValid => "Not yet valid",
        _ => "Valid"
    };

    public static string Of(ReportPeriod p) => p switch
    {
        ReportPeriod.Day => "Day",
        ReportPeriod.Week => "Week",
        ReportPeriod.Month => "Month",
        _ => "Year"
    };

    public static string Of(EmergencyServices s) => s switch
    {
        EmergencyServices.Ambulance => "Ambulance",
        EmergencyServices.FireBrigade => "Fire brigade",
        EmergencyServices.Police => "Police",
        _ => "None"
    };

    public static string Of(NotifiedParties n) => n switch
    {
        NotifiedParties.SecurityManager => "Security manager",
        NotifiedParties.HeadOfMission => "Head of mission / management",
        NotifiedParties.Host => "Host / manager of person",
        NotifiedParties.Facilities => "Facilities",
        _ => "None"
    };

    /// <summary>Names of the individual flags that are set.</summary>
    // Generic helper for [Flags] enums: returns the individual flags that are set,
    // e.g. Ambulance | Police -> [Ambulance, Police]. Skips the "None" (0) value.
    public static IEnumerable<T> Flags<T>(T value) where T : struct, Enum =>
        Enum.GetValues<T>().Where(f => Convert.ToInt32(f) != 0 && value.HasFlag(f));
}
