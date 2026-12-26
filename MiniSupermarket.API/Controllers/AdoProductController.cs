using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;

namespace MiniSupermarket.API.Controllers;

[ApiController]
[Route("api/ado-products")]
public sealed class AdoProductController(IConfiguration configuration) : ControllerBase
{
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection.");

    [HttpGet("barcode/{barcode}")]
    [Authorize(Roles = "Admin,Cashier")]
    public async Task<ActionResult<ProductLookupDto>> GetProductByBarcode(string barcode, CancellationToken cancellationToken)
    {
        barcode = barcode.Trim();
        if (barcode.Length is 0 or > 50)
            return BadRequest(new { message = "Mã vạch phải dài từ 1 đến 50 ký tự." });

        const string sql = """
            SELECT ProductId, Barcode, ProductName, Price, StockQuantity
            FROM dbo.Products
            WHERE Barcode = @Barcode;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Barcode", SqlDbType.NVarChar, 50).Value = barcode;

        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
            return NotFound(new { message = $"Không tìm thấy sản phẩm có mã vạch: {barcode}" });

        return Ok(ReadProduct(reader));
    }

    [HttpGet("disconnected-cache")]
    [Authorize(Roles = "Admin,Warehouse")]
    public IActionResult GetProductsDisconnected()
    {
        const string sql = """
            SELECT ProductId, Barcode, ProductName, Price, StockQuantity
            FROM dbo.Products
            ORDER BY ProductId;
            """;

        using var table = LoadTable(sql);
        var loadedAt = DateTimeOffset.Now;
        var products = new List<ProductLookupDto>(table.Rows.Count);
        foreach (DataRow row in table.Rows)
        {
            products.Add(new ProductLookupDto(row.Field<int>("ProductId"), row.Field<string>("Barcode")!,
                row.Field<string>("ProductName")!, row.Field<decimal>("Price"), row.Field<int>("StockQuantity")));
        }

        return Ok(new
        {
            totalLoaded = table.Rows.Count,
            cachedAt = loadedAt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
            data = products
        });
    }

    [HttpGet("filter-stock")]
    [Authorize(Roles = "Admin,Warehouse")]
    public async Task<IActionResult> FilterStock([Required, Range(0, int.MaxValue)] int? minStock, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT ProductId, Barcode, ProductName, Price, StockQuantity
            FROM dbo.Products
            WHERE StockQuantity <= @MinStock
            ORDER BY StockQuantity, ProductId;
            """;

        await using var connection = new SqlConnection(_connectionString);
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@MinStock", SqlDbType.Int).Value = minStock!.Value;

        var products = new List<ProductLookupDto>();
        await connection.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
            products.Add(ReadProduct(reader));

        return Ok(products);
    }

    [HttpGet("category-counts")]
    [Authorize(Roles = "Admin,Warehouse")]
    public IActionResult CountByCategory()
    {
        const string sql = """
            SELECT CategoryId, COUNT(*) AS Total
            FROM dbo.Products
            GROUP BY CategoryId
            ORDER BY CategoryId;
            """;

        using var table = LoadTable(sql);
        var counts = new List<CategoryCount>(table.Rows.Count);
        foreach (DataRow row in table.Rows)
            counts.Add(new CategoryCount(row.Field<int>("CategoryId"), row.Field<int>("Total")));

        return Ok(counts);
    }

    private DataTable LoadTable(string sql)
    {
        using var connection = new SqlConnection(_connectionString);
        using var command = new SqlCommand(sql, connection);
        using var adapter = new SqlDataAdapter(command);
        var table = new DataTable();
        try
        {
            // Fill mở kết nối đang đóng và trả lại trạng thái đóng sau khi nạp bảng.
            adapter.Fill(table);
            return table;
        }
        catch
        {
            table.Dispose();
            throw;
        }
    }

    private static ProductLookupDto ReadProduct(SqlDataReader reader) =>
        new(reader.GetInt32(0), reader.GetString(1), reader.GetString(2), reader.GetDecimal(3), reader.GetInt32(4));

    public sealed record ProductLookupDto(int ProductId, string Barcode, string ProductName, decimal Price, int StockQuantity);
    private sealed record CategoryCount(int CategoryId, int Total);
}
