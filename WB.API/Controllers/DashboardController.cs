using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WB.Application.UseCases;

namespace WB.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = "Commercial,Admin")] // 👉 Dashboard réservé aux commerciaux et admins
public class DashboardController : ControllerBase
{
    private readonly GetDashboardStatsUseCase _getDashboard;

    public DashboardController(GetDashboardStatsUseCase getDashboard)
    {
        _getDashboard = getDashboard;
    }

    // GET /api/dashboard/stats
    [HttpGet("stats")]
    public async Task<IActionResult> GetStats()
    {
        var stats = await _getDashboard.ExecuteAsync();
        return Ok(stats);
    }
}