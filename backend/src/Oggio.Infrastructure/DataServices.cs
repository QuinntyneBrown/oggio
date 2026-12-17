using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure;

public static class DataServices
{
    public const int CalendarByteLimit = 4 * 1024 * 1024;

    public static HttpClient CalendarClient(Func<HttpMessageHandler, HttpMessageHandler>? wrap = null)
    {
        var http = new SocketsHttpHandler
        {
            UseProxy = false, ConnectCallback = PublicPublisher.Connect,
            AllowAutoRedirect = false, UseCookies = false,
            AutomaticDecompression = System.Net.DecompressionMethods.All
        };
        return new HttpClient(wrap?.Invoke(http) ?? http)
        {
            MaxResponseContentBufferSize = CalendarByteLimit, Timeout = TimeSpan.FromSeconds(30)
        };
    }

    public static void AddOggioData(this IServiceCollection services, string? sql, string? file, Registry? registry = null, bool refreshingLocally = false)
    {
        if (!string.IsNullOrWhiteSpace(sql) && new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(sql)
                .InitialCatalog.Equals(DeletionRecovery.Destination, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Keep the recovery copy offline until deletion replay is complete.");

        services.AddSingleton(LocalData.Load());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITravel, StraightLine>();
        services.AddScoped<IHouseholds, Households>();
        services.AddScoped<IScores, Scores.ScoreStore>();
        services.AddSingleton(registry ?? Registry.Load());
        services.AddSingleton(s => new PublicCalendarIndex(s.GetRequiredService<TimeProvider>(),
            s.GetRequiredService<Registry>(), refreshingLocally));
        services.AddSingleton<PublishedCalendarCache>();
        services.AddSingleton<Oggio.Application.Areas.AreaEvents>();
        services.AddSingleton<Oggio.Application.Events.EventPages>();
        services.AddSingleton<Oggio.Application.Events.EventDetailsCache>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<Oggio.Application.Events.IEventPhotos, Oggio.Application.Events.NoEventPhotos>(services);
        services.AddScoped<EventDetailStore>();
        services.AddScoped<Oggio.Application.Events.IEventDetailStore>(s => s.GetRequiredService<EventDetailStore>());
        services.AddScoped<IFeedStore, FeedStore>();
        services.AddScoped<CalendarMonitor>();
        services.AddScoped<JobHistory>();
        services.AddTransient<DiscoveryWorker>();
        services.AddScoped<CalendarReader>();
        services.AddScoped<IListings, FeedStore>();
        services.AddSingleton<IEventAdapter, CalendarAdapter>();
        services.AddSingleton<IEventAdapter, LibraryCalendarAdapter>();
        services.AddSingleton<IEventAdapter, SchemaAdapter>();
        services.AddSingleton<ICalendarIndex, CalendarIndex>();
        services.AddSingleton<IEventAdapter, LocalSchemaAdapter>();
        services.AddSingleton<IEventAdapter, FeedAdapter>();
        services.AddSingleton<IEventAdapter, RoundupAdapter>();
        services.AddSingleton<IEventAdapter, NewsAdapter>();
        services.AddSingleton<IEventAdapter, TorontoAdapter>();
        services.AddSingleton<IEventAdapter, LibraryAdapter>();
        services.AddSingleton<IEventAdapter, OttawaCalendarAdapter>();
        services.AddSingleton<IEventAdapter, SharedEventsAdapter>();
        services.AddSingleton<IEventAdapter, ArtsdataAdapter>();
        services.AddSingleton<IEventAdapter, DropInCalendar>();
        services.AddSingleton<IEventAdapter, LocalProgramAdapter>();
        services.AddSingleton<IEventAdapter, LocalVenueAdapter>();
        services.AddSingleton<IEventAdapter, TimetableCalendar>();
        services.AddSingleton<IEventAdapter, WeeklyCalendar>();
        services.AddSingleton<IEventAdapter, RegistrationCalendar>();
        services.AddSingleton<IEventAdapter, ClassCalendar>();
        services.AddSingleton<IEventAdapter, DailyCalendar>();
        services.AddSingleton<IEventAdapter, CentreCalendar>();
        services.AddSingleton<IEventAdapter, AccordionCalendar>();
        services.AddSingleton<IEventAdapter, MonthCalendar>();
        services.AddSingleton<IEventAdapter, SeasonCalendar>();
        services.AddSingleton<IEventAdapter, KakioutCalendar>();
        services.AddSingleton<IEventAdapter, ActiveNetCalendar>();
        services.AddSingleton(_ => CalendarClient());
        services.AddSingleton<IFetcher>(s => new PoliteFetcher(s.GetRequiredService<HttpClient>(), (delay, token) => Task.Delay(delay, s.GetRequiredService<TimeProvider>(), token)));
        services.AddDbContext<FamilyDb>(options =>
        {
            if (!string.IsNullOrWhiteSpace(sql))
            {
                options.UseSqlServer(sql, server => server.EnableRetryOnFailure());
                // The shared snapshot records SQLite column types, which always look like changes here.
                // The SQLite test still finds a model change without a migration.
                options.ConfigureWarnings(warnings =>
                    warnings.Ignore(Microsoft.EntityFrameworkCore.Diagnostics.RelationalEventId.PendingModelChangesWarning));
            }
            else
            {
                var path = file ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "oggio.db");
                options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString());
            }
        });
    }
}
