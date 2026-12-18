using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Application.Recommendations;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure;

public static class DataServices
{
    public const int SourceByteLimit = 4 * 1024 * 1024;

    public static HttpClient SourceClient(Func<HttpMessageHandler, HttpMessageHandler>? wrap = null)
    {
        var http = new SocketsHttpHandler
        {
            UseProxy = false, ConnectCallback = PublicPublisher.Connect,
            AllowAutoRedirect = false, UseCookies = false,
            AutomaticDecompression = System.Net.DecompressionMethods.All
        };
        return new HttpClient(wrap?.Invoke(http) ?? http)
        {
            MaxResponseContentBufferSize = SourceByteLimit, Timeout = TimeSpan.FromSeconds(30)
        };
    }

    /// <param name="configuration">Reads <c>Embeddings:Endpoint</c>, <c>Embeddings:Deployment</c> and, locally,
    /// <c>Recommendations:Engine</c> (L2-318 criterion 11).</param>
    // Production registers only the vector engine. A local run without Azure keeps the points (L2-318 criterion 11).
    private static void AddRecommendations(IServiceCollection services, bool production,
        Microsoft.Extensions.Configuration.IConfiguration? configuration)
    {
        var endpoint = configuration?["Embeddings:Endpoint"];
        services.AddSingleton<Recommendations.EventVectorCache>();
        services.AddScoped<IEventVectors, Recommendations.EventVectorStore>();
        // Only a host with an endpoint can embed events.
        if (!string.IsNullOrWhiteSpace(endpoint))
        {
            services.AddScoped<EventEmbedder>();
            var deployment = configuration?["Embeddings:Deployment"] is { Length: > 0 } named ? named : EventVector.Model;
            // In Azure, the host's user-assigned identity. Locally, az login.
            var identity = new Azure.Identity.DefaultAzureCredentialOptions { ManagedIdentityClientId = configuration?["Embeddings:ClientId"] };
            services.AddSingleton<IEmbeddings>(_ => new Recommendations.AzureOpenAiEmbeddings(
                new HttpClient { Timeout = TimeSpan.FromSeconds(60) }, new Azure.Identity.DefaultAzureCredential(identity), new Uri(endpoint), deployment));
        }
        if (RecommendationSettings.Choose(production, configuration?["Recommendations:Engine"], endpoint) == RecommendationSettings.Vector)
        {
            services.AddScoped<VectorRecommendationEngine>();
            services.AddScoped<Oggio.Domain.IRecommendationEngine>(s => s.GetRequiredService<VectorRecommendationEngine>());
        }
        else
        {
            services.AddScoped<OfflineRecommendationEngine>();
            services.AddScoped<Oggio.Domain.IRecommendationEngine>(s => s.GetRequiredService<OfflineRecommendationEngine>());
        }
    }

    public static void AddOggioData(this IServiceCollection services, string? sql, string? file, Registry? registry = null,
        bool refreshingLocally = false, Microsoft.Extensions.Configuration.IConfiguration? configuration = null)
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
        services.AddSingleton(s => new PublicEventIndex(s.GetRequiredService<TimeProvider>(),
            s.GetRequiredService<Registry>(), refreshingLocally));
        services.AddSingleton<Oggio.Application.Areas.AreaEvents>();
        services.AddSingleton<Oggio.Application.Events.EventPages>();
        services.AddSingleton<Oggio.Application.Events.EventDetailsCache>();
        services.AddSingleton<Oggio.Application.Collections.CollectionEvents>();
        services.AddSingleton<Oggio.Application.Collections.CollectionPages>();
        services.AddScoped<Oggio.Application.Collections.ICollectionStore, Collections.CollectionStore>();
        // Only the web app sends email. It registers its own.
        services.TryAddScoped<Oggio.Application.Collections.ICollectionMail, Oggio.Application.Collections.NoCollectionMail>();
        services.AddSingleton<Oggio.Application.Recommendations.RecommendationPool>();
        services.AddScoped<Oggio.Application.Recommendations.RecommendationCandidates>();
        AddRecommendations(services, !string.IsNullOrWhiteSpace(sql), configuration);
        services.AddSingleton<Oggio.Application.Recommendations.SimilarEvents>();
        Microsoft.Extensions.DependencyInjection.Extensions.ServiceCollectionDescriptorExtensions.TryAddSingleton<Oggio.Application.Events.IEventPhotos, Oggio.Application.Events.NoEventPhotos>(services);
        services.AddScoped<EventDetailStore>();
        services.AddScoped<ItemTagStore>();
        services.AddScoped<Oggio.Application.Collections.IEventTags>(s => s.GetRequiredService<ItemTagStore>());
        services.AddScoped<Oggio.Application.Events.IEventDetailStore>(s => s.GetRequiredService<EventDetailStore>());
        services.AddScoped<IFeedStore, FeedStore>();
        services.AddScoped<SourceMonitor>();
        services.AddScoped<JobHistory>();
        services.AddTransient<DiscoveryWorker>();
        services.AddScoped<SourceReader>();
        services.AddScoped<IListings, FeedStore>();
        services.AddSingleton<IEventAdapter, IcalAdapter>();
        services.AddSingleton<IEventAdapter, LibraryIcalAdapter>();
        services.AddSingleton<IEventAdapter, SchemaAdapter>();
        services.AddSingleton<ILinkIndex, LinkIndex>();
        services.AddSingleton<IEventAdapter, LocalSchemaAdapter>();
        services.AddSingleton<IEventAdapter, FeedAdapter>();
        services.AddSingleton<IEventAdapter, RoundupAdapter>();
        services.AddSingleton<IEventAdapter, NewsAdapter>();
        services.AddSingleton<IEventAdapter, TorontoAdapter>();
        services.AddSingleton<IEventAdapter, LibraryAdapter>();
        services.AddSingleton<IEventAdapter, OttawaAdapter>();
        services.AddSingleton<IEventAdapter, SharedEventsAdapter>();
        services.AddSingleton<IEventAdapter, ArtsdataAdapter>();
        services.AddSingleton<IEventAdapter, DropInAdapter>();
        services.AddSingleton<IEventAdapter, LocalProgramAdapter>();
        services.AddSingleton<IEventAdapter, LocalVenueAdapter>();
        services.AddSingleton<IEventAdapter, TimetableAdapter>();
        services.AddSingleton<IEventAdapter, WeeklyAdapter>();
        services.AddSingleton<IEventAdapter, RegistrationAdapter>();
        services.AddSingleton<IEventAdapter, ClassAdapter>();
        services.AddSingleton<IEventAdapter, DailyAdapter>();
        services.AddSingleton<IEventAdapter, CentreAdapter>();
        services.AddSingleton<IEventAdapter, AccordionAdapter>();
        services.AddSingleton<IEventAdapter, MonthAdapter>();
        services.AddSingleton<IEventAdapter, SeasonAdapter>();
        services.AddSingleton<IEventAdapter, KakioutAdapter>();
        services.AddSingleton<IEventAdapter, ActiveNetAdapter>();
        services.AddSingleton(_ => SourceClient());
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
