# Design parity

How the Magic Patterns design, the [HTML mocks](mocks/README.md) and the app compare, screen by screen. Each change adds a row to the log. When they differ, the order of authority is in the [mocks README](mocks/README.md): requirements first, then the design.

## How a screen is compared

1. Open the design at 390, 768, 1024 and 1440 pixels. The [Responsive layouts](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=a5CsAXZxfzsdL9DxWJGmQv) canvas shows most screens at those sizes.
2. Open the mock and the built app at the same sizes, in both themes.
3. Compare what is on the page, then columns, spacing, type and controls.
4. Fix the mock and the app together, and add a browser test for the layout.

The design's grid is 4 columns on a phone, 8 from 768 pixels and 12 from 992, with 16, 24 and 32 pixel gutters. From 992 pixels the main region takes 8 columns and the side region 4.

## Kept different on purpose

| Design | Oggio | Why |
|---|---|---|
| A sidebar from 768 pixels | Tabs across the top | The later *Today* design replaced it (L2-236 to L2-243) |
| Film: "Near" filled in with the home area | Empty, and optional | Private location is never prefilled (L2-279) |
| Film: a list of cinemas nearby | Left out | Oggio has no cinema data and makes no claim about one |
| Film: streaming services | Left out | Streaming is outside L1-031 |
| British places, dates and certificates | Canadian ones | Oggio serves families in Canada |

## Still to match

| Screen | Gap | Needs |
|---|---|---|
| Film | The wide picture above the title | A backdrop image in the film catalogue |
| Film | The star rating beside the genres | The TMDB score in the film catalogue |

## Log

| # | Date | Screens | What changed |
|---|---|---|---|
| 1 | 17 December 2026 | Film, Coming to theatres, film rows on Today | Film was one narrow column. It now has the design's bar (Today, Not interested, Share), a large poster beside the title, the certificate in a box, and "Where to watch" as a panel: beside the film from 992 pixels and below it on smaller screens. "Find showtimes" uses the accent colour. Coming to theatres has no screen in the design, so it uses the design's film row in one, two or three columns. It had lost the app's tabs and has them back. |
