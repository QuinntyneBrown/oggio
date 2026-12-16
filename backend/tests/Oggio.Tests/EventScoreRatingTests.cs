// Acceptance Test
// Traces to: L2-122, L2-123
// Description: A configured rating service sees facts alone and must return exactly five safe factor ratings.
using System.Net;
using System.Text.Json;
using Oggio.Domain;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

public class EventScoreRatingTests
{
    internal static readonly DateTimeOffset Now = new(2026, 12, 15, 20, 0, 0, TimeSpan.Zero);
    internal static readonly Evidence[] Inputs = new[] { "listing: ages 3+, admission 12", "review: 5/5", "venue: step-free",
        "run: 2026-01-01", "run: 2026-02-02" }.Select(f => new Evidence(f, "https://venue.example.org", Now)).ToArray();
    internal static string Ratings(string reason = "Strong for families.") =>
        JsonSerializer.Serialize(EventScore.Factors.Zip(new[] { 94, 96, 88, 90, 70 })
            .Reverse().ToDictionary(x => x.First.Label, x => new { rating = x.Second, reason }));

    [Fact]
    public async Task SendsOnlyFactsAndOrdersValidatedResultsByWeight()
    {
        using var handler = new Model(_ => Ratings(new string('x', 160)));
        using var http = new HttpClient(handler);
        var result = await Rater(http).Rate(Inputs, default);
        Assert.NotNull(result);
        Assert.Equal([94, 96, 88, 90, 70], result.Select(f => f.Rating));
        var request = Assert.Single(handler.Messages);
        Assert.Equal(Inputs.Select(i => i.Fact), JsonSerializer.Deserialize<string[]>(request));
        Assert.DoesNotContain("example.org", request);
    }

    [Fact]
    public async Task StrictShapeAndTextValidationPrecedeCalculation()
    {
        var good = Ratings();
        foreach (var invalid in new[]
        {
            "not json", "null", "[]", "{}", good.Replace("Value", "Total"),
            good.Replace("Strong for families.", "\\ud800"),
            good.Replace("94", "-1"), good.Replace("94", "101"), good.Replace("94", "94.5"),
            good.Replace("94", "\"94\""), good.Replace("94", "94,\"rating\":12"),
            good.Replace("94", "94,\"finalScore\":99"), good[..^1] + ",\"score\":91}",
            Ratings(""), Ratings("   "), Ratings(new string('a', 161)), Ratings("<b>great</b>"),
            Ratings("Details at https://example.org"), Ratings("www.example.org"), Ratings("line\nbreak")
        })
        {
            using var handler = new Model(_ => invalid);
            using var http = new HttpClient(handler);
            Assert.Null(await Rater(http).Rate(Inputs, default));
            Assert.Equal(3, handler.Messages.Count);
        }
    }

    [Fact]
    public async Task AcceptsAValidRetryButStopsOnTimeout()
    {
        using var handler = new Model(i => i <= 2 ? "{}" : i == 3 ? Ratings() : throw new TaskCanceledException());
        using var http = new HttpClient(handler);
        Assert.NotNull(await Rater(http).Rate(Inputs, default));
        Assert.Null(await Rater(http).Rate(Inputs, default));
        Assert.Equal(4, handler.Messages.Count);
    }

    internal static FactorRater Rater(HttpClient client) => new(client, new("https://model.example.org/ratings"),
        "fixture-model", "fixture-secret");

    internal sealed class Model(Func<int, string> reply) : HttpMessageHandler
    {
        public List<string> Messages { get; } = [];

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal("model.example.org", request.RequestUri!.Host);
            Assert.False(request.Headers.Contains("Cookie"));
            var body = await request.Content!.ReadAsStringAsync(token);
            Assert.DoesNotContain("fixture-secret", body);
            using var input = JsonDocument.Parse(body);
            var messages = input.RootElement.GetProperty("messages");
            Assert.Equal(2, messages.GetArrayLength());
            Messages.Add(messages[1].GetProperty("content").GetString()!);
            var content = reply(Messages.Count);
            return new(HttpStatusCode.OK)
            {
                Content = new StringContent(JsonSerializer.Serialize(new { choices = new[] { new { message = new { content } } } }))
            };
        }
    }
}
