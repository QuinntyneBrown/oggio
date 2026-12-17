using System.Data;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Share;

public static class ShareState
{
    /// <summary>Sending means the provider may have the email already, so it is never tried again.</summary>
    public const string Queued = "queued", Sending = "sending", Sent = "sent", Failed = "failed", Skipped = "skipped";
}

public sealed record OneTimePerson(string Name, string Email);

/// <summary>All a request can say. It names an event and never describes one.</summary>
public sealed record ShareRequest(string Kind, string Id, Guid[] Contacts, OneTimePerson[] People, string? Note = null);

/// <summary>What became of a request. At most one of these is set, and none when the emails are queued.</summary>
public sealed record ShareOutcome(string? Gone = null, IReadOnlyList<OneTimePerson>? Stopped = null, TimeSpan? Wait = null);

/// <summary>L2-288, L2-291: checks a share and adds one email for each person, or none at all.</summary>
public sealed class ShareQueue(FamilyDb db, ShareContacts contacts, ShareEvents events, ShareStops stops, TimeProvider clock)
{
    public const int PerShare = 10, PerDay = 50;
    private static readonly TimeSpan Day = TimeSpan.FromHours(24);

    /// <param name="key">The hash of the request's Idempotency-Key.</param>
    public async Task<ShareOutcome> Add(Guid account, string key, ShareRequest request, CancellationToken token)
    {
        // A lost answer is asked for again. It gets the first one, whatever has changed since.
        if (await Known(account, key, token)) return new();
        var note = ShareText.Note(request.Note);
        if (ShareText.NoteProblem(note) is { } problem) throw Invalid("note", problem);
        var count = request.Contacts.Length + request.People.Length;
        if (count == 0) throw Invalid("people", "Pick someone to share with");
        if (count > PerShare) throw Invalid("people", $"Share with up to {PerShare} people at a time.");
        if (request.Contacts.Distinct().Count() != request.Contacts.Length) throw Invalid("people", "Pick each person once.");
        var found = await events.Find(request.Kind, request.Id, token);
        if (found.Event is not { } item) return new(Gone: found.Problem);

        return await db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            if (await Known(account, key, ct)) return new ShareOutcome();
            var people = await People(account, request, ct);
            var stopped = await stops.Stopped(account, [.. people.Select(x => x.Email)], ct);
            if (stopped.Count > 0) return new(Stopped: [.. people.Where(x => stopped.Contains(x.Email))]);

            var now = clock.GetUtcNow();
            var since = (now - Day).UtcTicks;
            // At most fifty rows.
            var recent = await db.Shares.AsNoTracking().Where(x => x.AccountId == account && x.CreatedTicks > since)
                .OrderBy(x => x.CreatedTicks).Select(x => x.CreatedTicks).ToListAsync(ct);
            if (recent.Count + people.Count - PerDay is > 0 and var over)
                return new(Wait: new DateTimeOffset(recent[over - 1], TimeSpan.Zero) + Day - now);
            db.Shares.AddRange(people.Select((person, i) => new ShareRow
            {
                Id = Guid.NewGuid(), AccountId = account, Key = key, Position = i, Kind = item.Kind, EventId = item.Id,
                Name = person.Name, Email = person.Email, Note = note, State = ShareState.Queued, CreatedTicks = now.UtcTicks,
            }));
            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new ShareOutcome();
        }, token);
    }

    private Task<bool> Known(Guid account, string key, CancellationToken token) =>
        db.Shares.AnyAsync(x => x.AccountId == account && x.Key == key, token);

    private async Task<List<OneTimePerson>> People(Guid account, ShareRequest request, CancellationToken token)
    {
        var saved = await contacts.Read(account, token);
        var known = saved.Family.Where(x => x.Id != null).Select(x => (x.Id!.Value, Person: new OneTimePerson(x.Name, x.Email!)))
            .Concat(saved.People.Select(x => (x.Id, Person: new OneTimePerson(x.Name, x.Email)))).ToDictionary(x => x.Item1, x => x.Person);
        var people = request.Contacts.Select(id => known.GetValueOrDefault(id) ?? throw new KeyNotFoundException()).ToList();
        foreach (var person in request.People)
        {
            var (name, email) = (person.Name.Trim(), person.Email.Trim());
            if (ShareText.NameProblem(name) is { } problem) throw Invalid("people", problem);
            if (!ShareContacts.CanMail(email)) throw Invalid("people", "Check the email address");
            if (people.Find(x => x.Email.Equals(email, StringComparison.OrdinalIgnoreCase)) is { } same)
                throw Invalid("people", $"{same.Name} already has this email");
            people.Add(new(name, email));
        }
        return people;
    }

    private static InvalidAnswers Invalid(string field, string message) => new(new() { [field] = [message] });
}
