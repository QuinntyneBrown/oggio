using System.Globalization;
using System.Text;
using Oggio.Domain;

namespace Oggio.Application.Discovery;

internal static class LinkedCalendar
{
    // Keep a publisher inside its share of the pass. Recheck priority
    // events and rotate through unseen details, then the oldest attempts.
    public static async Task<FeedSnapshot> Read(Source source, IEventAdapter parser, IFetcher fetch,
        ICalendarIndex index, string html, FeedSnapshot? previous, Catalog catalog, TimeProvider clock,
        bool due, string mapping, CancellationToken token)
    {
        var remaining = 12 * 1024 * 1024 - Encoding.UTF8.GetByteCount(html);
        var local = TimeZoneInfo.ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), source.Zone);
        var first = DateOnly.FromDateTime(local.Date);
        var reader = source.Series == null ? null :
            parser as ISeriesCalendar ?? throw new InvalidDataException("Unsupported series reader.");
        var cards = source.DayCards == null ? null :
            parser as ICardCalendar ?? throw new InvalidDataException("Unsupported calendar cards.");
        var overview = reader?.Index(source, html, first);
        var calendar = overview?.Series ?? index.Details(source, html);
        var missingGuide = false;
        // Leave at least half the combined budget for event details. Only
        // current guide pages can corroborate a new calendar snapshot.
        async Task<string> ReadGuide(Uri url, string terms)
        {
            var download = await fetch.Read(source with
            {
                Url = url, Approved = true, Terms = terms, Guide = null
            }, null, token);
            if (download?.Body is not { } body) throw new InvalidDataException("Guide unavailable.");
            remaining -= Encoding.UTF8.GetByteCount(body);
            return remaining >= 6 * 1024 * 1024 ? body : throw new InvalidDataException("Guide too large.");
        }
        if (source.Format == "local-month" && first.AddDays(13).Month != first.Month)
        {
            var month = first.AddDays(1 - first.Day).AddMonths(1);
            var expected = new Uri(source.Url, month.ToString("yyyy-MM", CultureInfo.InvariantCulture) + "/");
            if (overview?.NextMonth is { } next && next.AbsoluteUri != expected.AbsoluteUri)
                throw new InvalidDataException("Unexpected monthly calendar link.");
            try
            {
                if (overview?.NextMonth == null) throw new InvalidDataException("Missing next month.");
                var body = await ReadGuide(expected, source.Terms);
                var future = reader!.Index(source with { Url = expected }, body, month);
                calendar = [.. calendar, .. future.Series.Where(l =>
                    l.Day is { } day && day >= month && day <= first.AddDays(13))];
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                missingGuide = true;
            }
        }
        if (overview != null && calendar.Any(link => !Approved(source, link.Url)))
            throw new InvalidDataException("Series link outside the approved calendar.");
        if (source.Series?.Appointments is { Approved: true } venueBoard && reader is IAppointmentCalendar appointments &&
            calendar.Any(appointments.NeedsAppointment))
        {
            try
            {
                var hoursPage = await ReadGuide(venueBoard.Url, venueBoard.Terms);
                var current = appointments.MatchAppointments(source, calendar, first, hoursPage);
                var approved = calendar.Select(link => link.Url).ToHashSet();
                if (current.Any(link => !approved.Contains(link.Url)))
                    throw new InvalidDataException("Venue timetable supplied a new link.");
                calendar = current;
            }
            catch (Exception error) when (!token.IsCancellationRequested && remaining >= 0 &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                missingGuide = true;
                calendar = [.. calendar.Where(l => !appointments.NeedsAppointment(l))];
            }
        }
        if (source.Series?.Schedule is { Approved: true } schedule && reader is IProgrammeGuide programmes &&
            calendar.Any(programmes.NeedsSchedule))
        {
            try
            {
                var article = programmes.Article(schedule, await ReadGuide(schedule.Url, schedule.Terms));
                // A rolling bulletin may have no current events guide.
                if (article != null)
                {
                    var root = schedule.Url.AbsolutePath.TrimEnd('/') + "/";
                    if (!Approved(source with { Url = schedule.Url }, article, root))
                        throw new InvalidDataException("Outside the approved updates path.");
                    var checkedLinks = programmes.Confirm(source, calendar, article,
                        await ReadGuide(article, schedule.Terms));
                    if (!calendar.Select(c => c.Url).SequenceEqual(checkedLinks.Select(c => c.Url)))
                        throw new InvalidDataException("Guide changed the calendar links.");
                    calendar = checkedLinks;
                }
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                missingGuide = true;
            }
        }
        if (source.Guide is { Approved: true } guide)
        {
            try
            {
                var article = index.Article(guide, await ReadGuide(guide.Url, guide.Terms))
                    ?? throw new InvalidDataException("Missing current guide.");
                var supplement = index.Details(source, await ReadGuide(article, guide.Terms), article);
                missingGuide = supplement.Length == 0;
                // A venue's own current calendar can supersede an old guide
                // URL. Share one page across all matching referrals.
                if (guide.VenueCalendar is { } venue && index is IVenueCalendarReader locator &&
                    locator.ReferencesVenue(supplement, first))
                {
                    try
                    {
                        supplement = locator.Resolve(source, supplement, await ReadGuide(venue.Url, source.Terms), first);
                    }
                    catch (Exception error) when (!token.IsCancellationRequested && remaining >= 0 &&
                        error is InvalidDataException or HttpRequestException or OperationCanceledException)
                    {
                        // Keep the original, approved links if the venue cannot be read.
                        missingGuide = true;
                    }
                }
                calendar = [.. calendar, .. supplement];
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                missingGuide = true;
            }
        }
        if (source.CategoryPath != null && index.Category(source, html, first) is { } category)
        {
            if (!Approved(source, category, source.CategoryPath))
                throw new InvalidDataException("Category outside the approved calendar.");
            try
            {
                var supplement = await fetch.Read(source with { Url = category }, null, token);
                if (supplement?.Body is not { } body ||
                    (remaining -= Encoding.UTF8.GetByteCount(body)) < 6 * 1024 * 1024)
                    throw new InvalidDataException("Missing or oversized calendar category.");
                var extra = index.Details(source, body, category);
                missingGuide = extra.Length == 0;
                calendar = [.. calendar, .. extra];
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                missingGuide = true;
            }
        }
        if ((source.ConfirmStarts || source.CategoryPath != null) && calendar.Any(l => l.Slot == null))
            throw new InvalidDataException("Missing published event starts.");
        if (source.DayCards != null && calendar.Any(l => l.DateHint == null))
            throw new InvalidDataException("Missing event date on card.");
        var checks = new DetailChecks([], 0, 0) { IncludeQuery = source.Format == "local-imis" };
        var links = calendar.Select(l => l.DateHint == null ? l : l with { Day = l.DateHint.Upcoming(first) })
            .Where(l => l.InWindow(first) && (l.Slot == null || l.Slot.Start >= local && l.Priority(first) == 0) &&
                (l.DateHint == null || l.Day != null))
            .OrderBy(l => l.Slot?.Free == true ? 0 : 1)
            .ThenBy(link => link.Priority(first))
            .DistinctBy(link => checks.Key(link.Url).TrimEnd('/')).ToArray();
        if (calendar.Length == 0 && overview?.Direct.Length is not > 0 && overview?.ConfirmedEmpty != true)
            throw new InvalidDataException("No approved event links found.");
        var seen = previous?.Mapping == mapping && previous.Details?.IncludeQuery == checks.IncludeQuery
            ? previous.Details.Attempts : null;
        var attempts = checks.Attempts;
        var results = new List<Listing>();
        var unchanged = new List<Listing>();
        var earlier = new List<Listing>();
        var unlabelled = new List<(CalendarLink Link, AudienceCandidate Candidate)>();
        var missingAudiences = 0;
        var cache = new DetailCache(seen == null ? null : previous, checks, source);
        var failed = 0;
        var policies = new Dictionary<Uri, string?>();
        async Task<string> Admission(Uri url)
        {
            if (!url.IsAbsoluteUri || source.DayCards?.AdmissionPages.Any(page =>
                    page.AbsoluteUri == url.AbsoluteUri) != true)
                throw new InvalidDataException("Unreviewed admissions page.");
            if (policies.TryGetValue(url, out var body))
                return body ?? throw new InvalidDataException("Admission information unavailable.");
            // Record even failures, so multiple dates of one programme never
            // make repeated requests for the same policy in a single pass.
            policies[url] = null;
            var page = await fetch.Read(source with { Url = url }, null, token);
            if (page?.Body is not { } policy || (remaining -= Encoding.UTF8.GetByteCount(policy)) < 0)
                throw new InvalidDataException("Missing admission information.");
            return policies[url] = policy;
        }
        var navigation = source.CategoryPath == null ? null : index as ISessionNavigation;
        var combined = source.Series?.Companion?.Approved == true ? reader as ICombinedCalendar : null;
        var companion = new CompanionPages(source, ReadGuide);
        if (navigation != null) LastSession.Identify(links);
        var limit = CalendarPass.DetailLimit(source);
        var visits = cache.Select(links, clock.GetUtcNow(), limit).ToList();
        FollowingSession? continuation = null;
        for (var i = 0; i < visits.Count && i < limit; i++)
        {
            var link = visits[i];
            token.ThrowIfCancellationRequested();
            var url = link.Url;
            var detail = source with { Url = url };
            attempts[checks.Key(url)] = clock.GetUtcNow();
            // Keep only the digest and time of an unsuccessful attempt.
            // Never revalidate an empty or failed page with HTTP headers.
            cache.Record(link, null, null);
            try
            {
                // An admission decision depending on a second page cannot be
                // revalidated using the event page's HTTP headers alone.
                var corroborate = combined?.MayNeedCompanion(link) == true;
                var prior = cards == null && !corroborate && link is not LastSession
                    ? cache.Conditional(link, clock.GetUtcNow()) : null;
                var download = await fetch.Read(detail, prior, token);
                if (download is { Body: null } && prior != null)
                {
                    unchanged.AddRange(prior.Listings);
                    cache.NotModified(link);
                    continue;
                }
                if (download?.Body is not { } body) { failed++; continue; }
                if ((remaining -= Encoding.UTF8.GetByteCount(body)) < 0)
                    throw new InvalidDataException("Event detail budget exceeded.");
                Listing[] page;
                string? audienceDigest = null;
                if (corroborate)
                {
                    try { page = await combined!.Sessions(detail, link, body, companion.Read); }
                    catch (Exception error) when (!token.IsCancellationRequested && remaining >= 0 &&
                        error is InvalidDataException or HttpRequestException or OperationCanceledException)
                    {
                        // Retain only what the independent primary reader can
                        // establish without any of the missing information.
                        page = reader!.Sessions(detail, link, body).ToArray();
                        failed++;
                    }
                }
                else if (cards != null) page = await cards.ReadCard(detail, link.DateHint!, body, Admission);
                else if (reader != null) page = reader.Sessions(detail, link, body).ToArray();
                else
                {
                    var parsed = parser.Detail(detail, body);
                    if (parsed.MissingAudience && parsed.Listings.Length == 0)
                    {
                        missingAudiences++;
                        if (!missingGuide)
                        {
                            var retainedAudience = cache.EarlierAudience(link, parsed.AudienceDigest);
                            earlier.AddRange(retainedAudience);
                            if (retainedAudience.Length == 0)
                                foreach (var candidate in parsed.Unlabelled) unlabelled.Add((link, candidate));
                        }
                        continue;
                    }
                    page = parsed.Listings;
                    audienceDigest = parsed.AudienceDigest;
                }
                if (!corroborate && !missingGuide && cache.RecordEmpty(link, page)) continue;
                var before = results.Count;
                results.AddRange(page.Where(item => link.Matches(item) && checks.SamePage(url, item.Url)));
                if (results.Count == before) continue;
                cache.Record(link, download.Tag, download.Modified, audienceDigest);
                if (continuation == null && link is LastSession { Slot: { } slot } &&
                    navigation?.NextSession(detail, body, slot.Title) is { } next && Approved(source, next) &&
                    !calendar.Any(p => p.Url.AbsolutePath.TrimEnd('/') == next.AbsolutePath.TrimEnd('/')))
                {
                    // One undated continuation can use a spare slot. It must
                    // never displace a visit to a published, dated session.
                    continuation = new(next, url, slot, local.AddDays(30));
                    if (visits.Count < limit) visits.Add(continuation);
                }
            }
            catch (Exception error) when (!token.IsCancellationRequested && remaining >= 0 &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                failed++;
            }
        }
        token.ThrowIfCancellationRequested();
        if (failed > 0 && failed >= attempts.Count && results.Count == 0 && unchanged.Count == 0 &&
            overview?.Direct.Length is not > 0)
            throw new InvalidDataException("All event details unavailable.");

        ServiceHours? hours = null;
        if (source.Notices is { Approved: true } policy)
        {
            if (parser is not IClosureReader notices) throw new InvalidDataException("Unsupported service notice.");
            try
            {
                var feed = await ReadGuide(policy.Url, policy.Terms);
                if (notices.Bulletin(policy, feed, clock.GetUtcNow()) is { } bulletin)
                {
                    if (!Approved(source with { Url = policy.Url }, bulletin.Url, policy.ArticlePath))
                        throw new InvalidDataException("Service bulletin outside the reviewed path.");
                    var htmlNotice = await ReadGuide(bulletin.Url, policy.Terms);
                    hours = new(clock.GetUtcNow(), notices.Closures(source, bulletin, htmlNotice));
                }
            }
            catch (Exception error) when (!token.IsCancellationRequested &&
                error is InvalidDataException or HttpRequestException or OperationCanceledException)
            {
                failed++;
                if (previous?.Mapping == mapping && previous.Details?.Hours is { } priorHours &&
                    Verification.Fresh(priorHours.CheckedAt, clock.GetUtcNow())) hours = priorHours;
            }
        }
        var now = clock.GetUtcNow();
        var byPath = links.ToDictionary(l => checks.Key(l.Url));
        if (continuation != null) byPath.Add(checks.Key(continuation.Url), continuation);
        var deferred = byPath.Keys.Where(p => !attempts.ContainsKey(p)).ToHashSet();
        if (overview != null)
        {
            // No series date can be verified from the index's broad date
            // range. Only mark independent, directly published starts fresh.
            foreach (var item in overview.Direct)
            {
                var url = new Uri(item.Url);
                if (!Approved(source, url) || byPath.ContainsKey(checks.Key(url))) continue;
                results.Add(item);
                attempts.TryAdd(checks.Key(url), now);
            }
        }
        var fresh = Verification.Check(previous, results, now, catalog, scheduledRecheck: due);
        var confirmed = unchanged.Count == 0 ? [] :
            Verification.Check(previous, unchanged, now, catalog, scheduledRecheck: due, revalidated: true);
        // Keep only still-linked, unvisited pages. Do not re-verify them or
        // extend their expiry merely because the publisher index was refreshed.
        var retained = new List<Listing>();
        if (seen != null)
        {
            foreach (var path in deferred)
                if (seen.TryGetValue(path, out var at) && previous!.Details!.Fresh(byPath[path].Url, now) &&
                    cache.Retain(byPath[path]))
                    attempts[path] = at;
            foreach (var item in previous!.Listings)
            {
                var path = checks.Key(new Uri(item.Url));
                if (item.End > now && deferred.Contains(path) && attempts.ContainsKey(path) &&
                    byPath[path].Matches(item)) retained.Add(item);
            }
        }
        bool Available(Listing item)
        {
            if (hours?.Closures.Any(c => c.Overlaps(item)) != true) return true;
            // A 304 for the underlying timetable cannot restore an omitted
            // date if the closure changes. Read its full schedule next time.
            var key = checks.Key(new Uri(item.Url));
            if (cache.Next.GetValueOrDefault(key)?.AudienceUntil == null) cache.Next.Remove(key);
            return false;
        }
        // Only this pass's observations. Do not retain, revalidate or pass
        // these through Verification.Check on subsequent refreshes.
        var pending = unlabelled.Select(x => x.Candidate.Check(x.Link, checks, hours)).OfType<PendingSchedule>()
            .Where(s => s.Start >= now && s.Start < now.AddDays(30)).Distinct()
            .OrderBy(s => s.Start).Take(DetailChecks.MaxPending).ToArray();
        return new FeedSnapshot(source.Url.AbsoluteUri, now, null, null,
            fresh.Concat(confirmed).Concat(earlier).Concat(retained).Where(Available).DistinctBy(Verification.Key).ToArray())
        {
            Mapping = mapping, Details = checks with
            {
                Failed = failed + (missingGuide ? 1 : 0), Deferred = deferred.Count - cache.Reused - cache.SkippedEmpty,
                SkippedEmpty = cache.SkippedEmpty, MissingAudiences = missingAudiences,
                PendingAudience = pending.Length == 0 ? null : pending,
                Reused = cache.Reused, Hours = hours,
                Validators = cache.Next.Count == 0 ? null : cache.Next
            }
        };
    }

    internal static bool Approved(Source source, Uri url, string? categoryPath = null)
    {
        if ((categoryPath ?? source.DetailPath) is not { } path || !url.IsAbsoluteUri || url.Scheme != "https" ||
            !url.IsDefaultPort || url.IdnHost != source.Url.IdnHost || url.UserInfo.Length > 0 ||
            url.Fragment.Length > 0 || url.AbsolutePath == source.Url.AbsolutePath ||
            !url.AbsolutePath.StartsWith(path, StringComparison.Ordinal)) return false;
        var slug = url.AbsolutePath[path.Length..];
        if (source.Format == "local-imis")
            return categoryPath == null && slug == RegistrationLink.Page && RegistrationLink.Read(url, out _);
        if (url.Query.Length > 0) return false;
        if (slug.EndsWith('/') && (categoryPath != null || source.CategoryPath != null ||
            source.Format is "local-timetable" or "local-classes" or "local-month")) slug = slug[..^1];
        if (source.Format == "local-month" && categoryPath == null && source.Series?.Appointments?.Approved == true &&
            AppointmentBoard.Occurrence(slug, out _)) return true;
        return slug.Length is > 0 and <= 180 && slug.All(c => char.IsAsciiLetterOrDigit(c) || c == '-');
    }
}
