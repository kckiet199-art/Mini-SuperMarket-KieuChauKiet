using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Authorize(Roles = "Cashier")]
[Route("api/orders/history")]
public sealed class OrderHistoryController(IConfiguration configuration) : ControllerBase
{
    private const int PageSize = 50;
    private readonly string connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection.");

    [HttpGet]
    public async Task<IActionResult> List(DateOnly? date, [Range(1, int.MaxValue / PageSize)] int page = 1,
        CancellationToken cancellationToken = default)
    {
        var day = date ?? DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        if (day.Year is < 2000 or > 2099)
            return BadRequest(new { message = "Ngày bán không hợp lệ." });

        var startUtc = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc).AddHours(-7);
        const string sql = """
            SELECT SalesOrderId, RequestId, CreatedAtUtc, CustomerPhone, TotalAmount,
                COALESCE(CashReceived, TotalAmount), PointsAwarded
            FROM dbo.SalesOrders
            WHERE CashierUsername = @Cashier AND CreatedAtUtc >= @StartUtc AND CreatedAtUtc < @EndUtc
            ORDER BY CreatedAtUtc DESC, SalesOrderId DESC
            OFFSET @Offset ROWS FETCH NEXT 51 ROWS ONLY;
            """;
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddCashier(command);
        command.Parameters.Add("@StartUtc", SqlDbType.DateTime2).Value = startUtc;
        command.Parameters.Add("@EndUtc", SqlDbType.DateTime2).Value = startUtc.AddDays(1);
        command.Parameters.Add("@Offset", SqlDbType.Int).Value = (page - 1) * PageSize;
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        var orders = new List<OrderSummary>(PageSize);
        while (orders.Count < PageSize && await reader.ReadAsync(cancellationToken))
        {
            var id = reader.GetInt32(0);
            var soldAt = reader.GetDateTime(2).AddHours(7);
            var code = reader.IsDBNull(1) ? $"HD-{id}" : $"HD-{soldAt:yyyyMMdd}-{reader.GetGuid(1):N}";
            orders.Add(new OrderSummary(id, code, soldAt, reader.IsDBNull(3) ? null : reader.GetString(3),
                reader.GetDecimal(4), reader.GetDecimal(5), reader.IsDBNull(6) ? null : reader.GetInt32(6)));
        }

        return Ok(new { orders, hasMore = await reader.ReadAsync(cancellationToken) });
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Details(int id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT line.ProductId, line.ProductName, line.Quantity, line.UnitPrice, line.TotalPrice
            FROM dbo.SalesOrders AS sale
            LEFT JOIN dbo.SalesOrderItems AS line ON line.SalesOrderId = sale.SalesOrderId
            WHERE sale.SalesOrderId = @Id AND sale.CashierUsername = @Cashier
            ORDER BY line.SalesOrderItemId;
            """;
        await using var connection = new SqlConnection(connectionString);
        await using var command = new SqlCommand(sql, connection);
        AddCashier(command);
        command.Parameters.Add("@Id", SqlDbType.Int).Value = id;
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return NotFound(new { message = "Không tìm thấy hóa đơn." });

        var items = new List<OrderLine>();
        do
        {
            if (!reader.IsDBNull(0))
                items.Add(new OrderLine(reader.GetInt32(0), reader.GetString(1), reader.GetInt32(2),
                    reader.GetDecimal(3), reader.GetDecimal(4)));
        }
        while (await reader.ReadAsync(cancellationToken));

        return Ok(items);
    }

    private void AddCashier(SqlCommand command) =>
        command.Parameters.Add("@Cashier", SqlDbType.NVarChar, 50).Value = User.Identity!.Name!;

    private sealed record OrderSummary(int OrderId, string OrderCode, DateTime SoldAtLocal, string? CustomerPhone,
        decimal TotalAmount, decimal CashReceived, int? PointsAwarded);
    private sealed record OrderLine(int ProductId, string ProductName, int Quantity, decimal UnitPrice, decimal TotalPrice);
}