using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace MiniSupermarket.WinForms;

internal static class ApiClientService
{
    private static readonly HttpClient Client = new()
    {
        BaseAddress = new Uri("https://localhost:7123/api/"),
        Timeout = TimeSpan.FromSeconds(10)
    };

    public static async Task<bool> LoginAsync(string username, string password)
    {
        SessionManager.Clear();
        using var response = await Client.PostAsJsonAsync("auth/login", new { username, password });
        if (response.StatusCode == HttpStatusCode.Unauthorized)
            return false;

        response.EnsureSuccessStatusCode();
        var result = await response.Content.ReadFromJsonAsync<LoginResponse>();
        if (result is null || !result.Success || string.IsNullOrWhiteSpace(result.Token)
            || string.IsNullOrWhiteSpace(result.Username) || string.IsNullOrWhiteSpace(result.FullName)
            || result.Role is not ("Admin" or "Cashier" or "Warehouse"))
            throw new JsonException("Phản hồi đăng nhập thiếu thông tin hoặc vai trò hợp lệ.");

        SessionManager.Start(result.Token, result.Username, result.FullName, result.Role);
        return true;
    }

    public static async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path,
        HttpContent? content = null)
    {
        using var request = new HttpRequestMessage(method, path) { Content = content };
        if (!string.IsNullOrWhiteSpace(SessionManager.JwtToken))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", SessionManager.JwtToken);

        return await Client.SendAsync(request);
    }

    private sealed record LoginResponse(bool Success, string Token, string Username, string FullName, string Role);
}
