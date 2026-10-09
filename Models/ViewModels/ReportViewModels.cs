namespace PharmaTrack.Models.ViewModels;

public class InventorySummary
{
    public int MedicineCount { get; set; }
    public int TotalUnits { get; set; }
    public decimal StockValue { get; set; }
    public int LowStockCount { get; set; }
    public int OutOfStockCount { get; set; }
    public int ExpiringSoonCount { get; set; }
    public int ExpiredCount { get; set; }
}

public class GroupSummaryRow
{
    public string Name { get; set; } = string.Empty;
    public int Items { get; set; }
    public int Units { get; set; }
    public decimal Value { get; set; }
}

public class MovementSummaryRow
{
    public TransactionType Type { get; set; }
    public int Count { get; set; }
    public int Units { get; set; }
}

public class InventoryReportViewModel
{
    public DateTime GeneratedAt { get; set; } = DateTime.Now;
    public int ExpiryWarningDays { get; set; }
    public int MovementDays { get; set; }
    public InventorySummary Summary { get; set; } = new();
    public List<GroupSummaryRow> ByCategory { get; set; } = new();
    public List<GroupSummaryRow> BySupplier { get; set; } = new();
    public List<Medicine> LowStock { get; set; } = new();
    public List<Medicine> ExpiringSoon { get; set; } = new();
    public List<Medicine> Expired { get; set; } = new();
    public List<MovementSummaryRow> Movements { get; set; } = new();
}

public class DashboardViewModel
{
    public InventorySummary Summary { get; set; } = new();
    public List<Medicine> LowStock { get; set; } = new();
    public List<Medicine> ExpiringSoon { get; set; } = new();
    public List<StockTransaction> RecentTransactions { get; set; } = new();
    public int ExpiryWarningDays { get; set; }
}

public class UserRoleViewModel
{
    public string UserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Role { get; set; } = "(none)";
    public bool IsCurrentUser { get; set; }
}

/// <summary>Data for the reusable "list of medicines needing attention" report table.</summary>
public record MedicineAlertTable(string Title, string CssClass, List<Medicine> Items, string EmptyMessage);
