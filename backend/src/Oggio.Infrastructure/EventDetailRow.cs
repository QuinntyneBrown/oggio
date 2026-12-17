using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

namespace Oggio.Infrastructure;

[PrimaryKey(nameof(EventId), nameof(Key))]
public sealed class EventDetailRow
{
    [MaxLength(64)] public required string EventId { get; init; }
    [MaxLength(40)] public required string Key { get; init; }
    public required string Value { get; set; }
    [ConcurrencyCheck] public Guid Version { get; set; }
    public string History { get; set; } = "";
}
