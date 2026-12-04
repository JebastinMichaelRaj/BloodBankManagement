using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Repositories;

namespace BloodBankManagement.Services;

public interface IDonorService
{
    Task<IReadOnlyList<DonorListItem>> SearchAsync(DonorSearchCriteria criteria);
    Task<Donor?> GetAsync(int donorId);
    Task<DonorDetails?> GetDetailsAsync(int donorId);
    Task<int> RegisterAsync(Donor donor);
    Task UpdateAsync(Donor donor);
}

public class DonorService(IDonorRepository repository) : IDonorService
{
    public async Task<IReadOnlyList<DonorListItem>> SearchAsync(DonorSearchCriteria criteria)
    {
        var today = DateTime.Today;
        var donors = await repository.SearchAsync(criteria, today);
        return donors.Select(d => new DonorListItem(d, EligibilityRules.Evaluate(d, today))).ToList();
    }

    public Task<Donor?> GetAsync(int donorId) => repository.GetAsync(donorId);

    public async Task<DonorDetails?> GetDetailsAsync(int donorId)
    {
        var donor = await repository.GetAsync(donorId);
        if (donor is null) return null;
        var history = await repository.GetDonationHistoryAsync(donorId);
        return new DonorDetails(donor, EligibilityRules.Evaluate(donor, DateTime.Today), history);
    }

    public Task<int> RegisterAsync(Donor donor)
    {
        Normalize(donor);
        Validate(donor);
        return repository.CreateAsync(donor);
    }

    public async Task UpdateAsync(Donor donor)
    {
        Normalize(donor);
        Validate(donor);
        if (!await repository.UpdateAsync(donor))
            throw new BusinessRuleException("Donor not found.");
    }

    private static void Normalize(Donor d)
    {
        d.FullName = d.FullName.Trim();
        d.Phone = d.Phone.Trim();
        d.Gender = d.Gender.Trim().ToUpperInvariant();
        d.Email = string.IsNullOrWhiteSpace(d.Email) ? null : d.Email.Trim();
        d.Address = string.IsNullOrWhiteSpace(d.Address) ? null : d.Address.Trim();
        d.DeferralReason = string.IsNullOrWhiteSpace(d.DeferralReason) ? null : d.DeferralReason.Trim();
    }

    private static void Validate(Donor d)
    {
        var today = DateTime.Today;
        if (d.DateOfBirth.Date > today)
            throw new BusinessRuleException("Date of birth cannot be in the future.");
        if (EligibilityRules.AgeOn(d.DateOfBirth, today) < EligibilityRules.MinAge)
            throw new BusinessRuleException($"Donors must be at least {EligibilityRules.MinAge} years old.");
        if (d.DeferralUntil.HasValue && string.IsNullOrWhiteSpace(d.DeferralReason))
            throw new BusinessRuleException("Please provide a reason when setting a deferral date.");
        if (!d.DeferralUntil.HasValue && !string.IsNullOrWhiteSpace(d.DeferralReason))
            throw new BusinessRuleException("A deferral reason was entered without a deferral date.");
    }
}
