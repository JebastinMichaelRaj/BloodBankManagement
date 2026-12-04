using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using Dapper;

namespace BloodBankManagement.Repositories;

public interface IReferenceRepository
{
    Task<IReadOnlyList<BloodGroup>> GetBloodGroupsAsync();
    Task<IReadOnlyList<BloodComponent>> GetComponentsAsync();
}

public class ReferenceRepository(ISqlConnectionFactory factory) : IReferenceRepository
{
    public async Task<IReadOnlyList<BloodGroup>> GetBloodGroupsAsync()
    {
        await using var conn = factory.Create();
        return (await conn.QueryAsync<BloodGroup>(
            "SELECT BloodGroupId, Name FROM dbo.BloodGroups ORDER BY BloodGroupId")).AsList();
    }

    public async Task<IReadOnlyList<BloodComponent>> GetComponentsAsync()
    {
        await using var conn = factory.Create();
        return (await conn.QueryAsync<BloodComponent>(
            "SELECT ComponentId, Name, ShelfLifeDays FROM dbo.BloodComponents ORDER BY ComponentId")).AsList();
    }
}
