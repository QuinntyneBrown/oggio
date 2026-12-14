using MediatR;

namespace Oggio.Application.Discovery;

public record Refresh(Source Source) : IRequest<string>
{
    public const string Unavailable = "Access declined or unavailable";
}
