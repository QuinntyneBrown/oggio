using Microsoft.Extensions.DependencyInjection;
namespace Oggio.Application;

public static class RequestServices
{
    // MediatR 12.5.0 is the last Apache-2.0 release; Directory.Packages.props pins it so 13.x (commercial) never arrives by accident.
    public static IServiceCollection AddOggioRequests(this IServiceCollection services) => services.AddMediatR(options =>
    {
        options.Lifetime = ServiceLifetime.Scoped;
        options.RegisterServicesFromAssemblyContaining<IHouseholds>();
        options.AddOpenBehavior(typeof(RequestPipeline<,>));
    });
}
