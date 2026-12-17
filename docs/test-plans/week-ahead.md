# Week ahead

Open **Ahead** after setup. The [walkthrough](../videos/06-week-ahead/README.md) follows a Saturday through Friday in Ottawa. The weekly list shows one recommendation per day. Use **Next 30 days** to inspect additional picks.

Compare the [desktop week in dark mode](../assets/week-ahead-dark.png) with the phone list. Today spans the first row on larger screens. The other six days fill two or three columns, in date order. A day with other available outings still has a link to browse them.

## Run the checks

From the repository root, run the HTTP and ranking tests.

~~~sh
dotnet test backend/tests/Oggio.Tests -c Release -m:1
~~~

From the frontend directory, run the range and retry test, build the app, then run the Chromium checks.

~~~sh
npm run ng -- test forecast --watch=false
npm run build
npm run e2e -- forecast.spec.ts
~~~

The [API tests](../../backend/tests/Oggio.Tests/ForecastTests.cs) use a fixed clock. The [household test](../../backend/tests/Oggio.Tests/FamilyDayTests.cs) saves a plan through HTTP. The [browser tests](../../frontend/e2e/specs/forecast.spec.ts) supply a repeatable week with two candidates on each populated day.

| Criterion | Expected result |
|---|---|
| [L2-040](../specs/L2.md#l2-040-forecast-api) 1 | Seven and thirty return every consecutive local date, including empty days. |
| L2-040 2 | Fourteen, zero, an empty value and a missing parameter return HTTP 400 with “Choose 7 or 30 days.” |
| L2-040 3 | At 23:30 in Vancouver on March 8, 2025, the list starts on March 8 and continues across the clock change. |
| [L2-041](../specs/L2.md#l2-041-next-7-days) 1 | Coming up opens on Next 7 days. The arrow keys switch ranges. Below 992 px Tab then reaches How sure? |
| L2-041 2 | Today through Friday show the first pick and venue where available. After Ballet, After Mass and After Swimming use the pick’s plan title. |
| L2-041 3 | A day at home shows Nothing fits yet without a meter. An entirely quiet week still shows all seven dates. View outings opens the search on that date, and Back to forecast returns to the same button. |
| L2-041 5 | Today reads “Plus Splash morning at 11:00 AM”. The other days say why their pick fits, without the plan. |
| L2-041 6 | While the forecast loads, seven blank cards hold the place of the days. |
| [L2-043](../specs/L2.md#l2-043-confidence-meter-and-how-sure) 1 | Verified, Likely and Early look have three, two and one filled bars respectively. |
| L2-043 2 | How sure? opens the introduction and all three explanations. Escape and Got it return focus. |
| L2-043 3 | The sheet slides up at 320 px and centres at 768 px. |
| L2-043 4 | The How sure? panel follows the days at 768 px and sits beside them at 1024 px, where the button goes away. A phone has the button only. |

The [Angular test](../../frontend/projects/forecast/src/lib/forecast/forecast.spec.ts) switches ranges while loading, simulates a failed request and retries the active range.

## Small screens and zoom

Covers L2-080, L2-085 and L2-086 for the week, the [month](month-ahead.md) and **How sure?** Each state passed on 15 December 2026 at 320 × 640 and 640 × 400 px, in Light, Auto-dark and Dark. The second size is a 1280 × 800 window at 200%.

| View | States |
|---|---|
| Next 7 days | Loading, failed, a full week with a long title, a quiet week |
| Next 30 days | Every date, the key, a chosen day at each confidence, a chosen day with no picks |
| How sure? | Opened from the week and from the month |

[ahead-reflow.spec.ts](../../frontend/e2e/specs/ahead-reflow.spec.ts) checks each state. The page does not scroll sideways and no text is cut off. Every control takes focus and then shows in full with nothing over it. Picks, confidence labels and explanations can be scrolled clear of the tabs. Axe finds no violations. At 640 × 400 px the explanations are taller than the dialog, so the test also scrolls them by keyboard.

**Real zoom:** on 15 December 2026 all three views were opened in a visible Chromium 160 window 1280 px wide, with the browser's zoom set to 200%. The page measured 633 px wide. Every control was fully in view when focused, in light and dark. A script drove the browser. The dark screens were then checked by eye from pictures.
