using BloodBankManagement.Models;

namespace BloodBankManagement.ViewModels;

public class DashboardViewModel
{
    public DashboardCounts Counts { get; init; } = new();
    public StockMatrix Stock { get; init; } = new([]);
    public IReadOnlyList<BloodRequest> OpenRequests { get; init; } = [];
    public IReadOnlyList<RecentDonation> RecentDonations { get; init; } = [];
    public int ExpiringSoonDays { get; init; }
}
