using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Application.Carousels;

namespace Oggio.Infrastructure.Carousels;

// A draft carousel the model proposed. It reaches families only as a carousel an admin saved and published.
public sealed record Suggestion(Guid Id, string Title, string Note, string Size, string Reason,
    ProposedEvent[] Events, DateTimeOffset At)
{
    public Theme Theme => new(Title, [.. Events.Select(e => e.Id)]);
}

public sealed record Dismissal(Suggestion Suggestion, int Index, string By, DateTimeOffset At);

public sealed class SuggestionBook
{
    public List<Suggestion> Suggestions { get; init; } = [];
    public List<Dismissal> Dismissed { get; init; } = [];
    public Dictionary<Guid, CarouselTopUp> TopUps { get; init; } = [];

    public CarouselTopUp TopUp(Guid carousel) =>
        TopUps.TryGetValue(carousel, out var state) ? state : TopUps[carousel] = new();
}

// Suggestions are kept apart from the carousels, so the nightly run and an admin's edit never collide.
public sealed class SuggestionStore(FamilyDb db)
{
    public const string Id = "carousel-suggestions";

    public async Task<SuggestionBook> Read(CancellationToken token) =>
        Book(await db.AdminDocuments.AsNoTracking().SingleAsync(doc => doc.Id == Id, token));

    private static SuggestionBook Book(AdminDocument row) => JsonSerializer.Deserialize<SuggestionBook>(row.Data)!;

    // Apply a change to the latest book. Another writer's change is read again and the change retried.
    public async Task<SuggestionBook> Change(Action<SuggestionBook> change, CancellationToken token)
    {
        var row = await Stage(change, token);
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                await db.SaveChangesAsync(token);
                return Book(row);
            }
            catch (DbUpdateConcurrencyException) when (attempt < 2)
            {
                await db.Entry(row).ReloadAsync(token);
                Apply(row, change);
            }
        }
    }

    // Change the book without saving, so the caller's next save stores it with its own change.
    public async Task<AdminDocument> Stage(Action<SuggestionBook> change, CancellationToken token)
    {
        var row = await db.AdminDocuments.SingleAsync(doc => doc.Id == Id, token);
        Apply(row, change);
        return row;
    }

    private static void Apply(AdminDocument row, Action<SuggestionBook> change)
    {
        var book = Book(row);
        change(book);
        row.Data = JsonSerializer.Serialize(book);
        row.Version = Guid.NewGuid();
    }

    // The live and draft carousels a proposal must not repeat. Paused ones no longer cover a theme.
    public async Task<Theme[]> Covered(CancellationToken token)
    {
        var row = await db.AdminDocuments.AsNoTracking().SingleAsync(doc => doc.Id == "carousels", token);
        using var book = JsonDocument.Parse(row.Data);
        if (!book.RootElement.TryGetProperty("Carousels", out var carousels)) return [];
        return [.. carousels.EnumerateArray()
            .Where(item => !item.TryGetProperty("Status", out var status) || status.GetString() is "draft" or "live")
            .Select(item => item.GetProperty("Draft"))
            .Select(draft => new Theme(draft.GetProperty("Title").GetString() ?? "",
                [.. draft.GetProperty("EventIds").EnumerateArray().Select(id => id.GetString() ?? "")]))];
    }
}
