namespace Oggio.Application.Discovery;

public record Venue(double Latitude, double Longitude, string? Name = null, bool FreeDropIns = false)
{
    // Shared boards may publish a directory in addition to dated rows.
    // Require its address when a location has been reviewed against it.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? Street { get; init; }

    // Publisher's directory code. The branch schedule can outlive a
    // particular event URL and is for readers to check manually.
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string? BranchCode { get; init; }

    public static bool ValidCode(string? code) =>
        code is { Length: >= 2 and <= 8 } && code.All(char.IsAsciiLetterUpper);
}
