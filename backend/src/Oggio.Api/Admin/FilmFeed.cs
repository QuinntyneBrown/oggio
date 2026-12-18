using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

namespace Oggio.Api;

public sealed class FilmFeed(FamilyDb db, TimeProvider clock, TmdbReader reader, IDataProtectionProvider protection)
{
    private const string Access = "tmdb-access";
    private readonly IDataProtector protector = protection.CreateProtector("Oggio.Tmdb.v1");
    private sealed record Connection(string Protected, string Suffix, DateTimeOffset Attempt, bool Failed);
    private DateTimeOffset Now => clock.GetUtcNow();
    private DateOnly Today => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeBySystemTimeZoneId(Now, "America/Toronto").DateTime);

    private async Task<T?> Load<T>(string id, CancellationToken token) where T : class =>
        await db.AdminDocuments.FindAsync([id], token) is { } row ? JsonSerializer.Deserialize<T>(row.Data) : null;

    private async Task Store(string id, object value, CancellationToken token)
    {
        var row = await db.AdminDocuments.FindAsync([id], token);
        if (row == null) db.AdminDocuments.Add(row = new() { Id = id, Data = "" });
        row.Data = JsonSerializer.Serialize(value);
        row.Version = Guid.NewGuid();
    }

    public async Task<string> Status(CancellationToken token)
    {
        var data = await Load<FilmCatalogue>(FeedStore.FilmKey, token);
        if (data == null) return "Not connected";
        if (!data.Settings.Enabled) return "Paused";
        if (Now - data.CheckedAt >= TimeSpan.FromHours(48)) return "Stale";
        if (await Load<Connection>(Access, token) is { Failed: true }) return "Failed";
        return data.Releases.Length == 0 ? "Empty" : "Healthy";
    }

    public async Task<object> View(CancellationToken token)
    {
        var account = await Load<Connection>(Access, token);
        var data = await Load<FilmCatalogue>(FeedStore.FilmKey, token);
        var today = Today;
        return new
        {
            account?.Suffix, account?.Attempt, account?.Failed, data?.CheckedAt,
            settings = data?.Settings ?? new FilmSettings(),
            films = data?.Releases.Where(f => Film.Rank(f.Certificate) >= 0 && f.Release >= today && f.Release < today.AddDays(30)) ?? [],
            // L2-392 criterion 5: each film's tags, by its number. They stay beside the films, which a refresh replaces.
            tags = await new ItemTagStore(db, TimeProvider.System).Of(TagRules.Film, token)
        };
    }

    public async Task<bool> Save(FilmSettings settings, CancellationToken token)
    {
        if (!settings.Valid || await Load<FilmCatalogue>(FeedStore.FilmKey, token) is not { } data) return false;
        await Store(FeedStore.FilmKey, data with { Settings = settings }, token);
        await db.SaveChangesAsync(token);
        return true;
    }

    public async Task<bool> Refresh(string? replacement, bool scheduled, CancellationToken token)
    {
        var account = await Load<Connection>(Access, token);
        if (account == null && replacement == null) return scheduled;
        var old = await Load<FilmCatalogue>(FeedStore.FilmKey, token);
        if (scheduled && (old?.Settings.Enabled != true || Now - account!.Attempt < TimeSpan.FromHours(1)
            || old.CheckedAt > Now.AddDays(-1)
            // A snapshot from a version that looked less far ahead is due now.
            && old.Days == FilmCatalogue.Horizon)) return true;

        // Claim this run with the document version before making requests on another replica.
        if (account != null && replacement == null)
        {
            account = account with { Attempt = Now };
            await Store(Access, account, token);
            await db.SaveChangesAsync(token);
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
        timeout.CancelAfter(TimeSpan.FromMinutes(3));
        FilmDownload[] downloads;
        string key;
        try
        {
            key = replacement ?? protector.Unprotect(account!.Protected);
            downloads = await reader.Read(key, Today, timeout.Token);
        }
        catch (Exception e) when (!token.IsCancellationRequested && e is HttpRequestException or JsonException
            or OperationCanceledException or CryptographicException)
        {
            if (account != null && replacement == null)
            {
                await Store(Access, account with { Failed = true }, token);
                await db.SaveChangesAsync(token);
            }
            return false;
        }

        var releases = downloads.Select(d => d.Film).ToArray();
        foreach (var id in (old?.Releases ?? []).Select(f => f.Id).Except(downloads.Where(d => d.Jpeg != null).Select(d => d.Film.Id)))
            if (await db.AdminDocuments.FindAsync([PosterKey(id)], token) is { } row) db.Remove(row);
        foreach (var download in downloads)
            if (download.Jpeg is { } jpeg) await Store(PosterKey(download.Film.Id), jpeg, token);
        await Store(FeedStore.FilmKey, new FilmCatalogue(Now, old?.Settings ?? new(), releases, FilmCatalogue.Horizon), token);
        await Store(Access, new Connection(protector.Protect(key), key[^4..], Now, false), token);
        await db.SaveChangesAsync(token);
        return true;
    }

    public static string PosterKey(int id) => $"tmdb-poster-{id}";
}
