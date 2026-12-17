namespace Oggio.Domain;

/// <summary>An event and the most recent time anyone confirmed it.</summary>
public sealed record KnownEvent(Listing Item, DateTimeOffset CheckedAt)
{
    public bool Open(DateTimeOffset now) => Item.End > now && !Item.RegistrationClosed(now);
}
