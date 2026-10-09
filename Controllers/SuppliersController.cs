using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaTrack.Data;
using PharmaTrack.Models;

namespace PharmaTrack.Controllers;

/// <summary>Suppliers. Everyone signed-in can read; only Admins can change.</summary>
[Authorize(Roles = AppRoles.AdminOrPharmacist)]
public class SuppliersController : Controller
{
    private const string EditableFields = "Name,ContactPerson,Phone,Email,Address";

    private readonly ApplicationDbContext _context;
    private readonly ILogger<SuppliersController> _logger;

    public SuppliersController(ApplicationDbContext context, ILogger<SuppliersController> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IActionResult> Index() =>
        View(await _context.Suppliers.AsNoTracking().Include(s => s.Medicines).OrderBy(s => s.Name).ToListAsync());

    [Authorize(Roles = AppRoles.Admin)]
    public IActionResult Create() => View(new Supplier());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([Bind(EditableFields)] Supplier supplier)
    {
        supplier.Name = supplier.Name?.Trim() ?? string.Empty;
        if (await _context.Suppliers.AnyAsync(s => s.Name == supplier.Name))
            ModelState.AddModelError(nameof(Supplier.Name), "A supplier with this name already exists.");

        if (!ModelState.IsValid) return View(supplier);

        try
        {
            _context.Add(supplier);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Supplier '{supplier.Name}' was created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not create supplier {Name}", supplier.Name);
            ModelState.AddModelError(string.Empty, "The supplier could not be saved. Please try again.");
            return View(supplier);
        }
    }

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var supplier = await _context.Suppliers.FindAsync(id);
        return supplier == null ? NotFound() : View(supplier);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int id, [Bind("SupplierId," + EditableFields)] Supplier supplier)
    {
        if (id != supplier.SupplierId) return NotFound();
        supplier.Name = supplier.Name?.Trim() ?? string.Empty;
        if (await _context.Suppliers.AnyAsync(s => s.Name == supplier.Name && s.SupplierId != id))
            ModelState.AddModelError(nameof(Supplier.Name), "A supplier with this name already exists.");

        if (!ModelState.IsValid) return View(supplier);

        try
        {
            _context.Update(supplier);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Supplier '{supplier.Name}' was updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Suppliers.AnyAsync(s => s.SupplierId == id)) return NotFound();
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not update supplier {Id}", id);
            ModelState.AddModelError(string.Empty, "The supplier could not be saved. Please try again.");
            return View(supplier);
        }
    }

    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var supplier = await _context.Suppliers.AsNoTracking().Include(s => s.Medicines)
            .FirstOrDefaultAsync(s => s.SupplierId == id);
        return supplier == null ? NotFound() : View(supplier);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var supplier = await _context.Suppliers.FindAsync(id);
        if (supplier == null) return RedirectToAction(nameof(Index));

        if (await _context.Medicines.AnyAsync(m => m.SupplierId == id))
        {
            TempData["Error"] = $"'{supplier.Name}' still supplies medicines and cannot be deleted.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Suppliers.Remove(supplier);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Supplier '{supplier.Name}' was deleted.";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not delete supplier {Id}", id);
            TempData["Error"] = "The supplier could not be deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
