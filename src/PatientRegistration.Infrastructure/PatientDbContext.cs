using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;

namespace PatientRegistration.Infrastructure;

public sealed class PatientDbContext(DbContextOptions<PatientDbContext> options) : DbContext(options)
{
    public DbSet<Patient> Patients => Set<Patient>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var patient = modelBuilder.Entity<Patient>();
        patient.ToTable("Patients");
        patient.HasKey(p => p.Id);

        // Store the enum name, not its ordinal: readable in the DB and resilient to
        // reordering the enum members later.
        patient.Property(p => p.Sex).HasConversion<string>().HasMaxLength(20).IsRequired();
        patient.Property(p => p.DateOfBirth).IsRequired();

        // The three value objects are owned types, so they become columns on the Patients
        // table rather than separate tables.
        patient.OwnsOne(p => p.Name, name =>
        {
            name.Property(n => n.FirstName).HasColumnName("FirstName").HasMaxLength(100).IsRequired();
            name.Property(n => n.LastName).HasColumnName("LastName").HasMaxLength(100).IsRequired();
        });
        patient.Navigation(p => p.Name).IsRequired();

        patient.OwnsOne(p => p.Contact, contact =>
        {
            contact.Property(c => c.PhoneNumber).HasColumnName("PhoneNumber").HasMaxLength(50);
            contact.Property(c => c.Email).HasColumnName("Email").HasMaxLength(256);
        });
        // Contact is deliberately NOT marked required at the EF level. Both of its columns
        // are nullable, and EF cannot express "at least one of these two is non-null"
        // without a check constraint; marking the navigation required while every column is
        // nullable makes EF unable to tell "no ContactInfo" from "ContactInfo with all-null
        // values". ContactInfo's own constructor already guarantees at least one is set, so
        // a row with both null cannot be written by this application.

        patient.OwnsOne(p => p.Address, address =>
        {
            address.Property(a => a.Street).HasColumnName("Street").HasMaxLength(200).IsRequired();
            address.Property(a => a.City).HasColumnName("City").HasMaxLength(100).IsRequired();
            address.Property(a => a.State).HasColumnName("State").HasMaxLength(100).IsRequired();
            address.Property(a => a.PostalCode).HasColumnName("PostalCode").HasMaxLength(20).IsRequired();
        });
        patient.Navigation(p => p.Address).IsRequired();
    }
}
