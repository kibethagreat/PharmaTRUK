using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;

namespace PharmaTrack.Models;

public enum TransactionType
{
    Received,    // new stock arrives from a supplier  (+)
    Dispensed,   // sold / dispensed to a patient      (-)
    Returned,    // customer return put back on shelf  (+)
    WrittenOff   // expired, damaged or lost           (-)
}

public static class TransactionTypeExtensions
{
    /// <summary>+1 when the transaction adds stock, -1 when it removes stock.</summary>
    public static int Sign(this TransactionType type) =>
        type is TransactionType.Received or TransactionType.Returned ? 1 : -1;
}

/// <summary>
/// One row in the stock ledger. Rows are insert-only so the history is a reliable audit trail.
/// </summary>
public class StockTransaction
{
    public int StockTransactionId { get; set; }

    public int MedicineId { get; set; }
    public Medicine? Medicine { get; set; }

    public TransactionType Type { get; set; }

    [Range(1, 100000)]
    public int Quantity { get; set; }

    [StringLength(250)]
    public string? Notes { get; set; }

    public DateTime TransactionDateUtc { get; set; } = DateTime.UtcNow;

    /// <summary>Foreign key to the Identity user (AspNetUsers.Id) who recorded the movement.</summary>
    public string PerformedByUserId { get; set; } = string.Empty;
    public IdentityUser? PerformedBy { get; set; }
}
