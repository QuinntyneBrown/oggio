# Today carousels

The [browser checks](../../frontend/e2e/specs/today-carousels.spec.ts) use
[fictional rows](../../frontend/e2e/fixtures/carousels.ts). Run them from
`frontend` with `npx playwright test today-carousels` after `npm run build`.

| Requirement | Check |
|---|---|
| L2-135 | The section follows the picks with its count, rows in the team’s order, the end line and Ahead link. No section shows on a quiet day or when nothing qualifies. |
| L2-136 | Card and image sizes at 390 px and 1060 px, edges and snapping, scroll buttons, keyboard order, reduced motion, and 15 rows at 320 px, 200% zoom and 1440 px in all three appearances with axe. |
| L2-137 | Time, travel, price, **Free**, score or **New**, weekday for another day, image fallback, one link with its full name, and one source credit. |
| L2-139 | Three placeholders, failure with **Try again**, picks that stay in place, one announcement and nothing while Today loads or fails. |

The [household read](../../backend/tests/Oggio.Tests/AdminCarouselPublishTests.cs)
checks which events a family receives. A quiet run with real listings and a
screen reader has not been done by hand.
