using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace PharmaTrack.Models;

public enum DosageForm
{
    Tablet,
    Capsule,
    Syrup,
    Injection,
    Cream,
    Drops,
    Inhaler,
    Other
}

/// <summary>
/// An inventory item (one product line in the pharmacy).
/// Stock levels are changed through <see cref="StockTransaction"/> records so that
/// every change is auditable.
/// </summary>
public class Medicine
{
    public int MedicineId { get; set; }

    [Required(ErrorMessage = "Please enter the medicine name.")]
    [StringLength(150, MinimumLength = 2)]
    [Display(Name = "Medicine name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(150)]
    [Display(Name = "Generic name")]
    public string? GenericName { get; set; }

    [Required(ErrorMessage = "Please enter a SKU / product code.")]
    [StringLength(30)]
    [RegularExpression(@"^[A-Za-z0-9\-]+$", ErrorMessage = "SKU may only contain letters, numbers and hyphens.")]
    [Display(Name = "SKU")]
    public string Sku { get; set; } = string.Empty;

    [Display(Name = "Dosage form")]
    public DosageForm DosageForm { get; set; } = DosageForm.Tablet;

    [Required(ErrorMessage = "Please enter the strength (e.g. 500 mg).")]
    [StringLength(40)]
    public string Strength { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Please select a category.")]
    [Display(Name = "Category")]
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Please select a supplier.")]
    [Display(Name = "Supplier")]
    public int SupplierId { get; set; }
    public Supplier? Supplier { get; set; }

    [Range(0.01, 100000, ErrorMessage = "Unit price must be between 0.01 and 100,000.")]
    [DataType(DataType.Currency)]
    [Column(TypeName = "decimal(10,2)")]
    [Display(Name = "Unit price")]
    public decimal UnitPrice { get; set; }

    [Range(0, 1000000, ErrorMessage = "Quantity must be between 0 and 1,000,000.")]
    [Display(Name = "Quantity in stock")]
    public int QuantityInStock { get; set; }

    [Range(0, 100000, ErrorMessage = "Reorder level must be between 0 and 100,000.")]
    [Display(Name = "Reorder level")]
    public int ReorderLevel { get; set; } = 10;

    [DataType(DataType.Date)]
    [DisplayFormat(DataFormatString = "{0:yyyy-MM-dd}", ApplyFormatInEditMode = true)]
    [Display(Name = "Expiry date")]
    public DateTime ExpiryDate { get; set; } = DateTime.Today.AddYears(1);

    [Display(Name = "Prescription only")]
    public bool RequiresPrescription { get; set; }

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ICollection<StockTransaction> StockTransactions { get; set; } = new List<StockTransaction>();

    // ---- Derived values (not stored in the database) ----
    [NotMapped] public bool IsOutOfStock => QuantityInStock == 0;
    [NotMapped] public bool IsLowStock => QuantityInStock > 0 && QuantityInStock <= ReorderLevel;
    [NotMapped] public bool IsExpired => ExpiryDate.Date < DateTime.Today;
}
