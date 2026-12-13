using Mediator;
namespace Oggio.Application.Discovery;

public record Refresh(Source Source) : ICommand<string>;
