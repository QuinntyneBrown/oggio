using System.Globalization;
namespace Oggio.Domain;

public static partial class Onboarding
{
    private const string Alone = "Just me";
    private const string Couple = "Me and a partner";
    private const string Parent = "Me and my kids";
    private const string Family = "Me, a partner and kids";
    private static string[] FaithChoices =>
        ["Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith"];

    private static string? HomeLabel(string? value) => value switch
    {
        "solo" => Alone, "partner" => Couple, "kids" => Parent, "family" => Family, _ => null
    };

    private static bool ValidName(string name) =>
        name.Length <= 40 && name.Any(char.IsLetter) && !name.Any(char.IsWhiteSpace);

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

    // Older homes kept two flags and each child's "add another" answer.
    // Reconstruct the card list from the actual fields, even for an unfinished card.
    // Never mutate the stored row on read. The next successful write persists the conversion.
    private static Household ForSetup(Household family)
    {
        family = WithHomeAnswer(family);
        if (family.Answer("home") is Parent or Family)
        {
            var answers = new Dictionary<string, string[]>(family.Answers);
            var last = Array.FindLastIndex(ChildIds, id =>
                answers.ContainsKey(id + "-name") || answers.ContainsKey(id + "-age") || answers.ContainsKey(id + "-interests"));
            for (var i = 0; i <= last; i++)
            {
                var id = ChildIds[i];
                if (i < last) answers[id + "-more"] = ["Yes"];
                else if (i == ChildIds.Length - 1 || !answers.ContainsKey(id + "-more")) answers[id + "-more"] = ["No"];
            }
            family = family with { Answers = answers };
        }
        if (family.ResumeKey is not { } key) return family;
        var cursor = key switch
        {
            "about" => "name",
            "partner" when !family.ReturnToHousehold => "partner-name",
            "children" when !family.ReturnToHousehold => "child1-name",
            "driving" => "cars",
            _ when key.EndsWith("-more", StringComparison.Ordinal) => null,
            _ => key
        };
        if (family.ReturnToHousehold && cursor != null && PersonGroup(cursor) is { } person) cursor = person;
        return family with { ResumeKey = cursor };
    }

    private static string[]? Values(Household family, string key)
    {
        var values = family.Answers.GetValueOrDefault(key);
        // An old walker had a fixed limit. A cursor on travel means they still have to answer.
        if (key == "travel" && values is null && family.ResumeKey != "travel" && family.TravelLimit() is > 0 and var minutes)
            return [Math.Min(60, minutes).ToString(CultureInfo.InvariantCulture)];
        return values;
    }

    public static Journey View(Household family, Catalog data)
    {
        family = WithHomeAnswer(family);
        var path = Path(family, data).ToArray();
        var placeName = family.Home?.NearestCity(data);
        // An edit must retain access to all the other saved sections while new people are being added.
        var editing = family.ReturnToHousehold && family.ResumeKey is "partner" or "children";
        var steps = new List<Step>();
        foreach (var step in path)
        {
            var values = Values(family, step.Key);
            var percent = Math.Max(6, 100d * (steps.Count + 1) / (path.Length + 1));
            steps.Add(step with { Values = values, Percent = percent });
            if (!editing && (values is null || step.Key == family.ResumeKey))
                return new(step.Key, steps, path.Length, placeName, ReturnToHousehold: family.ReturnToHousehold);
        }
        return new(editing ? family.ResumeKey : null, steps, path.Length, placeName, family.TravelLimit(), editing);
    }

    // Group the saved fields even when an earlier release left the cursor
    // at the first unanswered field, or at a field the family was revisiting.
    public static Journey SetupView(Household family, Catalog data)
    {
        family = ForSetup(family);
        var view = View(family, data);
        if (view.ReturnToHousehold || view.Next is not { } key || SetupGroup(key) is not { } group)
            return view;
        var steps = view.Steps.TakeWhile(step => SetupGroup(step.Key) != group).ToList();
        foreach (var step in Path(family, data).Where(step => SetupGroup(step.Key) == group))
        {
            steps.Add(step with
            {
                Values = Values(family, step.Key),
                Percent = Math.Max(6, 100d * (steps.Count + 1) / (view.Total + 1))
            });
        }
        return view with
        {
            Next = group,
            Steps = steps,
            TravelLimit = group == "driving" && family.TravelLimit() is > 0 and var limit ? limit : view.TravelLimit
        };
    }

    private static string? SetupGroup(string key) =>
        key is "name" or "home" ? "about" :
        key is "cars" or "travel" ? "driving" : PersonGroup(key);

    private static string? PersonGroup(string key) =>
        key.StartsWith("partner-", StringComparison.Ordinal) ? "partner" :
        key.StartsWith("child", StringComparison.Ordinal) ? "children" : null;

    private static IEnumerable<Step> Path(Household family, Catalog data)
    {
        yield return new("name", "First, who's this for?");
        yield return new("home", "Who's at home?", "choice", [Alone, Couple, Parent, Family]);
        if (family.Answer("home") is Couple or Family)
        {
            foreach (var step in Person(family, "partner", "your partner", data)) yield return step;
        }
        if (family.Answer("home") is Parent or Family)
        {
            for (var i = 1; i <= ChildIds.Length; i++)
            {
                var id = $"child{i}";
                foreach (var step in Person(family, id, i == 1 ? "your child" : "your next child", data)) yield return step;
                yield return new(id + "-more", "Add another child?", "choice", i >= 10 ? ["No"] : ["Yes", "No"]);
                if (family.Answer(id + "-more") != "Yes") break;
            }
        }
        yield return new("faith", "Does your family follow a faith?", "choice", FaithChoices, Optional: true);
        yield return new("location", "Where do you live?", "location");
        yield return new("cars", "How do you get about?", "choice", ["None", "One", "Two or more"]);
        yield return new("travel", family.Answer("cars") == "None" ? "Furthest you'll travel" : "Furthest you'll drive", "travel");
        yield return new("commitments", "Anything you do every week?", "plans", Optional: true);
    }

    private static IEnumerable<Step> Person(Household family, string id, string who, Catalog data)
    {
        yield return new(id + "-name", $"What’s {who}’s first name?");
        var name = family.Answer(id + "-name");
        yield return new(id + "-age", $"How old is {name}?", "age");
        yield return new(id + "-interests", $"What does {name} love?", "interests", data.Interests);
    }

    public static Household Save(Household family, string key, string[] values, Catalog data, bool returnToHousehold = false)
    {
        // Apply both answers in memory. The handler persists only the final, validated household.
        if (key == "about" && values is [var firstName, var household])
        {
            var selection = HomeLabel(household) ?? throw new ArgumentException("Choose an option.");
            var named = Save(family, "name", [firstName], data);
            return Save(named, "home", [selection], data);
        }
        family = WithHomeAnswer(family);
        var journey = View(family, data);
        if (returnToHousehold && journey.Next != null && !family.ReturnToHousehold)
            throw new ArgumentException("Finish setup first.");
        var step = journey.Steps.Find(s => s.Key == key) ?? throw new ArgumentException("Return to your current question.");
        values = values.Select(v => v.Trim()).ToArray();
        if (step.Kind == "location")
        {
            var home = Place.Resolve(values, data);
            family = family with { Home = home };
            values = home.Coordinates();
        }
        var valid = step.Kind switch
        {
            "name" => values is [var name] && ValidName(name),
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
