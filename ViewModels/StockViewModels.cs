using System.ComponentModel.DataAnnotations;
using BloodBankManagement.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.ViewModels;

public class UnitSearchViewModel
{
    public string? Status { get; set; } = UnitStatuses.Available;
    [Display(Name = "Blood group")] public int? BloodGroupId { get; set; }
    [Display(Name = "Component")] public int? ComponentId { get; set; }
    [Display(Name = "Expiring soon only")] public bool ExpiringSoonOnly { get; set; }

    [ValidateNever] public IReadOnlyList<BloodUnit> Results { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> BloodGroups { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> Components { get; set; } = [];
}

public class IssueStockViewModel
{
    [Required(ErrorMessage = "Please select a request."), Display(Name = "Blood request")]
    public int? RequestId { get; set; }

    [Range(1, 20, ErrorMessage = "Issue between 1 and 20 units."), Display(Name = "Units to issue")]
    public int UnitsToIssue { get; set; } = 1;

    [Display(Name = "Source blood group (optional)")]
    public int? SourceBloodGroupId { get; set; }

    [Required, StringLength(100), Display(Name = "Issued by (staff name)")]
    public string IssuedBy { get; set; } = "";

    [ValidateNever] public IEnumerable<SelectListItem> Requests { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> BloodGroups { get; set; } = [];
}
