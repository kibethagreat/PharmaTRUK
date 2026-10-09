using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PharmaTrack.Models;
using PharmaTrack.Models.ViewModels;

namespace PharmaTrack.Controllers;

/// <summary>User administration: list accounts and change their role. Admin only.</summary>
[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<IdentityUser> _userManager;
    private readonly ILogger<UsersController> _logger;

    public UsersController(UserManager<IdentityUser> userManager, ILogger<UsersController> logger)
    {
        _userManager = userManager;
        _logger = logger;
    }

    public async Task<IActionResult> Index()
    {
        var currentId = _userManager.GetUserId(User);
        var users = await _userManager.Users.AsNoTracking().OrderBy(u => u.Email).ToListAsync();

        var list = new List<UserRoleViewModel>();
        foreach (var user in users)
        {
            var roles = await _userManager.GetRolesAsync(user);
            list.Add(new UserRoleViewModel
            {
                UserId = user.Id,
                Email = user.Email ?? user.UserName ?? "(unknown)",
                Role = roles.FirstOrDefault() ?? "(none)",
                IsCurrentUser = user.Id == currentId
            });
        }
        return View(list);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SetRole(string id, string role)
    {
        if (!AppRoles.All.Contains(role))
        {
            TempData["Error"] = "Unknown role.";
            return RedirectToAction(nameof(Index));
        }
        if (id == _userManager.GetUserId(User))
        {
            TempData["Error"] = "You cannot change your own role (this prevents locking out the last administrator).";
            return RedirectToAction(nameof(Index));
        }

        var user = await _userManager.FindByIdAsync(id);
        if (user == null) return NotFound();

        var current = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, current);
        var result = await _userManager.AddToRoleAsync(user, role);

        if (result.Succeeded)
        {
            _logger.LogInformation("{Admin} set role of {User} to {Role}", User.Identity?.Name, user.Email, role);
            TempData["Success"] = $"{user.Email} is now a {role}.";
        }
        else
        {
            TempData["Error"] = string.Join(" ", result.Errors.Select(e => e.Description));
        }
        return RedirectToAction(nameof(Index));
    }
}
