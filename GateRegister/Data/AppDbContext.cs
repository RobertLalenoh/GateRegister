using GateRegister.Models;
using Microsoft.EntityFrameworkCore;

namespace GateRegister.Data;

// The DbContext is EF Core's gateway to the database. Each DbSet<T> is a table;
// LINQ queries on it (db.Visits.Where(...)) are translated to SQL.
// The (options) syntax is a C# 12 primary constructor: the options from Program.cs are passed to DbContext.
public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Person> People => Set<Person>();
    public DbSet<Visit> Visits => Set<Visit>();
    public DbSet<Incident> Incidents => Set<Incident>();
    public DbSet<IncidentLogEntry> IncidentLog => Set<IncidentLogEntry>();

    // Fine-tuning of the database schema that attributes on the classes cannot express:
    // indexes, enum storage and relationships.
    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Person>(e =>
        {
            // Unique index: the database itself refuses two people with the same badge number.
            e.HasIndex(p => p.BadgeNo).IsUnique();   // contractors only; employees have NULL
            e.HasIndex(p => new { p.Type, p.Name });
            // Store enums as text ("Employee") instead of numbers (0), so the table is readable in SQL.
            e.Property(p => p.Type).HasConversion<string>().HasMaxLength(20);
            // Self-reference: a contractor's contact person is another Person.
            // Restrict: a person who is someone's contact cannot be deleted by accident.
            e.HasOne(p => p.ContactPerson).WithMany().HasForeignKey(p => p.ContactPersonId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Visit>(e =>
        {
            e.HasIndex(v => v.CheckInUtc);
            // Indexes on the columns used in the most frequent queries (period reports, "who is inside").
            e.HasIndex(v => v.CheckOutUtc);   // "inside now" = CheckOutUtc IS NULL
            e.Property(v => v.PersonType).HasConversion<string>().HasMaxLength(20);
            e.Property(v => v.Method).HasConversion<string>().HasMaxLength(20);
            e.HasOne(v => v.Person).WithMany(p => p.Visits).HasForeignKey(v => v.PersonId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Incident>(e =>
        {
            e.HasIndex(i => i.Number).IsUnique();
            e.HasIndex(i => i.OccurredUtc);
            e.Property(i => i.Type).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Severity).HasConversion<string>().HasMaxLength(20);
            e.Property(i => i.Status).HasConversion<string>().HasMaxLength(20);
            // One incident has many log entries; deleting an incident deletes its log (Cascade).
            e.HasMany(i => i.Log).WithOne(l => l.Incident).HasForeignKey(l => l.IncidentId).OnDelete(DeleteBehavior.Cascade);
        });
    }
}
