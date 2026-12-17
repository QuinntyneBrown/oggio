using System.Text.Json;

namespace Oggio.Api.Admin;

// L2-266: one description of the file, for the Format dialog and the template alike.
public static class ImportFormat
{
    public sealed record Field(string Name, string Type, bool Required, string Note);

    public static readonly string[] Categories =
    [
        "Nature", "Animals", "Arts & crafts", "Books", "Museums", "Music", "Theatre", "Film", "Sport", "Swimming",
        "Festivals"
    ];

    public static readonly Field[] Fields =
    [
        new("eventId", "String", false, "Oggio event ID from Event details. Required to import details."),
        new("details", "Object", false, "Optional public fields. Live imports fill missing fields only."),
        new("externalId", "String", false, "Your ID. A match in this source updates the event."),
        new("title", "String", true, "Up to 120 characters."),
        new("start", "ISO date-time", true, "Include the offset, e.g. 2025-06-21T10:00:00+01:00."),
        new("end", "ISO date-time", true, "Include the offset. Must be after start."),
        new("venue", "String", true, "Name of the venue."),
        new("area", "String", false, "For example, Hove or Kemptown."),
        new("organiser", "String", true, "Name of the organiser."),
        new("ageMin", "Number", true, "0–18."),
        new("ageMax", "Number", true, "From ageMin to 99. Use 99 for adults too."),
        new("price", "Number", true, "Price per child. Use 0 for free."),
        new("category", "String", true,
            string.Join(", ", Categories[..^1]) + " or " + Categories[^1] + "."),
        new("url", "HTTPS URL", true, "Booking or listing page."),
        new("image", "HTTPS URL", false, "Cover image.")
    ];

    public const string TemplateName = "oggio-events-template.json";

    public static readonly string Example = JsonSerializer.Serialize(new[]
    {
        new
        {
            eventId = "replace-with-the-oggio-event-id",
            details = new { summary = "Explore rock pools with a local guide." },
            externalId = "my-org-2025-06-21-rockpools",
            title = "Rock pool rummage",
            start = "2025-06-21T10:00:00+01:00",
            end = "2025-06-21T11:30:00+01:00",
            venue = "Hove Lagoon",
            area = "Hove",
            organiser = "Sussex Wildlife Trust",
            ageMin = 4,
            ageMax = 11,
            price = 0,
            category = "Nature",
            url = "https://example.org/events/rockpools",
            image = "https://example.org/images/rockpools.jpg"
        }
    }, new JsonSerializerOptions { WriteIndented = true, Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping });
}
