using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmaTrack.Data;
using PharmaTrack.Models;
using PharmaTrack.Models.ViewModels;

namespace PharmaTrack.Services;

/// <summary>
/// Business-logic layer for summaries and reports. Controllers call this service so that the
/// calculation code is not mixed with presentation code (MVC separation of concerns).
/// NOTE: The SQLite provider cannot SUM/ORDER decimal columns in SQL, so money values are
/// aggregated in memory. That is fine for the data volumes of a single pharmacy.
/// </summary>
public class InventoryReportService
{
    private readonly ApplicationDbContext _context;
    private readonly PharmacySettings _settings;

    public InventoryReportService(ApplicationDbContext context, IOptions<PharmacySettings> settings)
    {
        _context = context;
        _settings = settings.Value;
    }

    public async Task<List<Medicine>> GetAllMedicinesAsync() =>
        await _context.Medicines.AsNoTracking()
            .Include(m => m.Category).Include(m => m.Supplier)
            .OrderBy(m => m.Name).ToListAsync();

    public InventorySummary BuildSummary(IReadOnlyCollection<Medicine> medicines)
    {
        var today = DateTime.Today;
        var warnUntil = today.AddDays(_settings.ExpiryWarningDays);
        return new InventorySummary
        {
            MedicineCount = medicines.Count,
            TotalUnits = medicines.Sum(m => m.QuantityInStock),
            StockValue = medicines.Sum(m => m.UnitPrice * m.QuantityInStock),
            LowStockCount = medicines.Count(m => m.IsLowStock),
            OutOfStockCount = medicines.Count(m => m.IsOutOfStock),
            ExpiredCount = medicines.Count(m => m.IsExpired),
            ExpiringSoonCount = medicines.Count(m => m.ExpiryDate.Date >= today && m.ExpiryDate.Date <= warnUntil)
        };
    }

    public async Task<DashboardViewModel> BuildDashboardAsync()
    {
        var medicines = await GetAllMedicinesAsync();
        var today = DateTime.Today;
        var warnUntil = today.AddDays(_settings.ExpiryWarningDays);

        return new DashboardViewModel
        {
            ExpiryWarningDays = _settings.ExpiryWarningDays,
            Summary = BuildSummary(medicines),
            LowStock = medicines.Where(m => m.QuantityInStock <= m.ReorderLevel)
                                .OrderBy(m => m.QuantityInStock).Take(5).ToList(),
            ExpiringSoon = medicines.Where(m => m.ExpiryDate.Date >= today && m.ExpiryDate.Date <= warnUntil)
                                    .OrderBy(m => m.ExpiryDate).Take(5).ToList(),
            RecentTransactions = await _context.StockTransactions.AsNoTracking()
                .Include(t => t.Medicine).Include(t => t.PerformedBy)
                .OrderByDescending(t => t.TransactionDateUtc).Take(5).ToListAsync()
        };
    }

    public async Task<InventoryReportViewModel> BuildReportAsync()
    {
        var medicines = await GetAllMedicinesAsync();
        var today = DateTime.Today;
        var warnUntil = today.AddDays(_settings.ExpiryWarningDays);
        var since = DateTime.UtcNow.AddDays(-_settings.MovementReportDays);

        var movements = await _context.StockTransactions.AsNoTracking()
            .Where(t => t.TransactionDateUtc >= since)
            .Select(t => new { t.Type, t.Quantity }).ToListAsync();

        return new InventoryReportViewModel
        {
            ExpiryWarningDays = _settings.ExpiryWarningDays,
            MovementDays = _settings.MovementReportDays,
            Summary = BuildSummary(medicines),
            ByCategory = medicines.GroupBy(m => m.Category?.Name ?? "(none)")
                .Select(g => new GroupSummaryRow
                {
                    Name = g.Key, Items = g.Count(),
                    Units = g.Sum(m => m.QuantityInStock),
                    Value = g.Sum(m => m.UnitPrice * m.QuantityInStock)
                }).OrderByDescending(r => r.Value).ToList(),
            BySupplier = medicines.GroupBy(m => m.Supplier?.Name ?? "(none)")
                .Select(g => new GroupSummaryRow
                {
                    Name = g.Key, Items = g.Count(),
                    Units = g.Sum(m => m.QuantityInStock),
                    Value = g.Sum(m => m.UnitPrice * m.QuantityInStock)
                }).OrderByDescending(r => r.Value).ToList(),
            LowStock = medicines.Where(m => m.QuantityInStock <= m.ReorderLevel)
                                .OrderBy(m => m.QuantityInStock).ToList(),
            ExpiringSoon = medicines.Where(m => m.ExpiryDate.Date >= today && m.ExpiryDate.Date <= warnUntil)
                                    .OrderBy(m => m.ExpiryDate).ToList(),
            Expired = medicines.Where(m => m.IsExpired).OrderBy(m => m.ExpiryDate).ToList(),
            Movements = Enum.GetValues<TransactionType>().Select(type => new MovementSummaryRow
            {
                Type = type,
                Count = movements.Count(m => m.Type == type),
                Units = movements.Where(m => m.Type == type).Sum(m => m.Quantity)
            }).ToList()
        };
    }
}
