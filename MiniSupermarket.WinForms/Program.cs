using System;
using System.Windows.Forms;

namespace MiniSupermarket.WinForms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();

        while (true)
        {
            // Hiển thị màn hình đăng nhập
            using var login = new FormLogin();

            if (login.ShowDialog() != DialogResult.OK)
                break;

            // Kiểm tra phiên đăng nhập
            if (!SessionManager.IsLoggedIn)
                break;

            // Mở giao diện chính Buổi 4
            using var main = new FormMainShell();

            DialogResult result = main.ShowDialog();

            // Xóa phiên đăng nhập và JWT Token
            ApiClientService.Logout();

            // Quay lại đăng nhập nếu chọn đăng xuất
            if (result != DialogResult.Retry)
                break;
        }
    }
}