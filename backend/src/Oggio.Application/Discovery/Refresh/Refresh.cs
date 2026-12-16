using MediatR;

namespace Oggio.Application.Discovery;

public record Refresh(Source Source) : IRequest<string>
{
    public LocationDirectories? Directories { get; init; }
    public int? Duplicates { get; internal set; }
    public int? Rejected { get; internal set; }
    public const string Unavailable = "Access declined or unavailable";
}
