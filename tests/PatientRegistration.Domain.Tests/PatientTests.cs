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

    [Theory]
    [InlineData(-1)]
    [InlineData(0)]
    [InlineData(-36500)] //represents 100 years ago
    public void Register_accepts_a_valid_date_of_birth(int daysFromToday)
    {
        var dateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(daysFromToday));

        var patient = Patient.Register(ValidName, dateOfBirth, Sex.Female, ValidContact, ValidAddress);

        Assert.Equal(dateOfBirth, patient.DateOfBirth);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(3650)] //represents 10 years in the future
    public void Register_rejects_a_date_of_birth_in_the_future(int daysFromToday)
    {
        var dateOfBirth = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(daysFromToday));

        var exception = Assert.Throws<DomainValidationException>(
            () => Patient.Register(ValidName, dateOfBirth, Sex.Female, ValidContact, ValidAddress));

        Assert.Equal("Date of birth cannot be in the future.", exception.Message);
    }    
}
