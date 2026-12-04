using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Services;
using BloodBankManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.Controllers;

public class RequestsController(IBloodRequestService requests, IRecipientService recipients, IReferenceDataService reference)
    : BloodBankController(reference)
{
    public async Task<IActionResult> Index(string? status, string? urgency)
    {
        var list = await requests.SearchAsync(new RequestSearchCriteria { Status = status, Urgency = urgency });
        return View(new RequestListViewModel { Status = status, Urgency = urgency, Results = list });
    }

    public async Task<IActionResult> Details(int id)
    {
        var details = await requests.GetDetailsAsync(id);
        return details is null ? NotFound() : View(details);
    }

    [HttpGet]
    public async Task<IActionResult> Create(int? recipientId)
    {
        var vm = new RequestFormViewModel { RecipientId = recipientId };
        await PopulateAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RequestFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await requests.CreateAsync(vm.ToRequest());
                Success("Blood request created.");
                return RedirectToAction(nameof(Details), new { id });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }
        await PopulateAsync(vm);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        try
        {
            await requests.CancelAsync(id);
            Success("Request cancelled.");
        }
        catch (BusinessRuleException ex)
        {
            Error(ex.Message);
        }
        return RedirectToAction(nameof(Details), new { id });
    }

    private async Task PopulateAsync(RequestFormViewModel vm)
    {
        var all = await recipients.SearchAsync(new RecipientSearchCriteria());
        vm.Recipients = all.Where(r => r.IsActive)
            .Select(r => new SelectListItem($"{r.FullName} ({r.BloodGroup}) - {r.Hospital ?? "no hospital"}", r.RecipientId.ToString()))
            .ToList();
        vm.Components = await ComponentItemsAsync();
    }
}
