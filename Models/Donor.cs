namespace BloodBankManagement.Models;

public class Donor
{
    public int DonorId { get; set; }
    public string FullName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = "M";
    public int BloodGroupId { get; set; }
    public string BloodGroup { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Email { get; set; }
    public string? Address { get; set; }
    public decimal WeightKg { get; set; }
    public DateTime? LastDonationDate { get; set; }
    public DateTime? DeferralUntil { get; set; }
    public string? DeferralReason { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime RegisteredOn { get; set; }
}

public record EligibilityResult(bool IsEligible, string Message, DateTime? NextEligibleDate);

/// <summary>Donation rules. Keep in sync with usp_RecordDonation and DonorRepository.EligiblePredicate.</summary>
public static class EligibilityRules
{
    public const int MinAge = 18;
    public const int MaxAge = 65;
    public const int MinIntervalDays = 90;
    public const decimal MinWeightKg = 50m;

    public static int AgeOn(DateTime dateOfBirth, DateTime asOf)
    {
        var age = asOf.Year - dateOfBirth.Year;
        if (dateOfBirth.Date > asOf.Date.AddYears(-age)) age--;
        return age;
    }

    public static EligibilityResult Evaluate(Donor d, DateTime today)
    {
        today = today.Date;

        if (!d.IsActive)
            return new(false, "Donor record is inactive.", null);

        var age = AgeOn(d.DateOfBirth, today);
        if (age < MinAge || age > MaxAge)
            return new(false, $"Age {age} is outside the {MinAge}-{MaxAge} donation range.", null);

        if (d.WeightKg < MinWeightKg)
            return new(false, $"Weight is below the {MinWeightKg:0} kg minimum.", null);

        if (d.DeferralUntil is { } until && until.Date > today)
        {
            var reason = string.IsNullOrWhiteSpace(d.DeferralReason) ? "." : $" ({d.DeferralReason}).";
            return new(false, $"Deferred until {until:dd MMM yyyy}{reason}", until.Date);
        }

        if (d.LastDonationDate is { } last)
        {
            var next = last.Date.AddDays(MinIntervalDays);
            if (next > today)
                return new(false, $"Next donation allowed on {next:dd MMM yyyy}.", next);
        }

        return new(true, "Eligible to donate.", null);
    }
}

public record DonorListItem(Donor Donor, EligibilityResult Eligibility);

public class DonationHistoryItem
{
    public int DonationId { get; set; }
    public DateTime DonationDate { get; set; }
    public string Component { get; set; } = "";
    public int VolumeMl { get; set; }
    public string? Notes { get; set; }
    public string UnitNumber { get; set; } = "";
    public DateTime UnitExpiryDate { get; set; }
    public string UnitStatus { get; set; } = "";
}

public record DonorDetails(Donor Donor, EligibilityResult Eligibility, IReadOnlyList<DonationHistoryItem> History);
