using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Discovery;

internal static class FamilyReport
{
    public static async Task<int> School(string[] args, IServiceProvider services)
    {
        var approved = services.GetRequiredService<Registry>().SchoolCalendars.Where(s => s.Approved).ToArray();
        if (args is not [var region, var release] || !TimeOnly.TryParseExact(release, "HH:mm",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out var time) ||
            approved.FirstOrDefault(s => s.Region.Equals(region, StringComparison.OrdinalIgnoreCase)) is not { } calendar)
        {
            Console.Error.WriteLine("Use --school-release <region> HH:mm. Regions include " +
                string.Join(", ", approved.Select(s => s.Region)) + ".");
            return 2;
        }
        try
        {
            using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var plan = await SchoolHolidays.Read(services.GetRequiredService<IFetcher>(), calendar, time, limit.Token);
            Console.WriteLine(plan.Json());
            return 0;
        }
        catch (Exception error) when (error is IOException or InvalidDataException or HttpRequestException or OperationCanceledException)
        {
            Console.Error.WriteLine("Could not verify school holidays. Check the published calendar at " + calendar.Url);
            return 1;
        }
    }

    public static async Task<int> Run(string[] args, IServiceProvider services)
    {
        var all = false;
        var inventory = false;
        var plan = false;
        string? availabilityPath = null;
        string? originsPath = null;
        string? walkwaysPath = null;
        int? backupMinutes = null;
        var days = 14;
        static bool IsPath(string value) => !string.IsNullOrWhiteSpace(value) && !value.StartsWith("--", StringComparison.Ordinal);
        if (args is not [var file, ..] || !IsPath(file)) return Usage();
        var seen = new HashSet<string>();
        for (var i = 1; i < args.Length; i++)
        {
            var key = args[i];
            if (!seen.Add(key)) return Usage();
            if (key == "--all") all = true;
            else if (key == "--inventory") inventory = true;
            else if (key == "--recheck-plan") plan = true;
            else if (key == "--backup" && ++i < args.Length && int.TryParse(args[i], NumberStyles.None,
                CultureInfo.InvariantCulture, out var minutes) && minutes is >= 0 and <= 240) backupMinutes = minutes;
            else if (key == "--days" && ++i < args.Length && int.TryParse(args[i], NumberStyles.None,
                CultureInfo.InvariantCulture, out days) && days is >= 1 and <= 30) continue;
            else if (key == "--availability" && ++i < args.Length && IsPath(args[i])) availabilityPath = args[i];
            else if (key == "--origins" && ++i < args.Length && IsPath(args[i])) originsPath = args[i];
            else if (key == "--walkways" && ++i < args.Length && IsPath(args[i])) walkwaysPath = args[i];
            else return Usage();
        }
        if (walkwaysPath != null && originsPath == null || inventory && !all) return Usage();

        static int Usage()
        {
            Console.Error.WriteLine("Use --families <file.tsv> [--days 1-30] [--all [--inventory]] [--recheck-plan] [--backup 0-240] [--availability <file.json>] [--origins <file.json> [--walkways <file.geojsonseq>]].");
            return 2;
        }

        var catalog = services.GetRequiredService<Catalog>();
        FamilyQuery[] queries;
        FamilyAvailability? availability = null;
        var travel = services.GetRequiredService<ITravel>();
        MappedWalks? walks = null;
        try
        {
            using var origins = originsPath == null ? null : File.OpenRead(originsPath);
            queries = FamilyQuery.Read(File.ReadLines(file), catalog, origins);
            if (walkwaysPath != null)
                walks = MappedWalks.Read(File.ReadLines(walkwaysPath), travel, queries);
            if (availabilityPath != null)
            {
                using var json = File.OpenRead(availabilityPath);
                availability = FamilyAvailability.Read(json, queries);
            }
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
        {
            Console.Error.WriteLine(error is ArgumentException ? error.Message : "Cannot read a local family search file.");
            return 2;
        }

        if (!await services.GetRequiredService<FamilyDb>().Database.CanConnectAsync())
        {
            Console.Error.WriteLine("No local calendar yet. Run ingest first.");
            return 1;
        }
        var store = services.GetRequiredService<IListings>();
        var calendar = inventory ? await store.ReadInventory(default) : new(await store.Read(default), []);
        var listings = calendar.Listings;
        var now = DateTimeOffset.UtcNow;
        FamilyResult[] Search(Listing[] items) => FamilySearch.Find(queries, items, walks ?? travel, now, catalog, days, availability);
        FamilyResult[] results;
        try { results = Search(listings); }
        catch (ArgumentException error)
        {
            Console.Error.WriteLine(error.Message);
            return 2;
        }
        Console.WriteLine(JsonSerializer.Serialize(new
        {
            asOf = now, days, all, backupMinutes, listings = listings.Length,
            recheckPlans = plan ? await FamilyRechecks.Read(
                CalendarReach.Select(services.GetRequiredService<Registry>().Sources, queries),
                services.GetRequiredService<IFeedStore>(), catalog, now, results, Search, default) : null,
            // Keep the pre-filter evidence on the same read and clock as the
            // family results. A publisher venue needs its exact event URL.
            inventory = inventory ? listings.Select(e => new
            {
                e.Title, e.Venue, e.Start, end = e.UnknownEnd ? (DateTimeOffset?)null : e.End,
                e.PublisherVenue, url = e.PublisherVenue == null ? null : e.Url
            }) : null,
            pendingAudience = inventory ? calendar.PendingAudience.Where(e => e.Start >= now) : null,
            localOrigins = queries.Count(q => q.LocalOrigin),
            walkingMap = walks == null ? null : new
            {
                attribution = "Overture Maps transportation, © OpenStreetMap contributors, ODbL. Data from TomTom.",
                terms = "https://docs.overturemaps.org/attribution/",
                notice = "Estimates allow short gaps to a public path. Confirm entrances, construction and conditions. A missing path time means the route was not verified."
            },
            availability = availability == null ? null : new { availability.Coverage, availability.Attribution,
                availability.TravelBufferPercent, availability.ArriveEarlyMinutes, availability.MinimumNoticeMinutes,
                availability.RequireScheduleCheck },
            families = results.Select((row, index) =>
            {
                var query = queries[index];
                var zone = TimeZoneInfo.FindSystemTimeZoneById(row.Zone);
                var options = all ? row.Options : row.Shortlist();
                bool HasRoute(Listing e) => !query.Walk || walks == null || walks.Estimate(query.Origin, e).PathMinutes != null;
                var backup = backupMinutes is { } delay ? FamilyBackup.Find(row, now, delay, HasRoute) : null;
                var earlier = backup == null && backupMinutes is { } change
                    ? FamilyBackup.FindEarlier(row, now, change, HasRoute) : null;
                object Describe(FamilyOption o) => new
                {
                    o.Event.Title, o.Event.Venue, o.Event.PublisherVenue, start = TimeZoneInfo.ConvertTime(o.Event.Start, zone),
                    end = o.Event.UnknownEnd ? (DateTimeOffset?)null : TimeZoneInfo.ConvertTime(o.Event.End, zone),
                    programmeWindow = o.Event.ProgrammeWindow is { } window ? new ProgrammeWindow(
                        TimeZoneInfo.ConvertTime(window.Start, zone), TimeZoneInfo.ConvertTime(window.End, zone)) : null,
                    registerBy = o.Event.RegisterBy is { } by ? TimeZoneInfo.ConvertTime(by, zone) : (DateTimeOffset?)null,
                    o.Event.Url, o.Event.OrganizerUrl, o.Event.VenueCalendarUrl, o.Event.Price, o.Event.MinAge, o.Event.MaxAge,
                    o.Event.Audience, o.Event.BirthToMonths, o.Event.ChildRequired, o.Event.Category, o.Event.Provider,
                    o.Minutes, o.Interests, o.Confidence, o.Event.VerifiedAt, o.Event.PublisherUpdatedAt,
                    walking = query.Walk ? walks?.Estimate(query.Origin, o.Event) : null,
                    o.Event.Facility, o.Supervision,
                    o.Event.StartConflict, o.Event.TicketQuote, o.Event.DonationRequested, o.Event.Corroboration, o.Trip,
                    earlierPart = o.EarlierPart is { } prior
                        ? prior with { Start = TimeZoneInfo.ConvertTime(prior.Start, zone) } : null
                };
                return new
                {
                    row.Id, row.Zone, row.From, row.Through, eligible = row.Options.Length,
                    options = options.Select(Describe),
                    backup = backup == null ? null : new
                    {
                        backup.Rank, backup.DecisionAt, backup.LeaveBy, option = Describe(backup.Option)
                    },
                    earlierChoice = earlier == null ? null : new
                    {
                        earlier.Rank, earlier.LeaveBy, earlier.FallbackLeaveBy, option = Describe(earlier.Option)
                    }
                };
            })
        }, JsonSerializerOptions.Web));
        return 0;
    }
}
