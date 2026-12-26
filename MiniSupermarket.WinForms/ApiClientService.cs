using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiniSupermarket.WinForms;

internal static class ApiClientService
{
    public static HttpClient Client { get; } = new()
    {
        BaseAddress = new Uri("https://localhost:7123/api/"),
        Timeout = TimeSpan.FromSeconds(10)
    };

    // Đăng nhập thông qua Backend
    public static async Task<bool> LoginAsync(
        string username,
        string password)
    {
        Logout();

        using var response = await Client.PostAsJsonAsync(
            "auth/login",
            new { username, password });

        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;

        response.EnsureSuccessStatusCode();

        var result = await response.Content
            .ReadFromJsonAsync<LoginResponse>();

        if (result is null ||
            !result.Success ||
            string.IsNullOrWhiteSpace(result.Token) ||
            string.IsNullOrWhiteSpace(result.Username) ||
            result.Role is not ("Admin" or "Cashier" or "Warehouse"))
        {
            throw new JsonException(
                "Phản hồi đăng nhập không hợp lệ.");
        }

        // Lưu thông tin do Backend trả về
        SessionManager.Start(
            result.Token,
            result.Role,
            result.Username);

        SetToken(result.Token);

        return true;
    }

    // Gắn JWT Token
    public static void SetToken(string token)
    {
        Client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", token);
    }

    // Xóa JWT Token
    public static void ClearToken()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }

    // Gửi yêu cầu đến Backend
    public static async Task<HttpResponseMessage> SendAsync(
        HttpMethod method,
        string path,
        HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path)
        {
            Content = content
        };

        if (!string.IsNullOrWhiteSpace(SessionManager.JwtToken))
        {
            request.Headers.Authorization =
                new AuthenticationHeaderValue(
                    "Bearer",
                    SessionManager.JwtToken);
        }

        return await Client.SendAsync(request);
    }

    // Đăng xuất
    public static void Logout()
    {
        SessionManager.Clear();
        ClearToken();
    }

    // Dữ liệu trả về từ Backend
    private sealed record LoginResponse(
        bool Success,
        string Token,
        int UserId,
        string Username,
        string FullName,
        string Role);
}