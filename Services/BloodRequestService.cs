using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Repositories;

namespace BloodBankManagement.Services;

public interface IBloodRequestService
{
    Task<IReadOnlyList<BloodRequest>> SearchAsync(RequestSearchCriteria criteria);
    Task<BloodRequest?> GetAsync(int requestId);
    Task<RequestDetails?> GetDetailsAsync(int requestId);
    Task<int> CreateAsync(BloodRequest request);
    Task CancelAsync(int requestId);
}

public class BloodRequestService(IBloodRequestRepository repository, IReferenceDataService reference) : IBloodRequestService
{
    public Task<IReadOnlyList<BloodRequest>> SearchAsync(RequestSearchCriteria criteria) => repository.SearchAsync(criteria);

    public Task<BloodRequest?> GetAsync(int requestId) => repository.GetAsync(requestId);

    public async Task<RequestDetails?> GetDetailsAsync(int requestId)
    {
        var request = await repository.GetAsync(requestId);
        if (request is null) return null;
        return new RequestDetails(request, await repository.GetIssuedUnitsAsync(requestId));
    }

    public async Task<int> CreateAsync(BloodRequest request)
    {
        if (request.RequiredBy.Date < DateTime.Today)
            throw new BusinessRuleException("The required-by date cannot be in the past.");
        if (request.UnitsRequested is < 1 or > 20)
            throw new BusinessRuleException("Units requested must be between 1 and 20.");
        if (!UrgencyLevels.All.Contains(request.Urgency))
            throw new BusinessRuleException("Invalid urgency level.");

        var components = await reference.GetComponentsAsync();
        if (components.All(c => c.ComponentId != request.ComponentId))
            throw new BusinessRuleException("Unknown blood component.");

        request.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();
        return await repository.CreateAsync(request);
    }

    public async Task CancelAsync(int requestId)
    {
        if (!await repository.CancelAsync(requestId))
            throw new BusinessRuleException("Only pending requests with no units issued can be cancelled.");
    }
}
