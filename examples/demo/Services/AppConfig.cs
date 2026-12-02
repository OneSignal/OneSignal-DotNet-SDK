namespace OneSignalDemo.Services;

public static class AppConfig
{
    /// <summary>
    /// Shows the JWT UI (build.md Configuration). The .NET SDK only exposes
    /// <c>Login(externalId, jwt)</c>, so this gates just the Login dialog's JWT field.
    /// </summary>
    public static bool ShowJwt => DotEnv.Get("SHOW_JWT").Trim() == "true";
}
