# Finding events with Oggio

Run `./start` at the repository root, then open the address printed by the
launcher. Choose **Browse public events** on Welcome or add `/explore` to that
address. No account, AI model, search provider key or payment is needed.
Oggio shows listings gathered from [known calendars](sources.md) and files
you choose. It cannot promise every event on the internet, ticket availability
or coverage of every neighbourhood.

## Choosing a calendar

| What you want | Where to start | What the results mean |
| --- | --- | --- |
| A quick decision | Today or Ahead | Up to two recommended outings per day, checked against household constraints |
| More options that fit | Ahead → Browse outings, or a count for a particular date | Every matching session in the selected 7 or 30 days, including lower-scoring ones |
| A wider search | Browse public events, or More calendars in Ahead | Public listings for the area you choose. Check the trip, age rules and your other plans yourself |
| A venue missing from the directory | Open a calendar file | Local search of dates in the saved files. No upload or website visit |

Choose **Greater Toronto** and **Toronto recreation and library** to search
two city calendars in one download. This option is available in the full
app and both enhanced static builds. Choose **All calendars** for the same
city listings plus available libraries, Artsdata and all seven Togather
categories in one search. The basic static site offers **All categories**
without the local files.
A full check can take a minute or two. **View results so far** stops the
remaining requests and marks the list as partial. A single Togather category
also checks Artsdata and skips the city file.

When Togather supplies a next page, choose **Check next Togather page**
to fetch it. Your filters and earlier listings stay in place. You can keep
searching the existing results while the new page loads. **Stop checking**
cancels that request. No model or background process can advance the search.
If the button disappears while the partial notice remains, the site or
the browser reached a limit. Check the publisher for further dates.

In the full app or Ontario static build, choose a library for a single
download with no outside connections. **All calendars** includes these
libraries in the following areas.

| Area | Participating libraries outside Toronto |
| --- | --- |
| Greater Toronto | Ajax, Brampton and Oakville |
| Hamilton & Burlington | Hamilton and Oakville |
| Kitchener, Waterloo & Guelph | Cambridge and Waterloo |
| London & Middlesex | Middlesex County |

Each subscription covers up to 500 sessions before age and venue checks.
For later dates or registration, open **Local calendars to open directly**.

For other areas, the picker lists the publishers it will contact. **Check
calendars** starts the search. The browser sends the selected public area
or calendar, never your search or household. Select **My schedule** to
return to household results. An unreachable publisher leaves other sources
usable. The [privacy notice](../PRIVACY.md) covers what sites can see.

## On-device search

Try any of the following on a loaded calendar.

| Search | What it checks |
| --- | --- |
| `free this weekend except swimming` | Confirmed zero admission, weekend dates, swimming excluded |
| `music or theatre after 5 pm` | Alternatives within an evening time constraint |
| `crafts for ages 4 and 8` | Published age range must cover both ages |
| `next 7 days` | Today through the following six days, limited by the selected window |
| `one thing each day` | One matching session per available date with as many different activities as possible |

The filter panel also offers dates, periods, topics, ordering and free
admission. Household results include travel filters. A date with no
published time cannot satisfy a time filter. A missing price cannot satisfy
**Free only**. A public lead with unknown age limits cannot satisfy a
specific age request. Recurring sessions at different times count separately.
A count of 200 outings can represent far fewer than 200 distinct activities.

A [worker](../frontend/projects/forecast/src/lib/search/search-engine.ts)
builds a local index once per window. Matching handles word variants,
dates in the calendar's time zone, exclusions and numeric constraints.
**One per day** uses matching between dates and activities to avoid
using up the only distinct option on a later day. The same search works
without a worker on browsers that lack support.

