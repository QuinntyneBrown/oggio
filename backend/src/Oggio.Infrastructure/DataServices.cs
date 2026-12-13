using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Discovery;
using Oggio.Infrastructure.Discovery;
namespace Oggio.Infrastructure;

public static class DataServices
{
    public static void AddOggioData(this IServiceCollection services, string? sql, string? file, bool samples = false)
    {
        services.AddSingleton(LocalData.Load());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<ITravel, StraightLine>();
        services.AddScoped<IHouseholds, Households>();
        services.AddScoped<IFeedStore, FeedStore>();
        if (samples) services.AddSingleton<IListings, SampleListings>();
        else services.AddScoped<IListings, FeedStore>();
        services.AddSingleton<IEventAdapter, CalendarAdapter>();
        services.AddSingleton<IEventAdapter, SchemaAdapter>();
        services.AddSingleton<IEventAdapter, FeedAdapter>();
        services.AddSingleton<IEventAdapter, TorontoAdapter>();
        services.AddSingleton(_ => new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false, AutomaticDecompression = System.Net.DecompressionMethods.All }) { MaxResponseContentBufferSize = 4 * 1024 * 1024, Timeout = TimeSpan.FromSeconds(30) });
        services.AddSingleton<IFetcher>(s => new PoliteFetcher(s.GetRequiredService<HttpClient>(), (delay, token) => Task.Delay(delay, s.GetRequiredService<TimeProvider>(), token)));
        services.AddDbContext<FamilyDb>(options =>
        {
            if (sql != null) options.UseSqlServer(sql, server => server.EnableRetryOnFailure());
            else
            {
                var path = file ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "oggio.db");
                options.UseSqlite(new Microsoft.Data.Sqlite.SqliteConnectionStringBuilder { DataSource = path }.ToString());
            }
        });
    }
}
