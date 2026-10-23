using PatientRegistration.Domain;

namespace PatientRegistration.Domain.Tests;

public class ContactInfoTests
{
    [Fact]
    public void Phone_only_is_valid()
    {
        var contact = new ContactInfo("555-0100", null);

        Assert.Equal("555-0100", contact.PhoneNumber);
        Assert.Null(contact.Email);
    }

    [Fact]
    public void Email_only_is_valid()
    {
        var contact = new ContactInfo(null, "ada@example.com");

        Assert.Null(contact.PhoneNumber);
        Assert.Equal("ada@example.com", contact.Email);
    }

    [Fact]
    public void Blank_values_are_normalised_to_null()
    {
        var contact = new ContactInfo("   ", "ada@example.com");

        Assert.Null(contact.PhoneNumber);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", "")]
    [InlineData("   ", "   ")]
    public void Constructor_requires_at_least_one_contact_method(string? phone, string? email)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new ContactInfo(phone, email));

        Assert.Equal(
            "At least one contact method (phone number or email) is required.",
            exception.Message);
    }

    [Theory]
    [InlineData("not-an-email")]
    [InlineData("missing@dot")]
    [InlineData("@example.com")]
    [InlineData("spaces in@example.com")]
    public void Constructor_rejects_malformed_email(string email)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new ContactInfo(null, email));

        Assert.Equal("Email is not a valid email address.", exception.Message);
    }
}
