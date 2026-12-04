using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Repositories;

namespace BloodBankManagement.Services;

public interface IRecipientService
{
    Task<IReadOnlyList<Recipient>> SearchAsync(RecipientSearchCriteria criteria);
    Task<Recipient?> GetAsync(int recipientId);
    Task<int> RegisterAsync(Recipient recipient);
    Task UpdateAsync(Recipient recipient);
}

public class RecipientService(IRecipientRepository repository) : IRecipientService
{
    public Task<IReadOnlyList<Recipient>> SearchAsync(RecipientSearchCriteria criteria) => repository.SearchAsync(criteria);

    public Task<Recipient?> GetAsync(int recipientId) => repository.GetAsync(recipientId);

    public Task<int> RegisterAsync(Recipient recipient)
    {
        Normalize(recipient);
        Validate(recipient);
        return repository.CreateAsync(recipient);
    }

    public async Task UpdateAsync(Recipient recipient)
    {
        Normalize(recipient);
        Validate(recipient);
        if (!await repository.UpdateAsync(recipient))
            throw new BusinessRuleException("Recipient not found.");
    }

    private static void Normalize(Recipient r)
    {
        r.FullName = r.FullName.Trim();
        r.Phone = r.Phone.Trim();
        r.Gender = r.Gender.Trim().ToUpperInvariant();
        r.Hospital = string.IsNullOrWhiteSpace(r.Hospital) ? null : r.Hospital.Trim();
        r.Address = string.IsNullOrWhiteSpace(r.Address) ? null : r.Address.Trim();
    }

    private static void Validate(Recipient r)
    {
        if (r.DateOfBirth.Date > DateTime.Today)
            throw new BusinessRuleException("Date of birth cannot be in the future.");
    }
}
