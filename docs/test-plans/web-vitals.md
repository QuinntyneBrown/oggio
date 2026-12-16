# Mobile web vitals

`node tools/vitals.mjs` measures Welcome and Today against [L2-099](../specs/L2.md#l2-099-web-vitals) and both account entry pages against [L2-168](../specs/L2.md#l2-168-sign-in-performance). It publishes the API with the production Angular build, as the Dockerfile does, so the SDK serves Brotli and gzip assets. It seeds a fresh SQLite store, starts the host on a local port and runs Lighthouse three times on each page. The budgets apply to the median of each metric.

| Metric | Budget |
|---|---|
| Largest contentful paint (LCP) | 2.5 s or less |
| Cumulative layout shift (CLS) | 0.1 or less |
| Total blocking time (TBT) | 200 ms or less |

A missing metric, a Lighthouse runtime error, an over-budget median or a measured page that is not the requested route fails the command. A run that lacks a metric counts as missing, so the other runs cannot hide it.

## Settings

- Lighthouse 13.8.0, pinned in `tools/vitals.mjs` and fetched with `npx`. Nothing is added to the app's lockfiles.
- Chrome from the Playwright install, headless.
- Mobile form factor with Lighthouse's default simulated throttling: 150 ms round trip, 1 638 kbps and a 4× CPU slowdown.
- **Welcome:** route `/` of a clean browser. No cookie, so it shows the bundled public pick and its featured image.
- **Today:** route `/today` with a synthetic household. `tools/vitals-seed.cs` stores one verified public listing for today, "Family swim at the community pool". The command then completes setup over HTTP (Ada, Mia aged 6 who likes swimming, Toronto, one car, 30 minutes) and checks that `GET /api/today` returns that pick before measuring. It sends the household cookie with every request. The report must end on `/today`, so a redirect to setup, an error or a quiet day cannot be measured by accident. No real family data is used.
- `VITALS_RUNS` changes the run count. `--save <file>` keeps the raw reports. `--report <file>` checks saved reports.

## Cold account visits, 16 December 2026

The account entry document preloads the shared sign-in and sign-up module while the browser loads Angular. [Static route checks](../../backend/tests/Oggio.Tests/StaticTests.cs) keep that hint off Welcome and Today. The [browser test](../../frontend/e2e/specs/sign-in-performance.spec.ts) measures the additional scripts with gzip and watches the requests. The shared lazy module adds 5,802 bytes gzipped against a 6,000 byte allowance. The family build still warns at 513 kB initial. Neither mode fetches a Google script or an aside image on a phone.

Before preloading, the local three-run medians were 2,494 ms for sign-in and 2,491 ms for sign-up. With the preload and responsive image at `f2724391`, `VITALS_RUNS=5 node tools/vitals.mjs` measured the following on macOS with Chromium 160. Today had scored 2,503 ms in a separate three-run check. Its margin is small.

| Page | LCP runs in ms | Median in ms | CLS | TBT in ms |
|---|---|---|---|---|
| Welcome | 2453, 2402, 2401, 2401, 2401 | 2401 | 0 | 19 |
| Today | 2541, 2487, 2487, 2485, 2486 | 2487 | 0 | 24 |
| Sign in | 2336, 2337, 2339, 2337, 2336 | 2337 | 0 | 18 |
| Sign up | 2338, 2346, 2337, 2336, 2336 | 2337 | 0 | 18 |

After the tall photo crop change at `6af909af`, the default three-run command passed all four routes. Welcome measured 2,402 ms and Today 2,486 ms. Sign-in measured 2,338, 2,337 and 2,336 ms. Sign-up measured 2,337, 2,336 and 2,337 ms. Both account medians were **2,337 ms**, with CLS 0 and TBT 18 ms.

These cold visits use fictional client settings. [Google exchange timings](google-sign-in.md#provider-timing) are measured separately.

## Before preloading, 16 December 2026

`node tools/vitals.mjs` now also measures `/sign-in` and `/sign-up` in a clean browser, with fictional Google credentials so the pages show their normal state. This run used a different machine from the result below. Commit `33f5ed4d` measured Welcome at 2 377 ms on it, close to the 2 386 ms recorded then, so LCP is comparable. Total blocking time on this machine ran about twice the recorded figure and is not compared.

| Page | LCP median | Budget | Verdict |
|---|---|---|---|
| Welcome | 2 716 ms | 2 500 ms | Over |
| Today | 2 873 ms | 2 500 ms | Over |
| Sign in | 2 970 ms | 2 500 ms | Over |
| Sign up | 3 231 ms | 2 500 ms | Over |

The initial bundle has grown from 471 kB to 500 kB raw since the result below. That run missed L2-168 criterion 1 and L2-099.

## Result, 15 December 2026

| Page | LCP runs | LCP median | CLS | TBT | Verdict |
|---|---|---|---|---|---|
| Welcome | 2 242, 2 386, 2 415 ms | **2 386 ms** | 0 | 187 ms | Within budget |
| Today | 2 331, 2 445, 2 559 ms | **2 445 ms** | 0.011 | 180 ms | Within budget |

The margins are thin: 114 ms on Welcome's LCP and 55 ms on Today's, and TBT is within 20 ms of its budget. One Today run (2 559 ms) was over on its own, which is why the median of three decides.

### What changed

The first Welcome measurement was LCP 6 545 ms. The largest paint was the featured image, an 818 KB JPEG that was not requested until the app had started. Three changes fixed it:

1. **Smaller featured image.** The bundled picture keeps its crop and subject at 1024 px wide and about 72 KB (was 1 344 px and 818 KB).
2. **Welcome in the main bundle.** The first visit lands on Welcome, so it no longer waits for lazy chunks.
3. **Today in the main bundle.** Returning households land on Today every day. This took the first Today median from 2 957 ms to 2 673 ms. The initial bundle is now 471 kB raw, inside the 500 kB budget.

A preload of the featured image helped Welcome, but it also made `/today` download 72 KB it never uses, so Today got slower. With Welcome in the main bundle the preload no longer helped Welcome either, so it was removed.

4. **Head start for Today's data.** The route guard's `GET /api/household` ran before the page asked for `GET /api/today`. The guard now starts Today's request beside the household check, and an interceptor hands that response to the page's own request once (`today-head-start.ts`). If the household check fails, the early response is never used. Today went from 2 673 ms to 2 445 ms.

## Known limits

- Single Lighthouse runs vary by about ±130 ms, which is why the median decides.
- Re-run the command after changes to the main bundle, fonts or the route guard. A regression of 100 ms is enough to fail Today.
- The command is not in the pull request workflow. Lighthouse needs a browser and about four minutes, so it runs on request.

## Today with 15 carousels, 16 December 2026

`node tools/vitals.mjs` now seeds 15 live carousels and stops if Today does not show them. Median of three runs on a Windows development machine:

| Today | LCP | CLS | TBT |
|---|---:|---:|---:|
| With 15 carousels | 3.46 s | 0 | 883 ms |
| With none, same machine | 3.19 s | 0.13 | 643 ms |

Those runs loaded the rows at once. The rows' code and request began before the heading was painted, so they counted against the largest paint. Today now loads them when the browser is idle. On the same machine that cut LCP from 3.43 s to 2.96 s (five runs each).

The development machine is too slow to judge the budget, so the change was measured once on a GitHub `ubuntu-latest` runner, five runs a page, with 15 carousels ([run 49857834076](https://github.com/QuinntyneBrown/oggio/actions/runs/49857834076)):

| Page | LCP | CLS | TBT | Verdict |
|---|---:|---:|---:|---|
| Today | 2.41 s | 0 | 155 ms | Within budget |
| Welcome | 2.40 s | 0 | 99 ms | Within budget |
| Sign in | 2.60 s | 0 | 102 ms | LCP over (L2-168) |
| Sign up | 2.60 s | 0 | 104 ms | LCP over (L2-168) |

L2-151 criterion 2 is met. The account pages belong to L2-168.
