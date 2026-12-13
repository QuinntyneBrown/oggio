using Microsoft.Extensions.Logging;
using Mediator;
namespace Oggio.Application;

public sealed class RequestPipeline<T, R>(ILogger<RequestPipeline<T, R>> logger) : IPipelineBehavior<T, R> where T : IMessage
{
    public ValueTask<R> Handle(T message, MessageHandlerDelegate<T, R> next, CancellationToken token)
    {
        logger.LogInformation("Handling {Operation}", typeof(T).Name);
        if (message is IValidatable { Valid: false }) throw new ArgumentException("Check your answer.");
        return next(message, token);
    }
}
