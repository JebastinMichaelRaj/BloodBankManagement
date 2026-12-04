using BloodBankManagement.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.Controllers;

public abstract class BloodBankController(IReferenceDataService reference) : Controller
{
    protected async Task<IEnumerable<SelectListItem>> GroupItemsAsync() =>
        (await reference.GetBloodGroupsAsync())
            .Select(g => new SelectListItem(g.Name, g.BloodGroupId.ToString())).ToList();

    protected async Task<IEnumerable<SelectListItem>> ComponentItemsAsync() =>
        (await reference.GetComponentsAsync())
            .Select(c => new SelectListItem(c.Name, c.ComponentId.ToString())).ToList();

    protected void Success(string message) => TempData["Success"] = message;
    protected void Error(string message) => TempData["Error"] = message;
}
