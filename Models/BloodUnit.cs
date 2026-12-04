namespace BloodBankManagement.Models;

public class BloodUnit
{
    public int UnitId { get; set; }
    public string UnitNumber { get; set; } = "";
    public string BloodGroup { get; set; } = "";
    public string Component { get; set; } = "";
    public DateTime CollectedOn { get; set; }
    public DateTime ExpiryDate { get; set; }
    public string Status { get; set; } = UnitStatuses.Available;

    public int DaysToExpiry(DateTime today) => (ExpiryDate.Date - today.Date).Days;
}

public class StockSummaryRow
{
    public int BloodGroupId { get; set; }
    public string BloodGroup { get; set; } = "";
    public int ComponentId { get; set; }
    public string Component { get; set; } = "";
    public int Available { get; set; }
    public int ExpiringSoon { get; set; }
}

public class StockMatrix(IReadOnlyList<StockSummaryRow> rows)
{
    public IReadOnlyList<StockSummaryRow> Rows { get; } = rows;

    public IEnumerable<(int Id, string Name)> Groups =>
        Rows.Select(r => (Id: r.BloodGroupId, Name: r.BloodGroup)).Distinct();

    public IEnumerable<(int Id, string Name)> Components =>
        Rows.Select(r => (Id: r.ComponentId, Name: r.Component)).Distinct();

    public StockSummaryRow? Cell(int groupId, int componentId) =>
        Rows.FirstOrDefault(r => r.BloodGroupId == groupId && r.ComponentId == componentId);

    public int TotalForGroup(int groupId) => Rows.Where(r => r.BloodGroupId == groupId).Sum(r => r.Available);
    public int TotalForComponent(int componentId) => Rows.Where(r => r.ComponentId == componentId).Sum(r => r.Available);
    public int Total => Rows.Sum(r => r.Available);
}
