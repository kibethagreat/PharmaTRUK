using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace PharmaTrack.Models.ViewModels;

public enum StockStatus
{
    All,
    LowStock,
    OutOfStock,
    ExpiringSoon,
    Expired
}

/// <summary>Search / filter / sort / paging values for the medicine list (bound from query string or form).</summary>
public class MedicineFilter
{
    public string? Search { get; set; }
    public int? CategoryId { get; set; }
    public int? SupplierId { get; set; }
    public StockStatus Status { get; set; } = StockStatus.All;
    public string? Sort { get; set; }
    public int Page { get; set; } = 1;
}

public class MedicineSearchViewModel
{
    public MedicineFilter Filter { get; set; } = new();
    public SelectList? Categories { get; set; }
    public SelectList? Suppliers { get; set; }
}

public class MedicineIndexViewModel : MedicineSearchViewModel
{
    public List<Medicine> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
    public int ExpiryWarningDays { get; set; }
    public DateTime WarnUntil { get; set; }
}

public class MedicineDetailsViewModel
{
    public Medicine Medicine { get; set; } = null!;
    public List<StockTransaction> RecentTransactions { get; set; } = new();
    public int ExpiryWarningDays { get; set; }
}

public class StockMovementViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select a medicine.")]
    [Display(Name = "Medicine")]
    public int MedicineId { get; set; }

    [Display(Name = "Movement type")]
    public TransactionType Type { get; set; } = TransactionType.Received;

    [Range(1, 100000, ErrorMessage = "Quantity must be between 1 and 100,000.")]
    public int Quantity { get; set; } = 1;

    [StringLength(250)]
    public string? Notes { get; set; }

    public SelectList? Medicines { get; set; }
}

public class StockTransactionFilter
{
    public int? MedicineId { get; set; }
    public TransactionType? Type { get; set; }
    [DataType(DataType.Date)] public DateTime? From { get; set; }
    [DataType(DataType.Date)] public DateTime? To { get; set; }
    public int Page { get; set; } = 1;
}

public class StockTransactionIndexViewModel
{
    public StockTransactionFilter Filter { get; set; } = new();
    public SelectList? Medicines { get; set; }
    public List<StockTransaction> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
