using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.Data.SqlClient;
using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Services;

public sealed class PosCheckoutService(IConfiguration configuration, ILogger<PosCheckoutService> logger)
{
    private const decimal MaxAmount = 9999999999999999.99m;
    private readonly string _connectionString = configuration.GetConnectionString("DefaultConnection")
        ?? throw new InvalidOperationException("Thiếu chuỗi kết nối DefaultConnection.");

    public Task<CheckoutReceipt> CheckoutAsync(CheckoutInput input, string username, CancellationToken cancellationToken)
    {
        var saleId = input.SaleId ?? Guid.NewGuid();
        if (saleId == Guid.Empty || input.Items.Any(item => item is null) ||
            input.Items.Select(item => item.ProductId).Distinct().Count() != input.Items.Count)
            throw new CheckoutException(400, "Giỏ hàng không hợp lệ.");

        if (input.Items.Any(item => item.UnitPrice < 0 || item.UnitPrice > MaxAmount ||
            decimal.Round(item.UnitPrice, 2) != item.UnitPrice))
            throw new CheckoutException(400, "Đơn giá trong giỏ hàng không hợp lệ.");

        if (input.CashReceived is decimal cash && (cash < 0 || cash > MaxAmount || decimal.Round(cash, 2) != cash))
            throw new CheckoutException(400, "Số tiền khách đưa không hợp lệ.");

        return ExecuteTransactionAsync(saleId, async transaction =>
        {
            using (var existing = Command(transaction, """
                SELECT CashierUsername, CreatedAtUtc, TotalAmount, CashReceived, PointsAwarded
                FROM dbo.SalesOrders WHERE RequestId = @SaleId;
                """))
            {
                existing.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = saleId;
                await using var reader = await existing.ExecuteReaderAsync(cancellationToken);
                if (await reader.ReadAsync(cancellationToken))
                {
                    if (!string.Equals(reader.GetString(0), username, StringComparison.OrdinalIgnoreCase))
                        throw new CheckoutException(409, "Mã giao dịch đã được sử dụng.");

                    return new CheckoutReceipt(saleId, reader.GetDateTime(1), reader.GetDecimal(2),
                        reader.GetDecimal(3), reader.IsDBNull(4) ? 0 : reader.GetInt32(4));
                }
            }

            using (var canceled = Command(transaction, "SELECT 1 FROM dbo.CanceledSales WHERE SaleId = @SaleId;"))
            {
                canceled.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = saleId;
                if (await canceled.ExecuteScalarAsync(cancellationToken) is not null)
                    throw new CheckoutException(409, "Mã giao dịch đã bị hủy.");
            }

            var lines = new List<SoldLine>();
            decimal total = 0;
            foreach (var item in input.Items.OrderBy(item => item.ProductId))
            {
                const string updateStock = """
                    UPDATE dbo.Products SET StockQuantity = StockQuantity - @Quantity
                    OUTPUT inserted.ProductName, inserted.Price
                    WHERE ProductId = @ProductId AND StockQuantity >= @Quantity AND Price = @Price;
                    """;
                using var command = Command(transaction, updateStock);
                command.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                command.Parameters.Add("@Quantity", SqlDbType.Int).Value = item.Quantity;
                AddMoney(command, "@Price", item.UnitPrice);
                await using var reader = await command.ExecuteReaderAsync(cancellationToken);
                if (!await reader.ReadAsync(cancellationToken))
                {
                    await reader.DisposeAsync();
                    using var priceCheck = Command(transaction, "SELECT Price FROM dbo.Products WHERE ProductId = @ProductId;");
                    priceCheck.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                    var currentPrice = await priceCheck.ExecuteScalarAsync(cancellationToken);
                    if (currentPrice is decimal price && price != item.UnitPrice)
                        throw new CheckoutException(409, $"Giá sản phẩm ID={item.ProductId} đã thay đổi. Hãy quét lại.");

                    throw new CheckoutException(400, $"Sản phẩm ID={item.ProductId} không tồn tại hoặc không đủ tồn kho.");
                }

                decimal unitPrice = reader.GetDecimal(1);
                lines.Add(new SoldLine(item.ProductId, reader.GetString(0), item.Quantity, unitPrice));
                total += unitPrice * item.Quantity;
            }

            if (total > MaxAmount)
                throw new CheckoutException(400, "Tổng tiền vượt giới hạn của một hóa đơn.");

            decimal cashReceived = input.CashReceived ?? total;
            if (cashReceived < total)
                throw new CheckoutException(400, "Tiền khách đưa chưa đủ.");

            string? customerPhone = string.IsNullOrWhiteSpace(input.CustomerPhone) ? null : Customer.NormalizePhone(input.CustomerPhone);
            int? customerId = input.CustomerId;
            if (customerPhone is not null)
            {
                if (customerPhone.Length != 10 || customerPhone[0] != '0' || !customerPhone.All(char.IsAsciiDigit))
                    throw new CheckoutException(400, "Số điện thoại khách hàng không hợp lệ.");

                using var find = Command(transaction, "SELECT CustomerId FROM dbo.Customers WHERE PhoneNumber = @Phone;");
                find.Parameters.Add("@Phone", SqlDbType.VarChar, 15).Value = customerPhone;
                if (await find.ExecuteScalarAsync(cancellationToken) is not int memberId ||
                    (customerId is int requestedId && requestedId != memberId))
                    throw new CheckoutException(400, "Không tìm thấy khách hàng khớp với số điện thoại.");

                customerId = memberId;
            }

            int points = 0;
            if (customerId is int member)
                points = await AwardPointsAsync(transaction, member, total, cancellationToken);

            var receipt = new CheckoutReceipt(saleId, DateTime.UtcNow, total, cashReceived, points);
            await InsertSaleAsync(transaction, receipt, username, customerId, customerPhone, lines, cancellationToken);
            return receipt;
        }, cancellationToken);
    }

