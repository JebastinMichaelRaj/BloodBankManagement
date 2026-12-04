namespace BloodBankManagement.Models;

public class BloodRequest
{
    public int RequestId { get; set; }
    public int RecipientId { get; set; }
    public string RecipientName { get; set; } = "";
    public string? Hospital { get; set; }
    public int BloodGroupId { get; set; }
    public string BloodGroup { get; set; } = "";
    public int ComponentId { get; set; }
    public string Component { get; set; } = "";
    public int UnitsRequested { get; set; }
    public int UnitsIssued { get; set; }
    public string Urgency { get; set; } = UrgencyLevels.Routine;
    public string Status { get; set; } = RequestStatuses.Pending;
    public DateTime RequiredBy { get; set; }
    public string? Notes { get; set; }
    public DateTime RequestedOn { get; set; }

    public int UnitsOutstanding => UnitsRequested - UnitsIssued;
    public bool IsOpen => Status is RequestStatuses.Pending or RequestStatuses.PartiallyIssued;
}

public class IssuedUnit
{
    public int UnitId { get; set; }
    public string UnitNumber { get; set; } = "";
    public string BloodGroup { get; set; } = "";
    public string Component { get; set; } = "";
    public DateTime ExpiryDate { get; set; }
    public string? IssuedBy { get; set; }
    public DateTime? IssuedOn { get; set; }
}

public record RequestDetails(BloodRequest Request, IReadOnlyList<IssuedUnit> Units);
