using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaTrack.Data;
using PharmaTrack.Models;

namespace PharmaTrack.Controllers;

/// <summary>Medicine categories. Everyone signed-in can read; only Admins can change.</summary>
[Authorize(Roles = AppRoles.AdminOrPharmacist)]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<CategoriesController> _logger;

    public CategoriesController(ApplicationDbContext context, ILogger<CategoriesController> logger)
    {
        _context = context;
        _logger = logger;
    }

    // READ (list)
    public async Task<IActionResult> Index() =>
        View(await _context.Categories.AsNoTracking().Include(c => c.Medicines).OrderBy(c => c.Name).ToListAsync());

    // CREATE
    [Authorize(Roles = AppRoles.Admin)]
    public IActionResult Create() => View(new Category());

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Create([Bind("Name,Description")] Category category)
    {
        category.Name = category.Name?.Trim() ?? string.Empty;
        if (await _context.Categories.AnyAsync(c => c.Name == category.Name))
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");

        if (!ModelState.IsValid) return View(category);

        try
        {
            _context.Add(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category '{category.Name}' was created.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not create category {Name}", category.Name);
            ModelState.AddModelError(string.Empty, "The category could not be saved. Please try again.");
            return View(category);
        }
    }

    // UPDATE
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int? id)
    {
        if (id == null) return NotFound();
        var category = await _context.Categories.FindAsync(id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Edit(int id, [Bind("CategoryId,Name,Description")] Category category)
    {
        if (id != category.CategoryId) return NotFound();
        category.Name = category.Name?.Trim() ?? string.Empty;
        if (await _context.Categories.AnyAsync(c => c.Name == category.Name && c.CategoryId != id))
            ModelState.AddModelError(nameof(Category.Name), "A category with this name already exists.");

        if (!ModelState.IsValid) return View(category);

        try
        {
            _context.Update(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category '{category.Name}' was updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (DbUpdateConcurrencyException)
        {
            if (!await _context.Categories.AnyAsync(c => c.CategoryId == id)) return NotFound();
            throw;
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not update category {Id}", id);
            ModelState.AddModelError(string.Empty, "The category could not be saved. Please try again.");
            return View(category);
        }
    }

    // DELETE
    [Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> Delete(int? id)
    {
        if (id == null) return NotFound();
        var category = await _context.Categories.AsNoTracking().Include(c => c.Medicines)
            .FirstOrDefaultAsync(c => c.CategoryId == id);
        return category == null ? NotFound() : View(category);
    }

    [HttpPost, ActionName("Delete"), ValidateAntiForgeryToken, Authorize(Roles = AppRoles.Admin)]
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return RedirectToAction(nameof(Index));

        if (await _context.Medicines.AnyAsync(m => m.CategoryId == id))
        {
            TempData["Error"] = $"'{category.Name}' still contains medicines and cannot be deleted. Move or delete them first.";
            return RedirectToAction(nameof(Index));
        }

        try
        {
            _context.Categories.Remove(category);
            await _context.SaveChangesAsync();
            TempData["Success"] = $"Category '{category.Name}' was deleted.";
        }
        catch (DbUpdateException ex)
        {
            _logger.LogError(ex, "Could not delete category {Id}", id);
            TempData["Error"] = "The category could not be deleted.";
        }
        return RedirectToAction(nameof(Index));
    }
}
