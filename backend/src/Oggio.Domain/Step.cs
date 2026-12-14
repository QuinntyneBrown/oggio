namespace Oggio.Domain;

public record Step(string Key, string Question, string Kind = "name", string[]? Options = null, bool Optional = false,
    string[]? Values = null, double Percent = 0);
