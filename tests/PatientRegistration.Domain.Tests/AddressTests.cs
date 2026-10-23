using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class AddressTests
{
    private static Address CreateValidAddress() => new("1 Main St", "Springfield", "IL", "62701");

    [Fact]
    public void Constructor_with_all_parts_sets_properties()
    {
        var address = CreateValidAddress();

        Assert.Equal("1 Main St", address.Street);
        Assert.Equal("Springfield", address.City);
        Assert.Equal("IL", address.State);
        Assert.Equal("62701", address.PostalCode);
    }

    [Fact]
    public void Constructor_rejects_missing_street()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("  ", "Springfield", "IL", "62701"));

        Assert.Equal("Street is required.", exception.Message);
    }

    [Fact]
    public void Constructor_rejects_missing_city()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("1 Main St", "", "IL", "62701"));

        Assert.Equal("City is required.", exception.Message);
    }

    [Fact]
    public void Constructor_rejects_missing_state()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("1 Main St", "Springfield", null!, "62701"));

        Assert.Equal("State is required.", exception.Message);
    }

    [Fact]
    public void Constructor_rejects_missing_postal_code()
    {
        var exception = Assert.Throws<DomainValidationException>(
            () => new Address("1 Main St", "Springfield", "IL", ""));

        Assert.Equal("Postal code is required.", exception.Message);
    }
}
