using System.Globalization;
using System.Text.RegularExpressions;
namespace Oggio.Domain;

public record Place(double Latitude, double Longitude, string Zone)
{
    public double KilometresTo(double latitude, double longitude)
    {
        const double rad = Math.PI / 180;
        var h = Math.Pow(Math.Sin((latitude - Latitude) * rad / 2), 2)
            + Math.Cos(Latitude * rad) * Math.Cos(latitude * rad) * Math.Pow(Math.Sin((longitude - Longitude) * rad / 2), 2);
        return 12742 * Math.Asin(Math.Sqrt(Math.Clamp(h, 0, 1)));
    }

    public string? NearestCity(Catalog data) => data.Places
        .Where(pair => pair.Key.Length > 3)
        .OrderBy(pair => KilometresTo(pair.Value.Latitude, pair.Value.Longitude))
        .Select(pair => pair.Key).FirstOrDefault();

    public static Place? Find(string input, Catalog data)
    {
        var name = input.Replace(" ", "").ToUpperInvariant();
        // Only a postal area or full code can match a short catalog prefix.
        if (Regex.IsMatch(name, @"\A[A-Z][0-9][A-Z]([0-9][A-Z][0-9])?\z"))
        {
            for (var length = 3; length > 0; length--)
                if (data.Places.TryGetValue(name[..length], out var point)) return point;
            return null;
        }
        // Accent and punctuation variants should resolve locally, including St. John’s.
        static string City(string text) => text.Replace(" ", "").Replace(".", "").Replace(",", "")
            .Replace("-", "").Replace("’", "").Replace("'", "");
        var city = City(name);
        bool Same(string key) => CultureInfo.InvariantCulture.CompareInfo.Compare(city, City(key),
            CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
        foreach (var (key, place) in data.Places)
            if (key.Length > 3 && Same(key)) return place;
        foreach (var (alias, key) in data.PlaceAliases)
            if (Same(alias)) return data.Places.GetValueOrDefault(key);
        return null;
    }

    public static Place Resolve(string[] values, Catalog data)
    {
        if (values is [var input] && Find(input, data) is { } place) return place;
        if (values is [var lat, var lon, var zone] &&
            double.TryParse(lat, NumberStyles.Float, CultureInfo.InvariantCulture, out var x) && x is >= -90 and <= 90 &&
            double.TryParse(lon, NumberStyles.Float, CultureInfo.InvariantCulture, out var y) && y is >= -180 and <= 180 &&
            (zone == "UTC" || zone.Contains('/')) && TimeZoneInfo.TryFindSystemTimeZoneById(zone, out _))
            return new(Math.Round(x, 2), Math.Round(y, 2), zone);
        throw new ArgumentException("Try a supported city, postal code or device location.");
    }

    public string[] Coordinates() => [Latitude.ToString(CultureInfo.InvariantCulture), Longitude.ToString(CultureInfo.InvariantCulture), Zone];
}
