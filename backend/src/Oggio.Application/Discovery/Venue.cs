namespace Oggio.Application.Discovery;

public record Venue(double Latitude, double Longitude, string? Name = null, bool FreeDropIns = false);
