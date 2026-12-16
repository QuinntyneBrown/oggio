# Event discovery acceptance checks

Run `./ci full` from the repository root. The automated checks use isolated test
data and make no requests to real calendar providers. The manual checks below
use current public listings. Don't assume a fixed count or that any one
publisher will be online.

## Full app

1. From a clean checkout, run `./start`. Record the printed origin. Check
   `.oggio/calendars.log` for a result per source. Restarting before a source
   is due should log `Not due`. The app must be usable while a check runs.
2. With no household, open `/explore`. Inspect the browser network panel.
   Opening the picker and selecting an area must make no calendar requests.
   **Greater Toronto → Toronto recreation & library → Check calendars**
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

### Public calendars on small screens and under zoom

Covers L2-080, L2-085 and L2-086. Each state passed on 15 December 2026 at 320 × 640 and 640 × 400 px, in Light, Auto-dark and Dark. The second size is a 1280 × 800 window at 200%.

| Area | States |
|---|---|
| Picker | Arrival, Greater Toronto with every section and link open, opened from Ahead above the tabs |
| Checking | In progress, every calendar failed, one failed and one loaded, no listings |
| Credits | Ottawa, with the longest addresses |
| Saved files | Broken, without events, readable |

[calendars-reflow.spec.ts](../../frontend/e2e/specs/calendars-reflow.spec.ts) checks each state. The page does not scroll sideways and no text is cut off. The picker, its sections and links, the file control, **Check calendars**, **Cancel** and each source link take focus and then show in full. Every area and calendar name fits its box. Axe finds no violations. Publishers are simulated, and no real site is contacted.

**Real zoom:** on 15 December 2026 the open picker, an unreadable file and partial results were opened in a visible Chromium 160 window 1280 px wide, with the browser's zoom set to 200%. The page measured 633 px wide. Every control was fully in view when focused, in light and dark. A script drove the browser. The dark screens were then checked by eye from pictures, which showed a calendar name cut off. The name was shortened, and the test above now measures every choice.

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

`WriteLatencyTests` uses the same data (50 feeds of 500 listings, in memory) for step writes. It warms the database with 30 writes that are not timed, then times 200 `PUT /api/steps/about` writes. Each returns 200 with only `next`. Outside the timed interval the test reads the saved name from `GET /api/household` and verifies the last answer in the database. With `OGGIO_PERF=1` it requires a p95 of at most 200 ms (a 3.3 ms p95 was measured on 15 December 2026). The household write limit would stop 230 writes in a minute, so this test, and only this test, registers a larger allowance. A separate test fails if the production allowance moves from 60.

The same file times 200 `PUT /api/commitments/{id}` updates of one plan after 30 untimed updates, with the plan created beforehand and untimed. Each must return 200 with the saved name and place, no second plan may appear, and the stored plan is read back. A rejection, a duplicate insert or a retry fails the test instead of entering the sample. Step and plan percentiles are printed on separate lines (5.2 ms and 2.4 ms on 15 December 2026).

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release \
  --filter 'FullyQualifiedName~DiscoveryScaleTests' \
  --logger 'console;verbosity=detailed'
