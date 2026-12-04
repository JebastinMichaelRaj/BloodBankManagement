using System.Diagnostics;
using BloodBankManagement.Services;
using BloodBankManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BloodBankManagement.Controllers;

public class HomeController(IDashboardService dashboard) : Controller
{
    public async Task<IActionResult> Index() => View(await dashboard.GetAsync());

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}
