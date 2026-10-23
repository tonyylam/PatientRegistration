using Microsoft.EntityFrameworkCore;
using PatientRegistration.Domain;

namespace PatientRegistration.Infrastructure;

public sealed class PatientRepository(PatientDbContext dbContext) : IPatientRepository
{
    public async Task AddAsync(Patient patient, CancellationToken ct)
    {
        dbContext.Patients.Add(patient);
        await dbContext.SaveChangesAsync(ct);
    }

    public async Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await dbContext.Patients.FirstOrDefaultAsync(p => p.Id == id, ct);

    public async Task<IReadOnlyList<Patient>> ListAsync(CancellationToken ct) =>
        await dbContext.Patients
            .OrderBy(p => p.Name.LastName)
            .ThenBy(p => p.Name.FirstName)
            .ToListAsync(ct);
}
