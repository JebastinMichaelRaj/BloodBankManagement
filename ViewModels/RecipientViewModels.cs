using System.ComponentModel.DataAnnotations;
using BloodBankManagement.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.ViewModels;

public class RecipientSearchViewModel
{
    [Display(Name = "Search")] public string? Term { get; set; }
    [Display(Name = "Blood group")] public int? BloodGroupId { get; set; }

    [ValidateNever] public IReadOnlyList<Recipient> Results { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> BloodGroups { get; set; } = [];
}

public class RecipientFormViewModel
{
    public int RecipientId { get; set; }

    [Required, StringLength(100, MinimumLength = 2), Display(Name = "Full name")]
    public string FullName { get; set; } = "";

    [Required, DataType(DataType.Date), Display(Name = "Date of birth")]
    public DateTime? DateOfBirth { get; set; }

    [Required, RegularExpression("^[MFO]$", ErrorMessage = "Select a gender.")]
    public string Gender { get; set; } = "M";

    [Range(1, int.MaxValue, ErrorMessage = "Please select a blood group."), Display(Name = "Blood group")]
    public int BloodGroupId { get; set; }

    [Required, RegularExpression(@"^\+?[0-9][0-9\s\-]{6,18}$", ErrorMessage = "Enter a valid phone number.")]
    public string Phone { get; set; } = "";

    [StringLength(150)]
    public string? Hospital { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [ValidateNever] public IEnumerable<SelectListItem> BloodGroups { get; set; } = [];

    public Recipient ToRecipient() => new()
    {
        RecipientId = RecipientId,
        FullName = FullName,
        DateOfBirth = DateOfBirth!.Value,
        Gender = Gender,
        BloodGroupId = BloodGroupId,
        Phone = Phone,
        Hospital = Hospital,
        Address = Address,
        IsActive = IsActive
    };

    public static RecipientFormViewModel FromRecipient(Recipient r) => new()
    {
        RecipientId = r.RecipientId,
        FullName = r.FullName,
        DateOfBirth = r.DateOfBirth,
        Gender = r.Gender,
        BloodGroupId = r.BloodGroupId,
        Phone = r.Phone,
        Hospital = r.Hospital,
        Address = r.Address,
        IsActive = r.IsActive
    };
}
