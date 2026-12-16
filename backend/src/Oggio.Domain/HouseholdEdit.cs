using System.Globalization;

namespace Oggio.Domain;

public sealed record PersonAnswer(string? Name, int? Age, string[]? Interests);

public abstract record HouseholdEdit
{
    public sealed record About(string? Name, string? Home) : HouseholdEdit;
    public sealed record Partner(PersonAnswer Person) : HouseholdEdit;
    public sealed record Children(PersonAnswer[] People) : HouseholdEdit;
    public sealed record Faith(string? Choice) : HouseholdEdit;
    public sealed record Location(string[]? Values) : HouseholdEdit;
    public sealed record Driving(int? Cars, int? Minutes) : HouseholdEdit;
}

public sealed class InvalidAnswers(Dictionary<string, string[]> errors) : ArgumentException("Some answers need another look.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}

public static partial class Onboarding
{
    public static Household Edit(Household current, HouseholdEdit group, Catalog data)
    {
        var family = WithHomeAnswer(current);
        if (!family.ReturnToHousehold && View(family, data).Next != null)
            throw new ArgumentException("Finish setup first.");
        var answers = new Dictionary<string, string[]>(family.Answers);
        var home = family.Home;
        var errors = new Dictionary<string, string[]>();
        const string choose = "Choose an option.";
        const string unavailable = "Return to your current question.";

        string Name(string field, string? input)
        {
            var name = input?.Trim() ?? "";
            if (name.Length == 0)
                errors[field] = [field == "name" ? "Add your first name so we know what to call you."
                    : "Add a name so we know what to call them."];
            else if (!ValidName(name)) errors[field] = ["Enter just a first name."];
            return name;
        }

        void Person(string id, string field, PersonAnswer person, string? previous)
        {
            var name = Name(field + ".name", person.Name);
            var partner = id == "partner";
            if (person.Age is not int age || (partner ? age is < 18 or > 120 : age is < 0 or > 17))
                errors[field + ".age"] = [partner ? "Enter an age from 18 to 120." : "Enter an age from 0 to 17."];
            else answers[id + "-age"] = [age.ToString(CultureInfo.InvariantCulture)];

            var known = previous == null ? [] : family.Answers.GetValueOrDefault(previous + "-interests") ?? [];
            if (person.Interests == null || person.Interests.Any(i => !data.Interests.Contains(i) && !known.Contains(i)))
                errors[field + ".interests"] = [choose];
            else answers[id + "-interests"] = [.. person.Interests.Distinct()];
            answers[id + "-name"] = [name];
        }

        switch (group)
        {
            case HouseholdEdit.About about:
                answers["name"] = [Name("name", about.Name)];
                if (HomeLabel(about.Home) is { } label) answers["home"] = [label];
                else errors["home"] = [about.Home is null or "" ? "Choose who's at home." : choose];
                break;
            case HouseholdEdit.Partner partner:
                if (family.Answer("home") is not (Couple or Family)) throw new ArgumentException(unavailable);
                Person("partner", "partner", partner.Person, "partner");
                break;
            case HouseholdEdit.Children children:
                if (family.Answer("home") is not (Parent or Family)) throw new ArgumentException(unavailable);
                var count = children.People.Length;
                if (count is < 1 or > 10)
                {
                    errors["children"] = [count == 0 ? "Add at least one child." : "You can add up to 10 children."];
                    break;
                }
                var previous = PreviousChildren(family, children.People);
                for (var i = 0; i < count; i++)
                {
                    Person(ChildIds[i], $"children[{i}]", children.People[i], previous[i]);
                    answers[ChildIds[i] + "-more"] = [i + 1 < count ? "Yes" : "No"];
                }
                break;
            case HouseholdEdit.Faith faith:
                if (faith.Choice == null) answers["faith"] = [];
                else if (FaithChoices.Contains(faith.Choice)) answers["faith"] = [faith.Choice];
                else errors["faith"] = [choose];
                break;
            case HouseholdEdit.Location { Values: { } values }:
                try
                {
                    home = Place.Resolve(values, data);
                    answers["location"] = home.Coordinates();
                }
                catch (ArgumentException ex) { errors["location"] = [ex.Message]; }
                break;
            case HouseholdEdit.Driving driving:
                if (driving.Cars is >= 0 and <= 2)
                    answers["cars"] = [driving.Cars switch { 0 => "None", 1 => "One", _ => "Two or more" }];
                else errors["cars"] = [choose];
                if (driving.Minutes is int minutes && (minutes is >= 5 and <= 60 && minutes % 5 == 0 ||
                    minutes == 120 && family.TravelLimit() == 120))
                    answers["travel"] = [minutes.ToString(CultureInfo.InvariantCulture)];
                else errors["minutes"] = [choose];
                break;
        }
        if (errors.Count > 0) throw new InvalidAnswers(errors);

        var changed = family with { Answers = answers, Home = home, ResumeKey = null, ReturnToHousehold = false };
        var allowed = Path(changed, data).Select(step => step.Key).ToHashSet();
        if (!answers.ContainsKey("travel")) allowed.Add("drive");
        foreach (var key in answers.Keys.Except(allowed).ToArray()) answers.Remove(key);
        var next = View(changed, data).Next switch
        {
            null => null,
            string key when key.StartsWith("partner-", StringComparison.Ordinal) => "partner",
            string key when key.StartsWith("child", StringComparison.Ordinal) => "children",
            _ => throw new ArgumentException("Finish setup first.")
        };
        return changed with
        {
            Plans = ReassignPlans(family, changed),
            ResumeKey = next,
            ReturnToHousehold = next != null
        };
    }

    private static readonly string[] ChildIds = [.. Enumerable.Range(1, 10).Select(i => $"child{i}")];

    private static string?[] PreviousChildren(Household before, PersonAnswer[] children)
    {
        // Reserve saved interests for each unchanged name first. A sibling may have moved rows.
        // Only a remaining position can then be a rename with a retired interest.
        var available = ChildIds.Where(id => before.Answer(id + "-name") != null).ToList();
        var matches = new string?[children.Length];
        for (var i = 0; i < children.Length; i++)
        {
            var name = children[i].Name?.Trim();
            var previous = available.Find(id => before.Answer(id + "-name") == name);
            if (previous == null) continue;
            matches[i] = previous;
            available.Remove(previous);
        }
        for (var i = 0; i < children.Length; i++)
            if (matches[i] == null && available.Contains(ChildIds[i])) matches[i] = ChildIds[i];
        return matches;
    }

    private static Commitment[] ReassignPlans(Household before, Household after)
    {
        // A plan names its attendee. Match unchanged names before interpreting a position as a rename.
        Commitment Reassign(Commitment plan)
        {
            if (plan.Who == "Everyone" || after.HasMember(plan.Who)) return plan;
            var key = before.Answers.FirstOrDefault(entry =>
                (entry.Key == "name" || entry.Key.EndsWith("-name", StringComparison.Ordinal)) &&
                entry.Value.Contains(plan.Who)).Key;
            if (key == null) return plan;
            var replacement = after.Answer(key);
            if (key.StartsWith("child", StringComparison.Ordinal) &&
                ChildIds.Any(child => before.Answer(child + "-name") == replacement)) replacement = null;
            return plan with { Who = replacement ?? "Everyone" };
        }
        return [.. before.Plans.Select(Reassign)];
    }
}
