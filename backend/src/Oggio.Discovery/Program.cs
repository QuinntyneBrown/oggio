using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.EntityFrameworkCore;
using Oggio.Application;
using Oggio.Infrastructure;
using Oggio.Application.Discovery;
using Oggio.Discovery;
using Mediator;

var builder = Host.CreateApplicationBuilder(args);
builder.Configuration.AddJsonFile(Path.Combine(AppContext.BaseDirectory, "sources.json"));
builder.Services.AddOptions<Registry>().Bind(builder.Configuration).Validate(o => o.Valid(), "Invalid sources").ValidateOnStart();
builder.Services.AddOggioData(builder.Configuration.GetConnectionString("Sql"), builder.Configuration["LocalDatabase"]);
builder.Services.AddMediator(options =>
{
    options.ServiceLifetime = ServiceLifetime.Scoped;
    options.PipelineBehaviors = [typeof(RequestPipeline<,>)];
});
using var host = builder.Build();
await host.StartAsync();
var token = host.Services.GetRequiredService<IHostApplicationLifetime>().ApplicationStopping;
var sources = host.Services.GetRequiredService<IOptions<Registry>>().Value.Sources;
if (args.Contains("--list"))
{
    foreach (var source in sources) Console.WriteLine("{0} {1} {2}", source.Region, source.Format, source.Url.Host);
    await host.StopAsync();
    return;
}
foreach (var source in sources)
{
    await using var scope = host.Services.CreateAsyncScope();
    var services = scope.ServiceProvider;
    if (builder.Configuration.GetConnectionString("Sql") == null) await services.GetRequiredService<FamilyDb>().Database.MigrateAsync(token);
    try
    {
        var outcome = await services.GetRequiredService<IMediator>().Send(new Refresh(source), token);
        Console.WriteLine("{0} {1} {2}", source.Region, source.Url.Host, outcome);
    }
    catch (Exception error) when (!token.IsCancellationRequested)
    {
        Console.Error.WriteLine("{0} failed with {1}", source.Url.Host, error.GetType().Name);
        Environment.ExitCode = 1;
    }
}
await host.StopAsync();
