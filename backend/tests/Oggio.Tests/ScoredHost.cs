using Microsoft.AspNetCore.Hosting;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Infrastructure.Scores;

namespace Oggio.Tests;

// A family host whose scores are stored in a throwaway SQLite database.
internal sealed class ScoredHost(IListings listings, Action<IServiceCollection>? extend = null) : FamilyHost(listings)
{
    private readonly string path = Path.Combine(Path.GetTempPath(), $"oggio-scores-{Guid.NewGuid():N}.db");

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.UseSetting("ConnectionStrings:Sql", "").UseSetting("LocalDatabase", path)
            .ConfigureServices(services =>
            {
                services.AddScoped<IScores, ScoreStore>();
                extend?.Invoke(services);
            });
    }

    public async Task Migrate()
    {
        await using var scope = Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<FamilyDb>().Database.MigrateAsync();
    }

    public async Task Save(string id, Func<ScoreState?, ScoreState> change)
    {
        await using var scope = Services.CreateAsyncScope();
        var store = scope.ServiceProvider.GetRequiredService<ScoreStore>();
        await store.Save(id, change(await store.Read(id, default)), default);
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        using var connection = new SqliteConnection(new SqliteConnectionStringBuilder { DataSource = path }.ToString());
        SqliteConnection.ClearPool(connection);
        File.Delete(path);
    }
}
