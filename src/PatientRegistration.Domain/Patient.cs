namespace PatientRegistration.Domain;

public sealed class Patient
{
    // Required by EF Core for materialisation. The null-forgiving initialisers are safe
    // because EF always populates these immediately after construction, and the only
    // other way to obtain a Patient is Register(), which validates everything.
    private Patient()
    {
        Name = null!;
        Contact = null!;
        Address = null!;
    }

    private Patient(
        Guid id,
        PatientName name,
        DateOnly dateOfBirth,
        Sex sex,
        ContactInfo contact,
        Address address)
    {
        Id = id;
        Name = name;
        DateOfBirth = dateOfBirth;
        Sex = sex;
        Contact = contact;
        Address = address;
    }

    public Guid Id { get; private set; }

    public PatientName Name { get; private set; }

    public DateOnly DateOfBirth { get; private set; }

    public Sex Sex { get; private set; }

    public ContactInfo Contact { get; private set; }

    public Address Address { get; private set; }

    /// <summary>
    /// The only public way to create a Patient. Validates every invariant fail-fast,
    /// so an invalid Patient cannot exist in memory.
    /// </summary>
    public static Patient Register(
        PatientName name,
        DateOnly dateOfBirth,
        Sex sex,
        ContactInfo contact,
        Address address,
        TimeProvider timeProvider)
    {
        if (name is null)
        {
            throw new DomainValidationException("Name is required.");
        }

        if (contact is null)
        {
            throw new DomainValidationException("Contact information is required.");
        }

        if (address is null)
        {
            throw new DomainValidationException("Address is required.");
        }

        if (!Enum.IsDefined(sex))
        {
            throw new DomainValidationException("Sex is not a recognised value.");
        }

        if (dateOfBirth > DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime))
        {
            throw new DomainValidationException("Date of birth cannot be in the future.");
        }

        return new Patient(Guid.NewGuid(), name, dateOfBirth, sex, contact, address);
    }
}
