namespace BloodBankManagement.Models;

public class DashboardCounts
{
    public int ActiveDonors { get; set; }
    public int EligibleDonors { get; set; }
    public int ActiveRecipients { get; set; }
    public int OpenRequests { get; set; }
    public int UnitsAvailable { get; set; }
    public int UnitsExpiringSoon { get; set; }
    public int UnitsExpired { get; set; }
}

public class RecentDonation
{
    public DateTime DonationDate { get; set; }
    public string DonorName { get; set; } = "";
    public string BloodGroup { get; set; } = "";
    public string Component { get; set; } = "";
    public string UnitNumber { get; set; } = "";
}
