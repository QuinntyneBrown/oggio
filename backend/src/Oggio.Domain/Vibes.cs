namespace Oggio.Domain;

/// <summary>L2-415: the vibes Today's chip row filters by, worked out from an event's activities, price and ages.</summary>
public static class Vibes
{
    private static readonly IReadOnlyDictionary<string, string[]> FromActivity = new Dictionary<string, string[]>
    {
        ["nature"] = ["outdoors"], ["festivals"] = ["outdoors"], ["animals"] = ["animals", "outdoors"],
        ["arts"] = ["creative"], ["books"] = ["creative"],
        ["museums"] = ["culture"], ["theatre"] = ["culture"], ["films"] = ["culture"],
        ["music"] = ["music"], ["sport"] = ["active"], ["swimming"] = ["active"],
    };

    public static string[] Of(Listing item) => Of(Personalisation.ActivitiesOf(item), item.Price, item.MinAge);

    public static string[] Of(IEnumerable<string> activities, decimal? price, int? minAge) =>
    [
        .. activities.SelectMany(a => FromActivity.GetValueOrDefault(a) ?? []).Distinct(),
        .. price == 0 ? ["free"] : Array.Empty<string>(),
        .. minAge <= 2 ? ["little"] : Array.Empty<string>(),
    ];
}
