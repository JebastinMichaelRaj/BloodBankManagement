namespace BloodBankManagement.Models;

public class Recipient
{
    public int RecipientId { get; set; }
    public string FullName { get; set; } = "";
    public DateTime DateOfBirth { get; set; }
    public string Gender { get; set; } = "M";
    public int BloodGroupId { get; set; }
    public string BloodGroup { get; set; } = "";
    public string Phone { get; set; } = "";
    public string? Hospital { get; set; }
    public string? Address { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime RegisteredOn { get; set; }
}
