using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Services;
using BloodBankManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BloodBankManagement.Controllers;

public class RecipientsController(IRecipientService recipients, IReferenceDataService reference)
    : BloodBankController(reference)
{
    public async Task<IActionResult> Index(RecipientSearchViewModel vm)
    {
        vm.Results = await recipients.SearchAsync(new RecipientSearchCriteria
        {
            Term = vm.Term,
            BloodGroupId = vm.BloodGroupId
        });
        vm.BloodGroups = await GroupItemsAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View(new RecipientFormViewModel { BloodGroups = await GroupItemsAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RecipientFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await recipients.RegisterAsync(vm.ToRecipient());
                Success("Recipient registered successfully.");
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }
        vm.BloodGroups = await GroupItemsAsync();
        return View(vm);
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var recipient = await recipients.GetAsync(id);
        if (recipient is null) return NotFound();
        var vm = RecipientFormViewModel.FromRecipient(recipient);
        vm.BloodGroups = await GroupItemsAsync();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, RecipientFormViewModel vm)
    {
        vm.RecipientId = id;
        if (ModelState.IsValid)
        {
            try
            {
                await recipients.UpdateAsync(vm.ToRecipient());
                Success("Recipient updated.");
                return RedirectToAction(nameof(Index));
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }
        vm.BloodGroups = await GroupItemsAsync();
        return View(vm);
    }
}
