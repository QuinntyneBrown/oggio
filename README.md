# Oggio

One or two family outings, chosen for today. The browser never searches event sites. A scheduled process reads approved public calendars, and the API ranks stored facts in the household’s time zone.

Explore the [journey films](docs/videos/index.html) locally or browse the [scripts, slide decks and implementation guides](docs/videos/README.md). Each guide links the relevant screens, design components and acceptance checks.

## Local use

Use Node 24, npm 11 and the .NET 10 SDK specified in `global.json`. An SDK in the ignored `.dotnet` directory also works. Run the complete set of local CI checks from the root.

```sh
./ci
```

The command restores locked packages, builds the backend, runs xUnit, installs the web workspace and Chromium, builds Angular once, lints, type-checks the mocks, runs Vitest and serves the compiled app to Playwright. Local browser jobs share one install. Each printed time is elapsed from the start and includes dependencies. The GitHub runner, caches and artifact transfer can change these timings. Find coverage under `backend/tests/Oggio.Tests/TestResults` and `frontend/coverage/oggio`.

Start the API and Angular development server in separate terminals.

```sh
dotnet run --project backend/src/Oggio.Api
```

```sh
cd frontend
npm start
```

Open [localhost](http://localhost:4200). The development proxy keeps the cookie first-party. Use localhost on the same browser for resume. The API exposes [health](http://localhost:5080/health) and [development OpenAPI](http://localhost:5080/openapi/v1.json). Development runs EF migrations on startup. It uses `oggio.db` in the OS local application data folder. Set `LocalDatabase` to the same absolute path in both processes to override it.

To explore **sample** picks, start the API with `Samples=true dotnet run --project backend/src/Oggio.Api`, choose Toronto and try a morning or early afternoon in Toronto time. Samples have no live event page and are explicitly marked. Without this development switch, an empty database gives an empty day.

## Reviewing Today

Follow the [See today's picks manual test plan](docs/test-plans/see-todays-picks.md) to check the cards, retry a failed request and verify which outings qualify.

After setup, open **Today** to see up to two outings for the household’s local date. Open **Ahead** for the [weekly forecast](docs/test-plans/week-ahead.md) and use **How sure?** to interpret each confidence meter. The [Picks adjust walkthrough](docs/test-plans/picks-adjust.md) shows how changing a weekly plan’s location affects Today and Ahead. From tablet widths, **Coming up** previews the next four dates.

On a quiet day, Today shows how many listings were within the household’s walking or driving limit. The [Nothing today walkthrough](docs/test-plans/nothing-today.md) covers the count, tomorrow’s optional link to Ahead and what happens if either request fails.

The standard Playwright run compares each [Today screen](docs/mocks/pages/today/default.html) and [message](docs/mocks/notifications/today-toast/success.html) at phone and desktop sizes. After `./ci`, run the expanded review from the project root to capture 20 viewport sizes in both themes.

```sh
cd frontend
TODAY_REVIEW=1 npm run e2e -- today-visual
```

The [visual tests](frontend/e2e/specs/today-visual.spec.ts) render the production build and the original HTML with the same bundled Fredoka and DM Sans fonts. They hide the mock viewer controls, use [fixed household and listing data](frontend/e2e/fixtures/today.ts) and simulate the optional local model. Each full-page PNG must match exactly. The expanded review saves both images under `docs/mocks/.cache/today-review/` and runs axe at 360 and 1280 pixels in both themes. Rebuild with `./ci build` from the root after app changes.

## Changing an answer

Open **Household** and select a row. **Continue** saves the answer and returns to the summary. **Back** leaves the answer unchanged. To remove a faith preference, select **Skip this question**.

Use **You → Who’s at home?** to add or remove people. The **Partner** and **Children** questions link to ages and interests under **Other answers**. **Getting about → Travel limit** opens the slider. New household members need their details filled in before picks resume. The next **Today** or **Ahead** request uses the saved changes.

The [Change an answer test plan](docs/test-plans/change-an-answer.md) covers keyboard navigation, edits, interrupted setup and changes to recommendations.

## Public calendars

```sh
dotnet run --project backend/src/Oggio.Discovery -- --list
dotnet run --project backend/src/Oggio.Discovery
```

The first command checks the registry without accessing sites or storage. The second processes due feeds once. A first sighting can appear in a forecast. A match on a later fetch is necessary for Today. The registry covers all-ages swim and skate sessions at 119 mapped Toronto facilities and selected Ottawa Public Library storytimes. [Sources and attribution](docs/sources.md) explains the supported formats, current coverage and exclusions.

## Privacy and operations

Use **Household → Your data → Delete everything** to remove the server row, cookie and current tab’s drafts. During setup, **Privacy** is in the header. Clearing the cookie alone loses access to the household. There is no sign-in or recovery. A browser with the cookie can see and edit the household. No profile details go to the event publisher. Today’s optional rephrasing uses the [browser Prompt API](https://developer.chrome.com/docs/ai/get-started) on demand with an already installed model.

See [decisions](docs/decisions.md) and [deployment](docs/deployment.md). No provisioning or publishing runs in CI.
