using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

internal static class FamilyReport
{
    public static async Task<int> Run(string[] args, IServiceProvider services)
    {
        var all = args.Contains("--all");
        var days = 14;
        if (args is not [var file, ..] || string.IsNullOrWhiteSpace(file) || file.StartsWith("--", StringComparison.Ordinal) ||
            args[1..] is not ([] or ["--all"] or ["--days", _] or ["--days", _, "--all"] or ["--all", "--days", _]))
            return Usage();
        var position = Array.IndexOf(args, "--days");
        if (position >= 0 && (!int.TryParse(args[position + 1], NumberStyles.None, CultureInfo.InvariantCulture, out days)
            || days is < 1 or > 30)) return Usage();

        static int Usage()
        {
            Console.Error.WriteLine("Use --families <file.tsv> [--days 1-30] [--all].");
            return 2;
        }

        var catalog = services.GetRequiredService<Catalog>();
        FamilyQuery[] queries;
        try { queries = FamilyQuery.Read(File.ReadLines(file), catalog); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine(error is ArgumentException ? error.Message : "Cannot read the family file.");
            return 2;
        }

        if (!await services.GetRequiredService<FamilyDb>().Database.CanConnectAsync())
        {
            Console.Error.WriteLine("No local calendar yet. Run ingest first.");
            return 1;
        }
        var listings = await services.GetRequiredService<IListings>().Read(default);
        var now = DateTimeOffset.UtcNow;
        var results = FamilySearch.Find(queries, listings, services.GetRequiredService<ITravel>(), now, catalog, days);
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            asOf = now, days, all, listings = listings.Length, families = results.Select(row =>
            {
                var zone = TimeZoneInfo.FindSystemTimeZoneById(row.Zone);
                var options = all ? row.Options : row.Options.DistinctBy(o => o.Event.Title, StringComparer.OrdinalIgnoreCase).Take(3);
                return new
                {
                    row.Id, row.Zone, row.From, row.Through, eligible = row.Options.Length,
                    options = options.Select(o => new
                    {
                        o.Event.Title, o.Event.Venue, o.Event.PublisherVenue, start = TimeZoneInfo.ConvertTime(o.Event.Start, zone),
                        end = o.Event.UnknownEnd ? (DateTimeOffset?)null : TimeZoneInfo.ConvertTime(o.Event.End, zone),
                        o.Event.Url, o.Event.OrganizerUrl, o.Event.Price, o.Event.MinAge, o.Event.MaxAge,
                        o.Event.Audience, o.Event.ChildRequired, o.Event.Category, o.Event.Provider,
                        o.Minutes, o.Interests, o.Confidence, o.Event.VerifiedAt, o.Event.Facility, o.Supervision,
                        o.Event.StartConflict, o.Event.TicketQuote, o.Event.DonationRequested
                    })
                };
            })
        }, JsonSerializerOptions.Web));
        return 0;
    }
}
