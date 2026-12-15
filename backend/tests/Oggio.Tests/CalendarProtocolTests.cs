// Acceptance Test
// Traces to: L2-055
// Description: Verify protocol handling stays within the registered public address, bounds the request and remembers only a confirmed host issue.
using System.Security.Authentication;
using Oggio.Application.Discovery;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class CalendarProtocolTests
{
    private sealed class Primary(string error) : HttpMessageHandler
    {
        public int Calls { get; private set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Calls++;
            if (error == "response") return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.Forbidden));
            throw new HttpRequestException(HttpRequestError.SecureConnectionError, "Handshake",
                new AuthenticationException("Failed", new Exception(error)));
        }
    }

    [Fact]
    public async Task SupportsTheRegisteredVenueQueryWithoutRelaxingPublicEventLinks()
    {
        var national = Registry.Load().Sources.Single(s => s.Format == "artsdata");
        var uri = new ArtsdataAdapter(LocalData.Load()).Page(national, new(2032, 7, 1), null);
        var primary = new Primary("response");
        using var client = new HttpClient(new CalendarProtocol(primary, (_, _) => throw new InvalidOperationException()));
        using var response = await client.GetAsync(uri);
        Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
        var query = new Uri("https://events.example.org/calendar?locations=" + new string('a', 3500));
        Assert.False(Facts.PublicLink(query.AbsoluteUri));
        using var second = await client.GetAsync(query);
        Assert.Equal(2, primary.Calls);
    }

    [Theory]
    [InlineData("https://events.example.org/calendar?", 8192)]
    [InlineData("https://events.example.org/", 2100)]
    [InlineData("https://events.example.org/#", 2500)]
    [InlineData("https://user@events.example.org/calendar?", 2500)]
    [InlineData("https://localhost/calendar?", 2500)]
    [InlineData("https://events.example.org:9912/calendar?", 2500)]
    [InlineData("http://events.example.org/calendar?", 2500)]
    public async Task BoundsTheWholeRequestAndStillChecksItsPublicAddress(string address, int length)
    {
        var primary = new Primary("response");
        using var client = new HttpClient(new CalendarProtocol(primary, (_, _) => throw new InvalidOperationException()));
        await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(address + new string('a', length)));
        Assert.Equal(0, primary.Calls);
    }

    [Fact]
    public async Task RemembersOnlyTheHostWithAConfirmedProtocolIssue()
    {
        var primary = new Primary("bad protocol version");
        var requests = new List<Uri>();
        using var client = new HttpClient(new CalendarProtocol(primary, (request, _) =>
        {
            requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage());
        }));
        using var policy = await client.GetAsync("https://events.example.org/robots.txt");
        using var page = await client.GetAsync("https://events.example.org/calendar");
        using var other = await client.GetAsync("https://other.example.org/robots.txt");
        Assert.Equal(2, primary.Calls);
        Assert.Equal(["/robots.txt", "/calendar", "/robots.txt"], requests.Select(url => url.AbsolutePath));
    }

    [Theory]
    [InlineData("untrusted certificate")]
    [InlineData("wrong host")]
    [InlineData("response")]
    public async Task DoesNotRetryTrustErrorsOrHttpResponses(string failure)
    {
        var primary = new Primary(failure);
        using var client = new HttpClient(new CalendarProtocol(primary, (_, _) => throw new InvalidOperationException()));
        const string uri = "https://events.example.org/calendar";
        if (failure == "response")
        {
            using var response = await client.GetAsync(uri);
            Assert.Equal(System.Net.HttpStatusCode.Forbidden, response.StatusCode);
        }
        else await Assert.ThrowsAsync<HttpRequestException>(() => client.GetAsync(uri));
        Assert.Equal(1, primary.Calls);
    }
}
