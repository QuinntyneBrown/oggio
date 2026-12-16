# See today's picks

Use this [journey](../journeys.md) to check that a family can distinguish one verified outing from two, see why each fits and recover from a failed request. The [requirements](../specs/L2.md) cover both the screen and how listings qualify.

## Set up

Use the [local prerequisites](../../README.md#local-use). From `frontend`, run `npm ci`, `npx playwright install chromium` and `npm run build`. Leave port 4782 free. Use Playwright Inspector to step through the production app with the [Today fixtures](../../frontend/e2e/fixtures/today.ts). These intercept network requests, so no family account, live calendar or local database is needed.

From `frontend`, run `npm run e2e -- picks-replay --debug`. In Playwright Inspector, step over each `openToday` call, then inspect the page before moving to the next state. The [walkthrough](../../frontend/e2e/specs/picks-replay.spec.ts) runs once on a 360 × 780 light phone and once on a 1280 × 900 dark desktop. Count each layout as one pass. To inspect just one, append `-g phone` or `-g desktop`.

## Walk through Today

Compare the [light phone view](see-todays-picks-phone.jpg) with the [dark desktop view](see-todays-picks.jpg). Both show the same fictional family and listings.

| Step | Action | Expected result |
|---|---|---|
| 1 · L2-032, L2-033 | Open default for Maya. Read the local date, heading and first card. | Saturday 13 June appears in the header. The heading reads “Two good things today, Maya.” Animal tales storytime at Rockcliffe Park branch, Ottawa Public Library shows an illustration, 11:00 AM – 11:45 AM, 6 min drive and Free. The reason mentions Ada, animals and Ballet. Look for “Verified today” and “See the listing”. |
| 2 · L2-034 | Swipe or tab to the second pick on a phone. Compare both on desktop. | Dinosaur dig and Lego build has the same space as the first pick. Check its full illustration, 2:00 PM – 3:30 PM, 14 min drive, Free, Leo’s dinosaur reason, ages, verification, plan button and listing. Both picks share one Ottawa credit below the strip. |
| 3 · L2-032, L2-033 | Open one, then edge. | “One good thing today, Maya.” The single card fits without horizontal scrolling. The long title wraps within the viewport. The edge card says “10:30 AM · end unlisted” and “Check price”. |
| 4 · L2-037 | Open loading. Inspect the busy region in the accessibility tree. | One placeholder appears on a phone, two on desktop, under “Finding today's picks” with “Checking this morning's listings…”. |
| 5 · L2-037 | Open error. Step over the response handlers and the **Try again** click. | “We couldn’t check today’s plans.” clears and Splash morning appears without a document navigation. Only quiet days request the forecast for tomorrow. |

Run `npm run e2e -- pick-strip` to check the 320 px layout, the 576 px and 992 px breakpoints, both keyboard directions, swiping, retry, Undo, clashes and reloading a saved pick. [The acceptance tests](../../frontend/e2e/specs/pick-strip.spec.ts) hold the add request open to verify that only the selected button becomes busy.

## Check which listings qualify

From the repository root, run the following companion checks once per pass. They exercise the backend with independent fixed clocks and listings. The browser fixtures alone cannot establish ranking or freshness.

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~RankingTests|FullyQualifiedName~TodayTests|FullyQualifiedName~DiscoveryTests|FullyQualifiedName~ForecastTests|FullyQualifiedName~TodayPlanTests|FullyQualifiedName~CarouselPreviewTests|FullyQualifiedName~HouseholdGroupTests|FullyQualifiedName~TodayPlanRuleTests|FullyQualifiedName~TodayPlansTests"
```

- **L2-044** — Check the Toronto date when UTC has rolled over. Reject a 31-minute trip with a 30-minute limit, incompatible child ages, missed departures, stale listings and clashes during either travel leg or a plan buffer. Add a pick and confirm it survives its own reservation while a conflicting outing drops out. Check weekend candidates on their own dates and skip the two child restrictions only for sitter outings.
- **Household edits** — Reserve the second pick before and after changing the household’s city. Refresh Today. The reservation comes first with the travel time that applied when the outing was recommended. Removing the reservation clears its button state.
- **L2-045, L2-047** — A free match verified now at zero distance scores 98. Keep 35 and drop lower scores. With five tied candidates, expect only Pool then Z by start and ordinal title, even after reversing input.
- **L2-050, L2-051** — A first sighting can appear ahead. Today requires a same-local-day recheck. An unchanged recheck including HTTP 304 verifies, while a changed end clears verification. Check the label function separately at 25 hours on day zero (Verified), 30 hours on day two (Likely) and day six (Likely with two hosts, Early look with one), and 49 hours (Early look).

## Record a pass

Log the run number, revision, browser, viewport, theme and results for all five steps and the companion checks. Count a pass only when all succeed. For a failure, save the state, expected and observed results, screenshot or test output, and reproduction steps. Link the fix PR and record a fresh pass after the fix.

## Results from 15 December 2026

Chromium 160.0.8195.19 on Windows ran the production build at revision `ad9bbe1c` with fictional listings and fixed clocks. Each run also used the Release backend checks above. The phone and desktop sizes were simulated.

| Run | Viewport and theme | Heading and card | Second pick | One and edge | Loading | Retry | Backend |
|---|---|---|---|---|---|---|---|
| 1 | 360 × 780, light | Pass | Pass | Pass | Pass | Pass | 103/103 |
| 2 | 1280 × 900, dark | Pass | Pass | Pass | Pass | Pass | 103/103 |

## Earlier layout tested on 13 December 2026

All [100 runs](see-todays-picks-results.csv) passed on application revision `6dfc968`. Odd runs used the light phone layout and even runs used the dark desktop layout. Playwright 1.66.0 drove headless Chromium 160 on Windows with Node 22.23.2. The production build and the .NET 10 Release tests used fixed data. Live listings and physical devices were outside this run.

| Check | Passed |
|---|---:|
| Six-step browser walkthrough on phone | 50/50 |
| Six-step browser walkthrough on desktop | 50/50 |
| Backend suite (45 tests per run) | 4,500/4,500 |

The repetitions were automated, with visual spot checks of the captured screens. The log pairs independent browser and backend runs by number. An initial selector matched the second title and its link text. The count restarted after narrowing the selector. No product defect surfaced.

To repeat the browser batch from `frontend`, run `npm run e2e -- picks-replay --repeat-each=50`. Repeat the backend command above 100 times for the corresponding checks.
