using System.Globalization;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

internal static class GroupBody
{
    private const string Invalid = "Check your answer.";

    private static readonly Dictionary<string, string[]> Fields = new()
    {
        ["about"] = ["name", "home"],
        ["partner"] = ["name", "age", "interests"],
        ["children"] = ["children"],
        ["faith"] = ["faith"],
        ["location"] = ["place", "point"],
        ["driving"] = ["cars", "minutes"],
        ["commitments"] = []
    };

    internal static bool IsGroup(string key) => Fields.ContainsKey(key);

    private static void CheckFields(JsonElement body, string[] allowed, bool editing)
    {
        if (body.ValueKind != JsonValueKind.Object) throw new ArgumentException(Invalid);
        var seen = new HashSet<string>();
        foreach (var field in body.EnumerateObject())
        {
            if (!allowed.Contains(field.Name) || !seen.Add(field.Name)) throw new ArgumentException(Invalid);
            // Household's editor gives its existing keyed error for a long name.
            if (!(editing && field.Name == "name") && Text(field.Value) is { Length: > 100 })
                throw new ArgumentException(Invalid);
        }
    }

    private static JsonElement Field(JsonElement body, string key) =>
        body.ValueKind == JsonValueKind.Object && body.TryGetProperty(key, out var value) ? value : default;

    private static string? Text(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static string[]? Strings(JsonElement values)
    {
        if (values.ValueKind != JsonValueKind.Array) return null;
        if (values.GetArrayLength() > 50) throw new ArgumentException(Invalid);
        var result = new List<string>();
        foreach (var value in values.EnumerateArray())
        {
            if (Text(value) is not { } text) return null;
            if (text.Length > 100) throw new ArgumentException(Invalid);
            result.Add(text);
        }
        return [.. result];
    }

    private static int? Number(JsonElement value) =>
        value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : null;

    private static PersonAnswer Person(JsonElement person)
    {
        var value = Field(person, "age");
        var age = Number(value);
        if (Text(value) is { Length: <= 3 } digits &&
            int.TryParse(digits, NumberStyles.None, CultureInfo.InvariantCulture, out var typed)) age = typed;
        return new(Text(Field(person, "name")), age, Strings(Field(person, "interests")));
    }

    private static HouseholdEdit.Children Children(JsonElement value, bool editing)
    {
        if (value.ValueKind != JsonValueKind.Array) return new([]);
        var rows = value.EnumerateArray().ToArray();
        foreach (var row in rows)
            if (row.ValueKind == JsonValueKind.Object)
                CheckFields(row, ["name", "age", "interests", "previousIndex"], editing);
        var positions = rows.Select(row => Field(row, "previousIndex")).ToArray();
        // Distinguish an older client omitting every index from a missing or malformed entry.
        return new([.. rows.Select(Person)], positions.All(p => p.ValueKind == JsonValueKind.Undefined)
            ? null : [.. positions.Select(Number)]);
    }

    private static string[]? Location(JsonElement body)
    {
        // A blank saved-location edit keeps the coarse point without putting it back in an input.
        if (!body.EnumerateObject().Any()) return null;
        var point = Field(body, "point");
        var place = Field(body, "place");
        if (Text(place) is { Length: <= 100 } text && point.ValueKind == JsonValueKind.Undefined) return [text.Trim()];
        if (place.ValueKind == JsonValueKind.Undefined &&
            point.ValueKind == JsonValueKind.Array && point.GetArrayLength() == 3)
        {
            var values = point.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Number ? v.GetRawText() : Text(v) ?? "").ToArray();
            return values.All(v => v.Length <= 100) ? values : [];
        }
        return [];
    }

    internal static HouseholdEdit Read(string key, JsonElement body, bool editing)
    {
        if (!Fields.TryGetValue(key, out var fields)) throw new ArgumentException("Return to your current question.");
        try
        {
            CheckFields(body, fields, editing);
            return key switch
            {
                "about" => new HouseholdEdit.About(Text(Field(body, "name")), Text(Field(body, "home"))),
                "partner" => new HouseholdEdit.Partner(Person(body)),
                "children" => Children(Field(body, "children"), editing),
                "faith" => new HouseholdEdit.Faith(Field(body, "faith").ValueKind == JsonValueKind.Null
                    ? null : Text(Field(body, "faith")) ?? ""),
                "location" => new HouseholdEdit.Location(Location(body)),
                "driving" => new HouseholdEdit.Driving(Number(Field(body, "cars")), Number(Field(body, "minutes"))),
                "commitments" => new HouseholdEdit.Commitments(),
                _ => throw new ArgumentException(Invalid)
            };
        }
        // Property names and strings are decoded lazily, including invalid escaped surrogates.
        catch (InvalidOperationException) { throw new ArgumentException(Invalid); }
    }
}
