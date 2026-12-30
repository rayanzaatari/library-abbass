using LibrarySystem.Application.Dashboard;
using LibrarySystem.Domain.Constants;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LibrarySystem.Web.Controllers;

[Authorize(Roles = AppRoles.Staff)]
public class DashboardController(IDashboardService dashboardService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await dashboardService.GetSummaryAsync());
}
