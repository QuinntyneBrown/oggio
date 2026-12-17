using System.Collections.Concurrent;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Oggio.Domain;

namespace Oggio.Infrastructure.Discovery;

public sealed record FilmDownload(Film Film, byte[] Jpeg);

public sealed class TmdbReader(HttpClient http)
{
    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };
    private sealed record Page(int TotalPages, Movie[] Results);
    private sealed record Movie(int Id, bool? Adult, string? Title, int Runtime, string? PosterPath, Genre[]? Genres, string? Overview);
    private sealed record Genre(string Name);
    private sealed record Dates(Country[] Results);
    private sealed record Country([property: System.Text.Json.Serialization.JsonPropertyName("iso_3166_1")] string Iso31661, Opening[] ReleaseDates);
    private sealed record Opening(int Type, string? Certification, DateTimeOffset ReleaseDate);

    private async Task<T> Get<T>(string path, string key, CancellationToken token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "https://api.themoviedb.org/3/movie/" + path);
        request.Headers.Authorization = new("Bearer", key);
        using var response = await http.SendAsync(request, token);
        response.EnsureSuccessStatusCode();
        return JsonSerializer.Deserialize<T>(await response.Content.ReadAsByteArrayAsync(token), Json) ?? throw new JsonException();
    }

    public async Task<FilmDownload[]> Read(string key, DateOnly today, CancellationToken token)
    {
        var ids = new HashSet<int>();
        foreach (var list in new[] { "now_playing", "upcoming" })
        {
            for (var page = 1; ; page++)
            {
                var batch = await Get<Page>($"{list}?region=CA&page={page}", key, token);
                if (batch.Results == null || batch.TotalPages is < 0 or > 25 || batch.Results.Length > 20)
                    throw new JsonException();
                foreach (var item in batch.Results)
                    if (item is { Id: > 0, Adult: not true }) ids.Add(item.Id);
                if (page >= batch.TotalPages) break;
            }
        }

        var films = new ConcurrentBag<FilmDownload>();
        await Parallel.ForEachAsync(ids, new ParallelOptions { MaxDegreeOfParallelism = 4, CancellationToken = token },
            async (id, ct) =>
            {
                await Task.Delay(160, ct);
                var dates = await Get<Dates>($"{id}/release_dates", key, ct);
                var openings = (dates.Results ?? throw new JsonException()).Where(c => c.Iso31661 == "CA")
                    .SelectMany(c => c.ReleaseDates ?? throw new JsonException()).Where(d => d.Type is 2 or 3).ToArray();
                if (openings.Length == 0) return;
                var release = DateOnly.FromDateTime(openings.Min(d => d.ReleaseDate).Date);
                var ratings = openings.Select(d => d.Certification?.Trim()).Where(s => !string.IsNullOrEmpty(s)).ToArray();
                if (release < today.AddDays(-21) || release > today.AddDays(30) || ratings.Length == 0 ||
                    ratings.Any(r => Film.Rank(r) < 0)) return;
                var movie = await Get<Movie>(id.ToString(CultureInfo.InvariantCulture), key, ct);
                if (movie.Id != id || movie.Adult != false || movie.Runtime is <= 0 or > 600 ||
                    string.IsNullOrWhiteSpace(movie.Title) || movie.Title.Length > 240 ||
                    !Regex.IsMatch(movie.PosterPath ?? "", @"\A/[a-zA-Z0-9_-]{1,100}\.jpg\z")) return;

                using var poster = await http.GetAsync("https://image.tmdb.org/t/p/w342" + movie.PosterPath, ct);
                if (poster.StatusCode == System.Net.HttpStatusCode.NotFound) return;
                poster.EnsureSuccessStatusCode();
                var bytes = await poster.Content.ReadAsByteArrayAsync(ct);
                if (poster.Content.Headers.ContentType?.MediaType != "image/jpeg" || bytes is not [255, 216, 255, ..]) return;
                var genres = string.Join(", ", (movie.Genres ?? []).Take(3).Select(g => g.Name));
                films.Add(new(new(id, movie.Title.Trim(), ratings.MaxBy(Film.Rank)!, movie.Runtime, release,
                    $"/api/films/{id}/poster", genres, movie.Overview ?? ""), bytes));
            });
        return [.. films.OrderBy(x => x.Film.Release).ThenBy(x => x.Film.Id)];
    }
}
