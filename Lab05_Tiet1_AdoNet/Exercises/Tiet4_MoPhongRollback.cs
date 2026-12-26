using System.Data;
using Microsoft.Data.SqlClient;

namespace Lab05_Tiet1_AdoNet.Exercises;

public static class Tiet4_MoPhongRollback
{
    public static void Run(string connectionString)
    {
        Console.WriteLine("\nTiết 4 · Mô phỏng giao dịch trừ kho");
        Console.Write("ProductId của sản phẩm thứ nhất [1]: ");
        var input = Console.ReadLine();
        if (input is null)
            return;

        int productId = 1;
        if (!string.IsNullOrWhiteSpace(input) && (!int.TryParse(input, out productId) || productId <= 0))
        {
            Console.WriteLine("ProductId phải là số nguyên dương.");
            return;
        }

        using var connection = new SqlConnection(connectionString);
        connection.Open();

        using (var transaction = connection.BeginTransaction(IsolationLevel.ReadCommitted))
        {
            try
            {
                const string sql = """
                    UPDATE dbo.Products
                    SET StockQuantity = StockQuantity - @Quantity
                    OUTPUT deleted.StockQuantity, inserted.StockQuantity
                    WHERE ProductId = @Id AND StockQuantity >= @Quantity;
                    """;
                using var command = new SqlCommand(sql, connection, transaction);
                command.Parameters.Add("@Quantity", SqlDbType.Int).Value = 5;
                command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                        throw new InvalidOperationException($"Sản phẩm ID={productId} không tồn tại hoặc tồn kho dưới 5.");

                    Console.WriteLine($"Bước 1 · Tồn kho trong giao dịch: {reader.GetInt32(0)} → {reader.GetInt32(1)}.");
                }

                Console.WriteLine("Bước 2 · Giả lập kiểm tra mặt hàng thứ hai.");
                throw new InvalidOperationException("Mặt hàng thứ hai đã hết tồn kho (giả lập).");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Giao dịch dừng: {ex.Message}");
                transaction.Rollback();
                Console.WriteLine("Đã rollback giao dịch.");
            }
        }

        // Đọc lại ngoài giao dịch để đối chiếu với giá trị trước khi trừ kho.
        using var check = new SqlCommand("SELECT StockQuantity FROM dbo.Products WHERE ProductId = @Id;", connection);
        check.Parameters.Add("@Id", SqlDbType.Int).Value = productId;
        if (check.ExecuteScalar() is int stock)
            Console.WriteLine($"Tồn kho sau rollback: {stock}.");
        else
            Console.WriteLine($"Không tìm thấy sản phẩm ID={productId}.");
    }
}
