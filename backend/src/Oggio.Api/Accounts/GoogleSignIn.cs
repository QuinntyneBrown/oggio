using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Oggio.Api.Accounts;

/// <summary>
/// L2-161: the OpenID Connect authorization code flow with Google, with PKCE, <c>state</c> and
/// <c>nonce</c>. It asks only for <c>openid email profile</c>, keeps no token, and returns just
/// what Google verified about the person.
/// </summary>
public sealed class GoogleSignIn(IHttpClientFactory clients, IConfiguration config, TimeProvider clock)
{
    /// <summary>The HTTP client for Google. A call that takes over ten seconds fails (L2-168).</summary>
    public const string Client = "google-sign-in";
    private const string Authorize = "https://accounts.google.com/o/oauth2/v2/auth";
    private const string Exchange = "https://oauth2.googleapis.com/token";
    private const string Certificates = "https://www.googleapis.com/oauth2/v3/certs";
    private static readonly string[] Issuers = ["https://accounts.google.com", "accounts.google.com"];
    private static readonly TimeSpan Skew = TimeSpan.FromMinutes(2);
    /// <summary>
    /// L2-168: one deadline for the exchange, signing keys and any key refresh.
    /// </summary>
    public TimeSpan Patience { get; set; } = TimeSpan.FromSeconds(10);
    private readonly SemaphoreSlim gate = new(1, 1);
    private IList<SecurityKey>? keys;
    private DateTimeOffset keysUntil;

    /// <summary>L2-158: with no Google client set, sign-in is switched off and nothing else changes.</summary>
    public bool Configured => !string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(config["Accounts:Google:ClientSecret"]);

    private string? ClientId => config["Accounts:Google:ClientId"];

    /// <summary>A URL-safe random value of 256 bits.</summary>
    public static string Random() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

    /// <summary>Google's sign-in address for one attempt. Nothing about the household goes with it.</summary>
    public string Address(string redirect, string state, string nonce, string verifier, bool choose)
    {
        var challenge = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        var query = new Dictionary<string, string?>
        {
            ["client_id"] = ClientId, ["redirect_uri"] = redirect, ["response_type"] = "code",
            ["scope"] = "openid email profile", ["state"] = state, ["nonce"] = nonce,
            ["code_challenge"] = challenge, ["code_challenge_method"] = "S256",
        };
        if (choose) query["prompt"] = "select_account";
        return QueryHelpers.AddQueryString(Authorize, query);
    }

    /// <summary>
    /// Exchanges the code and checks Google's answer: the ID token's signature, issuer, audience,
    /// expiry and nonce, and that Google verified the email. Null means the answer cannot be trusted.
    /// The tokens are dropped here.
    /// </summary>
    public async Task<GoogleIdentity?> Redeem(string code, string verifier, string redirect, string nonce, CancellationToken token)
    {
        using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);
        deadline.CancelAfter(Patience);
        var limit = deadline.Token;
        try
        {
            using var http = clients.CreateClient(Client);
            using var answer = await http.PostAsync(Exchange, new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code", ["code"] = code, ["code_verifier"] = verifier,
                ["client_id"] = ClientId!, ["client_secret"] = config["Accounts:Google:ClientSecret"]!,
                ["redirect_uri"] = redirect,
            }), limit);
            if (!answer.IsSuccessStatusCode) return null;
            using var body = JsonDocument.Parse(await answer.Content.ReadAsStringAsync(limit));
            if (body.RootElement.ValueKind != JsonValueKind.Object || !body.RootElement.TryGetProperty("id_token", out var value) ||
                value.ValueKind != JsonValueKind.String || value.GetString() is not { Length: > 0 } identity) return null;
            var claims = await Check(http, identity, refresh: false, limit) ?? await Check(http, identity, refresh: true, limit);
            if (claims == null || Text(claims, "nonce") != nonce) return null;
            if (!(claims.TryGetValue("email_verified", out var verified) && verified is true or "true")) return null;
            if (Text(claims, "sub") is not { Length: > 0 and <= 255 } subject || Text(claims, "email") is not { Length: > 0 and <= 320 } email)
                return null;
            var name = Text(claims, "name") is { Length: > 0 } given ? given : email.Split('@')[0];
            return new(subject, email, name.Length > 200 ? name[..200] : name, Picture(Text(claims, "picture")));
        }
        catch (Exception error) when (error is HttpRequestException or OperationCanceledException or JsonException or SecurityTokenException)
        {
            // L2-158: an unreachable or slow Google and a malformed answer all read as one failure.
            // Only the visitor going away is passed on.
            if (token.IsCancellationRequested) throw;
            return null;
        }
    }

    /// <summary>L2-181: only a Google-hosted https picture address of at most 512 characters is kept.</summary>
    internal static string? Picture(string? address)
    {
        if (address is not { Length: > 0 and <= 512 } || !Uri.TryCreate(address, UriKind.Absolute, out var uri) ||
            !uri.IsWellFormedOriginalString() || uri.Scheme != Uri.UriSchemeHttps || !uri.IsDefaultPort || uri.UserInfo.Length != 0)
            return null;
        return uri.Host == "googleusercontent.com" || uri.Host.EndsWith(".googleusercontent.com", StringComparison.Ordinal)
            ? address : null;
    }

    private static string? Text(IDictionary<string, object> claims, string name) =>
        claims.TryGetValue(name, out var value) ? value as string : null;

    private async Task<IDictionary<string, object>?> Check(HttpClient http, string identity, bool refresh, CancellationToken token)
    {
        var now = clock.GetUtcNow().UtcDateTime;
        var result = await new JsonWebTokenHandler().ValidateTokenAsync(identity, new TokenValidationParameters
        {
            ValidIssuers = Issuers, ValidAudience = ClientId, IssuerSigningKeys = await Keys(http, refresh, token),
            ValidAlgorithms = [SecurityAlgorithms.RsaSha256], RequireSignedTokens = true, RequireExpirationTime = true,
            // The injected clock decides, so a test can move time.
            LifetimeValidator = (starts, ends, _, _) => ends is { } end && end > now - Skew && (starts is not { } start || start < now + Skew),
        });
        return result.IsValid ? result.Claims : null;
    }

    /// <summary>Google's signing keys, kept for an hour and fetched again when a token names a newer one.</summary>
    private async Task<IList<SecurityKey>> Keys(HttpClient http, bool refresh, CancellationToken token)
    {
        await gate.WaitAsync(token);
        try
        {
            if (keys == null || refresh || clock.GetUtcNow() >= keysUntil)
            {
                var json = await http.GetStringAsync(Certificates, token);
                // An invalid key set must not replace the previous keys or escape as an Oggio error.
                try { keys = new JsonWebKeySet(json).GetSigningKeys(); }
                catch (ArgumentException) { return []; }
                keysUntil = clock.GetUtcNow().AddHours(1);
            }
            return keys;
        }
        finally { gate.Release(); }
    }
}
