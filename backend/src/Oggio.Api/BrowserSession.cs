using System.Security.Cryptography;
using System.Text;
namespace Oggio.Api;

public static class BrowserSession
{
    public const string Cookie = "__Host-oggio";
    public static CookieOptions Options => new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = TimeSpan.FromDays(365) };
    public static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    public static string? Current(HttpContext context) => context.Request.Cookies[Cookie] is { Length: 64 } raw ? Hash(raw) : null;
    public static string Require(this HttpContext context) => Current(context) ?? throw new UnauthorizedAccessException();
}
