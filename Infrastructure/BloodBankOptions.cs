namespace BloodBankManagement.Infrastructure;

public class BloodBankOptions
{
    public const string SectionName = "BloodBank";

    /// <summary>How often the background job marks overdue units as Expired.</summary>
    public int ExpirySweepMinutes { get; set; } = 60;

    /// <summary>Units expiring within this many days are flagged as "expiring soon".</summary>
    public int ExpiringSoonDays { get; set; } = 7;
}