    public Task<bool> CancelAsync(Guid saleId, CancellationToken cancellationToken) =>
        ExecuteTransactionAsync(saleId, async transaction =>
        {
            using var sale = Command(transaction, "SELECT CustomerId, PointsAwarded FROM dbo.SalesOrders WHERE RequestId = @SaleId;");
            sale.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = saleId;
            int? customerId;
            int points;
            await using (var reader = await sale.ExecuteReaderAsync(cancellationToken))
            {
                if (!await reader.ReadAsync(cancellationToken))
                {
                    await reader.DisposeAsync();
                    using var canceled = Command(transaction, "SELECT 1 FROM dbo.CanceledSales WHERE SaleId = @SaleId;");
                    canceled.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = saleId;
                    if (await canceled.ExecuteScalarAsync(cancellationToken) is not null)
                        return true;
                    throw new CheckoutException(404, "Không tìm thấy hóa đơn.");
                }

                customerId = reader.IsDBNull(0) ? null : reader.GetInt32(0);
                points = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
            }

            var quantities = new List<(int ProductId, long Quantity)>();
            using (var details = Command(transaction, """
                SELECT ProductId, SUM(CONVERT(bigint, Quantity))
                FROM dbo.SalesOrderItems WHERE SalesOrderId = (SELECT SalesOrderId FROM dbo.SalesOrders WHERE RequestId = @SaleId)
                GROUP BY ProductId ORDER BY ProductId;
                """))
            {
                details.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = saleId;
                await using var reader = await details.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                    quantities.Add((reader.GetInt32(0), reader.GetInt64(1)));
            }

            foreach (var item in quantities)
            {
                using var restore = Command(transaction, """
                    UPDATE dbo.Products SET StockQuantity = StockQuantity + @Quantity
                    WHERE ProductId = @ProductId AND StockQuantity <= 2147483647 - @Quantity;
                    """);
                restore.Parameters.Add("@Quantity", SqlDbType.BigInt).Value = item.Quantity;
                restore.Parameters.Add("@ProductId", SqlDbType.Int).Value = item.ProductId;
                if (await restore.ExecuteNonQueryAsync(cancellationToken) != 1)
                    throw new CheckoutException(409, $"Không thể hoàn tồn kho cho sản phẩm ID={item.ProductId}.");
            }

            if (customerId is int id && points > 0)
            {
                using var deduct = Command(transaction, """
                    UPDATE dbo.Customers
                    SET RewardPoints = CASE WHEN RewardPoints >= @Points THEN RewardPoints - @Points ELSE 0 END
                    WHERE CustomerId = @CustomerId;
                    """);
                deduct.Parameters.Add("@Points", SqlDbType.Int).Value = points;
                deduct.Parameters.Add("@CustomerId", SqlDbType.Int).Value = id;
                await deduct.ExecuteNonQueryAsync(cancellationToken);
            }

            // Khóa ngoại hiện có tự xóa các dòng chi tiết khi xóa hóa đơn.
            using var remove = Command(transaction, """
                DELETE FROM dbo.SalesOrders WHERE RequestId = @SaleId;
                INSERT dbo.CanceledSales (SaleId) VALUES (@SaleId);
                """);
            remove.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = saleId;
            await remove.ExecuteNonQueryAsync(cancellationToken);
            return true;
        }, cancellationToken);

    private async Task<T> ExecuteTransactionAsync<T>(
        Guid saleId, Func<SqlTransaction, Task<T>> action, CancellationToken cancellationToken)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(IsolationLevel.ReadCommitted, cancellationToken);
        try
        {
            // Tuần tự hóa checkout, retry và hủy của cùng một SaleId.
            using var acquire = Command(transaction, """
                DECLARE @Result int;
                EXEC @Result = sys.sp_getapplock @Resource = @Resource, @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction', @LockTimeout = 5000;
                SELECT @Result;
                """);
            acquire.Parameters.Add("@Resource", SqlDbType.NVarChar, 255).Value = $"DailyFresh:Sale:{saleId:D}";
            if ((int)(await acquire.ExecuteScalarAsync(cancellationToken))! < 0)
                throw new CheckoutException(409, "Giao dịch đang được xử lý. Vui lòng thử lại.");

            T result = await action(transaction);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch
        {
            try
            {
                if (transaction.Connection is not null)
                    await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception ex) when (ex is SqlException or InvalidOperationException)
            {
                logger.LogError(ex, "Không xác nhận được rollback cho giao dịch {SaleId}.", saleId);
                throw;
            }

            throw;
        }
    }

