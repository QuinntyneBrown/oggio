using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Oggio.Domain;

/// <summary>The public facts of one event that a collection's rule can read (L2-328). The day and time are those where it is.</summary>
public sealed record CollectionCandidate(string Id, string Title, string Venue, string Organiser, string City, string[] Activity,
    string? Category, string Date, string StartTime, double? Price, int MinAge, int MaxAge, int? Score, bool Verified)
{
    /// <summary>The tags staff gave the event (L2-396). A rule can read them. No public answer ever holds them.</summary>
    public string[] Tags { get; init; } = [];
    /// <summary>Every category of an item that has several, such as a film's genres. A rule reads them in place of <c>Category</c>.</summary>
    public string[]? Categories { get; init; }
    /// <summary>
    /// The fields this item has no fact for (L2-413 criterion 8). A film has no venue or start time and a restaurant no
    /// day, so a test on one of them matches only a test for null.
    /// </summary>
    public string[] Lacks { get; init; } = [];
}

/// <summary>Why a rule cannot be read, in the words the browser uses, with the column it starts at.</summary>
public sealed class RuleProblemException(string message, int offset) : Exception($"{message} (column {offset + 1})");

/// <summary>
/// A collection's rule: the event picker's language over public facts (L2-250, L2-328). The browser reads it first, in
/// event-query.ts, and the two are tested with one table of rules. The text is never run as code.
/// </summary>
public sealed partial class CollectionRule
{
    public const int Longest = 2000;
    private const int Deepest = 12;
    private enum Kind { Text, Date, Time, Number, Flag }
    private static readonly Dictionary<string, Kind> Fields = new(StringComparer.OrdinalIgnoreCase)
    {
        ["text"] = Kind.Text,
        ["title"] = Kind.Text,
        ["venue"] = Kind.Text,
        ["organiser"] = Kind.Text,
        ["date"] = Kind.Date,
        ["startTime"] = Kind.Time,
        ["city"] = Kind.Text,
        ["age"] = Kind.Number,
        ["minAge"] = Kind.Number,
        ["maxAge"] = Kind.Number,
        ["activity"] = Kind.Text,
        ["category"] = Kind.Text,
        ["tag"] = Kind.Text,
        ["price"] = Kind.Number,
        ["score"] = Kind.Number,
        ["verified"] = Kind.Flag
    };
    private static readonly string[] Household = ["eligible", "distance", "driveMinutes"];

    [GeneratedRegex("""
        "(?:[^"\\]|\\.)*"|[0-9]{4}-[0-9][0-9]-[0-9][0-9]|[0-9][0-9]:[0-9][0-9]|[0-9]+(?:\.[0-9]+)?|[a-zA-Z]+|[!<>]=|\S
        """)]
    private static partial Regex Token();
    [GeneratedRegex(@"\A([01][0-9]|2[0-3]):[0-5][0-9]\z")]
    private static partial Regex Clock();

    private delegate bool Test(CollectionCandidate item, string today);
    // "today" is settled when the rule is used.
    private static readonly object Today = new();

    private readonly string text;
    private readonly Match[] tokens;
    private readonly Test matches;
    private readonly string sort = "startTime";
    private readonly bool descending;
    private int cursor;

    private CollectionRule(string text)
    {
        this.text = text;
        if (text.Length > Longest) throw new RuleProblemException("Shorten the query to 2,000 characters.", Longest);
        tokens = Token().Matches(text).ToArray();
        matches = Word.Length > 0 && !Is("FROM") && !Is("ORDER") ? Expression(0) : (_, _) => true;
        if (Is("FROM")) throw Fail("FROM needs a household, so a collection can’t use it.");
        if (Take("ORDER"))
        {
            Need("BY");
            sort = Field();
            descending = Take("DESC");
            if (!descending) Take("ASC");
        }
        if (Word.Length > 0) throw Fail("Use AND, OR or ORDER BY.");
    }

