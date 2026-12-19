using MiniSupermarket.API.Models;

namespace MiniSupermarket.API.Data;

internal static class DemoAccounts
{
    private static readonly (string Username, string FullName, string Role)[] Accounts =
    {
        ("admin01", "Nguyễn Quản Trị", "Admin"),
        ("admin02", "Trần Giám Đốc", "Admin"),
        ("cashier01", "Lê Thu Ngân", "Cashier"),
        ("cashier02", "Phạm Bán Hàng", "Cashier"),
        ("cashier03", "Hoàng Thu Ngân", "Cashier"),
        ("cashier04", "Vũ Thị Quầy", "Cashier"),
        ("cashier05", "Đỗ Bán Lẻ", "Cashier"),
        ("ware01", "Ngô Quản Kho", "Warehouse"),
        ("ware02", "Bùi Kiểm Kê", "Warehouse"),
        ("ware03", "Dương Thủ Kho", "Warehouse"),
        ("ware04", "Lý Nhập Hàng", "Warehouse"),
        ("admin_backup", "Đặng Hỗ Trợ", "Admin"),
        ("cashier06", "Hồ Ca Chiều", "Cashier"),
        ("ware05", "Trương Vận Chuyển", "Warehouse"),
        ("supervisor", "Mai Giám Sát", "Admin")
    };

    public static IEnumerable<UserAccount> Create()
    {
        return Accounts.Select((account, index) => new UserAccount
        {
            UserAccountId = index + 1,
            Username = account.Username,
            FullName = account.FullName,
            Role = account.Role,
            PasswordHash = PasswordHashing.HashSeed("123456", index + 1),
            IsActive = true
        });
    }
}
