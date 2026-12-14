namespace Oggio.Domain;

public record Journey(string? Next, List<Step> Steps, string? PlaceName = null, int? TravelLimit = null, bool ReturnToHousehold = false);
