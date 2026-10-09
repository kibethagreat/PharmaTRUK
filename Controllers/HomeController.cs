using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using PharmaTrack.Models;
using PharmaTrack.Services;

namespace PharmaTrack.Controllers;

public class HomeController : Controller
{
    private readonly InventoryReportService _reports;
    private readonly ILogger<HomeController> _logger;

    public HomeController(InventoryReportService reports, ILogger<HomeController> logger)
    {
        _reports = reports;
        _logger = logger;
    }

    /// <summary>Public landing page for visitors, live dashboard for signed-in users.</summary>
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return View("Dashboard", await _reports.BuildDashboardAsync());
        }
        return View();
    }

    public IActionResult Privacy() => View();

    /// <summary>Friendly pages for 403 / 404 / other status codes (see UseStatusCodePagesWithReExecute).</summary>
    public IActionResult HttpStatus(int code)
    {
        ViewData["Code"] = code;
        ViewData["Message"] = code switch
        {
            404 => "The page you are looking for could not be found.",
            403 => "You do not have permission to view this page.",
            _ => "Something went wrong while processing your request."
        };
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        var requestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier;
        _logger.LogError("Unhandled error, request id {RequestId}", requestId);
        return View(new ErrorViewModel { RequestId = requestId });
    }
}
