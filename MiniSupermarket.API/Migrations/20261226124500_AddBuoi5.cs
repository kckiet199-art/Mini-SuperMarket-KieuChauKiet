using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MiniSupermarket.API.Data;

namespace MiniSupermarket.API.Migrations;

[DbContext(typeof(SupermarketDbContext))]
[Migration("20261226124500_AddBuoi5")]
public sealed class AddBuoi5 : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            ALTER TABLE dbo.SalesOrders ADD
                RequestId uniqueidentifier NULL,
                CustomerId int NULL,
                CashReceived decimal(18,2) NULL,
                PointsAwarded int NULL;
            """);
        migrationBuilder.Sql("""
            UPDATE dbo.SalesOrders SET RequestId = NEWID(), CashReceived = TotalAmount;
            CREATE UNIQUE INDEX IX_SalesOrders_RequestId ON dbo.SalesOrders (RequestId)
                WHERE RequestId IS NOT NULL;
            CREATE INDEX IX_SalesOrders_CreatedAtUtc ON dbo.SalesOrders (CreatedAtUtc);
            CREATE TABLE dbo.CanceledSales (SaleId uniqueidentifier NOT NULL PRIMARY KEY);
            """);

        using var stream = typeof(AddBuoi5).Assembly
            .GetManifestResourceStream("MiniSupermarket.API.Sql.RevenueReports.sql")
            ?? throw new InvalidOperationException("Thiếu script RevenueReports.sql.");
        using var reader = new StreamReader(stream);
        foreach (var batch in Regex.Split(reader.ReadToEnd(), @"(?im)^[ \t]*GO[ \t]*\r?$"))
        {
            if (!string.IsNullOrWhiteSpace(batch))
                migrationBuilder.Sql($"EXEC(N'{batch.Trim().Replace("'", "''")}');");
        }
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP PROCEDURE IF EXISTS dbo.sp_GetDailySalesReport;
            DROP PROCEDURE IF EXISTS dbo.sp_GetTop5SellingProducts;
            DROP PROCEDURE IF EXISTS dbo.sp_GetRevenueByDateRange;
            DROP PROCEDURE IF EXISTS dbo.sp_GetRevenueByCashier;
            DROP TABLE dbo.CanceledSales;
            DROP INDEX IX_SalesOrders_CreatedAtUtc ON dbo.SalesOrders;
            DROP INDEX IX_SalesOrders_RequestId ON dbo.SalesOrders;
            ALTER TABLE dbo.SalesOrders DROP COLUMN RequestId, CustomerId, CashReceived, PointsAwarded;
            """);
    }
}