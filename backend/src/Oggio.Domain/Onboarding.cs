using System.Globalization;
namespace Oggio.Domain;

public static class Onboarding
{
    private const string Alone = "Just me";
    private const string Couple = "Me and a partner";
    private const string Parent = "Me and my kids";
    private const string Family = "Me, a partner and kids";

    // Read both generations of stored answers. Only a successful save rewrites the row.
    private static Household WithHomeAnswer(Household family)
    {
        if (family.Answer("partner") is not { } partner || family.Answer("kids") is not { } kids) return family;
        var home = (partner, kids) switch
        {
            ("With a partner", "Yes") => Family,
            ("With a partner", _) => Couple,
            (_, "Yes") => Parent,
            _ => Alone
        };
        var answers = new Dictionary<string, string[]>(family.Answers) { ["home"] = [home] };
        answers.Remove("partner");
        answers.Remove("kids");
        return family with { Answers = answers, ResumeKey = family.ResumeKey is "partner" or "kids" ? "home" : family.ResumeKey };
    }

    public static Journey View(Household family, Catalog data)
    {
        family = WithHomeAnswer(family);
        var steps = new List<Step>();
        foreach (var step in Path(family, data))
        {
            var values = family.Answers.GetValueOrDefault(step.Key);
            // Keep old journeys complete and offer the nearest slider value on edit.
            if (step.Key == "travel" && values is null && family.ResumeKey != "travel")
            {
                var legacyLimit = family.TravelLimit();
                if (legacyLimit > 0) values = [Math.Min(60, legacyLimit).ToString(CultureInfo.InvariantCulture)];
            }
            steps.Add(step with { Values = values });
            if (values is null || step.Key == family.ResumeKey)
                return new(step.Key, steps, ReturnToHousehold: family.ReturnToHousehold);
        }
        return new(null, steps, family.Home?.NearestCity(data), family.TravelLimit());
    }

    private static IEnumerable<Step> Path(Household family, Catalog data)
    {
        yield return new("name", "What’s your first name?", 6);
        yield return new("home", "Who’s at home?", 15, "choice", [Alone, Couple, Parent, Family]);
        if (family.Answer("home") is Couple or Family)
        {
            foreach (var step in Person(family, "partner", "your partner", 20, data)) yield return step;
        }
        if (family.Answer("home") is Parent or Family)
        {
            for (var i = 1; ; i++)
            {
                var id = $"child{i}";
                var percent = 65 - 27 / i;
                foreach (var step in Person(family, id, i == 1 ? "your child" : "your next child", percent, data)) yield return step;
                yield return new(id + "-more", "Add another child?", percent + 6, "choice", i >= 10 ? ["No"] : ["Yes", "No"]);
                if (family.Answer(id + "-more") != "Yes") break;
            }
        }
        yield return new("faith", "Does your family follow a faith?", 72, "choice",
            ["Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith"], Optional: true);
        yield return new("location", "Where do you live?", 78, "location");
        yield return new("cars", "How do you get about?", 84, "choice", ["None", "One", "Two or more"]);
        yield return new("travel", family.Answer("cars") == "None" ? "Furthest you'll travel" : "Furthest you'll drive", 90, "travel");
        yield return new("commitments", "Any regular commitments?", 96, "plans", Optional: true);
    }

    private static IEnumerable<Step> Person(Household family, string id, string who, int percent, Catalog data)
    {
        yield return new(id + "-name", $"What’s {who}’s first name?", percent);
        var name = family.Answer(id + "-name");
        yield return new(id + "-age", $"How old is {name}?", percent + 2, "age");
        yield return new(id + "-interests", $"What does {name} love?", percent + 4, "interests", data.Interests);
    }

    public static Household Save(Household family, string key, string[] values, Catalog data, bool returnToHousehold = false)
    {
        family = WithHomeAnswer(family);
        var journey = View(family, data);
        if (returnToHousehold && journey.Next != null && !family.ReturnToHousehold)
            throw new ArgumentException("Finish setup first.");
        var step = journey.Steps.Find(s => s.Key == key) ?? throw new ArgumentException("Return to your current question.");
        values = values.Select(v => v.Trim()).Where(v => v.Length > 0).ToArray();
        if (step.Kind == "location")
        {
            var home = Place.Resolve(values, data);
            family = family with { Home = home };
            values = home.Coordinates();
        }
        var valid = step.Kind switch
        {
            "name" => values is [{ Length: <= 40 } name] && name.Any(char.IsLetter) && !name.Any(char.IsWhiteSpace),
            "age" => values.Length == 1 && int.TryParse(values[0], out var age) && (key == "partner-age" ? age is >= 18 and <= 120 : age is >= 0 and <= 17),
            "choice" => step.Optional && values.Length == 0 || values.Length == 1 && step.Options!.Contains(values[0]),
            "travel" => values is [var value] && int.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out var minutes) &&
                        minutes is >= 5 and <= 60 && minutes % 5 == 0,
            "interests" => values.Length > 0 && values.All(data.Interests.Contains),
            "plans" => values.Length == 0,
            "location" => true,
            _ => false
        };
        if (!valid) throw new ArgumentException(step.Kind switch
        {
            "name" => "Enter just a first name.",
            "age" => key == "partner-age" ? "Enter an age from 18 to 120." : "Enter an age from 0 to 17.",
            _ => "Choose an option."
        });
        var answers = new Dictionary<string, string[]>(family.Answers) { [key] = values };
        var changed = family with { Answers = answers };
        var path = Path(changed, data).Select(s => s.Key).ToArray();
        var allowed = path.ToHashSet();
        if (!answers.ContainsKey("travel")) allowed.Add("drive");
        foreach (var obsolete in answers.Keys.Except(allowed).ToArray()) answers.Remove(obsolete);
        // Plans identify people by first name. Keep shared names intact and preserve every time slot.
        if (family.Plans.Length > 0 && (step.Kind == "name" || key == "home" || key.EndsWith("-more", StringComparison.Ordinal)))
        {
            var oldName = step.Kind == "name" ? family.Answer(key) : null;
            var plans = family.Plans.Select(plan =>
                plan.Who == "Everyone" || changed.HasMember(plan.Who) || !family.HasMember(plan.Who)
                    ? plan
                    : plan with { Who = plan.Who == oldName ? values[0] : "Everyone" });
            changed = changed with { Plans = plans.ToArray() };
        }
        // Re-evaluate without the old cursor. A skipped answer ([]) is still complete.
        if (returnToHousehold || family.ReturnToHousehold)
        {
            var missing = View(changed with { ResumeKey = null }, data).Next;
            return changed with { ResumeKey = missing, ReturnToHousehold = missing != null };
        }
        return changed with { ResumeKey = path.SkipWhile(k => k != key).Skip(1).FirstOrDefault() };
    }
}
