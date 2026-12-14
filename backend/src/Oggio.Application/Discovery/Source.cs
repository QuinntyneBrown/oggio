namespace Oggio.Application.Discovery;

public record Source(string Region, string Format, Uri Url, string Zone, bool Approved, string Terms, Dictionary<string, Venue> Venues)
{
    public string? DetailPath { get; init; }
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public string[]? DetailSuffixes { get; init; }
    public VenueBounds? NewVenues { get; init; }

    public bool AcceptsLocation(string name, double latitude, double longitude) =>
        Venues.TryGetValue(name, out var known)
            ? Math.Abs(known.Latitude - latitude) <= .002 && Math.Abs(known.Longitude - longitude) <= .002
            : NewVenues?.Contains(latitude, longitude) == true;
}

public record VenueBounds(double South, double North, double West, double East)
{
    public bool Valid => South >= -90 && North <= 90 && South < North && North - South <= 1 &&
        West >= -180 && East <= 180 && West < East && East - West <= 1;
    public bool Contains(double latitude, double longitude) =>
        Valid && latitude >= South && latitude <= North && longitude >= West && longitude <= East;
}

public interface ICalendarIndex
{
    Uri[] Details(Source source, string html);
}
