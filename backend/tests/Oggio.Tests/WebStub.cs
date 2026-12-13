namespace Oggio.Tests;

public class WebStub(string robots) : HttpMessageHandler
{
    public List<HttpRequestMessage> Calls { get; } = [];
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        Calls.Add(request);
        if (request.RequestUri?.AbsolutePath == "/robots.txt") return Task.FromResult(new HttpResponseMessage() { Content = new StringContent(robots) });
        return Task.FromResult(new HttpResponseMessage(System.Net.HttpStatusCode.NotModified));
    }
}
