# Month ahead

After setup, open **Ahead** and choose **Next 30 days**. The [walkthrough](../videos/19-month-ahead/README.md) uses Saturday 13 June through Sunday 12 July in 2026. The [desktop month](../assets/month-ahead.png) shows the chosen day beside the grid.

| [L2-042](../specs/L2.md#l2-042-next-30-days-calendar) | Check |
|---|---|
| 1 | The introduction reads “An early look. Most of these will change as organisers publish and confirm.” The weekday headings start on Monday: one letter each on a phone, Mon to Sun on wider screens. June 13 falls under Saturday, with five empty spaces before it. Count 30 dates, including quiet days, across the month boundary. |
| 2 | Use Tab to read the full weekday, date, confidence and event of each button. A quiet day announces “No picks”. From 1200 px each day also shows its event. Three dots mean Verified, two Likely and one Early look, as in the key. The selected button reports its pressed state. |
| 3 | Open Friday 19 June. Check the title, meter, reason and source, then the day’s second pick and Browse outings on this day. Open Monday 15 June with Enter. Its card says “Nothing yet — we'll keep looking.” Press Space on Sunday 12 July. The date, pick and confidence change without another forecast request. The card sits beside the grid from 992 px and below it on smaller screens. |
| 4 | The key shows Verified, Likely and Early look in both themes. Check that the grid fits at 320 px. |

Switch back to **Next 7 days**, then return to the calendar. Today should be selected again. In the [Angular tests](../../frontend/projects/forecast/src/lib/forecast/forecast.spec.ts), a delayed week response cannot replace the calendar and a failed monthly request retries the thirty-day range.

From `frontend`, run the [calendar checks](../../frontend/e2e/specs/forecast.spec.ts) and verify the [plan tag](../../frontend/e2e/specs/reasons.spec.ts) and [tomorrow link](../../frontend/e2e/specs/nothing-today.spec.ts).

~~~sh
npm run ng -- test forecast --watch=false
npm run build
npm run e2e -- forecast.spec.ts reasons.spec.ts nothing-today.spec.ts
~~~
