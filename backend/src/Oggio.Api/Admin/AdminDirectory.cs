using System.Globalization;
using System.Net.Mail;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Infrastructure;

namespace Oggio.Api;

public record AdminMember(string Id, string Name, string Email, string Initials, string Role,
    string LastSeen, bool Pending);

internal sealed record DirectoryEntry(string Id, string Name, string Email, string Role, DateTimeOffset At,
    string? Subject = null)
{
    public static bool ValidEmail(string? email) =>
        email is { Length: > 0 and <= 254 } && MailAddress.TryCreate(email, out var address) &&
        address.Address == email && address.Host.Contains('.') && !email.Any(char.IsWhiteSpace);

    public AdminMember Describe(DateTimeOffset now)
    {
        var date = TimeZoneInfo.ConvertTime(At, TimeZoneInfo.FindSystemTimeZoneById("America/Toronto"))
            .ToString("d MMM", CultureInfo.InvariantCulture);
        var age = now - At;
        var seen = Subject == null ? $"Invited {date}" : age.TotalMinutes < 2 ? "Now" :
            age.TotalHours < 1 ? $"{(int)age.TotalMinutes} min ago" : age.TotalDays < 1 ? $"{(int)age.TotalHours} h ago" : date;
        var initials = string.Concat(Name.Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Take(2).Select(word => StringInfo.GetNextTextElement(word))).ToUpperInvariant();
        return new(Id, Name, Email, initials, Role, seen, Subject == null);
    }
}

public sealed class AdminDirectory(FamilyDb db, IConfiguration config, TimeProvider clock)
{
    private AdminDocument row = null!;
    private List<DirectoryEntry>? entries;
    public AdminMember Me { get; private set; } = null!;

    private async Task<List<DirectoryEntry>> Read()
    {
        if (entries != null) return entries;
        row = await db.AdminDocuments.SingleAsync(document => document.Id == "directory");
        return entries = JsonSerializer.Deserialize<List<DirectoryEntry>>(row.Data)!;
    }

    private async Task Save()
    {
        row.Version = Guid.NewGuid();
        row.Data = JsonSerializer.Serialize(entries);
        await db.SaveChangesAsync();
    }

    internal async Task<DirectoryEntry?> Admit(string? email, string? subject, string? name)
    {
        if (string.IsNullOrWhiteSpace(subject) || !DirectoryEntry.ValidEmail(email)) return null;
        var all = await Read();
        var now = clock.GetUtcNow();
        var normalized = email!.ToLowerInvariant();
        // Bootstrap exactly once. A removed owner cannot log back in through configuration.
        if (all.Count == 0 && string.Equals(config["Admin:Owner"], normalized, StringComparison.OrdinalIgnoreCase))
            all.Add(new(Guid.NewGuid().ToString("N"), normalized, normalized, "Owner", now));
        var index = all.FindIndex(entry => entry.Email == normalized);
        if (index < 0 || all[index].Subject is { } bound && bound != subject) return null;
        var entry = all[index] with
        {
            Name = string.IsNullOrWhiteSpace(name) ? normalized.Split('@')[0] : name.Trim(),
            Subject = subject, At = now
        };
        all[index] = entry;
        await Save();
        return entry;
    }

    internal async Task<AdminMember?> Current(string? id)
    {
        var person = (await Read()).Find(entry => entry.Id == id && entry.Subject != null);
        if (person == null) return null;
        return Me = person.Describe(clock.GetUtcNow());
    }

    internal AdminMember[] List() => entries!.Select(entry => entry.Describe(clock.GetUtcNow())).ToArray();

    internal async Task Invite(string email, string role, string? resend)
    {
        var all = await Read();
        var now = clock.GetUtcNow();
        if (resend != null)
        {
            var index = all.FindIndex(entry => entry.Id == resend && entry.Subject == null);
            if (index < 0) throw new KeyNotFoundException();
            all[index] = all[index] with { At = now };
        }
        else
        {
            if (all.Exists(entry => entry.Email == email))
                throw new DbUpdateConcurrencyException();
            all.Add(new(Guid.NewGuid().ToString("N"), email.Split('@')[0], email, role, now));
        }
        await Save();
    }

    internal async Task Remove(string id)
    {
        var all = await Read();
        if (id == Me.Id) throw new ArgumentException("You cannot remove your own access.");
        if (all.RemoveAll(entry => entry.Id == id) != 1) throw new KeyNotFoundException();
        if (!all.Any(entry => entry.Role == "Owner" && entry.Subject != null))
            throw new ArgumentException("Keep at least one active owner.");
        await Save();
    }
}
