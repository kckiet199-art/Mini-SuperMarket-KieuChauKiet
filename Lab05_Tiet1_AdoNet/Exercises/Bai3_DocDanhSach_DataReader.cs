using Microsoft.Data.SqlClient;

namespace Lab05_Tiet1_AdoNet.Exercises;

public static class Bai3_DocDanhSach_DataReader
{
    public static void Run(string connectionString)
    {
        Console.WriteLine("\nBài 3 · Đọc danh sách sản phẩm");
        const string sql = """
            SELECT ProductId, Barcode, ProductName, Price, StockQuantity
            FROM dbo.Products
            ORDER BY ProductId;
            """;

        using var connection = new SqlConnection(connectionString);
        using var command = new SqlCommand(sql, connection);
        connection.Open();

        // Reader đọc từng dòng khi kết nối vẫn mở.
        using var reader = command.ExecuteReader();
        Console.WriteLine($"{"Mã SP",10} | {"Mã vạch",-14} | {"Tên sản phẩm",-30} | {"Đơn giá",14} | {"Tồn kho",10}");
        Console.WriteLine(new string('-', 90));
        int count = 0;

        while (reader.Read())
        {
            int id = reader.GetInt32(0);
            string barcode = reader.IsDBNull(1) ? "" : reader.GetString(1);
            string name = reader.IsDBNull(2) ? "" : reader.GetString(2);
            string price = reader.IsDBNull(3) ? "" : reader.GetDecimal(3).ToString("N2");
            string stock = reader.IsDBNull(4) ? "" : reader.GetInt32(4).ToString();
            Console.WriteLine($"{id,10} | {barcode,-14} | {name,-30} | {price,14} | {stock,10}");
            count++;
        }

        Console.WriteLine($"Đã đọc {count} sản phẩm.");
    }
}
