using System;
using System.Linq;

namespace MiniSupermarket.WinForms;

public static class SessionManager
{
    public static string JwtToken { get; set; } = string.Empty;

    public static string CurrentUsername { get; set; } = string.Empty;

    public static string CurrentRole { get; set; } = string.Empty;

    public static bool IsLoggedIn =>
        !string.IsNullOrWhiteSpace(JwtToken);

    public static bool IsAdmin =>
        HasRole("Admin");

    public static bool IsCashier =>
        HasRole("Cashier");

    public static bool IsWarehouse =>
        HasRole("Warehouse");

    // Khởi tạo phiên đăng nhập
    public static void Start(
        string token,
        string role,
        string username = "")
    {
        JwtToken = token;
        CurrentRole = role;
        CurrentUsername = username;
    }

    // Kiểm tra quyền
    public static bool HasRole(params string[] roles)
    {
        return roles.Any(role =>
            string.Equals(
                role,
                CurrentRole,
                StringComparison.OrdinalIgnoreCase));
    }

    // Xóa phiên đăng nhập
    public static void Clear()
    {
        JwtToken = string.Empty;
        CurrentUsername = string.Empty;
        CurrentRole = string.Empty;
    }
}