namespace Oggio.Application.Discovery;

public record Source(string Region, string Format, Uri Url, string Zone, bool Approved, string Terms, Dictionary<string, double[]> Venues);
