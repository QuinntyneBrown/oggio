# Today carousels

The [browser checks](../../frontend/e2e/specs/today-carousels.spec.ts) use
[fictional rows](../../frontend/e2e/fixtures/carousels.ts). Run them from
`frontend` with `npx playwright test today-carousel` after `npm run build`.

| Requirement | Check |
|---|---|
| L2-135 | The section follows the picks with its count, rows in the team’s order, the end line and Ahead link. No section shows on a quiet day or when nothing qualifies. |
| L2-136 | Card and image sizes at 390 px and 1060 px, edges and snapping, scroll buttons, keyboard order, reduced motion, and 15 rows at 320 px, 200% zoom and 1440 px in all three appearances with axe. |
| L2-137 | Time, travel, price, **Free**, score or **New**, weekday for another day, image fallback, one link with its full name, and one source credit. |
| L2-139 | Three placeholders, failure with **Try again**, picks that stay in place, one announcement and nothing while Today loads or fails. |
| L2-138 | The [page checks](../../frontend/e2e/specs/today-carousel-page.spec.ts) follow both links, load, fail, retry, show a gone row, guard a browser with no household, fill 2 to 5 columns and return to the same scroll position and link by the back link and the browser. |
| L2-246 | The [API checks](../../backend/tests/Oggio.Tests/AdminCarouselPublishTests.cs) freeze a Friday, Saturday, Sunday and Monday, drop early looks, cap the row at ten cards and leave the Today total and forecast unchanged. The page checks cover its heading line and gone state. |
| L2-244, L2-245 | The [API checks](../../backend/tests/Oggio.Tests/PersonalCarouselTests.cs) save events and sitter dates through the household endpoint and check the chosen save, the 14-day window, the 17:00 and age 16 limits, private responses and another household. |
| L2-140–L2-142 | [Rule checks](../../backend/tests/Oggio.Tests/CarouselRuleTests.cs) cover each rule and signal. The [family read checks](../../backend/tests/Oggio.Tests/PersonalCarouselTests.cs) compare two calls, cap 15 rows, check the public fields, refuse an unfinished household and search the logs for names and interests. |

The [household read](../../backend/tests/Oggio.Tests/AdminCarouselPublishTests.cs)
checks which events a family receives. A quiet run with real listings and a
screen reader has not been done by hand.
