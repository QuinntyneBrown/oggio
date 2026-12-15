using System.Collections.Concurrent;
using System.Security.Authentication;

namespace Oggio.Infrastructure.Discovery;

// Used only by the local macOS launcher. SecureTransport cannot negotiate
// some modern HTTPS endpoints. Try TLS 1.3 only on its explicit protocol
// version error, never after a certificate, network or HTTP failure.
public sealed class CalendarProtocol(HttpMessageHandler primary,
    Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> tls13) : DelegatingHandler(primary)
{
    // Queries built by a paged adapter can contain a whole set of venue
    // identifiers. RefreshHandler pins the endpoint to the registered path.
    // Keep the normal public-link limit for the origin and path, and put a
    // separate ceiling on the encoded request including its query string.
    private const int MaxRequestLength = 8192;
    private readonly ConcurrentDictionary<string, bool> upgraded = new(StringComparer.OrdinalIgnoreCase);

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
    {
        if (request.Method != HttpMethod.Get || request.Content != null || request.RequestUri is not { } uri ||
            !uri.IsAbsoluteUri || uri.AbsoluteUri.Length > MaxRequestLength ||
            !Facts.PublicLink(uri.GetLeftPart(UriPartial.Path)) || uri.Fragment.Length != 0)
            throw new HttpRequestException("Expected a public calendar request.");
        if (!upgraded.ContainsKey(uri.IdnHost))
        {
            try { return await base.SendAsync(request, token); }
            catch (HttpRequestException e) when (e.HttpRequestError == HttpRequestError.SecureConnectionError &&
                e.InnerException is AuthenticationException { InnerException.Message: "bad protocol version" })
            {
                token.ThrowIfCancellationRequested();
            }
        }
        var result = await tls13(request, token);
        upgraded.TryAdd(uri.IdnHost, true);
        return result;
    }
}
