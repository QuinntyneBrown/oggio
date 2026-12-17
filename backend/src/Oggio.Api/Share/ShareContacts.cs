using System.Data;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Share;

public sealed record FamilyContact(string Member, string Name, int? Age, Guid? Id, string? Email);
public sealed record OtherContact(Guid Id, string Name, string Email);
public sealed record Contacts(IReadOnlyList<FamilyContact> Family, IReadOnlyList<OtherContact> People);

/// <summary>
/// L2-286, L2-287: the addresses an account saved. Family members are read from the household each time, so
/// only their address is kept here. Every query names the account, which comes from the session alone.
/// </summary>
public sealed partial class ShareContacts(FamilyDb db)
{
    public const int Limit = 50;
    private const int NameLength = 60;

    public async Task<Contacts> Read(Guid account, CancellationToken token)
    {
        var (_, _, members) = await Home(account, token);
        var rows = await db.ShareContacts.AsNoTracking().Where(x => x.AccountId == account).ToListAsync(token);
        return new(
            [.. members.Select(x =>
            {
                var saved = rows.Find(row => row.Member == x.Slot);
                return new FamilyContact(x.Slot, x.Name, x.Age, saved?.Id, saved?.Email);
            })],
            [.. rows.Where(x => x.Member == null).Select(x => new OtherContact(x.Id, x.Name!, x.Email))
                .OrderBy(x => x.Name, StringComparer.InvariantCultureIgnoreCase).ThenBy(x => x.Id)]);
    }

    /// <summary>Saves a family member's address, or removes it when empty. Returns the contact, if there is one.</summary>
    public Task<FamilyContact> SaveFamily(Guid account, string member, string email, CancellationToken token) =>
        InTransaction(async ct =>
        {
            var (household, version, members) = await Home(account, ct);
            var person = members.SingleOrDefault(x => x.Slot == member) ?? throw new KeyNotFoundException();
            var address = email.Trim();
            var row = await db.ShareContacts.SingleOrDefaultAsync(x => x.AccountId == account && x.Member == member, ct);
            if (address.Length == 0)
            {
                if (row != null) db.ShareContacts.Remove(row);
            }
            else
            {
                await Check(account, members, row?.Id, address, null, ct);
                if (row == null)
                    db.ShareContacts.Add(row = new ShareContactRow { Id = Guid.NewGuid(), AccountId = account, Member = member, Email = address });
                else row.Email = address;
            }
            // Someone may be leaving the household at this moment. Whichever save is second is refused, so
            // an address never outlives its person or passes to the next one in their place.
            var current = await db.Families.Where(x => x.Id == household && x.Version == version)
                .ExecuteUpdateAsync(set => set.SetProperty(x => x.Version, Guid.NewGuid()), ct);
            if (current != 1) throw new DbUpdateConcurrencyException();
            await db.SaveChangesAsync(ct);
            return new FamilyContact(member, person.Name, person.Age, address.Length == 0 ? null : row!.Id,
                address.Length == 0 ? null : address);
        }, token);

    /// <summary>Adds someone outside the household, or changes the one named.</summary>
    public Task<OtherContact> SavePerson(Guid account, Guid? id, string name, string email, CancellationToken token) =>
        InTransaction(async ct =>
        {
            var (_, _, members) = await Home(account, ct);
            var row = id == null ? null : await db.ShareContacts
                .SingleOrDefaultAsync(x => x.Id == id && x.AccountId == account && x.Member == null, ct)
                ?? throw new KeyNotFoundException();
            var (called, address) = (name.Trim(), email.Trim());
            await Check(account, members, row?.Id, address, called, ct);
            if (row == null)
            {
                if (await db.ShareContacts.CountAsync(x => x.AccountId == account && x.Member == null, ct) >= Limit)
                    throw Invalid("email", $"You’ve saved {Limit} people. Remove one to add another.");
                db.ShareContacts.Add(row = new ShareContactRow { Id = Guid.NewGuid(), AccountId = account, Name = called, Email = address });
            }
            else (row.Name, row.Email) = (called, address);
            await db.SaveChangesAsync(ct);
            return new OtherContact(row.Id, called, address);
        }, token);

    public async Task<bool> RemovePerson(Guid account, Guid id, CancellationToken token) =>
        await db.ShareContacts.Where(x => x.Id == id && x.AccountId == account && x.Member == null).ExecuteDeleteAsync(token) == 1;

    private async Task Check(Guid account, HouseholdMember[] members, Guid? self, string email, string? name, CancellationToken token)
    {
        var errors = new Dictionary<string, string[]>();
        if (name != null && NameProblem(name) is { } problem) errors["name"] = [problem];
        if (!CanMail(email)) errors["email"] = ["Check the email address"];
        else
        {
            // At most 61 rows, compared here so every database treats capitals alike.
            var rows = await db.ShareContacts.AsNoTracking().Where(x => x.AccountId == account && x.Id != self).ToListAsync(token);
            if (rows.Find(x => x.Email.Equals(email, StringComparison.OrdinalIgnoreCase)) is { } taken)
            {
                var who = taken.Name ?? members.FirstOrDefault(x => x.Slot == taken.Member)?.Name ?? "Someone";
                errors["email"] = [$"{who} already has this email"];
            }
        }
        if (errors.Count > 0) throw new InvalidAnswers(errors);
    }

    /// <summary>A name is greeted in the email, so it can't carry an address for someone to visit.</summary>
    internal static string? NameProblem(string name) =>
        name.Length == 0 ? "Add a name so you know who it is."
        : name.Length > NameLength ? $"Use {NameLength} characters or fewer."
        : NotAName().IsMatch(name) ? "Enter just a name." : null;

    /// <summary>One plain address every mail server takes: no display name, quotes, spaces or second recipient.</summary>
    internal static bool CanMail(string email) => DirectoryEntry.ValidEmail(email) && Address().IsMatch(email);

    private async Task<(string? Household, Guid Version, HouseholdMember[] Members)> Home(Guid account, CancellationToken token)
    {
        var mine = await db.Accounts.AsNoTracking().Where(x => x.Id == account).Select(x => new { x.HouseholdId })
            .SingleOrDefaultAsync(token) ?? throw new UnauthorizedAccessException();
        var row = mine.HouseholdId == null ? null
            : await db.Families.AsNoTracking().SingleOrDefaultAsync(x => x.Id == mine.HouseholdId, token);
        return row == null ? (null, default, [])
            : (row.Id, row.Version, Onboarding.Others(JsonSerializer.Deserialize<Household>(row.Data)!));
    }

    private static InvalidAnswers Invalid(string field, string message) => new(new() { [field] = [message] });

    private Task<T> InTransaction<T>(Func<CancellationToken, Task<T>> write, CancellationToken token) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async ct =>
        {
            // On a retry discard any rows tracked by the rolled-back attempt.
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
            var result = await write(ct);
            await transaction.CommitAsync(ct);
            return result;
        }, token);

    [GeneratedRegex(@"[\p{C}<>@/\\:]|\.\p{L}{2,}")]
    private static partial Regex NotAName();

    [GeneratedRegex(@"\A[a-zA-Z0-9.!#$%&'*+/=?^_`{|}~-]{1,64}@(?:[a-zA-Z0-9](?:[a-zA-Z0-9-]{0,61}[a-zA-Z0-9])?\.)+[a-zA-Z][a-zA-Z0-9-]{0,61}[a-zA-Z0-9]\z")]
    private static partial Regex Address();
}
