using BloodBankManagement.Infrastructure;
using BloodBankManagement.Models;
using BloodBankManagement.Services;
using BloodBankManagement.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace BloodBankManagement.Controllers;

public class DonorsController(IDonorService donors, IStockService stock, IReferenceDataService reference)
    : BloodBankController(reference)
{
    public async Task<IActionResult> Index(DonorSearchViewModel vm)
    {
        vm.Results = await donors.SearchAsync(new DonorSearchCriteria
        {
            Term = vm.Term,
            BloodGroupId = vm.BloodGroupId,
            EligibleOnly = vm.EligibleOnly
        });
        vm.BloodGroups = await GroupItemsAsync();
        return View(vm);
    }

    public async Task<IActionResult> Details(int id)
    {
        var details = await donors.GetDetailsAsync(id);
        return details is null ? NotFound() : View(details);
    }

    [HttpGet]
    public async Task<IActionResult> Create() =>
        View(new DonorFormViewModel { BloodGroups = await GroupItemsAsync() });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(DonorFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                var id = await donors.RegisterAsync(vm.ToDonor());
                Success("Donor registered successfully.");
                return RedirectToAction(nameof(Details), new { id });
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
        var donor = await donors.GetAsync(id);
        if (donor is null) return NotFound();
        var vm = DonorFormViewModel.FromDonor(donor);
        vm.BloodGroups = await GroupItemsAsync();
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, DonorFormViewModel vm)
    {
        vm.DonorId = id;
        if (ModelState.IsValid)
        {
            try
            {
                await donors.UpdateAsync(vm.ToDonor());
                Success("Donor updated.");
                return RedirectToAction(nameof(Details), new { id });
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
    public async Task<IActionResult> Donate(int id)
    {
        var details = await donors.GetDetailsAsync(id);
        if (details is null) return NotFound();
        var vm = new DonationFormViewModel { DonorId = id };
        await FillDonationAsync(vm, details);
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Donate(DonationFormViewModel vm)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await stock.RecordDonationAsync(vm.DonorId, vm.ComponentId, vm.VolumeMl, vm.DonationDate!.Value, vm.Notes);
                Success("Donation recorded and a new blood unit was added to stock.");
                return RedirectToAction(nameof(Details), new { id = vm.DonorId });
            }
            catch (BusinessRuleException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        var details = await donors.GetDetailsAsync(vm.DonorId);
        if (details is null) return NotFound();
        await FillDonationAsync(vm, details);
        return View(vm);
    }

    private async Task FillDonationAsync(DonationFormViewModel vm, DonorDetails details)
    {
        vm.DonorName = details.Donor.FullName;
        vm.BloodGroup = details.Donor.BloodGroup;
        vm.EligibilityMessage = details.Eligibility.Message;
        vm.IsEligible = details.Eligibility.IsEligible;
        vm.Components = await ComponentItemsAsync();
    }
}