**Sort by** also orders the same matches by price or by occasion, in either
direction. A listing with no published price follows every priced one.
The occasion orders use a [fixed score](../frontend/projects/forecast/src/lib/search/occasion.ts)
from the listing's own facts: a one-off, ticketed festival or concert ranks
above a daily drop-in swim. The score is a rule of thumb, not a review.
The [requirements](specs/L2.md#l2-111-order-outings-from-memorable-to-casual)
list each rule. A one-per-day request and on-device AI priorities shape
**Variety** only.

### Optional Prompt API tools

Type a request and activate **Ask on-device AI**. The [adapter](../frontend/projects/forecast/src/lib/search/prompt-search.ts)
checks the [Prompt API](https://developer.chrome.com/docs/ai/prompt-api)
in a secure context. It uses only an already available English model. The
[draft tool calling interface](https://webmachinelearning.github.io/prompt-api/)
is optional. Browser, device, model and language support vary.

| Tool | Model can ask for |
| --- | --- |
| `list_topics` | Available activity types and counts |
| `search_events` | A validated filter refinement and up to eight matching IDs |
| `list_days` | Counts by date, time of day and confirmed free admission |
| `compare_events` | Times, price, travel minutes and topic labels for returned IDs |
| `prioritize_events` | Reordering within the current matches |
| `plan_days` | A varied outing per available day from the latest matches |

The [tool implementation](../frontend/projects/forecast/src/lib/search/search-tools.ts)
rejects unrecognised keys, arbitrary URLs and IDs outside the current
selection. The model receives the typed query and a limited view of the
index. It never receives raw publisher prose, saved files, names, household
answers or a list of links. It has no network or booking tool. The UI
resolves every card from source facts and reapplies explicit constraints.
No generated title, event, price or link is displayed.

Each request allows up to four tool rounds, six calls and 12 seconds.
If native calls aren't available, a supported browser can supply constrained
JSON filters. Invalid output, an absent model or cancellation leaves the
ordinary search usable. Changing a query or leaving the view releases the
session. There is no hosted model, automatic model download or paid search
fallback.

### Saved files

Open up to eight `.ics`, `.json`, `.jsonld`, `.html` or `.htm` files.
Each is limited to 2 MiB with 8 MiB and 4,000 events in total. Parsing
uses iCalendar occurrences or schema.org event data. Saved pages need
structured data embedded in the file. Scripts and links are never run.
Private invitations, recurrence rules and incomplete listings are skipped.
Floating times use the zone shown in the file picker. The file worker has
a 15 second timeout and can be cancelled.

For shows, concerts and sports, select Greater Toronto, Ottawa, Montréal,
Québec City or Halifax and expand **Open a calendar file**. Save the linked
[Has Things JSON](https://toronto.hasthings.com/feeds) and choose that
file in the same area. Its time zone must match. Each download covers up
to 1,000 listings and expires after 48 hours. A partial result is labelled.
Only the visitor opens the download link. Imported calendars stay local.

## Household results

The background job reads approved feeds independently of households. In
development `./start` checks due sources immediately and then every two hours.
`./stop` stops this checkout's job, servers and dedicated browser. A standalone
invocation checks once. No runtime mode injects sample events.

```sh
dotnet run --project backend/src/Oggio.Discovery -- --list
dotnet run --project backend/src/Oggio.Discovery
```

The API shares a public calendar index and reads changed feed versions.
Only public snapshots are shared between households. The API checks
the local day, departure, estimated travel, age ranges, plan conflicts and
the return trip before ranking. A listing for today must have been observed
again on the household's local date. Future days can include first sightings.
A score of 35 or more is required to be recommended. Ahead favours activities
that haven't led the previous six days and keeps the strongest distinct
alternative. If only one type fits, it may repeat.

The forecast reports a count for each date. Opening search fetches
`GET /api/discovery?days=7` or `?days=30` with the household cookie. It
contains public facts and trip estimates for the matching window. Typing,
filtering, planning, comparing and paging make no server search requests.
Household responses carry `Cache-Control: no-store`. Hidden or idle screens
defer updates. The browser handles departures locally during search and
refreshes an active window at midnight or after two hours. For a new local
installation, the app briefly checks for the first data while feeds arrive.

## Static site

This is the lowest infrastructure option for public discovery. It uses
ordinary file hosting with no Oggio API, scheduled cloud job, database,
analytics or model service. Visitors supply the search compute. The host
can still charge for traffic, storage or builds. Use the main app for
household matching and verified Today picks.

From the repository root with Node.js 24 and npm 11 installed, build and
preview the public site locally.

```sh
./ci install
npm --prefix frontend run build:calendars
python3 -m http.server 4180 --bind 127.0.0.1 --directory frontend/dist/calendars/browser
```

Open [the preview](http://127.0.0.1:4180/). Serving the files over localhost
or HTTPS allows scripts, workers and optional on-device features to work.
For hosting, serve only the contents of `frontend/dist/calendars/browser/`.
Keep `notices.txt` alongside the site. It includes data credits and the
licences for bundled libraries, fonts and icons. Use correct JS, font, CSS
and JSON MIME types. Enable gzip or Brotli where
available. Revalidate HTML and cache fingerprinted scripts, workers, styles
and fonts for up to a year. Keep the CSP in [calendars.html](../frontend/projects/oggio/src/calendars.html).
The page's own policy is a meta tag, which cannot carry `frame-ancestors`. Send
these headers from the static host:

- `frame-ancestors 'none'` in a `Content-Security-Policy` header on pages.
- `default-src 'none'; script-src 'self'; connect-src 'none'` on the two
  `worker-*.js` files, so the saved-file and search workers have no network.
- `X-Content-Type-Options: nosniff` and `Referrer-Policy: no-referrer`.
- `Strict-Transport-Security: max-age=31536000; includeSubDomains` over HTTPS.

The meta policy already limits connections to the seven calendar providers
listed in the CSP, allows no form posts and keeps scripts to `'self'`. The only
relaxation is `style-src 'unsafe-inline'`, which Angular's component styles need.

### Optional Ontario calendar files

For a site with no live backend, choose one command below in place of the
regular static build. These variants also require the repository's .NET SDK
and network access to the corresponding publishers on the build machine.

| Included files | Build from the repository root | Refresh a prepared build |
| --- | --- | --- |
| Toronto recreation and library | `npm --prefix frontend run build:calendars:toronto` | `node tools/toronto-calendar.mjs` |
| Toronto plus all seven library subscriptions listed above | `npm --prefix frontend run build:calendars:ontario` | `node tools/toronto-calendar.mjs --libraries` |

The [exporter](../tools/toronto-calendar.mjs) uses an ignored SQLite file
at `.oggio/public-calendars.db` by default. It writes only public fields
to `toronto-v1.json` and, in the Ontario build, `calendars/{key}-v1.json`
for each of the seven additional libraries. It makes no upload. Never publish
SQLite, the working directory, cookies or logs.

Keep the local database between exports so a source is only checked when
due. Refresh daily. The exporter checks the selected set before replacing
each file atomically. Update the public files on the host only after a
successful export. The browser rejects missing, malformed, incomplete and
expired files. Each expires 48 hours after its oldest observation, including
publisher timestamps when available. An outage leaves other calendar choices
available. Revalidate the JSON at the host and avoid a long-lived CDN copy.
A normal static build or `./ci build` replaces this variant, so prepare the
enhanced build last.

The full app serves the same paths from a shared cache. Requests for these
files omit credentials. The cache coalesces concurrent reads and rechecks at
the earliest of 15 minutes, Toronto midnight and expiry. Missing data returns
503 with a short retry interval. No request to this route starts a crawl.

See [deployment and costs](deployment.md), [source review](sources.md)
and [the test plan](test-plans/discovery.md).
