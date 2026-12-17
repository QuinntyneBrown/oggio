using System.Globalization;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Oggio.Api.Share;
using Oggio.Application;
using Oggio.Domain;
using Oggio.Infrastructure;

namespace Oggio.Api.Accounts;

/// <summary>
/// L2-212: the one file a family gets. Every value is named here, so nothing else a row holds, such as a
/// session, a token, a hash or a Google identifier, can reach it.
/// </summary>
public sealed class ExportBuilder(FamilyDb db, AccountStore accounts, IHouseholds households, IListings listings, ShareContacts shares,
    TimeProvider clock, IConfiguration config)
{
    private static readonly JsonSerializerOptions Format = new()
    {
        WriteIndented = true, NewLine = "\n", Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    private const string About =
        "Your Oggio data. account: who you signed in as. household: what you told us about your family and home. " +
        "plans: your weekly plans and the plans added from picks. saved: events you saved. sitterBookings: sitter " +
        "dates you recorded. picks: empty, because Oggio works picks out when you ask and keeps none. " +
        "contacts: people whose email you saved for sharing events. " +
        "preferences: your email and notification choices. personalisation: what you asked Oggio to suggest and " +
        "everything you said you were not interested in. devices: where you are signed in.";

    public async Task<(string Name, byte[] Content)> Build(Guid id, DateTimeOffset requestedAt, CancellationToken token)
    {
        var account = await db.Accounts.AsNoTracking().SingleAsync(x => x.Id == id, token);
        var family = account.HouseholdId is { } key ? await households.Find(key, token) : null;
        var zone = TimeZoneInfo.FindSystemTimeZoneById(family?.Home?.Zone ?? "America/Toronto");
        var events = family?.Saved.Length > 0
            ? (await listings.Read(token)).GroupBy(TodayPlan.EventIdOf).ToDictionary(x => x.Key, x => x.First())
            : [];
        var devices = await accounts.ExportedDevices(id, token);
        var notified = await (from push in db.PushSubscriptions
                              join session in db.AccountSessions on push.SessionId equals session.Id
                              where session.AccountId == id && session.EndedAt == null
                              select push.Id).CountAsync(token);

        var contacts = await shares.Read(id, token);

        var file = new
        {
            about = About,
            version = 2,
            exportedAt = clock.GetUtcNow(),
            account = new { account.Name, account.Email, account.CreatedAt, photo = account.PictureUrl },
            household = family == null ? null : new
            {
                family.Answers,
                home = family.Home == null ? null : new
                {
                    latitude = Math.Round(family.Home.Latitude, 2), longitude = Math.Round(family.Home.Longitude, 2),
                    timeZone = family.Home.Zone,
                },
                travelLimitMinutes = family.TravelLimit(),
                setupPosition = family.ResumeKey,
            },
            plans = (family?.Plans ?? []).Select(plan => (object)new
                {
                    title = plan.Name, day = plan.Day, start = plan.Start, end = plan.End, who = plan.Who, where = plan.Where,
                    // Absent for a plan added before the day was kept.
                    added = family!.PlansAdded.TryGetValue(plan.Id, out var on) ? on : (DateTimeOffset?)null,
                })
                .Concat((family?.TodayPlans ?? []).Select(plan => (object)new
                {
                    title = plan.Title, date = plan.Date, start = plan.Start, end = plan.End, where = plan.Venue,
                    listingAddress = plan.Url,
                })),
            saved = (family?.Saved ?? []).Select(item =>
            {
                // A listing that has left the database leaves only the day it was saved.
                var found = events.GetValueOrDefault(item.ListingId);
                return new
                {
                    title = found?.Title, start = found?.Start, place = found?.Venue, listingAddress = found?.Url,
                    item.SavedAt,
                };
            }),
            sitterBookings = (family?.SitterBookings ?? []).Select(item => new { item.Date, item.RecordedAt }),
            picks = Array.Empty<object>(),
            contacts = contacts.Family.Where(x => x.Email != null).Select(x => new { x.Name, x.Email, family = true })
                .Concat(contacts.People.Select(x => new { x.Name, Email = (string?)x.Email, family = false })),
            preferences = new
            {
                morningEmail = account.EmailPick, notifications = notified > 0, weeklyLookAhead = account.WeeklyLookAhead,
                emailTime = account.EmailTime, devicesWithNotifications = notified,
            },
            // L2-315: the household's own personalisation, with the titles of what it hid.
            personalisation = family?.Personalisation is { } personal ? new
            {
                personal.Mode, level = personal.Level, only = personal.Only, priceMaxDollars = personal.PriceMax,
                timesOfDay = personal.TimesOfDay, personal.Setting, personal.Discovery,
                mutedOrganisers = personal.MutedOrganisers,
                notInterested = personal.Hidden.Select(h => new { h.Title, reason = h.Detail, on = h.At }),
            } : null,
            devices,
        };
        var content = JsonSerializer.SerializeToUtf8Bytes(file, Format);
        // L2-212 criterion 9: unreachable within the caps, so a fault is stopped rather than sent.
        if (content.Length > config.GetValue("Export:MaxBytes", 5 * 1024 * 1024))
            throw new InvalidOperationException("The export is too large.");
        var date = TimeZoneInfo.ConvertTime(requestedAt, zone).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        return ($"oggio-data-{date}.json", content);
    }
}
