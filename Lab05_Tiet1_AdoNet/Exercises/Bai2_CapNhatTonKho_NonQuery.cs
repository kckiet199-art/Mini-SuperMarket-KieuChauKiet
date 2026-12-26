using System.Data;
using Microsoft.Data.SqlClient;

namespace Lab05_Tiet1_AdoNet.Exercises;

public static class Bai2_CapNhatTonKho_NonQuery
{
    public static void Run(string connectionString)
    {
        Console.WriteLine("\nBài 2 · Cập nhật tồn kho");
        Console.Write("Nhập ProductId: ");
        if (!int.TryParse(Console.ReadLine(), out int productId) || productId <= 0)
        {
            Console.WriteLine("ProductId phải là số nguyên dương.");
            return;
        }

        Console.Write("Nhập số lượng tồn kho mới: ");
        if (!int.TryParse(Console.ReadLine(), out int newStock) || newStock < 0)
        {
            Console.WriteLine("Tồn kho phải là số nguyên không âm.");
            return;
        }

        const string sql = """
            UPDATE dbo.Products
            SET StockQuantity = @Stock
            WHERE ProductId = @Id;
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Stock", SqlDbType.Int).Value = newStock;
        command.Parameters.Add("@Id", SqlDbType.Int).Value = productId;

        connection.Open();
        int rowsAffected = command.ExecuteNonQuery();
        Console.WriteLine(rowsAffected == 0
            ? $"Không tìm thấy sản phẩm ID={productId} (0 dòng)."
            : $"Đã cập nhật sản phẩm ID={productId}, tồn kho mới {newStock} ({rowsAffected} dòng).");
    }
}
