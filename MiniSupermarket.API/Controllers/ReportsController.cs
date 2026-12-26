using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/reports")]
public sealed class ReportsController(IConfiguration configuration) : ControllerBase
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection.");

    [HttpGet("revenue-by-cashier")]
    public async Task<IActionResult> GetRevenueByCashier(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateProcedure(connection, "dbo.sp_GetRevenueByCashier");
        return await ReadRevenueAsync(connection, command, cancellationToken);
    }

    [HttpGet("revenue-by-date-range")]
    public async Task<IActionResult> GetRevenueByDateRange(
        [Required] DateOnly? fromDate, [Required] DateOnly? toDate, CancellationToken cancellationToken)
    {
        if (fromDate is not { } firstDay || toDate is not { } lastDay ||
            firstDay.Year is < 2000 or > 2099 || lastDay.Year is < 2000 or > 2099 || firstDay > lastDay)
        {
            return BadRequest(new { message = "Khoảng ngày không hợp lệ. Chọn ngày từ 2000 đến 2099 theo thứ tự tăng dần." });
        }

        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateProcedure(connection, "dbo.sp_GetRevenueByDateRange");
        command.Parameters.Add("@FromDate", SqlDbType.DateTime2).Value = StartOfVietnameseDayUtc(firstDay);
        command.Parameters.Add("@ToDate", SqlDbType.DateTime2).Value = StartOfVietnameseDayUtc(lastDay.AddDays(1));
        return await ReadRevenueAsync(connection, command, cancellationToken);
    }

    [HttpGet("top-5-selling-products")]
    public async Task<IActionResult> GetTop5SellingProducts(CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateProcedure(connection, "dbo.sp_GetTop5SellingProducts");
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var data = new List<TopProduct>();
        while (await reader.ReadAsync(cancellationToken))
        {
            data.Add(new TopProduct(reader.GetInt32(0), reader.GetString(1),
                reader.IsDBNull(2) ? 0 : reader.GetInt64(2),
                reader.IsDBNull(3) ? 0m : reader.GetDecimal(3)));
        }

        return Ok(data);
    }

    [HttpGet("daily")]
    public async Task<IActionResult> GetDailyReport([Required] DateOnly? date, CancellationToken cancellationToken)
    {
        if (date is not { } day || day.Year is < 2000 or > 2099)
            return BadRequest(new { message = "Ngày báo cáo không hợp lệ." });

        await using var connection = new SqlConnection(_connectionString);
        await using var command = CreateProcedure(connection, "dbo.sp_GetDailySalesReport");
        command.Parameters.Add("@FromDate", SqlDbType.DateTime2).Value = StartOfVietnameseDayUtc(day);
        command.Parameters.Add("@ToDate", SqlDbType.DateTime2).Value = StartOfVietnameseDayUtc(day.AddDays(1));
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        await reader.ReadAsync(cancellationToken);
        return Ok(new
        {
            totalOrders = reader.GetInt64(0),
            totalRevenue = reader.IsDBNull(1) ? 0m : reader.GetDecimal(1),
            bestSeller = reader.IsDBNull(2) ? null : reader.GetString(2)
        });
    }

    private async Task<IActionResult> ReadRevenueAsync(SqlConnection connection, SqlCommand command, CancellationToken cancellationToken)
    {
        var data = new List<CashierRevenueDto>();
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            data.Add(new CashierRevenueDto(reader.GetString(0),
                reader.IsDBNull(1) ? 0 : reader.GetInt64(1),
                reader.IsDBNull(2) ? 0m : reader.GetDecimal(2),
                reader.IsDBNull(3) ? 0 : reader.GetInt64(3)));
        }

        return Ok(new
        {
            success = true,
            generatedAt = DateTime.UtcNow.AddHours(7).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            totalCashiers = data.Count,
            grandTotalRevenue = data.Sum(row => row.TotalRevenue),
            data
        });
    }

    private static SqlCommand CreateProcedure(SqlConnection connection, string name) =>
        new(name, connection) { CommandType = CommandType.StoredProcedure };

    private static DateTime StartOfVietnameseDayUtc(DateOnly date) =>
        date.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-7);

    private sealed record TopProduct(int ProductId, string ProductName, long TotalQuantity, decimal TotalRevenue);
}
