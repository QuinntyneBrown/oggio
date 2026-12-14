using System.Text.RegularExpressions;

namespace Oggio.Infrastructure.Discovery;

internal static partial class Attendance
{
    [GeneratedRegex(@"\b(cancelled|canceled|postponed|sold[ -]?out|private (rental|event|function)|members only|registration (?:is |is now )?(?:closed|full)|(?:event|session) is full|join the wait ?list|wait ?list only|online only|virtual only|test event|annulée?s?|reportée?s?|à guichets fermés|complet|complète)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex Status();

    public static bool Unavailable(string? name) => string.IsNullOrWhiteSpace(name) || Status().IsMatch(name);

    [GeneratedRegex(@"\b(1[89]|21)\s*\+|\badults?[ -]only\b|\bmust be (18|19|21)\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AdultRestriction();

    public static bool AdultOnly(string name) => AdultRestriction().IsMatch(name);
    [GeneratedRegex(@"\b(all[ -]ages|tous les âges|tous âges)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex AllAgesPattern();

    public static bool AllAges(string name) => AllAgesPattern().IsMatch(name);
}
