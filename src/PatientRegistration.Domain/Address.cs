namespace PatientRegistration.Domain;

public sealed record Address
{
    public Address(string street, string city, string state, string postalCode)
    {
        if (string.IsNullOrWhiteSpace(street))
        {
            throw new DomainValidationException("Street is required.");
        }

        if (string.IsNullOrWhiteSpace(city))
        {
            throw new DomainValidationException("City is required.");
        }

        if (string.IsNullOrWhiteSpace(state))
        {
            throw new DomainValidationException("State is required.");
        }

        if (string.IsNullOrWhiteSpace(postalCode))
        {
            throw new DomainValidationException("Postal code is required.");
        }

        Street = street;
        City = city;
        State = state;
        PostalCode = postalCode;
    }

    public string Street { get; }

    public string City { get; }

    public string State { get; }

    public string PostalCode { get; }
}