    private static async Task<int> AwardPointsAsync(SqlTransaction transaction, int customerId, decimal total, CancellationToken cancellationToken)
    {
        using var command = Command(transaction, """
            UPDATE dbo.Customers
            SET RewardPoints = CASE WHEN RewardPoints + @Points > 1000000 THEN 1000000 ELSE RewardPoints + @Points END
            OUTPUT inserted.RewardPoints - deleted.RewardPoints
            WHERE CustomerId = @CustomerId;
            """);
        command.Parameters.Add("@CustomerId", SqlDbType.Int).Value = customerId;
        command.Parameters.Add("@Points", SqlDbType.Int).Value = (int)Math.Min(1000000m, decimal.Floor(total / 10000));
        return await command.ExecuteScalarAsync(cancellationToken) is int points
            ? points
            : throw new CheckoutException(400, "Khách hàng không còn tồn tại.");
    }

    private static async Task InsertSaleAsync(SqlTransaction transaction, CheckoutReceipt receipt, string username,
        int? customerId, string? customerPhone, List<SoldLine> lines, CancellationToken cancellationToken)
    {
        using var sale = Command(transaction, """
            INSERT dbo.SalesOrders (RequestId, CreatedAtUtc, CashierUsername, TotalAmount, CashReceived, PointsAwarded, CustomerId, CustomerPhone)
            OUTPUT inserted.SalesOrderId
            VALUES (@SaleId, @SoldAtUtc, @Cashier, @Total, @Cash, @Points, @CustomerId, @Phone);
            """);
        sale.Parameters.Add("@SaleId", SqlDbType.UniqueIdentifier).Value = receipt.SaleId;
        sale.Parameters.Add("@SoldAtUtc", SqlDbType.DateTime2).Value = receipt.SoldAtUtc;
        sale.Parameters.Add("@Cashier", SqlDbType.NVarChar, 50).Value = username;
        AddMoney(sale, "@Total", receipt.Total);
        AddMoney(sale, "@Cash", receipt.CashReceived);
        sale.Parameters.Add("@Points", SqlDbType.Int).Value = receipt.RewardPoints;
        sale.Parameters.Add("@CustomerId", SqlDbType.Int).Value = (object?)customerId ?? DBNull.Value;
        sale.Parameters.Add("@Phone", SqlDbType.NVarChar, 15).Value = (object?)customerPhone ?? DBNull.Value;
        int orderId = (int)(await sale.ExecuteScalarAsync(cancellationToken))!;

        using var lineCommand = Command(transaction, """
            INSERT dbo.SalesOrderItems (SalesOrderId, ProductId, ProductName, Quantity, UnitPrice, TotalPrice)
            VALUES (@OrderId, @ProductId, @Name, @Quantity, @Price, @Price * @Quantity);
            """);
        lineCommand.Parameters.Add("@OrderId", SqlDbType.Int).Value = orderId;
        var product = lineCommand.Parameters.Add("@ProductId", SqlDbType.Int);
        var name = lineCommand.Parameters.Add("@Name", SqlDbType.NVarChar, 150);
        var quantity = lineCommand.Parameters.Add("@Quantity", SqlDbType.Int);
        var price = AddMoney(lineCommand, "@Price", 0m);
        foreach (var line in lines)
        {
            product.Value = line.ProductId;
            name.Value = line.Name;
            quantity.Value = line.Quantity;
            price.Value = line.Price;
            await lineCommand.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static SqlCommand Command(SqlTransaction transaction, string sql) => new(sql, transaction.Connection, transaction);

    private static SqlParameter AddMoney(SqlCommand command, string name, decimal value)
    {
        var parameter = command.Parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = 18;
        parameter.Scale = 2;
        parameter.Value = value;
        return parameter;
    }

    private sealed record SoldLine(int ProductId, string Name, int Quantity, decimal Price);
}

public sealed class CheckoutException(int statusCode, string message) : Exception(message)
{
    public int StatusCode { get; } = statusCode;
}

public sealed record CheckoutInput(
    Guid? SaleId,
    decimal? CashReceived,
    string? CustomerPhone,
    [Range(1, int.MaxValue)] int? CustomerId,
    [Required, MinLength(1), MaxLength(100)] List<CheckoutLine> Items);

public sealed record CheckoutLine(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 1000000)] int Quantity,
    decimal UnitPrice);

public sealed record CheckoutReceipt(Guid SaleId, DateTime SoldAtUtc, decimal Total, decimal CashReceived, int RewardPoints)
{
    public bool Success => true;
    public decimal Change => CashReceived - Total;
    public string OrderCode => $"HD-{SoldAtUtc.AddHours(7):yyyyMMdd}-{SaleId:N}";
}