    /// <exception cref="RuleProblemException">The rule cannot be read.</exception>
    public static CollectionRule Parse(string text) => new(text);

    /// <summary>
    /// The events that match, in the rule's order. Those that tie go by date, start time and ID, and those without the
    /// fact it orders by come last (L2-328 criterion 5). <paramref name="today"/> is a day such as 2026-06-13.
    /// </summary>
    public IEnumerable<CollectionCandidate> Choose(IEnumerable<CollectionCandidate> events, string today)
    {
        var found = events.Where(item => matches(item, today)).Select(item => (Item: item, Key: SortKey(item)))
            .OrderBy(x => x.Key == null);
        var order = Comparer<object?>.Create(Compare);
        return (descending ? found.ThenByDescending(x => x.Key, order) : found.ThenBy(x => x.Key, order))
            .ThenBy(x => Start(x.Item), StringComparer.Ordinal).ThenBy(x => x.Item.Id, StringComparer.Ordinal).Select(x => x.Item);
    }

    /// <summary>Whether the rule chooses this item on <paramref name="today"/>, whatever its order.</summary>
    public bool Matches(CollectionCandidate item, string today) => matches(item, today);

    private static string Start(CollectionCandidate item) => item.Date + item.StartTime;
    private object? SortKey(CollectionCandidate item) => sort == "startTime" ? Start(item)
        : Read(item, sort) is string[] several ? Lower(string.Join(' ', several)) : Lower(Read(item, sort));

    private static int Compare(object? one, object? other) =>
        one is string a && other is string b ? string.CompareOrdinal(a, b) : Comparer<object?>.Default.Compare(one, other);
    private static object? Lower(object? value) => value is string words ? words.ToLowerInvariant() : value;

    // Every number is a double, as it is in the browser.
    private static object? Read(CollectionCandidate item, string field) => item.Lacks.Contains(field) ? null : field switch
    {
        "text" => new[] { item.Title, item.Venue, item.Organiser },
        "title" => item.Title,
        "venue" => item.Venue,
        "organiser" => item.Organiser,
        "city" => item.City,
        "activity" => item.Activity,
        "category" => item.Categories ?? (object?)item.Category,
        "tag" => item.Tags,
        "date" => item.Date,
        "startTime" => item.StartTime,
        "price" => item.Price,
        "age" or "minAge" => (double)item.MinAge,
        "maxAge" => (double)item.MaxAge,
        "score" => (double?)item.Score,
        _ => item.Verified
    };

    private static Test Comparison(string field, string op, object?[] values)
    {
        bool One(CollectionCandidate item, object? raw, string today)
        {
            var actual = Lower(raw);
            return values.Any(value =>
            {
                var expected = value == Today ? today : value;
                if (actual == null || expected == null) return actual == expected;
                // An event is for an age when its range holds it.
                var upper = field == "age" ? (double)item.MaxAge : actual;
                return op switch
                {
                    "~" => ((string)actual).Contains((string)expected, StringComparison.Ordinal),
                    "<" => Compare(actual, expected) < 0,
                    "<=" => Compare(actual, expected) <= 0,
                    ">" => Compare(upper, expected) > 0,
                    ">=" => Compare(upper, expected) >= 0,
                    _ => field == "age" ? Compare(actual, expected) <= 0 && Compare(upper, expected) >= 0 : Compare(actual, expected) == 0
                };
            });
        }
        return (item, today) =>
        {
            var fact = Read(item, field);
            // An unknown fact matches only a test for null.
            if (fact == null && !values.Contains(null)) return false;
            // An item with no tags has none to compare, so only a test for null finds it.
            if (field == "tag" && fact is string[] { Length: 0 }) return (op == "!=") != values.Contains(null);
            return (op == "!=") != (fact is string[] several ? several.Any(x => One(item, x, today)) : One(item, fact, today));
        };
    }

