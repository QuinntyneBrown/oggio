using System.Globalization;
using System.Net;
using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Accounts;
using Oggio.Application;
using Oggio.Application.Outings;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Push;

/// <summary>
/// L2-191: one push when today's pick is ready and one more if it changes to another event. The log
/// is claimed before anything is sent, so no device gets more than two a day.
/// </summary>
public sealed class PushJob(IServiceScopeFactory scopes, IHttpClientFactory http, TimeProvider clock,
    IConfiguration config, ILogger<PushJob> logger) : BackgroundService
{
    public const string Client = "web-push";
    public static readonly TimeSpan ReadyFor = TimeSpan.FromHours(4), ChangedFor = TimeSpan.FromHours(1);
    // A subscription names its own address, so only the browsers' push services are ever called.
    private static readonly string[] Services =
        ["fcm.googleapis.com", ".push.services.mozilla.com", ".push.apple.com", ".notify.windows.com"];

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMinutes(5), clock);
        do
        {
            try { await Run(stoppingToken); }
            catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
            {
                logger.LogWarning("The push sweep failed ({Kind}). The next one will retry.", ex.GetType().Name);
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    public static bool Allowed(string endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var url) && url.Scheme == Uri.UriSchemeHttps && url.IsDefaultPort &&
        Services.Any(host => host[0] == '.' ? url.Host.EndsWith(host, StringComparison.OrdinalIgnoreCase)
            : url.Host.Equals(host, StringComparison.OrdinalIgnoreCase));

    public async Task Run(CancellationToken token)
    {
        if (VapidKeys.From(config) is not { } keys) return;
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDb>();
        var wanted = await (from p in db.PushSubscriptions
                            join s in db.AccountSessions on p.SessionId equals s.Id
                            select s.AccountId).Distinct().ToListAsync(token);
        foreach (var account in wanted)
        {
            try
            {
                await using var own = scopes.CreateAsyncScope();
                await Send(own.ServiceProvider, account, keys, token);
            }
            catch (Exception ex) when (!token.IsCancellationRequested)
            {
                logger.LogWarning("A push could not be sent ({Kind}).", ex.GetType().Name);
            }
        }
    }

    private async Task Send(IServiceProvider services, Guid account, VapidKeys keys, CancellationToken token)
    {
        var accounts = services.GetRequiredService<AccountStore>();
        // Revoked and expired sessions never receive anything (L2-171).
        var devices = await accounts.ActivePush(account, token);
        if (devices.Count == 0) return;
        if ((await accounts.Find(account, token))?.HouseholdId is not { } householdId) return;
        var household = await services.GetRequiredService<IHouseholds>().Find(householdId, token);
        if (household?.Home == null || household.ResumeKey != null) return;
        var today = await services.GetRequiredService<IMediator>().Send(new GetToday(householdId), token);
        if (today.Picks.FirstOrDefault() is not { Confidence: "Verified" } pick) return;

        var db = services.GetRequiredService<FamilyDb>();
        var key = pick.Id ?? pick.Url;
        var day = today.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        var log = db.PushSends.Where(x => x.AccountId == account && x.LocalDate == day);
        var (title, life) = ("Today’s pick is ready", ReadyFor);
        if (await log.AsNoTracking().SingleOrDefaultAsync(token) is not { } sent)
        {
            db.PushSends.Add(new PushSendRow { AccountId = account, LocalDate = day, PickKey = key, Count = 1 });
            try { await db.SaveChangesAsync(token); }
            catch (DbUpdateException) { return; } // Another replica claimed it.
        }
        else
        {
            if (sent.PickKey == key || sent.Count >= 2) return;
            if (await log.Where(x => x.Count == 1).ExecuteUpdateAsync(
                set => set.SetProperty(x => x.Count, 2).SetProperty(x => x.PickKey, key), token) == 0) return;
            (title, life) = ("Today’s pick changed", ChangedFor);
        }

        // Nothing about the family: the push service can read neither a name nor a reason.
        var body = $"{pick.Title} · {pick.When.Split('–')[0].Trim()}";
        var payload = JsonSerializer.SerializeToUtf8Bytes(new { title, body = body.Length > 200 ? body[..200] : body, url = "/" });
        foreach (var device in devices) await Deliver(db, device, payload, keys, life, token);
    }

    private async Task Deliver(FamilyDb db, PushSubscriptionRow device, byte[] payload, VapidKeys keys, TimeSpan life,
        CancellationToken token)
    {
        if (!Allowed(device.Endpoint)) return;
        for (var attempt = 0; attempt < 3; attempt++)
        {
            try
            {
                using var request = WebPush.Build(device.Endpoint, device.P256Dh, device.Auth, payload, keys, clock.GetUtcNow(), life);
                using var response = await http.CreateClient(Client).SendAsync(request, token);
                if (response.IsSuccessStatusCode) return;
                if (response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone)
                {
                    await db.PushSubscriptions.Where(x => x.Id == device.Id).ExecuteDeleteAsync(token);
                    return;
                }
            }
            catch (Exception ex) when (!token.IsCancellationRequested && ex is HttpRequestException or TaskCanceledException)
            {
                // Tried again below, without naming the endpoint in any log (L2-188).
            }
        }
        logger.LogWarning("A push service did not accept a message.");
    }
}
