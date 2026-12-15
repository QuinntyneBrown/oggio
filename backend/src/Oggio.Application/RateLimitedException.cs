namespace Oggio.Application;

/// <summary>A request was refused because its client has used its allowance. The API answers 429 with Retry-After.</summary>
public sealed class RateLimitedException(TimeSpan retryAfter) : Exception("Too many requests.")
{
    public TimeSpan RetryAfter { get; } = retryAfter;
}
