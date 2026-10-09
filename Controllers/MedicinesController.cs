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
/// CRUD + search for the pharmacy inventory.
/// Admin and Pharmacist can create / read / update; only Admin can delete.
/// </summary>
[Authorize(Roles = AppRoles.AdminOrPharmacist)]
public class MedicinesController : Controller
{
    // Fields a user may post on Create (protects against over-posting). After creation, stock quantity
    // is changed only through the Stock Movements screen, so Edit does not update it.
    private const string CreateFields =
        "Name,GenericName,Sku,DosageForm,Strength,CategoryId,SupplierId,UnitPrice,QuantityInStock,ReorderLevel,ExpiryDate,RequiresPrescription";

    private readonly ApplicationDbContext _context;
    private readonly PharmacySettings _settings;
    private readonly ILogger<MedicinesController> _logger;

    public MedicinesController(ApplicationDbContext context, IOptions<PharmacySettings> settings,
        ILogger<MedicinesController> logger)
    {
        _context = context;
        _settings = settings.Value;
        _logger = logger;
    }

    // ------------------------------------------------------------------ READ / SEARCH

    /// <summary>Inventory list with search, filter, sort and paging (query-string driven).</summary>
    public async Task<IActionResult> Index(MedicineFilter filter) =>
        View(await BuildIndexModelAsync(filter));

    /// <summary>Advanced search form (same pattern as ShowSearchForm in the course notes).</summary>
    public async Task<IActionResult> ShowSearchForm()
    {
        var model = new MedicineSearchViewModel();
        await FillLookupsAsync(model);
        return View(model);
    }

    /// <summary>Handles the search form POST and shows the results in the Index view.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ShowSearchResults(MedicineFilter filter)
    {
        filter.Page = 1;
        return View("Index", await BuildIndexModelAsync(filter));
    }

    public async Task<IActionResult> Details(int? id)
    {
        if (id == null) return NotFound();

        var medicine = await _context.Medicines.AsNoTracking()
            .Include(m => m.Category).Include(m => m.Supplier)
            .FirstOrDefaultAsync(m => m.MedicineId == id);
        if (medicine == null) return NotFound();

        var recent = await _context.StockTransactions.AsNoTracking()
            .Include(t => t.PerformedBy)
            .Where(t => t.MedicineId == id)
            .OrderByDescending(t => t.TransactionDateUtc).Take(10).ToListAsync();

        return View(new MedicineDetailsViewModel
        {
            Medicine = medicine, RecentTransactions = recent, ExpiryWarningDays = _settings.ExpiryWarningDays
        });
    }

    // ------------------------------------------------------------------ CREATE

    public async Task<IActionResult> Create()
    {
        await FillFormLookupsAsync();
        return View(new Medicine());
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Create([Bind(CreateFields)] Medicine medicine)
    {
        medicine.Sku = (medicine.Sku ?? string.Empty).Trim().ToUpperInvariant();
        medicine.Name = (medicine.Name ?? string.Empty).Trim();

        if (medicine.ExpiryDate.Date <= DateTime.Today)
            ModelState.AddModelError(nameof(Medicine.ExpiryDate), "A new batch must have an expiry date in the future.");
        await ValidateSkuAndRelationsAsync(medicine);

        if (!ModelState.IsValid)
        {
            await FillFormLookupsAsync(medicine);
            return View(medicine);
        }

        try
        {
            _context.Medicines.Add(medicine);

            // Record the opening balance in the ledger so history always matches the quantity
            if (medicine.QuantityInStock > 0)
            {
                _context.StockTransactions.Add(new StockTransaction
                {
                    Medicine = medicine,
                    Type = TransactionType.Received,
                    Quantity = medicine.QuantityInStock,
                    Notes = "Initial stock when the medicine was added",
                    PerformedByUserId = CurrentUserId()
                });
            }

            await _context.SaveChangesAsync();
            TempData["Success"] = $"'{medicine.Name}' was added to the inventory.";
            return RedirectToAction(nameof(Details), new { id = medicine.MedicineId });
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not create medicine {Sku}", medicine.Sku);
            ModelState.AddModelError(string.Empty, "The medicine could not be saved. Please check the values and try again.");
            await FillFormLookupsAsync(medicine);
            return View(medicine);
        }
    }

    // ------------------------------------------------------------------ UPDATE

    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var medicine = await _context.Medicines.FindAsync(id);
        if (medicine == null) return NotFound();

        await FillFormLookupsAsync(medicine);
        return View(medicine);
    }

    [HttpPost, ActionName("Edit"), ValidateAntiForgeryToken]
    public async Task<IActionResult> EditPost(int? id)
    {
        if (id == null) return NotFound();
        var medicine = await _context.Medicines.FirstOrDefaultAsync(m => m.MedicineId == id);
        if (medicine == null) return NotFound();

        // Copy only the allowed fields from the form onto the tracked entity
        if (await TryUpdateModelAsync(medicine, string.Empty,
                m => m.Name, m => m.GenericName, m => m.Sku, m => m.DosageForm, m => m.Strength,
                m => m.CategoryId, m => m.SupplierId, m => m.UnitPrice, m => m.ReorderLevel,
                m => m.ExpiryDate, m => m.RequiresPrescription))
        {
            medicine.Sku = medicine.Sku.Trim().ToUpperInvariant();
            medicine.Name = medicine.Name.Trim();
            await ValidateSkuAndRelationsAsync(medicine);

            if (ModelState.IsValid)
            {
                try
                {
                    await _context.SaveChangesAsync();
                    TempData["Success"] = $"'{medicine.Name}' was updated.";
                    return RedirectToAction(nameof(Details), new { id = medicine.MedicineId });
                }
                catch (DbUpdateConcurrencyException)
                {
                    ModelState.AddModelError(string.Empty, "This record was changed or deleted by another user. Reload and try again.");
                }
                catch (DbUpdateException ex)
                {
                    _logger.LogError(ex, "Could not update medicine {Id}", id);
                    ModelState.AddModelError(string.Empty, "The medicine could not be saved. Please try again.");
                }
            }
        }

        await FillFormLookupsAsync(medicine);
        return View(medicine);
    }

