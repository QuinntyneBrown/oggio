namespace Oggio.Domain;

public record Household(Dictionary<string, string[]> Answers, Place? Home = null)
{
    public string? ResumeKey { get; init; }
    public Commitment[] Plans { get; init; } = [];
    public Place ReadyHome() => Home is not null && ResumeKey is null
        ? Home
        : throw new ArgumentException("Finish setup first.");

    public string? Answer(string key) => Answers.GetValueOrDefault(key)?.FirstOrDefault();
}
