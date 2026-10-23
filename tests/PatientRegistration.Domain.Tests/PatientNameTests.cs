using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class PatientNameTests
{
    [Fact]
    public void Constructor_with_both_names_sets_properties()
    {
        var name = new PatientName("Ada", "Lovelace");

        Assert.Equal("Ada", name.FirstName);
        Assert.Equal("Lovelace", name.LastName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_rejects_missing_first_name(string? firstName)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new PatientName(firstName!, "Lovelace"));

        Assert.Equal("First name is required.", exception.Message);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_rejects_missing_last_name(string? lastName)
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new PatientName("Ada", lastName!));

        Assert.Equal("Last name is required.", exception.Message);
    }

    [Fact]
    public void Records_with_the_same_values_are_equal()
    {
        Assert.Equal(new PatientName("Ada", "Lovelace"), new PatientName("Ada", "Lovelace"));
    }
}
