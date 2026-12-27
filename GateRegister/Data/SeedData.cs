using GateRegister.Models;
using GateRegister.Services;

namespace GateRegister.Data;

/// <summary>Sample data for Development: people, a year of visits and a few incidents.</summary>
public static class SeedData
{
    public static void Seed(AppDbContext db, SiteClock clock)
    {
        // Only seed an empty database, so restarting the app does not add duplicates.
        if (db.People.Any()) return;

        var today = clock.Today;
        // Local helper function to keep the employee list short.
        Person Emp(string name, string dept) =>
            new() { Type = PersonType.Employee, Name = name, Company = "Eagle's Nest", Department = dept, IsActive = true };

        var budi = Emp("Budi Santoso", "Finance");
        var siti = Emp("Siti Rahmawati", "Consular affairs");
        var dewi = Emp("Dewi Lestari", "IT");
        var hendra = Emp("Hendra Wijaya", "Facilities");
        var maria = Emp("Maria Kusuma", "Political section");
        var joost = Emp("Joost de Vries", "Management");
        var employees = new[] { budi, siti, dewi, hendra, maria, joost };
        // SaveChanges here so the employees get their database Id, needed as ContactPersonId below.
        db.People.AddRange(employees);
        db.SaveChanges();

        var rudi = new Person { BadgeNo = "C2001", Type = PersonType.Contractor, Name = "Rudi Hartono", Company = "PT Bersih Jaya",
            ContactPersonId = hendra.Id, ValidFrom = new DateOnly(today.Year, 1, 1), ValidUntil = today.AddMonths(7),
            Note = "Cleaning crew, weekdays 06:00–14:00" };
        var andi = new Person { BadgeNo = "C2002", Type = PersonType.Contractor, Name = "Andi Pratama", Company = "PT Teknik Mandiri",
            ContactPersonId = hendra.Id, ValidFrom = today.AddMonths(-6), ValidUntil = today.AddDays(20) };
        var yusuf = new Person { BadgeNo = "C2003", Type = PersonType.Contractor, Name = "Yusuf Hidayat", Company = "PT Aman Sentosa",
            ContactPersonId = dewi.Id, ValidFrom = today.AddMonths(-3), ValidUntil = today.AddDays(-10) };
        db.People.AddRange(rudi, andi, yusuf);
        db.SaveChanges();

        // A year of weekday visits
        // Fixed seed (42): the "random" sample data is the same on every machine.
        // At() returns a random UTC time between two local hours on a given day.
        var rnd = new Random(42);
        DateTime At(DateOnly d, double fromH, double toH) =>
            clock.ToUtc(d.ToDateTime(TimeOnly.MinValue).AddHours(fromH + rnd.NextDouble() * (toH - fromH)));
        Visit V(Person p, DateTime inUtc, DateTime? outUtc) => new()
        {
            PersonId = p.Id, PersonType = p.Type, Name = p.Name, Organisation = p.OrganisationLine, BadgeNo = p.BadgeNo,
            CheckInUtc = inUtc, CheckOutUtc = outUtc, Method = RegistrationMethod.Manual,
            CheckedInBy = "Agus S.", CheckedOutBy = outUtc is null ? null : "Wayan P."
        };
        var guests = new (string Name, string? Org)[]
        {
            ("Ahmad Fauzi", "PT Telkom"), ("Sarah Jansen", "Nuffic Neso"), ("Rina Wulandari", "Kemenlu RI"), ("Tom Visser", "RVO"),
            ("Agus Salim", "DHL Express"), ("Nadia Putri", "Universitas Indonesia"), ("Kevin Tan", "Bank BCA"), ("Eva de Boer", null)
        };

        var visits = new List<Visit>();
        // Walk through the past year, weekdays only: most employees come in, the cleaner daily,
        // other contractors sometimes, and 0-3 walk-in visitors per day.
        for (var back = 365; back >= 1; back--)
        {
            var d = today.AddDays(-back);
            if (d.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            foreach (var e in employees)
                if (rnd.NextDouble() < 0.85) visits.Add(V(e, At(d, 7, 8.6), At(d, 16, 18.5)));
            foreach (var c in new[] { rudi, andi, yusuf })
            {
                if (c.ValidFrom > d || c.ValidUntil < d) continue;
                if (c == rudi || rnd.NextDouble() < 0.35) visits.Add(V(c, At(d, 6, 9), At(d, 13, 16.5)));
            }
            for (var k = rnd.Next(0, 4); k > 0; k--)
            {
                var g = guests[rnd.Next(guests.Length)];
                var host = employees[rnd.Next(employees.Length)];
                var i = At(d, 9, 15);
                visits.Add(new Visit
                {
                    PersonType = PersonType.Visitor, Name = g.Name, Organisation = g.Org, HostId = host.Id, HostName = host.Name,
                    Purpose = "Meeting", CheckInUtc = i, CheckOutUtc = i.AddHours(0.5 + rnd.NextDouble() * 2.5),
                    Method = RegistrationMethod.WalkIn, CheckedInBy = "Agus S.", CheckedOutBy = "Agus S."
                });
            }
        }

        // Open visits (no CheckOutUtc) = people currently on the premises.
        // People inside right now
        var now = clock.UtcNow;
        visits.Add(V(budi, now.AddHours(-2.5), null));
        visits.Add(V(dewi, now.AddHours(-9.2), null));
        visits.Add(V(maria, now.AddHours(-1.1), null));
        visits.Add(V(andi, now.AddHours(-3.4), null));
        visits.Add(new Visit { PersonType = PersonType.Visitor, Name = "Linda Chandra", Organisation = "Bank Mandiri", HostId = budi.Id,
            HostName = budi.Name, Purpose = "Meeting", CheckInUtc = now.AddHours(-0.6), Method = RegistrationMethod.WalkIn, CheckedInBy = "Agus S." });
        visits.Add(new Visit { PersonType = PersonType.Visitor, Name = "Pieter Bakker", HostId = joost.Id, HostName = joost.Name,
            Purpose = "Meeting", CheckInUtc = now.AddHours(-13), Method = RegistrationMethod.WalkIn, CheckedInBy = "Wayan P." });
        db.Visits.AddRange(visits);

        // Incidents
        var year = clock.Now.Year;
        db.Incidents.AddRange(
            new Incident
            {
                Number = $"INC-{year}-0001", OccurredUtc = now.AddDays(-41).AddHours(-3), ReportedUtc = now.AddDays(-41).AddHours(-3),
                Type = IncidentType.Medical, Severity = Severity.Medium, Location = "Consular counter", PeopleInvolved = "Visitor (name unknown)",
                Description = "Visitor felt dizzy in the waiting area and sat down; no fall.",
                ActionsTaken = "Water and first aid given by the first-aid team. Recovered after 20 minutes.",
                Notified = NotifiedParties.SecurityManager, Status = IncidentStatus.Closed, ReportedBy = "Agus S.",
                ClosedUtc = now.AddDays(-41).AddHours(-2.5), ClosedBy = "Agus S.",
                Log = [new IncidentLogEntry { AtUtc = now.AddDays(-41).AddHours(-2.6), Text = "Visitor left by taxi, accompanied by family.", By = "Agus S." }]
            },
            new Incident
            {
                Number = $"INC-{year}-0002", OccurredUtc = now.AddDays(-12).AddHours(-5), ReportedUtc = now.AddDays(-12).AddHours(-5),
                Type = IncidentType.Drill, Severity = Severity.Low, Location = "Building A",
                Description = "Planned evacuation drill. Building empty in 4 min 10 s.", ActionsTaken = "Headcount with evacuation list: complete.",
                Notified = NotifiedParties.SecurityManager | NotifiedParties.HeadOfMission, Status = IncidentStatus.Closed,
                ReportedBy = "Wayan P.", ClosedUtc = now.AddDays(-12).AddHours(-4.6), ClosedBy = "Wayan P."
            },
            new Incident
            {
                Number = $"INC-{year}-0003", OccurredUtc = now.AddDays(-2).AddHours(-7), ReportedUtc = now.AddDays(-2).AddHours(-7),
                Type = IncidentType.Damage, Severity = Severity.Medium, Location = "Generator room", PeopleInvolved = "Andi Pratama",
                Description = "Smell of burning from the generator room during maintenance.",
                ActionsTaken = "Power to generator switched off; area closed off.",
                Notified = NotifiedParties.SecurityManager | NotifiedParties.Facilities, Status = IncidentStatus.Open, ReportedBy = "Agus S.",
                Log = [new IncidentLogEntry { AtUtc = now.AddDays(-2).AddHours(-6), Text = "Contractor PT Teknik Mandiri inspecting; spare part ordered.", By = "Agus S." }]
            });

        db.SaveChanges();
    }
}
