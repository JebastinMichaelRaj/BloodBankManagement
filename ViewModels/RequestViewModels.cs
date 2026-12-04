using System.ComponentModel.DataAnnotations;
using BloodBankManagement.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.ViewModels;

public class RequestListViewModel
{
    public string? Status { get; set; }
    public string? Urgency { get; set; }
    public IReadOnlyList<BloodRequest> Results { get; set; } = [];
}

public class RequestFormViewModel
{
    [Required(ErrorMessage = "Please select a recipient."), Display(Name = "Recipient")]
    public int? RecipientId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a component."), Display(Name = "Component")]
    public int ComponentId { get; set; } = 1;

    [Range(1, 20, ErrorMessage = "Request between 1 and 20 units."), Display(Name = "Units required")]
    public int UnitsRequested { get; set; } = 1;

    [Required]
    public string Urgency { get; set; } = UrgencyLevels.Routine;

    [Required, DataType(DataType.Date), Display(Name = "Required by")]
    public DateTime? RequiredBy { get; set; } = DateTime.Today.AddDays(1);

    [StringLength(250)]
    public string? Notes { get; set; }

    [ValidateNever] public IEnumerable<SelectListItem> Recipients { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> Components { get; set; } = [];

    public BloodRequest ToRequest() => new()
    {
        RecipientId = RecipientId!.Value,
        ComponentId = ComponentId,
        UnitsRequested = UnitsRequested,
        Urgency = Urgency,
        RequiredBy = RequiredBy!.Value,
        Notes = Notes
    };
}
