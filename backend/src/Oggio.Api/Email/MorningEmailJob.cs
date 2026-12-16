using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>
/// L2-189: the one place picks are worked out without a request from the family's page. A send log
/// row is claimed before anything is handed to the provider, so no date is ever sent twice.
/// </summary>
public sealed class MorningEmailJob(IServiceScopeFactory scopes, TimeProvider clock, IConfiguration config,
    ILogger<MorningEmailJob> logger) : BackgroundService
{
    private const string Kind = UnsubscribeTokens.Morning;
    /// <summary>How long a send may be late or retried before the day is skipped.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(30);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(1), clock);
        do
        {
            try { await Run(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("The morning email sweep failed ({Kind}). The next one will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    /// <summary>A time the clocks skip moves past the gap; a time they repeat is the first of the two.</summary>
    public static DateTimeOffset SendAt(DateOnly date, TimeOnly time, TimeZoneInfo zone)
    {
        var local = date.ToDateTime(time);
        while (zone.IsInvalidTime(local)) local = local.AddMinutes(1);
        var offset = zone.IsAmbiguousTime(local) ? zone.GetAmbiguousTimeOffsets(local).Max() : zone.GetUtcOffset(local);
        return new(local, offset);
    }

    public async Task Run(CancellationToken token)
    {
        await using var scope = scopes.CreateAsyncScope();
        var services = scope.ServiceProvider;
        var preferences = services.GetRequiredService<EmailPreferences>();
        if (!preferences.Available) return;
        var db = services.GetRequiredService<FamilyDb>();
        var wanted = await db.Accounts.AsNoTracking().Where(x => x.EmailPick && x.HouseholdId != null)
            .Select(x => x.Id).ToListAsync(token);
        foreach (var account in wanted)
        {
            try
            {
                // Each family has a scope of its own, so one failure never affects the next.
                await using var own = scopes.CreateAsyncScope();
                await Send(own.ServiceProvider, account, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("A morning email could not be sent ({Kind}).", ex.GetType().Name);
            }
        }
    }

    private async Task Send(IServiceProvider services, Guid id, CancellationToken token)
    {
        var db = services.GetRequiredService<FamilyDb>();
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token);
        if (account is not { EmailPick: true, HouseholdId: { } householdId }) return;
        var household = await services.GetRequiredService<IHouseholds>().Find(householdId, token);
        if (household == null) return;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(household.Home?.Zone ?? "America/Toronto");
        var now = clock.GetUtcNow();
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        var due = SendAt(date, TimeOnly.ParseExact(account.EmailTime, "HH:mm", CultureInfo.InvariantCulture), zone);
        // Turning it on never sends for a morning that had already begun (L2-183).
        if (now < due || account.EmailPickConsentAt > due) return;
        var late = now > due + Patience;

        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var log = db.EmailSends.Where(x => x.AccountId == id && x.Kind == Kind && x.LocalDate == day);
        var state = await log.Select(x => x.State).SingleOrDefaultAsync(token);
        if (state != null && state != EmailSendState.Retry) return;
        if (late)
        {
            if (state != null) await log.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, EmailSendState.Skipped), token);
            return;
        }
        if (household.Home == null || household.ResumeKey != null) return;
        var today = await services.GetRequiredService<IMediator>().Send(new GetToday(householdId), token);
        if (state == null)
        {
            var row = new EmailSendRow
            {
                AccountId = id, Kind = Kind, LocalDate = day,
                // A quiet day is recorded too: silence is the message (L2-035).
                State = today.Picks.Length == 0 ? EmailSendState.Skipped : EmailSendState.Sending,
            };
            db.EmailSends.Add(row);
            try { await db.SaveChangesAsync(token); }
            catch (DbUpdateException) { return; } // Another replica claimed this date.
            db.Entry(row).State = EntityState.Detached;
            if (today.Picks.Length == 0) return;
        }
        else if (today.Picks.Length == 0 || await log.Where(x => x.State == EmailSendState.Retry)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, EmailSendState.Sending), token) == 0)
            return;

        // Read again at the last moment: a switch turned off or a changed address counts from now (L2-183).
        account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token);
        var outcome = EmailSendState.Skipped;
        try
        {
            if (account is { EmailPick: true })
            {
                var site = config["Email:SiteUrl"] ?? "https://oggio.ca";
                var link = $"{site}/unsubscribe?t={services.GetRequiredService<UnsubscribeTokens>().Issue(id, Kind)}";
                var name = household.Answer("name") ?? account.Name.Split(' ')[0];
                var mail = MorningEmail.Build(account.Email, name, today.Picks, site, link);
                await services.GetRequiredService<IMailSender>().Send(mail, token);
                outcome = EmailSendState.Sent;
            }
        }
        catch (TransientMailException) { outcome = EmailSendState.Retry; }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            outcome = EmailSendState.Failed;
            logger.LogWarning("The provider refused a morning email ({Kind}).", ex.GetType().Name);
        }
        await log.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, outcome), CancellationToken.None);
    }
}
