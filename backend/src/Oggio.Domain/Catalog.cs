namespace Oggio.Domain;

public record Catalog(string[] Interests, Dictionary<string, Place> Places, Dictionary<string, string[]>? Keywords = null);
