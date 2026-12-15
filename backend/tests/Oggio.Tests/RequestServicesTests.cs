// Acceptance Test
// Traces to: L2-102
// Description: Verify an invalid request stops in the pipeline before its handler.
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Oggio.Application;
using Oggio.Application.Households;
using Oggio.Domain;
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
        Assert.Contains(scope.ServiceProvider.GetServices<IPipelineBehavior<SaveStep, Journey>>(), x => x is RequestPipeline<SaveStep, Journey>);
        var error = await Assert.ThrowsAsync<ArgumentException>(() => scope.ServiceProvider.GetRequiredService<IMediator>().Send(new SaveStep("id", "interests", Enumerable.Repeat("x", 51).ToArray())));
        Assert.Equal("Check your answer.", error.Message);
    }
}
