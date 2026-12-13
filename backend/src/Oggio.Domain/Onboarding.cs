namespace Oggio.Domain;

public static class Onboarding
{
    public static Journey View(Household family)
    {
        var steps = new List<Step>();
        foreach (var step in Path(family))
        {
            var values = family.Answers.GetValueOrDefault(step.Key);
            steps.Add(step with { Values = values });
            if (values is null) return new(step.Key, steps);
        }
        return new(null, steps);
    }

    private static IEnumerable<Step> Path(Household family)
    {
        yield return new("name", "What’s your first name?", 6);
        yield return new("partner", "Are you with a partner?", 15, "choice", ["On my own", "With a partner"]);
    }

    public static Household Save(Household family, string key, string[] values)
    {
        var step = View(family).Steps.Find(s => s.Key == key) ?? throw new ArgumentException("Return to your current question.");
        values = values.Select(v => v.Trim()).Where(v => v.Length > 0).Distinct().ToArray();
        var valid = step.Kind switch
        {
            "name" => values is [{ Length: <= 40 } name] && name.Any(char.IsLetter) && !name.Any(char.IsWhiteSpace),
            "choice" => values.Length == 1 && step.Options!.Contains(values[0]),
            _ => false
        };
        if (!valid) throw new ArgumentException(step.Kind == "name" ? "Enter just a first name." : "Choose an option.");
        var answers = new Dictionary<string, string[]>(family.Answers) { [key] = values };
        return family with { Answers = answers };
    }
}
