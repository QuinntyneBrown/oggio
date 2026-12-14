namespace Oggio.Domain;

public record Catalog(string[] Interests, Dictionary<string, Place> Places, Dictionary<string, string[]>? Keywords = null)
{
    public Dictionary<string, string[]> SearchKeywords { get; init; } = [];
    public Dictionary<string, string[]> ActivityKeywords { get; init; } = [];
    public Dictionary<string, string> PlaceAliases { get; init; } = [];
    public Dictionary<string, FaithPreference> Faiths { get; init; } = [];
    public LineupProfile? Lineup { get; init; }
}

public record LineupProfile(int Days, int Minutes, int[] Ages, string[] Interests, string[] PreferredDays, bool Walk = false);
