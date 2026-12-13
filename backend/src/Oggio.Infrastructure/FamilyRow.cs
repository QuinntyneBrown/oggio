namespace Oggio.Infrastructure;

public class FamilyRow
{
    public required string Id { get; set; }
    public required string Data { get; set; }
    public Guid Version { get; set; }
}