```

For the deployed image, check the [deployment runbook](../deployment.md)
and record cold starts, memory, warm latency and source counts independently.
The SQLite test cannot establish hosted SQL latency or a cloud bill.

## API latency on an isolated host

`node tools/latency.mjs` publishes the API as the Dockerfile does and gives it a temporary SQLite file with 50 synthetic feeds of 500 listings (`tools/latency-seed.cs`, with a registry naming those feeds). It starts the host on a local port with production settings, creates ten synthetic households (the creation limit) and completes their setup. It warms each path with two untimed requests per household, then takes 200 timed samples per path, 20 from each household. Production limits stay on. Each household stays under 60 writes and 120 reads a minute. Any status other than the expected 200 stops the run, so a rejection, a retry or a 429 is never sampled. Each response is checked (Today has picks, the forecast has 30 days, each plan update returns its saved values and each setup acknowledgement leads to a separate read of the saved name) and every household must still hold exactly one plan. The p95 is the nearest rank (the 190th of 200 sorted samples). `tools/latency.test.mjs` shows the report fails on a short, missing or invalid sample set and on an over-budget p95, including a failing sample, before any run is recorded.

The grouped setup run on 16 December 2026 used the API and benchmark committed in `f1d82f4a` in [#305](https://github.com/QuinntyneBrown/oggio/issues/305). The client timed loopback requests to an isolated published Release build with file-backed SQLite on Windows ARM64, Snapdragon X X1E80100. The run seeded 50 synthetic feeds of 500 listings. It checked the saved name after each timed PUT.

| Path | Samples | p95 | Max | Budget | Result |
|---|---|---|---|---|---|
| `GET /api/today` | 200 | 38.2 ms | 76.4 ms | 300 ms | Within budget |
| `GET /api/forecast?days=30` | 200 | 172.5 ms | 220.9 ms | 800 ms | Within budget |
| `PUT /api/steps/about` | 200 | 29.5 ms | 99.3 ms | 200 ms | Within budget |
| `PUT /api/commitments/{id}` | 200 | 25.9 ms | 94.1 ms | 200 ms | Within budget |

Earlier individual-question result, 15 December 2026, revision `a7e373be`. Environment: isolated local host, published Release build, SQLite file on disk, Windows x64, 11th Gen Intel Core i7-1185G7. Times are measured by the client over loopback HTTP, so they include the server and the local network stack.

| Path | Samples | p95 | Max | Budget | Result |
|---|---|---|---|---|---|
| `GET /api/today` | 200 | 22.1 ms | 55.9 ms | 300 ms | Within budget |
| `GET /api/forecast?days=30` | 200 | 103.5 ms | 161.7 ms | 800 ms | Within budget |
| `PUT /api/steps/name` | 200 | 17.4 ms | 21.2 ms | 200 ms | Within budget |
| `PUT /api/commitments/{id}` | 200 | 17.1 ms | 21.2 ms | 200 ms | Within budget |

These historical client-side results cannot verify the hosted server budgets.

### Hosted SQL acceptance

Traces to: L2-097 (L1-022). Before adding hosted measurement, the [Playwright workload](../../frontend/e2e/latency/workload.spec.ts) failed on a fresh, unseeded store. Today showed a sample card instead of the measured household's swim session. The report also accepted a non-finite duration in position 200. The [report tests](../../tools/latency.test.mjs) require rejection even when the invalid value leaves the 190th sample inside budget.

Run the [hosted workflow](../../.github/workflows/hosted-latency.yml) to build the family client, seed fresh SQL Server on a GitHub-hosted runner, publish the API and run `node tools/latency.mjs --sql --browser --save durations.json`. The server binds an ephemeral loopback port. Use only synthetic data, never production. The seeder rereads all 50 snapshots and checks 500 listings per feed. The driver measures ASP.NET Core request completion events, excluding setup, warm-ups and verification reads. Each measured path requires 200 finite durations, all with HTTP 200.

After the writes, the driver completes the steps after About because that save resumes setup at Children. It leaves the measured name and plan untouched. Chromium confirmed the seeded picks, 30 dates, final name and edited plan on SQLite. All seven reporter tests passed. Replay saved timings with `node tools/latency.mjs --report durations.json`.

On 16 December 2026, [run 49882644950](https://github.com/QuinntyneBrown/oggio/actions/runs/49882644950) tested integrated revision `0ba6d150e12e2f90daa5acbae6f5acb0d273d1fb` (main `8bcac4df` plus [088c798d](https://github.com/QuinntyneBrown/oggio/commit/088c798d9c067936cc5811ee007cf457d50217b7), identical tree). The GitHub-hosted Ubuntu runner used an AMD EPYC 9V45, Linux x64, .NET SDK 10.0.405, Node 24.22.3 and a disposable SQL Server 2022 Developer container, build 16.0.4335.5. Kestrel and SQL shared the runner. The measurement covers server processing on this host and excludes public network and managed database latency.

The seeder confirmed 50 × 500 synthetic listings on SQL Server. All 800 warm requests passed their response checks, followed by the browser check. Replaying [the raw durations in milliseconds](hosted-latency.json) and separately sorting to rank 190 gave the same server p95 for each path.

| Path | Samples | p95 | Max | Budget | Result |
|---|---|---|---|---|---|
| `GET /api/today` | 200 | 76.5 ms | 118.3 ms | 300 ms | Within budget |
| `GET /api/forecast?days=30` | 200 | 66.5 ms | 86.0 ms | 800 ms | Within budget |
| `PUT /api/steps/about` | 200 | 2.3 ms | 13.3 ms | 200 ms | Within budget |
| `PUT /api/commitments/{id}` | 200 | 3.0 ms | 18.8 ms | 200 ms | Within budget |
