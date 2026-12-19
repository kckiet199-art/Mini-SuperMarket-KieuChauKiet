namespace MiniSupermarket.WinForms;

internal static class SessionManager
{
    public static string JwtToken { get; private set; } = string.Empty;
    public static string CurrentUsername { get; private set; } = string.Empty;
    public static string CurrentFullName { get; private set; } = string.Empty;
    public static string CurrentRole { get; private set; } = string.Empty;

    public static void Start(string token, string username, string fullName, string role)
    {
        JwtToken = token;
        CurrentUsername = username;
        CurrentFullName = fullName;
        CurrentRole = role;
    }

    public static void Clear()
    {
        JwtToken = string.Empty;
        CurrentUsername = string.Empty;
        CurrentFullName = string.Empty;
        CurrentRole = string.Empty;
    }
}
