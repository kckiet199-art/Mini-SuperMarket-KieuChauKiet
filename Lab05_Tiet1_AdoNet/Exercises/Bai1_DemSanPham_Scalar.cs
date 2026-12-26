using Microsoft.Data.SqlClient;

namespace Lab05_Tiet1_AdoNet.Exercises;

public static class Bai1_DemSanPham_Scalar
{
    public static void Run(string connectionString)
    {
        Console.WriteLine("\nBài 1 · Đếm sản phẩm");
        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand("SELECT COUNT(*) FROM dbo.Products;", connection);

        connection.Open();
        // COUNT(*) trả về một ô kiểu int, kể cả khi bảng rỗng.
        var count = (int)command.ExecuteScalar()!;
        Console.WriteLine($"Tổng số sản phẩm: {count}");
    }
}
