namespace Oggio.Domain;

public record Catalog(string[] Interests, Dictionary<string, Place> Places, Dictionary<string, string[]>? Keywords = null)
{
    public Dictionary<string, FaithPreference> Faiths { get; init; } = [];
}
