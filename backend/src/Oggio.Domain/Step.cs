namespace Oggio.Domain;

public record Step(string Key, string Question, int Percent, string Kind = "name", string[]? Options = null, bool Optional = false, string[]? Values = null);
