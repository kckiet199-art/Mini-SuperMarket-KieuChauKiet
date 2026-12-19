using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MiniSupermarket.API.Data;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin")]
public sealed class ReportsController(SupermarketDbContext db) : ControllerBase
{
    [HttpGet("daily")]
    public async Task<IActionResult> GetDaily([FromQuery] DateOnly date)
    {
        DateTime fromUtc = date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        DateTime toUtc = fromUtc.AddDays(1);
        var orders = db.SalesOrders.Where(order => order.CreatedAtUtc >= fromUtc && order.CreatedAtUtc < toUtc);
        var totalOrders = await orders.CountAsync();
        var totalRevenue = await orders.SumAsync(order => (decimal?)order.TotalAmount) ?? 0m;
        var bestSeller = await db.SalesOrderItems
            .Where(item => item.SalesOrder.CreatedAtUtc >= fromUtc && item.SalesOrder.CreatedAtUtc < toUtc)
            .GroupBy(item => item.ProductName)
            .Select(group => new { ProductName = group.Key, Quantity = group.Sum(item => item.Quantity) })
            .OrderByDescending(item => item.Quantity)
            .ThenBy(item => item.ProductName)
            .FirstOrDefaultAsync();
        return Ok(new { date, totalOrders, totalRevenue, bestSeller = bestSeller?.ProductName ?? "Chưa có dữ liệu", bestSellerQuantity = bestSeller?.Quantity ?? 0 });
    }
}
