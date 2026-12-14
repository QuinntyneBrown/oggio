using Microsoft.Extensions.Logging;
using MediatR;
namespace Oggio.Application;

public sealed class RequestPipeline<T, R>(ILogger<RequestPipeline<T, R>> logger) : IPipelineBehavior<T, R> where T : notnull
{
    public Task<R> Handle(T message, RequestHandlerDelegate<R> next, CancellationToken token)
    {
        logger.LogInformation("Handling {Operation}", typeof(T).Name);
        if (message is IValidatable { Valid: false }) throw new ArgumentException("Check your answer.");
        return next();
    }
}
