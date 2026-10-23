using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class PatientTests
{
    private static readonly PatientName ValidName = new("Ada", "Lovelace");
    private static readonly ContactInfo ValidContact = new("555-0100", "ada@example.com");
    private static readonly Address ValidAddress = new("1 Main St", "Springfield", "IL", "62701");
    private static readonly DateOnly ValidDateOfBirth = new(1815, 12, 10);

    [Fact]
    public void Register_sets_every_property_and_assigns_an_id()
    {
        var patient = Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress);

        Assert.NotEqual(Guid.Empty, patient.Id);
        Assert.Equal(ValidName, patient.Name);
        Assert.Equal(ValidDateOfBirth, patient.DateOfBirth);
        Assert.Equal(Sex.Female, patient.Sex);
        Assert.Equal(ValidContact, patient.Contact);
        Assert.Equal(ValidAddress, patient.Address);
    }

    [Fact]
    public void Register_assigns_a_distinct_id_per_patient()
    {
        var first = Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress);
        var second = Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress);

        Assert.NotEqual(first.Id, second.Id);
    }

    [Fact]
    public void Register_allows_a_date_of_birth_of_today()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var patient = Patient.Register(ValidName, today, Sex.Unspecified, ValidContact, ValidAddress);

        Assert.Equal(today, patient.DateOfBirth);
    }

    [Fact]
    public void Register_rejects_a_date_of_birth_in_the_future()
    {
        var tomorrow = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(1);

        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, tomorrow, Sex.Female, ValidContact, ValidAddress));

        Assert.Equal("Date of birth cannot be in the future.", exception.Message);
    }

    [Fact]
    public void Register_rejects_a_missing_name()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(null!, ValidDateOfBirth, Sex.Female, ValidContact, ValidAddress));

        Assert.Equal("Name is required.", exception.Message);
    }

    [Fact]
    public void Register_rejects_missing_contact_information()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, null!, ValidAddress));

        Assert.Equal("Contact information is required.", exception.Message);
    }

    [Fact]
    public void Register_rejects_a_missing_address()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, ValidDateOfBirth, Sex.Female, ValidContact, null!));

        Assert.Equal("Address is required.", exception.Message);
    }

    [Fact]
    public void Register_rejects_an_undefined_sex_value()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, ValidDateOfBirth, (Sex)99, ValidContact, ValidAddress));

        Assert.Equal("Sex is not a recognised value.", exception.Message);
    }
}
