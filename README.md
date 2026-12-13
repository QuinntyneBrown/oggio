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

## Public calendars

```sh
dotnet run --project backend/src/Oggio.Discovery -- --list
dotnet run --project backend/src/Oggio.Discovery
```

The first command checks the registry without accessing sites or storage. The second processes due feeds once. A first sighting can appear in a forecast. A match on a later fetch is necessary for Today. The registry covers all-ages swim and skate sessions at 119 mapped Toronto facilities and selected Ottawa Public Library storytimes. [Sources and attribution](docs/sources.md) explains the supported formats, current coverage and exclusions.

## Privacy and operations

Use **Privacy → Delete everything** to remove the server row, cookie and current tab’s drafts. Clearing the cookie alone loses access to the household. There is no sign-in or recovery. A browser with the cookie can see and edit the household. No profile details go to the event publisher. Today’s optional rephrasing uses the [browser Prompt API](https://developer.chrome.com/docs/ai/get-started) on demand with an already installed model.

See [decisions](docs/decisions.md) and [deployment](docs/deployment.md). No provisioning or publishing runs in CI.
