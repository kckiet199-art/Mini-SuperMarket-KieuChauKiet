using System.Text;
using Lab05_Tiet1_AdoNet.Exercises;
using Microsoft.Data.SqlClient;

Console.OutputEncoding = Encoding.UTF8;
const string defaultConnection = @"Server=(localdb)\MSSQLLocalDB;Database=DailyFreshDb;Trusted_Connection=True;TrustServerCertificate=True;";
var connectionString = Environment.GetEnvironmentVariable("DAILYFRESH_LAB_CONNECTION");
if (string.IsNullOrWhiteSpace(connectionString))
    connectionString = defaultConnection;

while (true)
{
    Console.WriteLine("\n--- BUỔI 5 · THỰC HÀNH ADO.NET ---");
    Console.WriteLine("1. Đếm sản phẩm (ExecuteScalar)");
    Console.WriteLine("2. Cập nhật tồn kho (ExecuteNonQuery + SqlParameter)");
    Console.WriteLine("3. Đọc danh sách sản phẩm (SqlDataReader)");
    Console.WriteLine("4. Tiết 4 · Mô phỏng trừ kho và rollback (SqlTransaction)");
    Console.WriteLine("0. Thoát");
    Console.Write("Chọn bài: ");

    try
    {
        switch (Console.ReadLine()?.Trim())
        {
            case "1": Bai1_DemSanPham_Scalar.Run(connectionString); break;
            case "2": Bai2_CapNhatTonKho_NonQuery.Run(connectionString); break;
            case "3": Bai3_DocDanhSach_DataReader.Run(connectionString); break;
            case "4": Tiet4_MoPhongRollback.Run(connectionString); break;
            case "0":
            case null:
                return;
            default:
                Console.WriteLine("Lựa chọn không hợp lệ.");
                break;
        }
    }
    catch (SqlException ex)
    {
        Console.WriteLine($"Lỗi SQL {ex.Number}. Kiểm tra kết nối và chạy Update-Database cho MiniSupermarket.API.");
        Console.WriteLine(ex.Message);
    }
    catch (ArgumentException)
    {
        Console.WriteLine("Chuỗi kết nối không hợp lệ. Kiểm tra DAILYFRESH_LAB_CONNECTION.");
    }
}
