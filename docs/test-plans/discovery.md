# Event discovery acceptance checks

Run `./ci` from the repository root. The automated checks use isolated test
data and make no requests to real calendar providers. The manual checks below
use current public listings. Don't assume a fixed count or that any one
publisher will be online.

## Full app

1. From a clean checkout, run `./start`. Record the printed origin. Check
   `.oggio/calendars.log` for a result per source. Restarting before a source
   is due should log `Not due`. The app must be usable while a check runs.
2. With no household, open `/explore`. Inspect the browser network panel.
   Opening the picker and selecting an area must make no calendar requests.
   **Greater Toronto → Toronto recreation and library → Check calendars**
   should request only `toronto-v1.json`. Inspect its public cache lifetime,
   ETag and compression. It must have no cookies, household facts, provider
   credentials or coordinates. An empty installation may return 503 until
   both calendars are ready. The other options must remain available.
3. Complete setup with a supported city. For an isolated smoke test, choose
   a new browser profile and a fresh SQLite path in `LocalDatabase` before
   starting. Record the date, approximate location, travel mode and limit.
   Keep personal details out of screenshots and logs.
4. Select **Ahead**. Compare the 7 and 30 day totals with the sum of the
   daily counts. Open an individual date and clear filters. With unchanged
   data and no departure in between, the counts should agree with the search.
   A repeated activity is allowed when other eligible alternatives run out.
5. Use a short travel limit, a child age outside a listing's audience and
   an overlapping plan in turn. Check the departure and return buffers
   as well as the event time. A first sighting cannot appear for today.
   After a genuinely due second pass, unchanged sessions can qualify.
   Verify their links and times against the source.
6. Record requests while typing `free this weekend except swimming`,
   selecting **One per day**, each price and occasion order under **Sort by**,
   changing filters and scrolling to the last result. Listings marked “Check price”
   must follow every paid one with a price and must never sit among the free
   ones: free outings come last under **Highest price**.
   Search terms, filter changes and scrolling must stay local. There is no
   **Show more** button: the list is virtually scrolled (L2-112), so count the
   rendered cards in DevTools and expect only the rows near the screen.
   Test keyboard focus while tabbing past the rendered rows, after scrolling a
   focused card off screen, closing search, an expired departure and a midnight change.
   Leave an idle tab open beyond its deadline. Expect a prompt for a fresh
   check and a single refresh on return, preserving the search text.
7. Test an area with no qualifying events. There must be no fallback listings.
   **Find outings** should offer the public calendars with no automatic request.
   On finishing, `./stop` should leave other checkouts running.

## Search on small screens and under zoom

Covers L2-080, L2-085 and L2-086 for outing search in Ahead. Each state passed on 15 December 2026 at 320 × 640 and 640 × 400 px, in Light, Auto-dark and Dark. The second size is a 1280 × 800 window at 200%.

| Area | States |
|---|---|
| Results | Loading, failed, 40 results with long titles and venues |
| Filters | Open, closed with the applied filters and order shown, no matches |
| On-device search | Unavailable on this device |
| Keyboard | Every link of all 40 results in order |

[search-reflow.spec.ts](../../frontend/e2e/specs/search-reflow.spec.ts) checks each state. The page does not scroll sideways and no text is cut off. Every option of every filter and sort order fits its box once chosen. Every control takes focus and then shows in full, and focus is never hidden on the way through the results. Axe finds no violations.

**Real zoom:** on 15 December 2026 open filters, no matches, unavailable on-device search and the last result were opened in a visible Chromium 160 window 1280 px wide, with the browser's zoom set to 200%. The page measured 633 px wide. Every search control was fully in view when focused, in light and dark. Tab reached all 40 results with focus always in view, in light. A script drove the browser. The light screens were then checked by eye from pictures.

## Public calendars and saved files

- Check **Ottawa & Gatineau**, **Greater Toronto**, a Québec area and an
  Alberta city. Compare disclosure with requested hosts, including query
  parameters and referrer. Only explicit public selections should leave
  the device. Check the credits and source links. Confirm that a public
  card shows no household verification, trip estimate or invented finish.
- Check the seven [library choices](../discovery.md) independently.
  Expect one public file from the Oggio origin with no referrer or cookies.
  Check attribution, age labels, the subscription limit and the direct
  calendar links. Switch from Greater Toronto to Waterloo. Brampton choices
  and results should disappear.
- Select **All calendars** in Greater Toronto. Verify the city file, Ajax,
  Brampton, Oakville and regional listings share one search without duplicates.
  Repeat with one file missing.
  View results early, then try cancelling
  a second scan. Late results must never replace the current calendar.
  Simulate one offline site, a 429 and a partial page in tests. Expect a
  source warning, retained good results and bounded request counts.
- On a completed check with a valid Togather continuation, type a search.
  Activate **Check next Togather page**. Verify one request to that
  endpoint with a page token and no search text. The other providers
  should receive no new requests. Check that earlier results and filters
  remain and new sessions are deduplicated. Repeat with **Stop checking**,
  a repeated token and a failed response.
- Import a saved Has Things JSON file in its city. Confirm the credit,
  licence link, local date, age limits, missing prices and truncation notice.
  No requests should run when reading it. Cancelled and sold-out sessions
  must not appear. Reject expired, truncated-in-transit and out-of-zone files.
- Open your own saved calendar and event page together. Verify local time
  and links. Confirm that the files, scripts, images, styles and embedded
  URLs make no requests. Repeat with no usable dates, an invalid time,
  a private invitation, a recurring rule and an oversized file.
- Check light and dark themes at 320, 390, 768 and 1280 pixels. Test keyboard
  navigation, announcements, enlarged text and horizontal overflow. Use
  the [accessibility checklist](../../ACCESSIBILITY.md).

## On-device model

1. Search on a browser without an available model. Nothing should download.
   Activate **Ask on-device AI**. Search must remain usable with an explanation.
2. On a secure origin with a compatible installed English model, try a
   natural-language request and inspect the selected results. Confirm
   that IDs exist in the loaded calendar and explicit exclusions hold.
   Cancel a second request and edit a query during a third one. No stale
   suggestion may replace the new results.
3. Run the [tool tests](../../frontend/projects/forecast/src/lib/search/prompt-search.spec.ts)
   for native calls, constrained filters, malformed output, invented IDs
   and timeouts. Simulated model tests cover the protocol. A real-device
   run is still needed to evaluate output quality on any target model.

## Static build and workload checks

Follow [the static instructions](../discovery.md#static-site). Serve the
directory under a path prefix as well as at the root. Verify a production
build loads both workers and requests no household API. Check the ordinary
build first, then the Toronto and Ontario builds. Confirm that the Ontario
export produces eight public files. Refresh the files without rebuilding JS.
A file older than 48 hours,
a missing group or a foreign listing link must be rejected. Check that a
rebuild with no fresh city data cannot publish replacement facts.

For the warm in-process HTTP test, use a quiet machine. It creates an
in-memory SQLite database with 50 test feeds and 500 listings in each.
The environment flag enables 200 requests per path and the L2-097 latency
limits for Today and Forecast. It also reports the time to serve a compressed
30-day discovery response with 25,000 matching events. No publisher is involved.

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release \
  --filter 'FullyQualifiedName~DiscoveryScaleTests' \
  --logger 'console;verbosity=detailed'
```

For the deployed image, check the [deployment runbook](../deployment.md)
and record cold starts, memory, warm latency and source counts independently.
The SQLite test cannot establish hosted SQL latency or a cloud bill.
