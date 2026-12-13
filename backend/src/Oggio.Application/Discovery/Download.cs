namespace Oggio.Application.Discovery;

public record Download(string? Body, string? Tag = null, DateTimeOffset? Modified = null);
