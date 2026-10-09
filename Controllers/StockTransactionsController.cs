using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using PharmaTrack.Data;
using PharmaTrack.Models;
using PharmaTrack.Models.ViewModels;

namespace PharmaTrack.Controllers;

/// <summary>
/// Stock ledger: receive, dispense, return and write-off stock. The ledger is insert-only
/// (no edit/delete) so that it stays a trustworthy audit trail.
/// </summary>
[Authorize(Roles = AppRoles.AdminOrPharmacist)]
public class StockTransactionsController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly PharmacySettings _settings;
    private readonly ILogger<StockTransactionsController> _logger;

    public StockTransactionsController(ApplicationDbContext context, IOptions<PharmacySettings> settings,
        ILogger<StockTransactionsController> logger)
    {
        _context = context;
        _settings = settings.Value;
        _logger = logger;
    }

    // READ: history with filters + paging
    public async Task<IActionResult> Index(StockTransactionFilter filter)
    {
        var query = _context.StockTransactions.AsNoTracking()
            .Include(t => t.Medicine).Include(t => t.PerformedBy).AsQueryable();

        if (filter.MedicineId.HasValue) query = query.Where(t => t.MedicineId == filter.MedicineId);
        if (filter.Type.HasValue) query = query.Where(t => t.Type == filter.Type);
        if (filter.From.HasValue)
        {
            var fromUtc = DateTime.SpecifyKind(filter.From.Value.Date, DateTimeKind.Local).ToUniversalTime();
            query = query.Where(t => t.TransactionDateUtc >= fromUtc);
        }
        if (filter.To.HasValue)
        {
            var toUtc = DateTime.SpecifyKind(filter.To.Value.Date.AddDays(1), DateTimeKind.Local).ToUniversalTime();
            query = query.Where(t => t.TransactionDateUtc < toUtc);
        }

        var total = await query.CountAsync();
        var pageSize = Math.Max(1, _settings.PageSize);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);

        return View(new StockTransactionIndexViewModel
        {
            Filter = filter,
            TotalCount = total,
            TotalPages = totalPages,
            Medicines = await MedicineSelectListAsync(filter.MedicineId),
            Items = await query.OrderByDescending(t => t.TransactionDateUtc)
                               .Skip((filter.Page - 1) * pageSize).Take(pageSize).ToListAsync()
        });
    }

    // CREATE
    public async Task<IActionResult> Create(int? medicineId)
    {
        var model = new StockMovementViewModel { MedicineId = medicineId ?? 0 };
        model.Medicines = await MedicineSelectListAsync(medicineId);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(StockMovementViewModel model)
    {
        var medicine = await _context.Medicines.FirstOrDefaultAsync(m => m.MedicineId == model.MedicineId);
        if (medicine == null)
        {
            ModelState.AddModelError(nameof(model.MedicineId), "Please select a valid medicine.");
        }
        else
        {
            // Business rules
            if (model.Type == TransactionType.Dispensed && medicine.IsExpired)
                ModelState.AddModelError(nameof(model.Type), "Expired medicine cannot be dispensed. Write it off instead.");

            var delta = model.Quantity * model.Type.Sign();
            if (medicine.QuantityInStock + delta < 0)
                ModelState.AddModelError(nameof(model.Quantity),
                    $"Not enough stock. Only {medicine.QuantityInStock} unit(s) of {medicine.Name} are available.");
        }

        if (!ModelState.IsValid)
        {
            model.Medicines = await MedicineSelectListAsync(model.MedicineId);
            return View(model);
        }

        try
        {
            // Both changes are saved in one SaveChanges call, i.e. in a single database transaction.
            medicine!.QuantityInStock += model.Quantity * model.Type.Sign();
            _context.StockTransactions.Add(new StockTransaction
            {
                MedicineId = medicine.MedicineId,
                Type = model.Type,
                Quantity = model.Quantity,
                Notes = string.IsNullOrWhiteSpace(model.Notes) ? null : model.Notes.Trim(),
                PerformedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)
                                    ?? throw new InvalidOperationException("No signed-in user.")
            });
            await _context.SaveChangesAsync();

            TempData["Success"] = $"{model.Type}: {model.Quantity} x {medicine.Name}. New stock level: {medicine.QuantityInStock}.";
            return RedirectToAction(nameof(Index), new { MedicineId = medicine.MedicineId });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not record stock movement for medicine {Id}", model.MedicineId);
            ModelState.AddModelError(string.Empty, "The stock movement could not be saved. Please try again.");
            model.Medicines = await MedicineSelectListAsync(model.MedicineId);
            return View(model);
        }
    }

    private async Task<SelectList> MedicineSelectListAsync(int? selectedId)
    {
        var items = await _context.Medicines.AsNoTracking().OrderBy(m => m.Name)
            .Select(m => new { m.MedicineId, Label = m.Name + " " + m.Strength + " (" + m.Sku + ")" })
            .ToListAsync();
        return new SelectList(items, "MedicineId", "Label", selectedId);
    }
}
