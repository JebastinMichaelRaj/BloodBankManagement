namespace BloodBankManagement.Models;

public class DonorSearchCriteria
{
    public string? Term { get; set; }
    public int? BloodGroupId { get; set; }
    public bool EligibleOnly { get; set; }
}

public class RecipientSearchCriteria
{
    public string? Term { get; set; }
    public int? BloodGroupId { get; set; }
}

public class RequestSearchCriteria
{
    public string? Status { get; set; }
    public string? Urgency { get; set; }
    public bool OpenOnly { get; set; }
}

public class UnitSearchCriteria
{
    public string? Status { get; set; }
    public int? BloodGroupId { get; set; }
    public int? ComponentId { get; set; }
    public bool ExpiringSoonOnly { get; set; }
}
