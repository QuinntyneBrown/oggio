# Admin Sources

Open **Sources** at `/jobs` on the Admin host. Editors can inspect the latest stored health report, follow a run, open its matching events and save personal queries. Owners can also queue discovery, inspect a public URL and maintain reviewed sources. Admin session validation and the custom write header apply to every request.

The [offline dashboard](mocks/pages/admin-sources/default.html) and [offline wizard](mocks/pages/admin-add-source/default.html) use invented sources. The [gallery](mocks/index.html) includes loading, empty, failed, running and awaiting-approval states. Its actions simulate navigation only.

## What the page shows

The top of the page answers one question: is Oggio reading its sources? It follows [L2-353](specs/L2.md#l2-353-the-state-of-the-sources-at-a-glance).

| Part | Built by | What it holds |
|---|---|---|
| Summary | `Jobs` (`jobs.ts`) | How many sources are failing and how many need a check, then the healthy, waiting and paused ones and the live events. A run in progress has a link. |
| Chart | `SourceTrend` (`source-trend.ts`) | Events read, failed reads or run time for 7 or 14 days in UTC, with the change against as many days before. **Every day’s numbers** opens the same figures as a table. |
| Needs attention | `SourceAttention` (`source-attention.ts`) | Up to five sources: failures with the most runs in a row first, then degraded, stale, empty and never read ones, then those awaiting approval. |

A source **to check** still runs but is degraded, stale, empty or has never been read. `GET /api/admin/jobs` adds `read`: what each source format supplied on each of the last 14 days. `kindOf` (`source-kinds.ts`) groups the formats into the four names in the legend:

| Kind | Formats |
|---|---|
| iCal feed | `ical`, `library-ical` |
| RSS feed | `rss`, `local-news`, `local-roundup` |
| Open data | `613cal`, `artsdata`, `shared-events`, `toronto-drop-in`, `toronto-library` |
| Web page | `jsonld` and every other `local-` format |

Events from a source that has since left the registry count as **Removed source**. A day with no measurement has no bar, and the table reads "Not measured". Film refreshes are not in the chart.

### The list

The list follows [L2-354](specs/L2.md#l2-354-the-list-of-sources). `SourceTable` (`source-table.ts`) draws it: columns when it is at least 888 px wide, and cards when it is not.

`GET /api/admin/jobs` gives each source `health`, `result`, `added`, `updated`, `rejected` and `seconds`, all from the reads that were not skipped. `health` is the percentage of reads in the last 30 days that did not fail, so a partial read counts as one that worked. `trends` holds what each source supplied on its last seven reads.

Every source shares one schedule, so the list says how many runs there are in a day. The next one is the first run after the source is due.

The query box takes a condition by itself. `expand` (`job-search.ts`) reads `status = "Failed"` as `Sources | where status = "Failed"`. A query that starts with Sources, Runs or SourceRuns is used as it is.

### One source

A source follows [L2-355](specs/L2.md#l2-355-one-source-in-a-drawer). `SourceDrawer` (`source-drawer.ts`) shows it over the list, in the shared dialog with `[drawer]="true"`.

`/jobs` and `/jobs/sources/{id}` are one route with a matcher, so the list is never rebuilt behind the drawer. The router scrolls to the top of every new address, and `Jobs.hold` puts the page back.

The recent runs come from `GET /api/admin/jobs/attempts`, which the page reads once, for the first drawer or the first query of `SourceRuns`. Pausing and resuming read the latest revision first, then save it with the new state, as the wizard does.

`GET /api/admin/jobs` gives each source `url`, its address without the query string, because some addresses hold a key there. `source-words.ts` holds the words that the list, "Needs attention" and the drawer share.

### One run

A run follows [L2-360](specs/L2.md#l2-360-one-run-in-full). `RunPage` (`run.ts`) shows it at `/jobs/runs/{id}`, from the drawer, the run history and the run in progress. The [mock](mocks/pages/admin-run/default.html) has every state.

| Part | Built by | What it holds |
|---|---|---|
| Outcome | `RunPage` (`run.ts`) | Whether the run worked, the results it had, its length and what it changed. A run under way has a progress bar. |
| Sources in this run | `RunResults` (`run-results.ts`) | Each source with its result, reason and counts, the failed first. Filters narrow it to one result. It has columns when it is at least 832 px wide. |
| Times and details | `RunDetails` (`run-details.ts`) | The times, ID, version and execution, and the unchanged, left out and duplicate events of each source in a table. |

The page reads the run and the dashboard again every seven seconds until the run ends. The dashboard gives the sources their names. One that Oggio no longer reads shows its host and cannot be retried.

`RunSources` (`run-sources.ts`) asks "Run … now?" for this page and for Sources. It starts the run and opens its page.

A run keeps the ID of the admin who asked for it, not a name, so the page says "you" or "an owner".

## Reading the numbers

- **Sources** has one row per configured source. It distinguishes the last attempt, the publication or check time of the latest usable data and the estimated next due time. The worker decides whether a request is due using the current snapshot and mapping. A source not read for 48 hours is marked stale, and its events stay listed until they end.
- **Runs** has one row per execution. Its checked and change counts sum source results. Two sources listing the same occurrence count twice here. Unique checked uses the public occurrence ID across successful reads. Unique upcoming uses the merged inventory at completion, including retained fresh data. Historical counts do not shrink when live events expire.
- **SourceRuns** has one row per reported source outcome. Checked counts distinct unexpired parsed occurrences. Added, updated, unchanged and removed compare complete snapshots using normalized title, venue and UTC start. Removed includes expirations. Verification and first-seen timestamps do not count as content changes. Failed, skipped or incomplete reads have no removal count. Duplicates and expired parsed records are counted before verification when available. Legacy adapters that discard malformed entries internally cannot report those discards. Unknown metrics remain null.
- A run with a successful source and an unavailable one is **Partial**, even if the platform reports success. The worker reports progress after each source. An accepted request without a worker start fails after three minutes. A running record without an end times out after eight minutes. Azure execution reconciliation runs every two minutes while an API replica is active and resumes at startup. It uses execution names and terminal outcomes, including executions that returned no worker record. Platform history can be incomplete after a long period at zero replicas.
- Matching events links intersect the historical occurrence IDs with the current Admin inventory. Expired events can leave the results. The run detail and counts remain available.

For a retry, open the run and choose **Retry**, which covers the sources that failed or were partly read. Check the sources and expected skips before choosing **Run now**. A request that overlaps active discovery follows the existing run. Manual requests leave the scheduled template and cadence intact. Stopping the browser does not cancel a queued or running job.

## Queries

The visual editor and text editor share the same typed query. Saved queries are stored per Admin membership in this browser, apart from event searches. Ask proposes text for review. Apply validates the query and runs it against the read-only dataset in memory. Queries are limited to 2,000 characters, 250 tokens, 12 nesting levels, windows up to 90 days and pages of 20 rows. The server provides the retained summaries. It never receives an executable query.

```text
SourceRuns
| where status = "Failed" AND startedAt >= ago(7d)
| summarize attempts = count() by source
| where attempts >= 2
| order by attempts DESC
```

Choose a group to inspect its contributing attempts. Dates accept ISO timestamps or relative windows. Daily bins are UTC. Use the UTC toggle to compare a schedule against local times across daylight-saving changes.

## Adding and managing a source

Adding follows [L2-356](specs/L2.md#l2-356-add-a-source-in-four-steps). `SourceWizard` (`source-wizard.ts`) fills the window at `/jobs/new` and `/jobs/sources/{id}/edit`, outside the Admin shell. Editing starts at step 3. Only owners see the steps.

1. **Source address.** Enter a direct public HTTPS feed or events page. **Read events** sends an explicit request to Oggio, which checks the destination at connection time and honours robots rules. Redirects are refused. If a web page links to feeds, choose one to read it. A source that Oggio already has links to it.
2. **Preview events.** Up to six events show as families would see them, with missing ages and prices flagged, and the number left out. Unsupported pages need a direct feed or a new adapter. A valid but empty feed cannot establish a working mapping.
3. **Review settings.** Oggio finds the type of feed. Set the IANA time zone, name, region, credit, terms page and intended use. Supply an exact venue and coordinates if the publisher omits them. A change to the address, time zone or place needs **Check again**, and **Test with** shows what the settings give for one event.
4. **Approve.** Confirm hosted use, scope, attribution and permission. Approval reads the feed again. **Approve and run now** runs just that source. **Approve for the next run** leaves it until the next scheduled check.

**Save draft** keeps a pending entry from any step. A saved draft or a restored version disables the entry until it is approved again. `SourceApproval` (`source-approval.ts`) draws step 4. Resume is in the source's drawer and rechecks the saved mapping. Competing writes must reopen the latest revision.

The type that a read finds replaces the saved one, and the page then ignores the blocker about a different type. The server still checks the type on approval.

**Suggest settings** (`SourceAssist`, `source-assist.ts`) is optional. Chrome may download Gemini Nano on explicit consent. For Gemma choose a compatible MediaPipe text model file on the device. The Admin build supplies the WebAssembly runtime. Model weights are separate. The model receives a small structured sample of dates, flags, counts and venue indexes. Publisher text, addresses, raw responses and personal data stay out of the prompt. Suggestions must match the schema and detected format. The user applies fields and reviews them before activation. Neither provider calls a cloud inference endpoint.

## Operations and retention

Apply [platform.bicep](../infra/platform.bicep) and [permissions.sql](../infra/permissions.sql) using the existing [setup procedure](../infra/setup.ps1) before rollout. An image-only release cannot provision the role, schedule configuration or SQL permissions. The API identity has job read, execution read and start authority scoped to discovery. It obtains an Azure managed identity token on the server. It copies the current execution template with a single run ID override. The worker rechecks membership, selected IDs and managed revisions. Development with SQLite uses the same worker locally. Scoring records its own outcomes and has no manual start control.

The shared database stores versioned registry revisions, membership IDs, queue leases, run summaries and occurrence identifiers in AdminDocuments. The scheduled worker removes run and matching-event records older than 90 days. SQL Server grants execution of the scoped cleanup procedure. SQLite uses the equivalent local cleanup. Registry revisions and the current lease per job persist. Raw documents and prompts are excluded. No new always-on service or hosted model is required. Extra job starts consume Container Apps execution time, API previews consume compute and traffic, and history increases SQL storage and reads. Model downloads use device bandwidth and disk space.

## Verification

Use a local test database and simulated publishers. From the repository root run the following PowerShell commands.

```powershell
$env:OGGIO_JOBS_BENCHMARK = '1'
dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~AdminJobsTests -v:normal
Set-Location frontend
npm run build:admin
npm run test:admin
npx playwright test admin-jobs.spec admin-run.spec admin-add-source.spec --workers=1
```

On 16 December 2026, 20 local measurements with 60 sources, four runs daily for 90 days and 21,600 attempts gave these p95 values.

| Check | Time |
| --- | ---: |
| SQLite test API dashboard including JSON decoding | 112 ms |
| SQLite test API attempt history including JSON decoding | 209 ms |
| Chromium first 20 rows with simulated API | 221 ms |
| Chromium first status query with simulated API | 104 ms |

The API and browser measurements are independent. Production latency depends on network, Azure cold starts and database load.

For release validation, use a staging Admin owner and a controlled public feed. Compare the stored execution name, version, schedule and partial outcomes with the platform. Repeat with manual entry, Gemini Nano and a licensed local Gemma file. Record proposed fields, corrections and final parsed events. With a screen reader, check the selected count, query error location, confirmation dialog, progress announcements and focus on return. Local automated checks cover keyboard and axe, simulated providers, denied access and worker results. They do not verify a live Azure launch, actual model quality or spoken announcements.

## Canadian films

`FilmFeed` (`film-feed/film-feed.ts`) at `/jobs/films` follows [L2-280](specs/L2.md#l2-280-manage-the-film-feed). The settings stand beside a preview of the next 30 days from 992 px, and above it when narrower. The certificate filters the preview in the browser, so its effect shows before saving. **Save changes** waits for a change, and **Run now** waits until the changes are saved. A failed refresh shows under **Connection**.

Before the first successful connection, Today can show [reviewed releases](sources.md#oggio-selections-before-connection) with Alberta ratings. They expire individually after three weeks. Connect TMDB for automatic updates. Choose **Every day for three weeks** to keep recent releases visible between opening days.

1. Confirm the [TMDB usage rights](licenses/tmdb.md). As an owner, open **Sources → Films from TMDB** or **Add source → Films from TMDB**. A source address and venue mapping are unnecessary.
2. Enter a TMDB API read access token and choose **Connect**. This runs a first Canadian cinema refresh and enables eligible results immediately. The token is protected with ASP.NET Data Protection. Only its final four characters return to the browser. Keep the database and key ring private. Replace a token here before revoking the old one.
3. Review the next 30 dates from Toronto’s current date. The preview shows titles under the selected certificate ceiling before household filtering. Select the release window and optional search link, then save. Turn off **Bring in new films** and save to suspend both automatic refresh and family recommendations. Owners can still run a manual preview refresh.
4. Families can open **See what’s coming to theatres** on Today. It lists popular films for the next 365 days, including films without a Canadian rating yet. The release window does not change that page.
5. **Run now** refreshes this feed alone. The API checks every 15 minutes for a daily refresh and retries failures after an hour. Run totals and **Run all** cover event sources, not films. Check the last successful run if the feed is empty. A failure leaves the previous films available to families until the next good read.

The [film acceptance checks](test-plans/films.md) show the family and admin screens with fictional data.
