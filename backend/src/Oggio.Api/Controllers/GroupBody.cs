using System.Globalization;
using System.Text.Json;
using Oggio.Domain;

namespace Oggio.Api.Controllers;

internal static class GroupBody
{
    private const string Invalid = "Check your answer.";

    private static JsonElement Field(JsonElement body, string key) =>
        body.ValueKind == JsonValueKind.Object && body.TryGetProperty(key, out var value) ? value : default;

    private static string? Text(JsonElement value)
    {
        if (value.ValueKind != JsonValueKind.String) return null;
        var text = value.GetString()!;
        return text.Length <= 100 ? text : throw new ArgumentException(Invalid);
    }

    internal static string[]? Strings(JsonElement values)
    {
        if (values.ValueKind != JsonValueKind.Array) return null;
        if (values.GetArrayLength() > 50) throw new ArgumentException(Invalid);
        var result = new List<string>();
        foreach (var value in values.EnumerateArray())
        {
            if (Text(value) is not { } text) return null;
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

    private static string[]? Location(JsonElement body)
    {
        // A blank saved-location edit keeps the coarse point without putting it back in an input.
        if (!body.EnumerateObject().Any()) return null;
        var point = Field(body, "point");
        var place = Field(body, "place");
        if (Text(place) is { } text && point.ValueKind == JsonValueKind.Undefined) return [text.Trim()];
        if (place.ValueKind == JsonValueKind.Undefined &&
            point.ValueKind == JsonValueKind.Array && point.GetArrayLength() == 3)
            return [.. point.EnumerateArray().Select(v => v.ValueKind == JsonValueKind.Number ? v.GetRawText() : Text(v) ?? "")];
        return [];
    }

    internal static HouseholdEdit Read(string key, JsonElement body)
    {
        if (body.ValueKind != JsonValueKind.Object) throw new ArgumentException(Invalid);
        return key switch
        {
            "about" => new HouseholdEdit.About(Text(Field(body, "name")), Text(Field(body, "home"))),
            "partner" => new HouseholdEdit.Partner(Person(body)),
            "children" => new HouseholdEdit.Children(Field(body, "children") is { ValueKind: JsonValueKind.Array } children
                ? [.. children.EnumerateArray().Select(Person)] : []),
            "faith" => new HouseholdEdit.Faith(Field(body, "faith").ValueKind == JsonValueKind.Null
                ? null : Text(Field(body, "faith")) ?? ""),
            "location" => new HouseholdEdit.Location(Location(body)),
            "driving" => new HouseholdEdit.Driving(Number(Field(body, "cars")), Number(Field(body, "minutes"))),
            _ => throw new ArgumentException("Return to your current question.")
        };
    }
}
