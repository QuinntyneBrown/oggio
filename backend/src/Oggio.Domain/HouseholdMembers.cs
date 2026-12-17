using System.Globalization;

namespace Oggio.Domain;

/// <summary>Someone at home other than the person who set the household up, by the place they hold in it.</summary>
public sealed record HouseholdMember(string Slot, string Name, int? Age);

public static partial class Onboarding
{
    private const string PartnerId = "partner";

    /// <summary>The partner, then each child, in setup order.</summary>
    public static HouseholdMember[] Others(Household family) =>
        [.. ChildIds.Prepend(PartnerId).Where(id => family.Answer(id + "-name") != null).Select(id =>
            new HouseholdMember(id, family.Answer(id + "-name")!,
                int.TryParse(family.Answer(id + "-age"), CultureInfo.InvariantCulture, out var age) ? age : null))];

    /// <summary>
    /// Where everyone who stays has moved to, by the place they had. Someone who left is absent. It uses
    /// the same match that keeps each child's plans and interests (<see cref="PreviousChildren"/>).
    /// </summary>
    public static Dictionary<string, string> Moved(Household before, HouseholdEdit edit, Household after)
    {
        var present = Others(after).Select(x => x.Slot).ToHashSet();
        if (edit is not HouseholdEdit.Children children)
            return Others(before).Where(x => present.Contains(x.Slot)).ToDictionary(x => x.Slot, x => x.Slot);
        var moved = new Dictionary<string, string>();
        if (present.Contains(PartnerId)) moved[PartnerId] = PartnerId;
        var previous = PreviousChildren(ForSetup(before), children) ?? [];
        for (var i = 0; i < previous.Length; i++)
            if (previous[i] is { } old) moved[old] = ChildIds[i];
        return moved;
    }
}
