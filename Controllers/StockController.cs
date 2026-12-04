using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Services;
using BloodBankManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.Controllers;

public class StockController(IStockService stock, IBloodRequestService requests, IReferenceDataService reference)
    : BloodBankController(reference)
{
    public async Task<IActionResult> Index() => View(await stock.GetMatrixAsync());

    public async Task<IActionResult> Units(UnitSearchViewModel vm)
    {
        vm.Results = await stock.SearchUnitsAsync(new UnitSearchCriteria
        {
            Status = vm.Status,
            BloodGroupId = vm.BloodGroupId,
            ComponentId = vm.ComponentId,
            ExpiringSoonOnly = vm.ExpiringSoonOnly
        });
        vm.BloodGroups = await GroupItemsAsync();
        vm.Components = await ComponentItemsAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Issue(int? requestId)
    {
        var vm = new IssueStockViewModel { RequestId = requestId };
        if (requestId is { } id && await requests.GetAsync(id) is { } request)
            vm.UnitsToIssue = Math.Max(1, request.UnitsOutstanding);

        await PopulateAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Issue(IssueStockViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var issued = await stock.IssueAsync(vm.RequestId!.Value, vm.UnitsToIssue, vm.IssuedBy, vm.SourceBloodGroupId);
                Success($"Issued {issued.Count} unit(s): {string.Join(", ", issued.Select(u => u.UnitNumber))}.");
                return RedirectToAction("Details", "Requests", new { id = vm.RequestId });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }
        await PopulateAsync(vm);
        return View(vm);
    }

    private async Task PopulateAsync(IssueStockViewModel vm)
    {
        var open = await requests.SearchAsync(new RequestSearchCriteria { OpenOnly = true });
        vm.Requests = open.Select(r => new SelectListItem(
            $"#{r.RequestId} | {r.RecipientName} | {r.BloodGroup} | {r.Component} | {r.UnitsOutstanding} outstanding | {r.Urgency}",
            r.RequestId.ToString())).ToList();
        vm.BloodGroups = await GroupItemsAsync();
    }
}
