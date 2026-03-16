using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SimulationService.Data;
using SimulationService.Models;

namespace SimulationService.Controllers;

[ApiController]
[Route("api")]
public class HealthController : ControllerBase
{
    private readonly DataStore _store;
    private static readonly DateTime _startTime = DateTime.UtcNow;

    public HealthController(DataStore store) => _store = store;

    // GET /api/health  (public — used by gateway for health checks)
    [HttpGet("health")]
    [AllowAnonymous]
    public IActionResult Health()
    {
        return Ok(new
        {
            Status    = "healthy",
            Service   = "SimulationService",
            Version   = "1.0.0",
            Timestamp = DateTime.UtcNow,
            Uptime    = (DateTime.UtcNow - _startTime).ToString(@"hh\:mm\:ss"),
        });
    }

    // GET /api/stats  (admin only)
    [HttpGet("stats")]
    [Authorize(Roles = "admin")]
    public IActionResult Stats()
    {
        return Ok(new ApiResponse<object>(true, "Service stats", new
        {
            Users      = _store.Users.Count,
            ActiveUsers= _store.Users.Count(u => u.IsActive),
            Products   = _store.Products.Count,
            ActiveProducts = _store.Products.Count(p => p.IsActive),
            Categories = _store.Categories.Count,
            Orders     = _store.Orders.Count,
            OrdersByStatus = _store.Orders.GroupBy(o => o.Status)
                .ToDictionary(g => g.Key.ToString(), g => g.Count()),
            TotalRevenue = _store.Orders
                .Where(o => o.Status != OrderStatus.Cancelled)
                .Sum(o => o.TotalAmount),
            Uptime     = (DateTime.UtcNow - _startTime).ToString(@"hh\:mm\:ss"),
        }));
    }
}
