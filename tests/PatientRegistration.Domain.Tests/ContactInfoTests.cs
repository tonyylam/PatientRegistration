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
    [InlineData(null, "not-an-email")]
    [InlineData(null, "missing@dot")]
    [InlineData(null, "@example.com")]
    [InlineData(null, "spaces in@example.com")]
    [InlineData("555-0100", "bad-email")]
    [InlineData(null, " ada@example.com ")]
    public void Constructor_rejects_malformed_email(string? phone, string? email)
    {
        var exception = Assert.Throws<DomainValidationException>(() => new ContactInfo(phone, email));

        Assert.Equal("Email is not a valid email address.", exception.Message);
    }

    [Theory]
    [InlineData("555-0100", "ada@example.com")]
    [InlineData(null, "a@b.c")]
    public void Constructor_accepts_valid_contact_details(string? phone, string? email)
    {
        var contact = new ContactInfo(phone, email);

        Assert.Equal(phone, contact.PhoneNumber);
        Assert.Equal(email, contact.Email);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("+1 (555) 0100")]
    // Documents current behavior: no phone format rule exists yet (see test-cases-contact-rule.md, open question 1).
    public void Constructor_accepts_nonnumeric_phone_number(string phone)
    {
        var contact = new ContactInfo(phone, null);

        Assert.Equal(phone, contact.PhoneNumber);
        Assert.Null(contact.Email);
    }
}
