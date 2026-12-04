namespace BloodBankManagement.Models;

public static class UrgencyLevels
{
    public const string Routine = "Routine";
    public const string Urgent = "Urgent";
    public const string Emergency = "Emergency";
    public static readonly string[] All = [Routine, Urgent, Emergency];
}

public static class RequestStatuses
{
    public const string Pending = "Pending";
    public const string PartiallyIssued = "PartiallyIssued";
    public const string Fulfilled = "Fulfilled";
    public const string Cancelled = "Cancelled";
    public static readonly string[] All = [Pending, PartiallyIssued, Fulfilled, Cancelled];
}

public static class UnitStatuses
{
    public const string Available = "Available";
    public const string Issued = "Issued";
    public const string Expired = "Expired";
    public const string Discarded = "Discarded";
    public static readonly string[] All = [Available, Issued, Expired, Discarded];
}
