using System.Text.Json.Nodes;
namespace Oggio.Tests;

/// <summary>Builds version 1 event files. Each test changes only the fact it is about.</summary>
internal static class EventFile
{
    public static readonly DateTimeOffset Now = new(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);
    public const string Source = "https://example.org/events";

    public static JsonObject Listing(string title = "Winter walks") => new()
    {
        ["Title"] = title,
        ["Venue"] = "Lake Park",
        ["Start"] = "2026-12-19T10:00:00-05:00",
        ["End"] = "2026-12-19T11:00:00-05:00",
        ["Latitude"] = 43.65,
        ["Longitude"] = -79.38,
        ["Url"] = "https://example.org/events/walks",
        ["Price"] = 0,
        ["MinAge"] = 4,
        ["MaxAge"] = 120,
        ["Interests"] = new JsonArray()
    };

    public static JsonObject Feed(params JsonObject[] listings) => new()
    {
        ["Source"] = Source,
        ["Format"] = null,
        ["CheckedAt"] = "2026-12-14T15:00:00Z",
        ["Listings"] = new JsonArray(listings)
    };

    public static JsonObject Document(params JsonObject[] feeds) => new()
    {
        ["schemaVersion"] = 1,
        ["feeds"] = new JsonArray(feeds)
    };
}
