using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RestoManager.Models;
using RestoManager.Services;

namespace RestoManager.Controllers;

[Authorize(Roles = AppRoles.Administrateur)]
public class AdminController : Controller
{
    private readonly AdminService _adminService;

    public AdminController(AdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        var viewModel = await _adminService.GetDashboardStatsAsync();
        return View(viewModel);
    }
}
