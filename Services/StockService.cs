using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Repositories;
using Microsoft.Extensions.Options;

namespace BloodBankManagement.Services;

public interface IStockService
{
    Task<StockMatrix> GetMatrixAsync();
    Task<IReadOnlyList<BloodUnit>> SearchUnitsAsync(UnitSearchCriteria criteria);
    Task<int> RecordDonationAsync(int donorId, int componentId, int volumeMl, DateTime donationDate, string? notes);
    Task<IReadOnlyList<IssuedUnit>> IssueAsync(int requestId, int units, string issuedBy, int? sourceGroupId);
    Task<int> ExpireOverdueUnitsAsync();
}

public class StockService(
    IStockRepository repository,
    IReferenceDataService reference,
    IOptions<BloodBankOptions> options) : IStockService
{
    private int Soon => options.Value.ExpiringSoonDays;

    public async Task<StockMatrix> GetMatrixAsync() =>
        new(await repository.GetStockSummaryAsync(DateTime.Today, Soon));

    public Task<IReadOnlyList<BloodUnit>> SearchUnitsAsync(UnitSearchCriteria criteria) =>
        repository.SearchUnitsAsync(criteria, DateTime.Today, Soon);

    public async Task<int> RecordDonationAsync(int donorId, int componentId, int volumeMl, DateTime donationDate, string? notes)
    {
        if (volumeMl is < 50 or > 600)
            throw new BusinessRuleException("Volume must be between 50 and 600 ml.");
        if (donationDate.Date > DateTime.Today)
            throw new BusinessRuleException("Donation date cannot be in the future.");

        var components = await reference.GetComponentsAsync();
        if (components.All(c => c.ComponentId != componentId))
            throw new BusinessRuleException("Unknown blood component.");

        notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        return await repository.RecordDonationAsync(donorId, componentId, volumeMl, donationDate, notes);
    }

    public Task<IReadOnlyList<IssuedUnit>> IssueAsync(int requestId, int units, string issuedBy, int? sourceGroupId)
    {
        if (units is < 1 or > 20)
            throw new BusinessRuleException("Units to issue must be between 1 and 20.");
        if (string.IsNullOrWhiteSpace(issuedBy))
            throw new BusinessRuleException("Issuing staff name is required.");

        // Compatibility, expiry and stock checks happen atomically inside usp_IssueUnits.
        return repository.IssueUnitsAsync(requestId, units, issuedBy.Trim(), sourceGroupId);
    }

    public Task<int> ExpireOverdueUnitsAsync() => repository.ExpireOverdueUnitsAsync();
}
