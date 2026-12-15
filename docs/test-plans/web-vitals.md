# Mobile web vitals

`node tools/vitals.mjs` measures the production Welcome and Today pages against [L2-099](../specs/L2.md#l2-099-web-vitals). It publishes the API with the production Angular build, as the Dockerfile does, so the SDK serves Brotli and gzip assets. It seeds a fresh SQLite store, starts the host on a local port and runs Lighthouse three times on each page. The budgets apply to the median of each metric.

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

## Result, 15 December 2026

| Page | LCP runs | LCP median | CLS | TBT | Verdict |
|---|---|---|---|---|---|
| Welcome | 2 300, 2 383, 2 415 ms | **2 383 ms** | 0 | 146 ms | Within budget |
| Today | 2 482, 2 682, 2 673 ms | **2 673 ms** | 0 | 162 ms | **LCP over budget by 173 ms** |

### What changed

The first Welcome measurement was LCP 6 545 ms. The largest paint was the featured image, an 818 KB JPEG that was not requested until the app had started. Three changes fixed it:

1. **Smaller featured image.** The bundled picture keeps its crop and subject at 1024 px wide and about 72 KB (was 1 344 px and 818 KB).
2. **Welcome in the main bundle.** The first visit lands on Welcome, so it no longer waits for lazy chunks.
3. **Today in the main bundle.** Returning households land on Today every day. This took the first Today median from 2 957 ms to 2 673 ms. The initial bundle is now 471 kB raw, inside the 500 kB budget.

A preload of the featured image helped Welcome, but it also made `/today` download 72 KB it never uses, so Today got slower. With Welcome in the main bundle the preload no longer helped Welcome either, so it was removed.

### Why Today is still over

The critical path is the main bundle (112 kB transfer, about 0.6 s at the simulated speed), then `GET /api/household` for the route guard, then `GET /api/today`, then the render. The two API calls run one after the other. Starting `/api/today` in parallel with the household check is the next change. It touches the route guard and the Today data flow, so it is a separate piece of work. `appearance.js` and the stylesheet block rendering by design (the theme must apply before the first paint, L2-109).

## Known limits

- Single Lighthouse runs vary by about ±130 ms, which is why the median decides.
- L2-099 stays **Partial**: Welcome meets the budgets and Today does not yet.
- The command is not in the pull request workflow. Lighthouse needs a browser and about four minutes, so it runs on request until Today passes.
