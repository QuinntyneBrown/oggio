namespace Oggio.Domain;

public record Journey(string? Next, List<Step> Steps, int Total, string? PlaceName = null, int? TravelLimit = null, bool ReturnToHousehold = false);