    // ------------------------------------------------------------------ DELETE (Admin only)

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var medicine = await _context.Medicines.AsNoTracking()
            .Include(m => m.Category).Include(m => m.Supplier)
            .FirstOrDefaultAsync(m => m.MedicineId == id);
        if (medicine == null) return NotFound();

        ViewData["HistoryCount"] = await _context.StockTransactions.CountAsync(t => t.MedicineId == id);
        return View(medicine);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var medicine = await _context.Medicines.FindAsync(id);
        if (medicine == null) return RedirectToAction(nameof(Index));

        try
        {
            _context.Medicines.Remove(medicine); // ledger rows are removed by cascade
            await _context.SaveChangesAsync();
            TempData["Success"] = $"'{medicine.Name}' was deleted.";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not delete medicine {Id}", id);
            TempData["Error"] = "The medicine could not be deleted.";
        }
        return RedirectToAction(nameof(Index));
    }

    // ------------------------------------------------------------------ helpers

    private string CurrentUserId() =>
        User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new InvalidOperationException("No signed-in user.");

    private async Task ValidateSkuAndRelationsAsync(Medicine medicine)
    {
        if (await _context.Medicines.AnyAsync(m => m.Sku == medicine.Sku && m.MedicineId != medicine.MedicineId))
            ModelState.AddModelError(nameof(Medicine.Sku), "This SKU is already used by another medicine.");
        if (!await _context.Categories.AnyAsync(c => c.CategoryId == medicine.CategoryId))
            ModelState.AddModelError(nameof(Medicine.CategoryId), "Please select a valid category.");
        if (!await _context.Suppliers.AnyAsync(s => s.SupplierId == medicine.SupplierId))
            ModelState.AddModelError(nameof(Medicine.SupplierId), "Please select a valid supplier.");
    }

    private async Task FillFormLookupsAsync(Medicine? selected = null)
    {
        ViewBag.Categories = new SelectList(await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            nameof(Category.CategoryId), nameof(Category.Name), selected?.CategoryId);
        ViewBag.Suppliers = new SelectList(await _context.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
            nameof(Supplier.SupplierId), nameof(Supplier.Name), selected?.SupplierId);
    }

    private async Task FillLookupsAsync(MedicineSearchViewModel model)
    {
        model.Categories = new SelectList(await _context.Categories.AsNoTracking().OrderBy(c => c.Name).ToListAsync(),
            nameof(Category.CategoryId), nameof(Category.Name), model.Filter.CategoryId);
        model.Suppliers = new SelectList(await _context.Suppliers.AsNoTracking().OrderBy(s => s.Name).ToListAsync(),
            nameof(Supplier.SupplierId), nameof(Supplier.Name), model.Filter.SupplierId);
    }

    private async Task<MedicineIndexViewModel> BuildIndexModelAsync(MedicineFilter filter)
    {
        var today = DateTime.Today;
        var warnUntil = today.AddDays(_settings.ExpiryWarningDays);

        var query = _context.Medicines.AsNoTracking()
            .Include(m => m.Category).Include(m => m.Supplier).AsQueryable();

        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var term = filter.Search.Trim();
            query = query.Where(m => m.Name.Contains(term) || m.Sku.Contains(term) ||
                                     (m.GenericName != null && m.GenericName.Contains(term)));
        }
        if (filter.CategoryId.HasValue) query = query.Where(m => m.CategoryId == filter.CategoryId);
        if (filter.SupplierId.HasValue) query = query.Where(m => m.SupplierId == filter.SupplierId);

        query = filter.Status switch
        {
            StockStatus.LowStock => query.Where(m => m.QuantityInStock > 0 && m.QuantityInStock <= m.ReorderLevel),
            StockStatus.OutOfStock => query.Where(m => m.QuantityInStock == 0),
            StockStatus.ExpiringSoon => query.Where(m => m.ExpiryDate >= today && m.ExpiryDate <= warnUntil),
            StockStatus.Expired => query.Where(m => m.ExpiryDate < today),
            _ => query
        };

        query = filter.Sort switch
        {
            "name_desc" => query.OrderByDescending(m => m.Name),
            "expiry" => query.OrderBy(m => m.ExpiryDate).ThenBy(m => m.Name),
            "stock" => query.OrderBy(m => m.QuantityInStock).ThenBy(m => m.Name),
            "stock_desc" => query.OrderByDescending(m => m.QuantityInStock).ThenBy(m => m.Name),
            _ => query.OrderBy(m => m.Name)
        };

        var total = await query.CountAsync();
        var pageSize = Math.Max(1, _settings.PageSize);
        var totalPages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
        filter.Page = Math.Clamp(filter.Page, 1, totalPages);

        var model = new MedicineIndexViewModel
        {
            Filter = filter,
            TotalCount = total,
            TotalPages = totalPages,
            ExpiryWarningDays = _settings.ExpiryWarningDays,
            WarnUntil = warnUntil,
            Items = await query.Skip((filter.Page - 1) * pageSize).Take(pageSize).ToListAsync()
        };
        await FillLookupsAsync(model);
        return model;
    }
}
