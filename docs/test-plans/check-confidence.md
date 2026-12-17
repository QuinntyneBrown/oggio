# Check confidence

Open **Ahead** with [the sample week](../videos/14-check-confidence/README.md). Use **How sure?** from the weekly list and from the thirty-day calendar.

| Criterion | Expected result |
|---|---|
| [L2-043](../specs/L2.md#l2-043-confidence-meter-and-how-sure) 1 | The meter has three bars. Verified fills three, Likely fills two and Early look fills one. The same labels appear beside the bars in the week, selected date and explanation. |
| L2-043 2 | The dialog explains that picks firm up as the day approaches. It distinguishes a listing checked again today, a recent listing awaiting another check, and a more tentative early look. Escape and **Got it** both return focus to **How sure?** without changing the range. |
| L2-043 3 | At 320 px the dialog slides up from the bottom. At 768 px it is centred. |
| L2-043 4 | From 768 px the same words show in a panel, in both ranges. From 992 px it sits beside the days and the button goes away. |
| [L2-050](../specs/L2.md#l2-050-confidence-labels) 1–2 | A check 25 hours ago on day zero gives Verified. A check 30 hours ago on day two gives Likely. |
| L2-050 3–4 | On day six with a 30-hour-old check, two distinct source hosts give Likely and one gives Early look. On day two a check 48 hours ago still gives Likely, while 49 hours gives Early look. |
| [L2-053](../specs/L2.md#l2-053-day-label) 1–2 | The day follows its first ranked pick even when a second pick has stronger evidence. An empty day returns “No picks” and displays no meter. |

Run the [ranking and forecast tests](../../backend/tests/Oggio.Tests/ForecastTests.cs) and [browser checks](../../frontend/e2e/specs/forecast.spec.ts) from the repository root.

~~~sh
dotnet test backend/tests/Oggio.Tests --filter FullyQualifiedName~ForecastTests
cd frontend
npm run build
npm run e2e -- forecast.spec.ts
~~~
