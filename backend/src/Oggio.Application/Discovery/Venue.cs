namespace Oggio.Application.Discovery;

public record Venue(double Latitude, double Longitude, string? Name = null, bool FreeDropIns = false)
{
    // Shared boards may publish a directory in addition to dated rows.
    // Require its address when a location has been reviewed against it.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Street { get; init; }
}
