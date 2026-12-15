using MediatR;

namespace Oggio.Application.Discovery;

public record Refresh(Source Source) : IRequest<string>
{
    public LocationDirectories? Directories { get; init; }
    public const string Unavailable = "Access declined or unavailable";
}
