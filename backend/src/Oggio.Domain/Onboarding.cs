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
        // The old "add another" question is now part of the Children card list.
        return family.ResumeKey?.EndsWith("-more", StringComparison.Ordinal) == true
            ? family with { ResumeKey = null }
            : family;
    }

    private static string[]? Values(Household family, string key)
    {
        var values = family.Answers.GetValueOrDefault(key);
        // An old walker had a fixed limit. A cursor on travel means they still have to answer.
        if (key == "travel" && values is null && family.ResumeKey != "travel" && family.TravelLimit() is > 0 and var minutes)
            return [Math.Min(60, minutes).ToString(CultureInfo.InvariantCulture)];
        return values;
    }

    // Expose every field in the current group, even when an earlier release stopped
    // partway through it. Later groups stay closed until that answer has been saved.
    public static Journey SetupView(Household family, Catalog data)
    {
        family = ForSetup(family);
        var path = Path(family, data).ToArray();
        var placeName = family.Home?.NearestCity(data);
        // Editing a saved household keeps all of its sections available while adding people.
        var cursor = family.ResumeKey is { } key ? SetupGroup(key) : null;
        var editing = family.ReturnToHousehold && cursor is "partner" or "children";
        string? next = editing ? cursor : null;
        var steps = new List<Step>();
        foreach (var step in path)
        {
            var group = SetupGroup(step.Key);
            if (!editing && next != null && group != next) break;
            var values = Values(family, step.Key);
            if (!editing && (values is null || group == cursor)) next = group;
            var percent = Math.Max(6, 100d * (steps.Count + 1) / (path.Length + 1));
            steps.Add(step with { Values = values, Percent = percent });
        }
        int? limit = next is null or "driving" || editing ? family.TravelLimit() : null;
        return new(next, steps, path.Length, placeName, limit is > 0 ? limit : null, editing);
    }

    private static string SetupGroup(string key) => key switch
    {
        "name" or "home" => "about",
        "cars" or "travel" => "driving",
        _ when key.StartsWith("partner-", StringComparison.Ordinal) => "partner",
        _ when key.StartsWith("child", StringComparison.Ordinal) => "children",
        _ => key
    };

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
}
