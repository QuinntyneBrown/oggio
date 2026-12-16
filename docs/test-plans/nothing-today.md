# Nothing today

Use this walkthrough to check all three [L2-035 criteria](../specs/L2.md#l2-035-nothing-today). The [journey guide](../videos/05-nothing-today/README.md) shows the Ottawa example and links to the [quiet-day screen](../mocks/pages/today/empty.html).

## Run the checks

From the repository root, use the [local prerequisites](../../README.md#local-use) and run `./ci full`. The API tests use a fixed clock, controlled listings and the production travel calculation. The browser tests use the compiled app with intercepted HTTP responses.

To inspect the journey after the build, run these commands from `frontend`. Add `--debug` to the first command to step through the interactions.

```sh
npm run e2e -- nothing-today
TODAY_REVIEW=1 npm run e2e -- today-visual -g 'empty-'
```

The [visual checks](../../frontend/e2e/specs/today-visual.spec.ts) compare the full page with the mock at 20 viewport sizes in each theme and run axe at 360 and 1280 pixels.

## Check the count and message

1. In the [API tests](../../backend/tests/Oggio.Tests/NothingTodayTests.cs), a five-year-old rules out three nearby Saturday sessions. One starts at 23:59 in Ottawa. A duplicate with different casing and spacing counts once. A fourth session takes 26 minutes to reach. A session at midnight belongs to Sunday.
2. Change only the one-way limit. For walking and driving, expect **3** listings at 25 minutes, **4** at 30 and **2** at 20. Today and the first forecast day should agree, with no picks. Households that kept the old “90+ minutes” setting should see the 120-minute limit the scheduler applies, even though the slider stops at 60.
3. In the [browser walkthrough](../../frontend/e2e/specs/nothing-today.spec.ts), check the heading “Nothing worth going out for today.” The message reports 14 listings within a 25-minute drive, mentions Leo, Ada and Ada’s Ballet, and ends “A slow day at home is a fine plan, Maya.”

## Follow tomorrow’s pick

From Ahead, return to Today. Focus should land on the heading. Press Tab once. The single link should announce “Tomorrow looks good”, “Sunday songs and stories” and “Why it fits” followed by the complete reason about Luca, the nine-minute drive and Mass. Press Enter, check Sunday in Ahead, then select **Next 30 days** and open Sunday. Check that the title and reason match.

The [Today component tests](../../frontend/projects/today/src/lib/today/today.spec.ts) check the first pick across New Year and omit the preview when tomorrow is empty or missing, even with a later pick. A failed forecast leaves the daily answer visible.

## Check zero and retry

With no listings on any date, expect “We checked 0 listings within a 20-minute walk. A slow day at home is a fine plan, Noor.” Only the saved household name and travel limit appear alongside the count. There is no preview.

While Today is pending, check for placeholders. A failed request or missing count should offer **Try again**. Retry in place, check that placeholders return and wait for the actual count before drawing a conclusion about today.
