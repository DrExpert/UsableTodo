namespace TodoApi.Services.Auth;

public static class AuthCookie
{
    public const string Name = "__Host-todoapi";
    public const string AntiforgeryName = "__Host-todoapi-antiforgery";

    public static CookieOptions CreateOptions() => new()
    {
        HttpOnly = true,
        Secure = true,
        SameSite = SameSiteMode.Strict,
        Path = "/",
        IsEssential = true
    };
}
