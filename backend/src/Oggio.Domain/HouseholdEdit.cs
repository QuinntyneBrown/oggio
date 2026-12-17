using System.Globalization;

namespace Oggio.Domain;

public sealed record PersonAnswer(string? Name, int? Age, string[]? Interests);

public abstract record HouseholdEdit
{
    public sealed record About(string? Name, string? Home) : HouseholdEdit;
    public sealed record Partner(PersonAnswer Person) : HouseholdEdit;
    public sealed record Children(PersonAnswer[] People, int?[]? PreviousIndices = null) : HouseholdEdit;
    public sealed record Faith(string? Choice) : HouseholdEdit;
    public sealed record Location(string[]? Values) : HouseholdEdit;
    public sealed record Commitments : HouseholdEdit;
    public sealed record Driving(int? Cars, int? Minutes) : HouseholdEdit;
}

public sealed class InvalidAnswers(Dictionary<string, string[]> errors) : ArgumentException("Some answers need another look.")
{
    public Dictionary<string, string[]> Errors { get; } = errors;
}

public static partial class Onboarding
{
    public static Household SaveGroup(Household current, HouseholdEdit group, Catalog data)
    {
        var family = ForSetup(current);
        var key = group switch
        {
            HouseholdEdit.About => "about",
            HouseholdEdit.Partner => "partner",
            HouseholdEdit.Children => "children",
            HouseholdEdit.Faith => "faith",
            HouseholdEdit.Location => "location",
            HouseholdEdit.Driving => "driving",
            HouseholdEdit.Commitments => "commitments",
            _ => throw new ArgumentException("Return to your current question.")
        };
        if (family.ReturnToHousehold || !SetupView(family, data).Steps.Any(step => SetupGroup(step.Key) == key))
            throw new ArgumentException("Return to your current question.");
        if (group is HouseholdEdit.Location { Values: null }) group = new HouseholdEdit.Location([]);
        var saved = Apply(family, group, data, setup: true);
        var path = Path(saved, data).Select(step => SetupGroup(step.Key)).Distinct();
        return saved with { ResumeKey = path.SkipWhile(groupKey => groupKey != key).Skip(1).FirstOrDefault() };
    }

    public static Household Edit(Household current, HouseholdEdit group, Catalog data)
    {
        var family = ForSetup(current);
        if (group is HouseholdEdit.Commitments) throw new ArgumentException("Return to your current question.");
        if (!family.ReturnToHousehold && SetupView(family, data).Next != null)
            throw new ArgumentException("Finish setup first.");
        var changed = Apply(family, group, data);
        var next = SetupView(changed, data).Next switch
        {
            null => null,
            "partner" => "partner",
            "children" => "children",
            _ => throw new ArgumentException("Finish setup first.")
        };
        return changed with { ResumeKey = next, ReturnToHousehold = next != null };
    }

    private static Household Apply(Household family, HouseholdEdit group, Catalog data, bool setup = false)
    {
        var answers = new Dictionary<string, string[]>(family.Answers);
        var home = family.Home;
        string?[]? previousChildren = null;
        var errors = new Dictionary<string, string[]>();
        const string choose = "Choose an option.";
        const string unavailable = "Return to your current question.";

        string Name(string field, string? input)
        {
            var name = input?.Trim() ?? "";
            if (name.Length == 0)
                errors[field] = [field == "name" ? "Add your first name so we know what to call you."
                    : "Add a name so we know what to call them."];
            else if (input is { Length: > 100 } || !ValidName(name)) errors[field] = ["Enter just a first name."];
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
                else errors["home"] = [!setup && about.Home is (null or "") ? "Choose who's at home." : choose];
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
                previousChildren = PreviousChildren(family, children);
                if (previousChildren == null)
                {
                    errors["children"] = ["Check the list of children and try again."];
                    break;
                }
                for (var i = 0; i < count; i++)
                {
                    Person(ChildIds[i], $"children[{i}]", children.People[i], previousChildren[i]);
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
            case HouseholdEdit.Commitments:
                answers["commitments"] = [];
                break;
            case HouseholdEdit.Driving driving:
                if (driving.Cars is >= 0 and <= 2)
                    answers["cars"] = [driving.Cars switch { 0 => "None", 1 => "One", _ => "Two or more" }];
                else errors["cars"] = [choose];
                if (driving.Minutes is int minutes && (minutes is >= 5 and <= 60 && minutes % 5 == 0 ||
                    minutes == family.TravelLimit() && (minutes is >= 5 and <= 60 or 120)))
                    answers["travel"] = [minutes.ToString(CultureInfo.InvariantCulture)];
                else errors["minutes"] = [choose];
                break;
        }
        if (errors.Count > 0) throw new InvalidAnswers(errors);

        var changed = family with { Answers = answers, Home = home, ResumeKey = null, ReturnToHousehold = false };
        var allowed = Path(changed, data).Select(step => step.Key).ToHashSet();
        if (!answers.ContainsKey("travel")) allowed.Add("drive");
        foreach (var key in answers.Keys.Except(allowed).ToArray()) answers.Remove(key);
        return changed with { Plans = ReassignPlans(family, changed, previousChildren) };
    }

    private static readonly string[] ChildIds = [.. Enumerable.Range(1, 10).Select(i => $"child{i}")];

    private static string?[]? PreviousChildren(Household before, HouseholdEdit.Children edit)
    {
        var children = edit.People;
        var matches = new string?[children.Length];
        if (edit.PreviousIndices is { } positions)
        {
            // Original rows are one-based. Zero represents a newly added child, even if a
            // different child occupied this same position before the edit.
            if (positions.Length != children.Length) return null;
            var used = new HashSet<int>();
            for (var i = 0; i < positions.Length; i++)
            {
                if (positions[i] is not int index || index < 0 || index > ChildIds.Length) return null;
                if (index == 0) continue;
                var id = ChildIds[index - 1];
                if (!used.Add(index) || before.Answer(id + "-name") == null) return null;
                matches[i] = id;
            }
            return matches;
        }

        // Reserve saved interests for each unchanged name first. A sibling may have moved rows.
        // Only a remaining position can then be a rename with a retired interest.
        var available = ChildIds.Where(id => before.Answer(id + "-name") != null).ToList();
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

    private static Commitment[] ReassignPlans(Household before, Household after, string?[]? previousChildren)
    {
        Commitment Reassign(Commitment plan)
        {
            if (plan.Who == "Everyone" || !before.HasMember(plan.Who)) return plan;
            if (previousChildren != null)
            {
                if (before.Answer("name") == plan.Who || before.Answer("partner-name") == plan.Who) return plan;
                // Plans identify people by first name. Keep shared names if still present.
                var names = Enumerable.Range(0, previousChildren.Length)
                    .Where(i => previousChildren[i] is { } id && before.Answer(id + "-name") == plan.Who)
                    .Select(i => after.Answer(ChildIds[i] + "-name")).Distinct().ToArray();
                if (names.Contains(plan.Who)) return plan;
                return plan with { Who = names is [string renamed] ? renamed : "Everyone" };
            }
            if (after.HasMember(plan.Who)) return plan;
            var key = before.Answers.FirstOrDefault(entry =>
                (entry.Key == "name" || entry.Key.EndsWith("-name", StringComparison.Ordinal)) &&
                entry.Value.Contains(plan.Who)).Key;
            return plan with { Who = after.Answer(key) ?? "Everyone" };
        }
        return [.. before.Plans.Select(Reassign)];
    }
}
