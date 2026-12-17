// Acceptance Test
// Traces to: L2-277
// Description: Read only Canadian cinema openings and download posters without forwarding credentials.
using System.Net;
using System.Net.Http.Json;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Tests;

public class FilmReaderTests
{
    [Fact]
    public async Task CanadianCinemaOnly()
    {
        var stub = new TmdbStub();
        var feed = await new TmdbReader(new HttpClient(stub)).Read("secret-token", new(2026, 12, 18), default);
        var film = Assert.Single(feed);
        Assert.Equal("Fox", film.Film.Title);
        Assert.Equal(new DateOnly(2026, 12, 18), film.Film.Release);
        Assert.Equal("14A", film.Film.Certificate);
        Assert.Equal(107, film.Film.Runtime);
        Assert.NotEmpty(film.Jpeg);
        Assert.Equal(4, stub.Lists);
        Assert.Equal(1, stub.FoxDates);
    }

    internal sealed class TmdbStub : HttpMessageHandler
    {
        public int Lists;
        public int FoxDates;
        public bool Fail { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var url = request.RequestUri!;
            Assert.Equal("https", url.Scheme);
            if (url.Host == "image.tmdb.org")
            {
                Assert.Null(request.Headers.Authorization);
                Assert.Equal("/t/p/w342/fox.jpg", url.PathAndQuery);
                return Task.FromResult(new HttpResponseMessage { Content = new ByteArrayContent([255, 216, 255, 217])
                    { Headers = { ContentType = new("image/jpeg") } } });
            }
            Assert.Equal("api.themoviedb.org", url.Host);
            Assert.Equal("Bearer secret-token", request.Headers.Authorization?.ToString());
            if (Fail) return Task.FromResult(new HttpResponseMessage(HttpStatusCode.TooManyRequests));
            static Task<HttpResponseMessage> Json(object body) =>
                Task.FromResult(new HttpResponseMessage { Content = JsonContent.Create(body) });
            if (url.AbsolutePath is "/3/movie/now_playing" or "/3/movie/upcoming")
            {
                Interlocked.Increment(ref Lists);
                Assert.Matches(@"^\?region=CA&page=[12]$", url.Query);
                return Json(new { total_pages = 2, results = url.Query.EndsWith('1') ?
                    new[] { new { id = 2 }, new { id = 3 } } : [new { id = 1 }] });
            }
            Assert.Equal("", url.Query);
            if (url.AbsolutePath.EndsWith("/release_dates", StringComparison.Ordinal))
            {
                if (url.AbsolutePath == "/3/movie/1/release_dates") Interlocked.Increment(ref FoxDates);
                object Date(int type, string certification, int day) =>
                    new { type, certification, release_date = $"2026-12-{day}T00:00:00.000Z" };
                object Country(string iso_3166_1, params object[] release_dates) => new { iso_3166_1, release_dates };
                return Json(new { results = new[] { Country("US", Date(3, "G", 10)), url.AbsolutePath switch
                {
                    "/3/movie/1/release_dates" => Country("CA", Date(4, "G", 12), Date(3, "PG", 20), Date(2, "14A", 18)),
                    "/3/movie/2/release_dates" => Country("CA", Date(4, "PG", 18)),
                    _ => Country("CA", Date(3, "", 18))
                } } });
            }
            Assert.Equal("/3/movie/1", url.AbsolutePath);
            return Json(new { id = 1, title = "Fox", adult = false, runtime = 107, poster_path = "/fox.jpg" });
        }
    }
}
