using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PharmaTrack.Models;
using PharmaTrack.Services;

namespace PharmaTrack.Controllers;

/// <summary>Inventory summaries and the CSV export.</summary>
[Authorize(Roles = AppRoles.AdminOrPharmacist)]
public class ReportsController : Controller
{
    private readonly InventoryReportService _reports;

    public ReportsController(InventoryReportService reports) => _reports = reports;

    public async Task<IActionResult> Index() => View(await _reports.BuildReportAsync());

    /// <summary>Downloads the full inventory as a CSV file that opens in Excel / LibreOffice.</summary>
    public async Task<IActionResult> ExportCsv()
    {
        var medicines = await _reports.GetAllMedicinesAsync();
        var inv = CultureInfo.InvariantCulture;

        var sb = new StringBuilder();
        sb.AppendLine("SKU,Name,Generic name,Category,Supplier,Dosage form,Strength,Unit price,Quantity,Reorder level,Stock value,Expiry date,Prescription only");
        foreach (var m in medicines)
        {
            sb.AppendLine(string.Join(",",
                Csv(m.Sku), Csv(m.Name), Csv(m.GenericName), Csv(m.Category?.Name), Csv(m.Supplier?.Name),
                Csv(m.DosageForm.ToString()), Csv(m.Strength),
                m.UnitPrice.ToString("F2", inv), m.QuantityInStock, m.ReorderLevel,
                (m.UnitPrice * m.QuantityInStock).ToString("F2", inv),
                m.ExpiryDate.ToString("yyyy-MM-dd", inv), m.RequiresPrescription ? "Yes" : "No"));
        }

        var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(sb.ToString())).ToArray();
        return File(bytes, "text/csv", $"inventory-{DateTime.Today:yyyyMMdd}.csv");
    }

    /// <summary>Quotes a CSV field and neutralises spreadsheet formula injection (=, +, -, @).</summary>
    private static string Csv(string? value)
    {
        value ??= string.Empty;
        if (value.Length > 0 && "=+-@".Contains(value[0])) value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
