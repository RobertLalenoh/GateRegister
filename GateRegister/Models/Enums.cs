namespace GateRegister.Models;

// Enums give a fixed list of allowed values. They are stored as text in the database
// (see AppDbContext) and shown to users via Labels.Of(...) + translation.
public enum PersonType { Employee, Contractor, Visitor }

public enum RegistrationMethod { Manual, WalkIn, Badge }

public enum IncidentType { Medical, Fire, Security, Intrusion, Evacuation, Drill, Damage, Traffic, Other }

public enum Severity { Low, Medium, High, Critical }

public enum IncidentStatus { Open, Closed }

// [Flags]: values are powers of two, so several can be combined in one number,
// e.g. Ambulance | Police = 5. Used for the checkboxes on the incident form.
[Flags]
public enum EmergencyServices { None = 0, Ambulance = 1, FireBrigade = 2, Police = 4 }

[Flags]
public enum NotifiedParties { None = 0, SecurityManager = 1, HeadOfMission = 2, Host = 4, Facilities = 8 }

/// <summary>Why a registered person may not be checked in.</summary>
public enum Refusal { None, Blocked, Expired, NotYetValid }

public enum ReportPeriod { Day, Week, Month, Year }