    private string Word => cursor < tokens.Length ? tokens[cursor].Value : "";
    private bool Is(string word) => Word.Equals(word, StringComparison.OrdinalIgnoreCase);
    private RuleProblemException Fail(string message) => new(message, cursor < tokens.Length ? tokens[cursor].Index : text.Length);
    private bool Take(string word)
    {
        if (!Is(word)) return false;
        cursor++;
        return true;
    }
    private void Need(string word)
    {
        if (!Take(word)) throw Fail($"Expected {word}.");
    }

    private string Field()
    {
        if (Household.FirstOrDefault(Is) is { } home) throw Fail($"{home} needs a household, so a collection can’t use it.");
        if (Is("occasion")) throw Fail("occasion is worked out on each device, so a collection can’t use it.");
        var field = Fields.Keys.FirstOrDefault(Is) ?? throw Fail($"Unknown field. Try {(Word.StartsWith('p') ? "price" : "title")}.");
        cursor++;
        return field;
    }

    private static string[] Operators(string field) => Fields[field] switch
    {
        Kind.Text => ["=", "!=", "IN", "~"],
        Kind.Flag => ["=", "!=", "IN"],
        _ => ["=", "!=", "IN", "<", "<=", ">", ">="]
    };

    private Test Expression(int depth)
    {
        var groups = new List<Test[]>();
        do
        {
            var group = new List<Test>();
            do group.Add(Atom(depth)); while (Take("AND"));
            groups.Add([.. group]);
        } while (Take("OR"));
        return (item, today) => groups.Any(group => group.All(test => test(item, today)));
    }

    private Test Atom(int depth)
    {
        if (depth > Deepest) throw Fail("Use at most 12 levels of parentheses or NOT.");
        if (Take("NOT"))
        {
            var inner = Atom(depth + 1);
            return (item, today) => !inner(item, today);
        }
        if (Take("("))
        {
            var inner = Expression(depth + 1);
            Need(")");
            return inner;
        }
        var field = Field();
        var op = Word.ToUpperInvariant();
        if (!Operators(field).Contains(op)) throw Fail($"Use {string.Join(", ", Operators(field))} with {field}.");
        cursor++;
        var values = new List<object?>();
        if (op == "IN")
        {
            Need("(");
            do values.Add(Value(field, op)); while (Take(","));
            Need(")");
        }
        else values.Add(Value(field, op));
        return Comparison(field, op, [.. values]);
    }

    private object? Value(string field, string op)
    {
        var token = Word;
        if (token.Length == 0) throw Fail($"Enter a value for {field}.");
        if (op is "=" or "!=" or "IN" && Take("NULL")) return null;
        if (field == "date" && Take("TODAY")) return Today;
        var quoted = token[0] == '"';
        var words = quoted ? Unquoted(token) : token;
        object value = words.ToLowerInvariant();
        switch (Fields[field])
        {
            case Kind.Flag:
                if (!Is("true") && !Is("false")) throw Fail("Use true or false.");
                value = Is("true");
                break;
            case Kind.Number:
                // A quoted number is text.
                if (!double.TryParse(token, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var number) || !double.IsFinite(number) ||
                    field == "score" && number > 100 || field != "price" && !double.IsInteger(number))
                    throw Fail(field == "score" ? "Use a score from 0 to 100." : $"Use a non-negative number for {field}.");
                value = number;
                break;
            case Kind.Date:
                if (!DateOnly.TryParseExact(words, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                    throw Fail("Use today or YYYY-MM-DD.");
                break;
            case Kind.Time:
                if (!Clock().IsMatch(words)) throw Fail("""Use HH:mm, for example "16:00".""");
                break;
            default:
                if (!quoted || string.IsNullOrWhiteSpace(words)) throw Fail("Use non-empty text in double quotes.");
                break;
        }
        cursor++;
        return value;
    }

    private string Unquoted(string token)
    {
        // Half of a character written as an escape is valid JSON that no text can hold.
        try { return JsonSerializer.Deserialize<string>(token)!; }
        catch (Exception unread) when (unread is JsonException or InvalidOperationException) { throw Fail("Check the double quotes."); }
    }
}
