// Acceptance Test
// Traces to: L2-102
// Description: Verify an invalid request stops in the pipeline before its handler.
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Households;
using Oggio.Domain;
using Oggio.Infrastructure;
namespace Oggio.Tests;

// Both hosts register MediatR through AddOggioRequests; the validation pipeline must wrap every request.
public class RequestServicesTests
{
    [Fact]
    public async Task InvalidRequestsStopInThePipelineBeforeTheHandler()
    {
        var services = new ServiceCollection().AddLogging().AddSingleton<IHouseholds>(new FakeHouseholds()).AddSingleton(new Catalog([], []));
        await using var provider = services.AddOggioRequests().BuildServiceProvider();
        await using var scope = provider.CreateAsyncScope();
        Assert.Contains(scope.ServiceProvider.GetServices<IPipelineBehavior<PreviewLocation, string?>>(), x => x is RequestPipeline<PreviewLocation, string?>);
        var error = await Assert.ThrowsAsync<ArgumentException>(() => scope.ServiceProvider.GetRequiredService<IMediator>().Send(new PreviewLocation("id", Enumerable.Repeat("x", 51).ToArray())));
        Assert.Equal("Check your answer.", error.Message);
    }

    // The import job registers only data and requests, and Development validates the whole graph on build.
    [Fact]
    public void DataAndRequestsAloneSatisfyEveryHandler()
    {
        var services = new ServiceCollection().AddLogging();
        services.AddOggioData(null, "unused.db");
        services.AddOggioRequests().BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true }).Dispose();
    }
}
