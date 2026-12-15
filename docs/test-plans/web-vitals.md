# Mobile web vitals

`node tools/vitals.mjs` measures the production Welcome page against [L2-099](../specs/L2.md#l2-099-web-vitals). It publishes the API with the production Angular build, as the Dockerfile does, so the SDK serves Brotli and gzip assets. It starts that host on a local port and runs Lighthouse three times. The budgets apply to the median of each metric.

| Metric | Budget |
|---|---|
| Largest contentful paint (LCP) | 2.5 s or less |
| Cumulative layout shift (CLS) | 0.1 or less |
| Total blocking time (TBT) | 200 ms or less |

A missing metric, a Lighthouse runtime error or an over-budget median fails the command. A run that lacks a metric counts as missing, so the other runs cannot hide it.

## Settings

- Lighthouse 13.8.0, pinned in `tools/vitals.mjs` and fetched with `npx`. Nothing is added to the app's lockfiles.
- Chrome from the Playwright install, headless.
- Mobile form factor with Lighthouse's default simulated throttling: 150 ms round trip, 1 638 kbps and a 4× CPU slowdown.
- Route `/` of a clean browser. No cookie, so Welcome shows the bundled public pick and its featured image. The page makes no real family data request.
- `VITALS_RUNS` changes the run count. `--save <file>` keeps the raw reports. `--report <file>` checks an existing report.

## Result, 15 December 2026

| Metric | Run 1 | Run 2 | Run 3 | Median | Budget |
|---|---|---|---|---|---|
| LCP | 2 310 ms | 2 360 ms | 2 368 ms | **2 360 ms** | 2 500 ms |
| CLS | 0 | 0 | 0 | **0** | 0.1 |
| TBT | | | | **77 ms** | 200 ms |

The first measurement was LCP 6 545 ms. The largest paint was the featured image, an 818 KB JPEG that was not requested until the app had started and loaded the Welcome chunk. Three changes fixed it:

1. **Smaller featured image.** The bundled picture keeps its crop and subject at 1024 px wide and about 72 KB (was 1 344 px and 818 KB).
2. **Preload.** `index.html` fetches the bundled image with the page, at high priority.
3. **Welcome in the main bundle.** The first visit lands on Welcome, so it no longer waits for two more round trips. The initial bundle grew by about 26 kB raw, well inside the 500 kB budget.

The sticky action and the featured image remain on the page. The 51 Welcome browser tests, including the 320 px and 200% zoom checks, pass.

## Known limits

- Single Lighthouse runs vary by about ±130 ms, which is why the median decides. The margin to the LCP budget is about 140 ms.
- Today is measured separately in [#179](https://github.com/QuinntyneBrown/oggio/issues/179), because it needs a populated household with deterministic picks. L2-099 stays open until that passes.
- The command is not in the pull request workflow. Lighthouse needs a browser and about two minutes, so it runs on request until the measurement is trusted as a gate.
