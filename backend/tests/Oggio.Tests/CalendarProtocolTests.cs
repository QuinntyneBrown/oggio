using System.Security.Authentication;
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
