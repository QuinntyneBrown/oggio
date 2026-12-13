namespace Oggio.Domain;

public record Household(Dictionary<string, string[]> Answers, Place? Home = null)
{
    public string? Answer(string key) => Answers.GetValueOrDefault(key)?.FirstOrDefault();
}
