using System.Text.Json;

namespace MiniSupermarket.WinForms;

internal static class ApiResponseHelper
{
    public static async Task<bool> EnsureSuccessAsync(IWin32Window owner, HttpResponseMessage response)
    {
        if (response.IsSuccessStatusCode)
            return true;
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            SessionManager.Clear();
            MessageBox.Show(owner, "Phiên làm việc đã hết hạn. Vui lòng đăng nhập lại.");
            var shell = Application.OpenForms.OfType<FormMainShell>().FirstOrDefault();
            if (shell is not null)
                shell.DialogResult = DialogResult.Retry;
            if (owner is Form child && child.TopLevel == false)
                child.Close();
            return false;
        }
        string message = response.StatusCode == System.Net.HttpStatusCode.Forbidden
            ? "Tài khoản hiện tại không có quyền thực hiện thao tác này."
            : $"API trả về HTTP {(int)response.StatusCode}.";
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            if (json.RootElement.TryGetProperty("message", out var value))
                message = value.GetString() ?? message;
            else if (json.RootElement.TryGetProperty("errors", out var errors))
                message = string.Join(Environment.NewLine, errors.EnumerateObject()
                    .SelectMany(error => error.Value.EnumerateArray())
                    .Select(error => error.GetString()));
        }
        catch (JsonException)
        {
        }
        MessageBox.Show(owner, message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }
}
