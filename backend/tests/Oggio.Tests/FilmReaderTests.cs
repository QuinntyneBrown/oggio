// Acceptance Test
// Traces to: L2-277, L2-317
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
        var film = Assert.Single(feed, f => f.Film.Release == new DateOnly(2026, 12, 18));
        Assert.Equal("Fox", film.Film.Title);
        Assert.Equal(new DateOnly(2026, 12, 18), film.Film.Release);
        Assert.Equal("14A", film.Film.Certificate);
        Assert.Equal(107, film.Film.Runtime);
        Assert.NotEmpty(film.Jpeg!);
        Assert.Equal(4, stub.Lists);
        Assert.Equal(1, stub.FoxDates);
    }

    [Fact]
    public async Task FindsFilmsMonthsAheadBeforeTheyHaveARating()
    {
        var feed = await new TmdbReader(new HttpClient(new TmdbStub())).Read("secret-token", new(2026, 12, 18), default);
        Assert.Equal(["Fox", "Summer Heroes", "Far Planet"], feed.Select(f => f.Film.Title));
        var (summer, planet) = (feed[1], feed[2]);
        Assert.Equal((new DateOnly(2027, 7, 2), "", 0, false), (summer.Film.Release, summer.Film.Certificate, summer.Film.Runtime, summer.Film.Expected));
        Assert.Equal("/api/films/4/poster", summer.Film.Poster);
        // Only the United States lists a date. Its rating is not used, and a missing poster does not hide the film.
        Assert.Equal((new DateOnly(2027, 7, 16), "", true), (planet.Film.Release, planet.Film.Certificate, planet.Film.Expected));
        Assert.Equal("", planet.Film.Poster);
        Assert.Null(planet.Jpeg);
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
                Assert.Contains(url.PathAndQuery, new[] { "/t/p/w342/fox.jpg", "/t/p/w185/summer.jpg" });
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
            if (url.AbsolutePath == "/3/discover/movie")
            {
                Assert.Matches(@"^\?region=(CA|US)&with_release_type=2%7C3&include_adult=false&sort_by=popularity\.desc" +
                    @"&release_date\.gte=20\d\d-\d\d-\d\d&release_date\.lte=20\d\d-\d\d-\d\d&page=1$", url.Query);
                // Film 6 opens after the horizon and film 7 has already opened in the United States alone.
                return Json(new { total_pages = 1, results = new[] { new { id = 1 }, new { id = 4 }, new { id = 5 }, new { id = 6 }, new { id = 7 } } });
            }
            Assert.Equal("", url.Query);
            if (url.AbsolutePath.EndsWith("/release_dates", StringComparison.Ordinal))
            {
                if (url.AbsolutePath == "/3/movie/1/release_dates") Interlocked.Increment(ref FoxDates);
                object On(int type, string certification, string date) => new { type, certification, release_date = date + "T00:00:00.000Z" };
                object Date(int type, string certification, int day) => On(type, certification, $"2026-12-{day}");
                object Country(string iso_3166_1, params object[] release_dates) => new { iso_3166_1, release_dates };
                if (url.AbsolutePath.Split('/')[3] is ("4" or "5" or "6" or "7") and var film)
                    return Json(new { results = new[] { film switch
                    {
                        "4" => Country("CA", On(3, "", "2027-07-02")),
                        "5" => Country("US", On(3, "PG-13", "2027-07-16")),
                        "6" => Country("CA", On(3, "PG", "2028-07-02")),
                        _ => Country("US", On(3, "PG", "2026-12-18"))
                    } } });
                return Json(new { results = new[] { Country("US", Date(3, "G", 10)), url.AbsolutePath switch
                {
                    "/3/movie/1/release_dates" => Country("CA", Date(4, "G", 12), Date(3, "PG", 20), Date(2, "14A", 18)),
                    "/3/movie/2/release_dates" => Country("CA", Date(4, "PG", 18)),
                    _ => Country("CA", Date(3, "", 18))
                } } });
            }
            if (url.AbsolutePath == "/3/movie/4")
                return Json(new { id = 4, title = "Summer Heroes", adult = false, runtime = 0, poster_path = "/summer.jpg" });
            if (url.AbsolutePath == "/3/movie/5")
                return Json(new { id = 5, title = "Far Planet", adult = false, runtime = 0, genres = new[] { new { name = "Horror" } } });
            Assert.Equal("/3/movie/1", url.AbsolutePath);
            return Json(new { id = 1, title = "Fox", adult = false, runtime = 107, poster_path = "/fox.jpg" });
        }
    }
}
