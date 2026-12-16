using System.Security.Cryptography;
using System.Text;
namespace Oggio.Api;

public static class BrowserSession
{
    public const string Cookie = "__Host-oggio";
    public static CookieOptions Options => new() { HttpOnly = true, Secure = true, SameSite = SameSiteMode.Lax, Path = "/", MaxAge = TimeSpan.FromDays(365) };
    public static string Hash(string raw) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(raw)));
    /// <summary>Where the account session keeps the household it worked out for this request.</summary>
    internal const string Item = "oggio.household";
    /// <summary>
    /// The household this request opens. An API request has it worked out once, because a signed-in
    /// account or a lent cookie can name another household than the cookie's own hash (L2-160).
    /// </summary>
    public static string? Current(HttpContext context) =>
        context.Items.TryGetValue(Item, out var household) ? household as string :
        context.Request.Cookies[Cookie] is { Length: 64 } raw ? Hash(raw) : null;
    public static string Require(this HttpContext context) => Current(context) ?? throw new UnauthorizedAccessException();
}
