# Search one calendar for many families

`households.tsv` contains 100 fictional Mississauga families. No household data is required. A different TSV with the same header can use other supported cities or postal areas, family sizes, constraints and interests.

Run from the repository root with the same local SQLite database for each command.

```sh
./ingest --estimate
./ingest --estimate --in-minutes 120
./ingest --traffic
./ingest --families tools/families/households.tsv > .oggio/shortlist.json
./ingest --families tools/families/households.tsv --days 14 --all > .oggio/eligible.json
```

The [offline estimate](../../docs/sources.md#refresh-rules) lists due calendars and request limits. Only `./ingest --traffic` contacts calendar publishers in this example. It refreshes approved sources when due and reports actual requests and bytes. Searches read one merged calendar, use one clock for the entire batch and leave saved households alone. The command requires the local Development environment and SQLite. Keep downloaded reports private and follow the [calendar source terms](../../docs/sources.md).

### Refresh fewer calendars

Use the same local TSV for the estimate, refresh and search. Compare the first command with an unrestricted `./ingest --estimate` to see how many requests the travel limits could save.

```sh
./ingest --estimate --for-families tools/families/households.tsv
./ingest --traffic --for-families tools/families/households.tsv
./ingest --families tools/families/households.tsv --all > .oggio/eligible.json
```

`--for-families` uses the search's walking and driving estimates with an allowance for coordinate differences. A single reachable venue keeps the entire feed. The selector can also skip a calendar that accepts new venues inside a bounded area. To skip it, the reader must enforce that boundary and the entire area and any separately mapped venues must be too far for every household. Calendars with unrestricted coverage stay in scope. This selection works across registry regions and never adds household details to publisher requests.

The selector limits the sources checked in this run. It leaves the shared cache intact. `--families` searches every fresh calendar there. If a different family will use that cache, include them in the TSV or run the full refresh. A location or travel limit change has no effect until the next command.

### Recheck the calendars behind current results

Use the regular family refresh to discover new events. Between discovery runs you can limit a scheduling check to the calendars that support a set of current results. Start from a populated cache and include the same origins, walking map, day count and availability settings as your family search.

```sh
./ingest --families tools/families/households.tsv --all --recheck-plan > .oggio/search.json
ids=$(node -p "require('./.oggio/search.json').recheckPlans.shortlist.selector")
./ingest --estimate --source "$ids"
```

The search and estimate work offline. Each plan uses the same local clock as the search. Choose the group that fits the decision.

| Field under `recheckPlans` | Results reproduced for each household |
| --- | --- |
| `first` | Highest-ranked eligible outing, if any |
| `shortlist` | Up to three different activities, in order |
| `all` | Every eligible option, including those used for departure backups |

The reported `calendars` and `requestLimit` at the top level cover reachable approved calendars. The three plans use the same assumption that all calendars are due on the search date. The `options` count sums the displayed options across households. For the current cost, use the estimate command above. To refresh those calendars when due, run `./ingest --traffic --source "$ids"`. Search again to see the resulting choices. Normal cadence, access checks and publisher rate limits still apply.

The planner keeps secondary evidence, earlier sessions and calendars that overlap on the same occurrence. Even a feed without a visible pick can carry a conflicting age limit or an earlier registration deadline. The planner repeats the search from the proposed group and checks every household’s results, including fees, warnings, travel and order. A scope returns `null` if it cannot reproduce the selection or the entire search is empty. The selector consists solely of local calendar IDs. It contains no family or event details.

This replay measures the existing snapshot. A later calendar can change or add events. Rebuild a plan after a broad refresh or a change to the inputs. Continue full discovery for new opportunities, households with no options, catalogue changes and new dates. A targeted check leaves other calendars in the local cache until they expire.

### Use a public meeting point

The built-in postal lookup uses at most the first three characters of a Canadian code. Especially for walkers, the centre of that area can be several kilometres away. To use a closer public landmark, keep a JSON array of meeting points in an ignored local file such as `.oggio/origins.json`. This example applies to rows with Ottawa in the home column.

```json
[{"home":"Ottawa","latitude":45.424,"longitude":-75.699}]
```

Each home must appear in the TSV. Spaces and letter case are ignored. A full postal code matches only that code. Other homes keep their usual estimates. Use one point per home, within 50 km of the supported area to catch misplaced coordinates. The search rounds coordinates to three decimal places and keeps the area's time zone. Use public places and keep the file private.

```sh
./ingest --estimate --for-families .oggio/group.tsv --origins .oggio/origins.json
./ingest --traffic --for-families .oggio/group.tsv --origins .oggio/origins.json
./ingest --families .oggio/group.tsv --origins .oggio/origins.json --all > .oggio/group.json
```

Supply the same file for the estimate, refresh and search. The search returns the number of families using a meeting point in `localOrigins`. The points stay out of the shared catalogue, publisher requests and results. The usual travel estimate still uses straight-line distance with a detour allowance. Check crossings, entrances and construction for trips close to a time limit.

### Check walking detours offline

For neighbourhoods separated by a highway or river, use `--walkways` with the local meeting points. Prepare a small public-area extract of [Overture transportation segments](https://docs.overturemaps.org/guides/transportation/) once. The optional [Overture client](https://docs.overturemaps.org/getting-data/overturemaps-py/) takes a bounding box in west, south, east, north order. This example covers part of Ottawa. Include enough space for connecting paths beyond the venues.

```sh
overturemaps download --bbox=-75.74,45.39,-75.66,45.45 --type=segment -f geojsonseq -o .oggio/walkways.geojsonseq
./ingest --families .oggio/group.tsv --origins .oggio/origins.json --walkways .oggio/walkways.geojsonseq --all > .oggio/group.json
```

Only the download contacts a map provider. Reuse the extract across dates and households. Replace it when the area or path network changes. The search reads a GeoJSON sequence with one segment per line, up to 128 million characters total. It connects footpaths by shared junction IDs, including cycle paths only with explicit pedestrian access. It omits stairs, marked construction, restricted paths and conditional pedestrian access. A path may start or finish up to 100 metres from a junction. The estimate includes these gaps and uses the same walking speed as the usual calculation.

The result uses the longer of `walking.usualMinutes` and `walking.pathMinutes`. If either endpoint lacks a connection, the path time is null and the usual estimate still applies. The initial calendar selection can use the usual estimate throughout. A walking map cannot bring a more distant source inside the limit. This optional check leaves drives unchanged. It cannot confirm a step-free entrance, open sidewalk or safe route. Check current conditions and the full walk yourself.

Map data from Overture Maps, © OpenStreetMap contributors, available under the [Open Database License](https://www.openstreetmap.org/copyright). Data from TomTom. See [Overture attribution and licensing](https://docs.overturemaps.org/attribution/). Keep local extracts out of version control.

## Input

Use one row per family, UTF-8 text, tabs between columns and no embedded tabs or newlines. Keep the header in the supplied order. A malformed row stops the batch with its line number.

| Field | Meaning |
| --- | --- |
| id | Unique identifier with up to 64 letters, digits, underscores, dots or hyphens. Start with an ASCII letter or digit. |
| home | Supported city or Canadian postal code. Postal codes resolve locally to an approximate area. |
| family, goal | Notes for the reader. The search does not use or return these fields. |
| adults | Positive number of accompanying adults. Check the organizer's supervision requirements. |
| ages | Comma-separated whole years, one per child from 0 through 17. Confirm any limits expressed in months. |
| mode, minutes | `walk` or `drive` and a one-way estimated travel limit of 1–240 minutes. Estimates use straight-line distance with a detour allowance. |
| days | `*` or comma-separated weekday abbreviations such as `Thu,Sat`. |
| earliest, latest | Inclusive local start times in 24-hour HH:mm format. These do not limit finish time. |
| admission | `free` requires a confirmed zero fee. `prefer-free` gives free events priority within the same interest. `any` allows unknown prices. |
| interests | Ordered comma-separated topics in the [catalog](../../backend/src/Oggio.Infrastructure/catalog.json) under Interests, SearchKeywords or SearchContexts. |

Contextual matches need evidence from two fields on one listing. For example, a title about feathers or beaks in a natural history programme can match Animals. A sports team name alone does not qualify. This matching runs on the downloaded facts. It uses no extra requests and leaves the publisher’s title intact.

## Optional departure and return limits

The TSV describes acceptable event starts. To check the trip as well, save a private file such as `.oggio/times.json` and use `./ingest --families tools/families/households.tsv --availability .oggio/times.json`.

```json
{
  "travelBufferPercent": 25,
  "arriveEarlyMinutes": 10,
  "rules": [
    {
      "minAge": 6,
      "days": ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday"],
      "readyAt": "15:15"
    },
    { "maxAge": 4, "homeBy": "20:45" }
  ]
}
```

In this example a group with a three-year-old and a nine-year-old must meet both limits on a Friday. On Saturday only the return limit applies. The unbuffered estimate remains in `minutes`. The optional `trip` reports the one-way estimate after padding and rounding up, when to leave and the estimated return time. Each padded leg must still fit the TSV travel limit. The arrival allowance applies once, before the event. A missing end leaves the return unknown and excludes that session wherever a return deadline applies.

Limits use the household's zone on the event date, with inclusive 24-hour `HH:mm` times. The optional `minAge` and `maxAge` select any child in the range. Restrict a rule to specific IDs using a `families` array or leave it out to consider every row. Each rule can exclude an array named `except` of inclusive date ranges with `from` and `through` in YYYY-MM-DD format. The optional top-level `coverage` range uses the same format and must include every search day.

The travel buffer accepts 0–100 percent and early arrival accepts 0–240 minutes. Either can be used with an empty `rules` array. Times and IDs stay local. The search checks only listed constraints. Confirm routes, school calendars, traffic and session lengths before setting out.

### Advance notice

To leave a full day to decide, add `"minimumNoticeMinutes": 1440` to the availability file. This setting accepts 0–43,200 minutes and also works with an empty `rules` array. The default is zero. The clock runs from the search time until the family must leave, including travel and early arrival in that calculation. An advertised registration deadline must still be open when the notice period ends. This uses elapsed minutes across daylight saving changes. It keeps the original search dates and the order of the remaining trips. Rerun the local search with different settings without refreshing the calendars.

### Recently checked schedules

Use the following availability file for a shorter list when the family needs to commit to a trip. The same flag works alongside departure and return limits.

```json
{ "rules": [], "requireScheduleCheck": true }
```

This local filter keeps only sessions with a repeated schedule check in the past 48 hours. It also excludes conflicting starts, older or future-dated publisher records and reported facility alerts or closures. A publisher without individual record timestamps still needs a recent schedule check. Newly discovered events can take until the next scheduled refresh to qualify. The filter leaves the stored calendar and the order of remaining results unchanged. It does not verify registration or ticket inventory.

### School holidays

For local, non-commercial planning, generate a reusable rule with a weekday departure time you choose. For example, this command uses 3:15 p.m.

```sh
./ingest --school-release Ontario 15:15 > .oggio/school.json
./ingest --families tools/families/households.tsv --availability .oggio/school.json
```

Only the first command in this pair fetches the [Ontario Ministry of Education calendar](https://www.ontario.ca/page/school-year-calendars). It reads the published school-year columns and dates under School holidays. It includes the source credit in the output. Reuse the file while its dates are current. Generate it again before the coverage ends or when the ministry announces changes. Check for a successful exit before replacing an existing file.

The planning assumptions are a September–June school year, weekdays and children aged six through seventeen. July and August are treated as time off. The rule does not account for professional activity days, local changes or a particular child's schedule. Check your board and adjust the local rules as needed. The departure time should allow for travel from school.

## Results

The default horizon covers today through local day 13. Use `--days` to choose 1–30 calendar days. The current day requires a scheduled confirmation. Travel time, every child's age and the start window must fit. Only matching interests qualify. The first matching interest matters most. Within that interest, undisputed start times come first, followed by any preference for free admission, then rink conditions where known. When venue schedules disagree on a game, `startConflict` gives the other page and time. Check with the venue before travelling.

For a programme published in numbered parts, `earlierPart` links to the preceding session when one unambiguous earlier match appears on the same calendar at the same venue. The parts must have compatible names and ages. Check attendance and registration separately. The earlier session may fall outside the family’s own filters. Within the same interest, fee preference and schedule conditions the search puts standalone and introductory sessions ahead of continuations.

For otherwise similar choices, shorter travel, lower cost, freshness, the audience and additional interests guide the order.

- An operator-confirmed indoor facility adds four points. A closer venue or better age match can outweigh that advantage.
- Extra topics contribute six points each, up to two. An explicit pair of matching programme categories adds another six.
- A child-specific age range adds 18 points divided by one plus the age span in years divided by six. A session for ages 4–10 gets nine points. If the youngest and oldest children are four and ten, the exact fit adds another six. A group for babies up to 15 months has three months more range than a group up to 12 months. An explicit child attendance requirement gives a minimum audience bonus of eight, even with no upper age limit.
- A recent confirmation adds up to four points. When admission is `any`, cost carries a third of its usual weight. Free admission adds four points in that case.

Where a publisher supplies a record timestamp, `publisherUpdatedAt` shows the last change to the event. `verifiedAt` refers to matching schedule checks. A calendar download cannot confirm availability on a record at least 48 hours old. Older records can appear for future days with `Check availability`. A fresh record also needs a scheduled confirmation before it can appear for today. Always check seats and admission on the publisher’s page.

If a publisher replaces an event page, use `venueCalendarUrl` where available to look for the same title, date and time on the venue's current schedule. This link appears as **Venue calendar** in the offline report. It supplies no extra verification or score.

When a broader programme has published hours but the individual session has no confirmed finish, `programmeWindow` holds the start and end of that programme. The session’s `end` stays empty. The comparison marks an unconfirmed finish separately via `unconfirmedEndRank` when one option has the right title, place and start. This earns no exact credit for a choice with a known finish. The return-time filter and backup check still require the session’s own finish.

Check the audience, child attendance requirement, category and provider where available. A published age range expressed in years can hide age limits expressed in months.

For drop-in boards and centre schedules with a limit measured from birth, `birthToMonths` preserves that published number. A group from birth to 15 months includes the entire first year. For a one-year-old, the search needs coverage for the full second year because the household supplies whole years. Confirm the exact cutoff with the centre.

Interests describe subject matter. For example, Animals includes prehistoric animals and wildlife exhibits. It does not imply contact with living animals. The category and title describe the advertised activity. Check the linked programme for specific experiences.

Some calendars describe activities only in the body of a programme. For those calendars the reader keeps recognised activity names with the event category. Local search can still find a craft table, board games or a gallery tour after the description has been discarded. A separately priced class uses its own activity line and supporting class details. The rest of a fair's programme does not describe that class.

The JSON includes each ID, local date range, time zone, eligible session count and up to three different activity titles. Use `--all` to include every qualifying occurrence in rank order. A family with no options still has a row. Times include the local UTC offset. Unknown prices and unlisted end times are null. The listing link is the place to check remaining space, exact age rules, weather and admission before leaving. A calendar recheck does not reserve seats or confirm ticket inventory.

An accent difference between two calendars takes just one shortlist spot when the venue, start, known end, price and age range match. The full list preserves both published titles. The exact comparison still distinguishes the two spellings.

A ticketed event may have a `ticketQuote` with the advertised base amounts in dollars. A missing `maximum` indicates a starting price. Identical bounds describe a single advertised base amount. `extras` contains any stated tax or fee labels. Confirm the actual total for your group. A `donationRequested` flag can appear for a suggested contribution. Neither field qualifies an event for a free-only search.

For required registration, `registerBy` gives the published cutoff with the local UTC offset when the calendar supplies a precise deadline. The event drops out of recommendations at that moment. A missing value leaves the cutoff unknown. Check available places with the organizer before travelling.

Toronto ice sessions and some local pool and rink sessions can include a `facility` record. A service alert or reported closure rules out a same-day choice. A `SiteNotice` can concern another room or a future maintenance period. These sessions remain visible with a warning, behind unflagged choices within the same interest and fee preference. Backups and searches that require a checked schedule exclude them.

The `confirmedIndoor` field describes a facility listed by the operator. A false value means the indoor inventory did not match. The notice time is the last calendar check. Neither `NoneListed` nor `Unknown` guarantees access. Follow the supplied link for current conditions.

For swims with reviewed age limits, `supervision` links to the city's policy and gives a caregiver estimate. The search counts only accompanying adults, assumes no swim tests or extra equipment and applies the strictest relevant ratio to the children who need supervision. It leaves out sessions if the estimated number of caregivers exceeds the adult count. This conservative estimate can exclude a group the pool would admit. A missing estimate provides no assurance of entry.

## Browse a saved search offline

Run a single search for all households and save the eligible options. To explore them in a browser, use Node with the saved JSON file.

```sh
./ingest --families tools/families/households.tsv --days 14 --all > .oggio/eligible.json
node tools/families/browse.mjs .oggio/eligible.json --profiles tools/families/households.tsv > .oggio/outings.html
```

Open `.oggio/outings.html` locally. The file contains each family ID, eligible options and trip details. The optional `--profiles` flag adds the family name and travel mode from a TSV with the same IDs. You can include publisher credits with `--credits credits.json`, using the array of links described below. Keep the HTML private. It excludes raw inventory, household coordinates and review files. Only following a source link opens a website.

Choose a family, then select all the interests an outing should match. The list keeps the original rank on each card even when sorted by trip length or start. Use **One per title** to see the first remaining occurrence of each title in the selected order. The date filter uses the family's local start date. **Listed finish time** requires an end for the specific event. **Free admission** excludes unknown fees and donation requests.

In this [fictional family example](offline-example.png), selecting **Nature** and **Free admission** narrows six outings to four. The second visible card still shows rank 3 because the outing ranked second charges admission.

The travel filter uses the padded trip duration when supplied. **Still time to leave** checks departure and any published registration deadline against the device clock when the view updates. Without a trip plan it subtracts the one-way estimate from the start. Confirm availability with the organizer. Rebuild the page from a new search to change the date window or use a refreshed calendar. Browsing the file never changes the original search, comparisons or future ranking.

## Find an alternative before leaving home

```sh
./ingest --families tools/families/households.tsv --backup 15 > .oggio/with-backups.json
```

Use `--backup` with 0–240 minutes to change plans. If the first choice falls through just as the family is about to leave home, the command searches the full eligible list in order for another activity. This takes no network requests. The usual shortlist and exact scores stay the same.

Each available `backup` gives the original departure time (`decisionAt`), the alternative’s latest departure (`leaveBy`), the full `option` and its one-based `rank` in the complete search. Both departures include any travel padding and early arrival set with `--availability`. With a 15-minute switch, an alternative must allow at least 15 minutes between departures and any published registration deadline must still be open after those 15 minutes. Use school or other availability rules if needed.

The alternative must have a different title and venue, with map locations at least 100 metres apart. It needs a known end and a fresh schedule check. A conflicting start, earlier programme part, uncertain hours or a facility check with unknown status or an alert rules it out. With `--walkways`, a walking alternative also needs a connected path. A null backup with `backupMinutes` set means no option met those checks. Confirm admission, route, capacity and weather before setting out. This assumes the family is still at home and says nothing about travel between venues.

If no backup is possible at departure, `earlierChoice` can suggest an outing to try first. The original favourite then stays in reserve. The earlier departure must be at least 24 hours away and on an earlier local day, with enough time to switch back to the original plan. Both options need fresh checks, known finishes, matching interests, age bands and listed prices. The earlier option can add up to four minutes of one-way travel within the saved limit, including any travel padding. The original ranks stay unchanged. These pairs are counted separately because the opportunity to leave for the earlier outing will have passed by the original departure time.

## Measure exact rediscovery

Have a reviewer select real events independently of the importer. Save their choices before searching the local snapshot. Supply one or more private JSON files, each containing a `families` array. Each row needs the query `id` and a nonempty `reference` array with the primary choice first. Each choice has `title`, `venue`, `start` and optionally `end`. Use ISO 8601 timestamps including offsets. Do not put these files in the source registry.

```sh
node tools/families/compare.mjs .oggio/eligible.json .oggio/review-*.json
./ci families
```

The comparison uses the entire eligible list for the same family. It requires a matching title, venue and start instant. If the reviewer knows the end, that instant must match too. The text comparison normalizes Unicode composition, letter case and whitespace only. A different performance, another branch or a similar title earns no credit. The output separates the primary choice, first rank, first three distinct titles, any choice and all choices. It reports the number assessed separately when you provide a subset of the families. A missing family, incomplete row or duplicate reference is an error. A missing event may be absent from the calendar or ineligible for that family.

`unique` counts each requested occurrence once across households. `uniqueExact` counts occurrences returned to at least one family that requested them. `uniqueForEveryFamily` counts those returned to all the requesting families. `uniqueWithoutEnd` shows how many only have a confirmed start. Inconsistent reference durations for the same occurrence are an error.

The separate `publisher` counts include exact display matches and a second kind of evidence. A reviewed feed may give a short branch name that Oggio expands with the city. To count this case, the reference must carry the same HTTPS event `url`, the original `publisherVenue` must equal the reference venue and the title and all known times must match. `originalOnly` counts only these extra cases. No approximate names or address substitutions qualify.

Some tourism calendars publish a separate booking page on a reviewed venue domain. The importer keeps an `organizerUrl` when the visible named link agrees with the structured offer. It removes tracking parameters only and makes no request to the linked site. The calendar remains the source for times.

For events checked against a second public calendar, `corroboration.page` links to that listing. The original calendar heading is in `corroboration.publisherTitle`. Check both pages for class times inside a longer event, and check `ticketQuote.extras` for per-child charges or surcharges on admission. The comparison still uses the returned display title only.

`organizerOnly` identifies additional evidence for manual review. It requires one candidate with the exact HTTPS organizer link, display venue, start and known end. All title words must match the event page slug and appear in the candidate title in order, allowing punctuation changes or an appended “at” location. Generic admission pages, ambiguous results and query strings are excluded. These cases remain outside both the strict and publisher counts.

Never give the importer the reference file. Keep the input dates and source evidence for each comparison. Schedule changes and expiring listings can change results across runs.

### Separate calendar coverage from household eligibility

When an expected event is missing, use `--inventory` with `--all` to check whether the merged local calendar had the session before filtering. The search reads the same snapshot once. This adds no publisher requests. Keep the output private because it also lists sessions outside the selected families and date range.

```sh
./ingest --families tools/families/households.tsv --all --inventory > .oggio/observed.json
node tools/families/compare.mjs .oggio/observed.json .oggio/review-*.json
```

The optional `calendar` summary counts exact matches and verified original venue names separately. `confirmed` combines those two counts. `filtered` counts the choices present in the calendar that the household search excluded. They receive no household credit. Inspect age, travel, schedule, admission, interests and verification before changing an importer.

Each check also includes a `calendar` field. Its value is `exact` or `publisher` for the two kinds of match, `end` or `start` for a time mismatch, `venue` for a matching title elsewhere, or `absent` when the title is missing. Changes in the published wording can affect these counts. The inventory contains titles, venues and times, with a URL only for entries with an original publisher venue. The report omits the inventory itself.

The separate `pendingAudience` array holds times on freshly read event pages that lost their audience, category and accessibility labels. A supported reader must confirm the venue, event link, visible schedule and event metadata. For a series, each date needs a matching session link. This evidence expires with the detail check and is replaced on refresh. It cannot supply ages, prices or recommendations.

A check with `pendingAudience: true` means the title, venue, start and known finish matched a held schedule and the session was missing from the merged calendar. The `calendar.pendingAudience` count is separate from `confirmed`, `filtered` and every household score. Check the organizer’s age policy before planning a visit.

## Compare repeated searches offline

Keep one full search and its independent reference files per round. Save a manifest such as `.oggio/study.json`. Paths are relative to the manifest.

```json
{
  "baseline": "original.json",
  "rounds": [
    {
      "change": "First calendar refresh",
      "search": "first/eligible.json",
      "references": ["first/morning.json", "first/afternoon.json"]
    },
    {
      "change": "Added venue timetables",
      "search": "next/eligible.json",
      "references": ["next/choices.json"],
      "reviewArrivalMinutes": 15,
      "measurement": "next/cost.json",
      "retry": {
        "change": "Library calendar",
        "search": "next/retry.json",
        "measurement": "next/retry-cost.json"
      }
    }
  ]
}
```

```sh
node tools/families/report.mjs .oggio/study.json > .oggio/plans.html
```

Open the HTML file locally. Search by household, interest, event or venue. Each plan shows the reviewer’s choices and the first three distinct titles from that search. Each exact rank refers to the full eligible list. When the search includes `--backup`, the report shows the departure check separately below the shortlist and counts families with an alternative in the results view.

In **Round results**, select a count in **Where the first choice appeared** to open the corresponding family plans. The report separates exact matches in the first spot, elsewhere on the shortlist and farther down the eligible list. The last two groups cover choices found only with the original branch name and choices still missing. Each family appears once per round.

To keep attribution with the offline report, set the manifest’s optional
`credits` field to a JSON file path. Supply an array of objects with a
short `label`, a distinct HTTPS `address` and an optional `summary` such
as a copyright notice. The footer lists those links under Sources and credits.

Set `reviewArrivalMinutes` to the number of minutes the reviewer allowed
for early arrival that round (0–240). Give each reviewed or optional
event its one-way `minutes` estimate. The report shows a departure and,
when the reviewer supplied an end, a return time. Automatic suggestions
keep the search’s own trip estimates. This setting affects only the report.

The results view compares the first round’s fixed choices with every new search, including the number of choices that had already started. It also scores each new set of choices against the previous search. The optional `baseline` is another `--all` snapshot taken before the study.

Supply every family exactly once in each round. The report reads the optional profile columns from the reference rows alongside `id` and `reference`. Keep these profiles consistent. An optional `judgement` explains the selection. An event may include `url`, `source`, `minutes`, `price`, `matched` interests and a `note`. To show an unscored backup, supply `extras` as an array of JSON paths on the round. Each file maps family IDs to objects containing an `optional` event or a venue `url`, with `kind` and `when` for the explanation.

For links to venue rules or passes, give the reviewed or optional event a string `ref` and set the manifest’s top-level `evidence` to a JSON path. Map each `ref` to one to four objects with a distinct HTTPS `address`, a `label` of up to 72 characters and an optional `summary` of up to 300 characters. Use a new key if the guidance changes. Only these fields appear under **Plan your visit**. These links never influence suggestions or scoring.

For timed research, include `first` and `through` timestamps with offsets on each reference file, `seconds` per family and an optional `research` array of searches with a `purpose`. The report adds overlapping family durations, shows the group windows separately and rejects a reference closed after its search or recorded refresh start. A shared `profiles_sha256` can identify the original TSV.

The optional measurement file accepts `start`, `seconds`, `revision`, the `traffic` counters from `--traffic` and `health` counts such as `ok`, `failed`, `partial`, `drop` and `missing`. Use the exact search timestamp for `asOf` if included. Document changes in the round’s `note`. Keep the main timing and traffic confined to that run.

If you retry a calendar, save a new `--all` search and optionally a separate cost file. Include the `retry` object only when you have this second observation. It must fall after the original search and before the next round, with the same families, time zones and local date ranges. The report shows exact matches gained and lost, marks the affected family choices and preserves the first run for all comparisons across rounds. Start a new round when the local window rolls over.

The report uses Node built-ins. Installed frontend fonts are embedded with their licenses when available. Viewing the file makes no requests until you open a source link. It contains family notes and event links. Keep it and its inputs private.
