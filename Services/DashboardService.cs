using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Repositories;
using BloodBankManagement.ViewModels;
using Microsoft.Extensions.Options;

namespace BloodBankManagement.Services;

public interface IDashboardService
{
    Task<DashboardViewModel> GetAsync();
}

public class DashboardService(
    IDashboardRepository repository,
    IStockService stock,
    IBloodRequestService requests,
    IOptions<BloodBankOptions> options) : IDashboardService
{
    public async Task<DashboardViewModel> GetAsync()
    {
        var soon = options.Value.ExpiringSoonDays;
        var counts = await repository.GetCountsAsync(DateTime.Today, soon);
        var recent = await repository.GetRecentDonationsAsync(5);
        var matrix = await stock.GetMatrixAsync();
        var open = (await requests.SearchAsync(new RequestSearchCriteria { OpenOnly = true })).Take(5).ToList();

        return new DashboardViewModel
        {
            Counts = counts,
            Stock = matrix,
            OpenRequests = open,
            RecentDonations = recent,
            ExpiringSoonDays = soon
        };
    }
}
