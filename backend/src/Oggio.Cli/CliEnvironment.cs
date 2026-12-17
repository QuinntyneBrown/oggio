using System.Data.Common;
using Microsoft.Data.SqlClient;
namespace Oggio.Cli;

/// <summary>What og reads from the computer around it. Tests supply their own.</summary>
public sealed record CliEnvironment(Func<string, string?> Configuration)
{
    public CancellationToken Cancel { get; init; }
    // Tests interrupt a transfer at a named point.
    public Action<string>? Fault { get; init; }
    public TimeProvider Clock { get; init; } = TimeProvider.System;
    // Production connections are built here from a checked server name. Tests stand in another server.
    public Func<SqlConnectionStringBuilder, DbConnection> Production { get; init; } =
        builder => new SqlConnection(builder.ConnectionString);
    // Listing pages, pictures and Nano Banana. Tests answer these themselves.
    public Func<HttpClient> Http { get; init; } = () =>
        new HttpClient(new SocketsHttpHandler { AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(90) };
    public Func<TimeSpan, CancellationToken, Task> Pause { get; init; } = Task.Delay;
}
