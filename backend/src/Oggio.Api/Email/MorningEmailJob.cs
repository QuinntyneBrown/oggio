using System.Globalization;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Email;

/// <summary>
/// L2-189 and L2-186: the one place picks are worked out without a request from the family's page. A send log
/// row is claimed before anything is handed to the provider, so no date is ever sent twice.
/// </summary>
public sealed class MorningEmailJob(IServiceScopeFactory scopes, TimeProvider clock, IConfiguration config,
    ILogger<MorningEmailJob> logger) : BackgroundService
{
    private const string Kind = UnsubscribeTokens.Morning;
    /// <summary>How long a send may be late or retried before the day is skipped.</summary>
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(30);
    private static readonly TimeOnly LookAhead = new(18, 0);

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
        if (!services.GetRequiredService<EmailPreferences>().Available) return;
        var db = services.GetRequiredService<FamilyDb>();
        var wanted = await db.Accounts.AsNoTracking()
            .Where(x => (x.EmailPick || x.WeeklyLookAhead) && x.HouseholdId != null)
            .Select(x => new { x.Id, x.EmailPick, x.WeeklyLookAhead }).ToListAsync(token);
        foreach (var account in wanted)
        {
            if (account.EmailPick) await Each(account.Id, Kind, token);
            if (account.WeeklyLookAhead) await Each(account.Id, UnsubscribeTokens.Sunday, token);
        }
    }

    private async Task Each(Guid account, string kind, CancellationToken token)
    {
        try
        {
            // Each send has a scope of its own, so one failure never affects the next.
            await using var own = scopes.CreateAsyncScope();
            await Send(own.ServiceProvider, account, kind, token);
        }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            logger.LogWarning("An email could not be sent ({Kind}).", ex.GetType().Name);
        }
    }

    private static DateTimeOffset? Consent(AccountRow account, string kind) => kind == Kind
        ? account.EmailPick ? account.EmailPickConsentAt : null
        : account.WeeklyLookAhead ? account.WeeklyLookAheadConsentAt : null;

    private async Task Send(IServiceProvider services, Guid id, string kind, CancellationToken token)
    {
        var db = services.GetRequiredService<FamilyDb>();
        var account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token);
        if (account?.HouseholdId is not { } householdId || Consent(account, kind) is not { } consented) return;
        var household = await services.GetRequiredService<IHouseholds>().Find(householdId, token);
        if (household == null) return;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(household.Home?.Zone ?? "America/Toronto");
        var now = clock.GetUtcNow();
        var date = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(now, zone).DateTime);
        if (kind != Kind && date.DayOfWeek != DayOfWeek.Sunday) return;
        var time = kind == Kind
            ? TimeOnly.ParseExact(account.EmailTime, "HH:mm", CultureInfo.InvariantCulture) : LookAhead;
        var due = SendAt(date, time, zone);
        // The first eligible instant must be strictly after consent (L2-183, L2-186).
        if (now < due || consented >= due) return;
        var late = now > due + Patience;

        var day = date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var log = db.EmailSends.Where(x => x.AccountId == id && x.Kind == kind && x.LocalDate == day);
        var state = await log.Select(x => x.State).SingleOrDefaultAsync(token);
        if (state != null && state != EmailSendState.Retry) return;
        if (late)
        {
            if (state != null) await log.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, EmailSendState.Skipped), token);
            return;
        }
        if (household.Home == null || household.ResumeKey != null) return;
        if (!services.GetRequiredService<MailAllowance>().TryTake()) return;
        var mail = await Compose(services, kind, householdId, household, token);
        if (state == null)
        {
            var row = new EmailSendRow
            {
                AccountId = id, Kind = kind, LocalDate = day,
                // A quiet day is recorded too: silence is the message (L2-035).
                State = mail == null ? EmailSendState.Skipped : EmailSendState.Sending,
            };
            db.EmailSends.Add(row);
            try { await db.SaveChangesAsync(token); }
            catch (DbUpdateException) { return; } // Another replica claimed this date.
            db.Entry(row).State = EntityState.Detached;
            if (mail == null) return;
        }
        else if (mail == null || await log.Where(x => x.State == EmailSendState.Retry)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.State, EmailSendState.Sending), token) == 0)
            return;

        // Read again at the last moment: a switch turned off or a changed address counts from now (L2-183).
        account = await db.Accounts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id, token);
        var outcome = EmailSendState.Skipped;
        try
        {
            if (account?.HouseholdId == householdId && Consent(account, kind) == consented)
            {
                var site = config["Email:SiteUrl"] ?? "https://oggio.ca";
                var link = $"{site}/unsubscribe?t={services.GetRequiredService<UnsubscribeTokens>().Issue(id, kind)}";
                var name = household.Answer("name") ?? account.Name.Split(' ')[0];
                await services.GetRequiredService<IMailSender>().Send(mail(account.Email, name, site, link), token);
                outcome = EmailSendState.Sent;
            }
        }
        catch (TransientMailException) { outcome = EmailSendState.Retry; }
        catch (Exception ex) when (!token.IsCancellationRequested)
        {
            outcome = EmailSendState.Failed;
            logger.LogWarning("Email delivery could not be confirmed ({Kind}).", ex.GetType().Name);
        }
        await log.ExecuteUpdateAsync(set => set.SetProperty(x => x.State, outcome), CancellationToken.None);
    }

    /// <summary>What there is to say now, or null when there is nothing worth sending.</summary>
    private static async Task<Func<string, string, string, string, Mail>?> Compose(IServiceProvider services, string kind,
        string householdId, Household household, CancellationToken token)
    {
        var mediator = services.GetRequiredService<IMediator>();
        if (kind == Kind)
        {
            var today = await mediator.Send(new GetToday(householdId, IgnoringTodayPlans: true), token);
            return today.Picks.Length == 0 ? null
                : (to, name, site, link) => MorningEmail.Build(to, name, today.Picks, site, link);
        }
        // Ahead's own thirty days: Monday to Sunday follow the Sunday this is sent on (L2-190).
        var week = (await mediator.Send(new GetForecast(householdId, 30), token)).Skip(1).Take(7).ToArray();
        return week.All(day => day.Picks.Length == 0) ? null
            : (to, _, site, link) => SundayEmail.Build(to, week, site, link);
    }
}
