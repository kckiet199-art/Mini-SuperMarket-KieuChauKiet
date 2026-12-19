namespace MiniSupermarket.WinForms;

internal static class SessionManager
{
    public static string JwtToken { get; private set; } = string.Empty;
    public static string CurrentRole { get; private set; } = string.Empty;

    public static void Start(string token, string role)
    {
        JwtToken = token;
        CurrentRole = role;
    }

    public static void Clear()
    {
        JwtToken = string.Empty;
        CurrentRole = string.Empty;
    }
}
