using BloodBankManagement.Models;
using BloodBankManagement.Repositories;
using Microsoft.Extensions.Caching.Memory;

namespace BloodBankManagement.Services;

public interface IReferenceDataService
{
    Task<IReadOnlyList<BloodGroup>> GetBloodGroupsAsync();
    Task<IReadOnlyList<BloodComponent>> GetComponentsAsync();
}

/// <summary>Blood groups and components never change at runtime, so they are cached.</summary>
public class ReferenceDataService(IReferenceRepository repository, IMemoryCache cache) : IReferenceDataService
{
    public async Task<IReadOnlyList<BloodGroup>> GetBloodGroupsAsync() =>
        (await cache.GetOrCreateAsync("ref:groups", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return repository.GetBloodGroupsAsync();
        }))!;

    public async Task<IReadOnlyList<BloodComponent>> GetComponentsAsync() =>
        (await cache.GetOrCreateAsync("ref:components", entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
            return repository.GetComponentsAsync();
        }))!;
}
