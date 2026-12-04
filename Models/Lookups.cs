namespace BloodBankManagement.Models;

public class BloodGroup
{
    public int BloodGroupId { get; set; }
    public string Name { get; set; } = "";
}

public class BloodComponent
{
    public int ComponentId { get; set; }
    public string Name { get; set; } = "";
    public int ShelfLifeDays { get; set; }
}
