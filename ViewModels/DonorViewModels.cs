using System.ComponentModel.DataAnnotations;
using BloodBankManagement.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace BloodBankManagement.ViewModels;

public class DonorSearchViewModel
{
    [Display(Name = "Search")] public string? Term { get; set; }
    [Display(Name = "Blood group")] public int? BloodGroupId { get; set; }
    [Display(Name = "Eligible donors only")] public bool EligibleOnly { get; set; }

    [ValidateNever] public IReadOnlyList<DonorListItem> Results { get; set; } = [];
    [ValidateNever] public IEnumerable<SelectListItem> BloodGroups { get; set; } = [];
}

public class DonorFormViewModel
{
    public int DonorId { get; set; }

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

    [EmailAddress, StringLength(150)]
    public string? Email { get; set; }

    [StringLength(250)]
    public string? Address { get; set; }

    [Range(30, 250, ErrorMessage = "Weight must be between 30 and 250 kg."), Display(Name = "Weight (kg)")]
    public decimal WeightKg { get; set; } = 60;

    [DataType(DataType.Date), Display(Name = "Deferred until")]
    public DateTime? DeferralUntil { get; set; }

    [StringLength(200), Display(Name = "Deferral reason")]
    public string? DeferralReason { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;

    [ValidateNever] public IEnumerable<SelectListItem> BloodGroups { get; set; } = [];

    public Donor ToDonor() => new()
    {
        DonorId = DonorId,
        FullName = FullName,
        DateOfBirth = DateOfBirth!.Value,
        Gender = Gender,
        BloodGroupId = BloodGroupId,
        Phone = Phone,
        Email = Email,
        Address = Address,
        WeightKg = WeightKg,
        DeferralUntil = DeferralUntil,
        DeferralReason = DeferralReason,
        IsActive = IsActive
    };

    public static DonorFormViewModel FromDonor(Donor d) => new()
    {
        DonorId = d.DonorId,
        FullName = d.FullName,
        DateOfBirth = d.DateOfBirth,
        Gender = d.Gender,
        BloodGroupId = d.BloodGroupId,
        Phone = d.Phone,
        Email = d.Email,
        Address = d.Address,
        WeightKg = d.WeightKg,
        DeferralUntil = d.DeferralUntil,
        DeferralReason = d.DeferralReason,
        IsActive = d.IsActive
    };
}

public class DonationFormViewModel
{
    public int DonorId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a component."), Display(Name = "Component")]
    public int ComponentId { get; set; } = 1;

    [Range(50, 600, ErrorMessage = "Volume must be between 50 and 600 ml."), Display(Name = "Volume (ml)")]
    public int VolumeMl { get; set; } = 450;

    [Required, DataType(DataType.Date), Display(Name = "Donation date")]
    public DateTime? DonationDate { get; set; } = DateTime.Today;

    [StringLength(250)]
    public string? Notes { get; set; }

    // Display-only (nullable so they are never implicitly required on POST)
    public string? DonorName { get; set; }
    public string? BloodGroup { get; set; }
    public string? EligibilityMessage { get; set; }
    public bool IsEligible { get; set; }

    [ValidateNever] public IEnumerable<SelectListItem> Components { get; set; } = [];
}
