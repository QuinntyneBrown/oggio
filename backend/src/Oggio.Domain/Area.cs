namespace Oggio.Domain;

/// <summary>A named group of places whose events are found together (L2-281).</summary>
public sealed record Area(string Key, string Name, string Zone, string[] Places)
{
    /// <summary>An event belongs to an area when it is this close to one of the area's places (L2-282).</summary>
    public const double Kilometres = 25;

    /// <summary>Other names people use for the area, such as "GTA" (L2-405).</summary>
    public string[] Also { get; init; } = [];
}
