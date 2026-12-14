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
| [L2-041](../specs/L2.md#l2-041-next-7-days) 1 | Coming up opens on Next 7 days. The arrow keys switch ranges. Tab reaches How sure? |
| L2-041 2 | Today through Friday show the first pick and venue where available. After Ballet, After Mass and After Swimming use the pick’s plan title. |
| L2-041 3 | A day at home shows Nothing fits yet without a meter. An entirely quiet week still shows all seven dates. |
| [L2-043](../specs/L2.md#l2-043-confidence-meter-and-how-sure) 1 | Verified, Likely and Early look have three, two and one filled bars respectively. |
| L2-043 2 | How sure? opens the introduction and all three explanations. Escape and Got it return focus. |
| L2-043 3 | The sheet slides up at 320 px and centres at 768 and 1280 px. |

The [Angular test](../../frontend/projects/forecast/src/lib/forecast/forecast.spec.ts) switches ranges while loading, simulates a failed request and retries the active range.
