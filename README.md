<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/assets/oggio-dark.png">
    <img src="docs/assets/oggio.png" width="224" alt="Oggio">
  </picture>
</h1>

<p align="center"><strong>One or two family outings that fit your day.</strong></p>

<p align="center">
  <a href="#local-use">Quickstart</a> ·
  <a href="#documentation">Docs</a> ·
  <a href="CONTRIBUTING.md">Contribute</a> ·
  <a href="SUPPORT.md">Support</a> ·
  <a href="LICENSE">MIT</a>
</p>

Oggio is a web app that helps families decide what to do today. It checks
children’s ages, interests, travel time and weekly plans before suggesting
an outing. Each pick explains why it fits. Live picks link to the original listing.

<picture>
  <source media="(prefers-color-scheme: dark)" srcset="docs/assets/today-dark.png">
  <img src="docs/assets/today.png" alt="Oggio’s Today screen showing a library storytime after ballet, a second outing and the next four days">
</picture>

## Local use

Install [Node.js 24](https://nodejs.org/) with npm 11 and the
[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) specified in
[global.json](global.json). The local app uses SQLite and reads public event listings.
You do not need an Azure account.

Clone the repository once if you haven't already.

```sh
git clone https://github.com/QuinntyneBrown/oggio.git
cd oggio
```

Run the start command for your platform from the repository root.

| Platform | Start or restart | Stop |
| --- | --- | --- |
| Windows PowerShell or Command Prompt | `.\start.cmd` | `.\stop.cmd` |
| macOS or Linux | `./start` | `./stop` |

The launcher installs missing frontend dependencies, builds the API, starts
both servers and the discovery job, then opens Oggio in a dedicated Chrome
window. The job checks for updates at startup and every two hours while
the app runs. If Chrome is missing, Playwright installs Chromium. The
first run can take a few minutes.

Run the same command again to replace this checkout’s previous servers and browser.
The launcher prefers ports 4200 and 5080, automatically selects free ports
when needed and prints the addresses. Use the window it opens to keep your
household in the same browser profile across runs.

Run the stop command from the same directory to close the dedicated browser,
both servers and the discovery job. Other checkouts, browser profiles and
unrelated services stay open. Logs and the development browser profile live
in the ignored `.oggio/` directory.
See [manual setup](SUPPORT.md#manual-setup) to run the services separately.

### Set up your household

Choose **Find events**. Oggio saves each answer as you continue. When you
return in the same browser, **Carry on** opens the saved question.
**Start over** deletes the unfinished household. After setup, use
**Household** to [change an answer](docs/test-plans/change-an-answer.md)
and **Plans** to [manage weekly plans](docs/test-plans/weekly-plans.md).
To add or remove people, open **Household → You → Who's at home?**

### Find outings

- **On Welcome**, everyone sees the same featured event until an editor changes it
  in [Oggio Admin](docs/admin.md). The original pick is Charlie Brown Christmas.
  The [admin mocks](docs/mocks/index.html) work offline. To run the separate Angular
  app with the local API, use `npm run start:admin` in `frontend` and open
  `http://localhost:4201`. See [production setup](docs/deployment.md#admin-site)
  for Google sign-in and the `admin.oggio.ca` domain.
- **Without setup**, choose **Browse public events** or visit `/explore`.
  Choose an area and press **Find events**. Every upcoming event stored for
  that area appears on the page, ready to search, however far ahead it is.
- **With a household**, open **Ahead**. Choose **Browse outings** to
  search all the events that fit your schedule over 7 or 30 days. Try
  `free this weekend except swimming`, `music or theatre` or
  `one thing each day`. If nothing fits, **Find events** opens the public
  search. Those events have no household checks.
- Ordinary search works without AI. **Ask on-device AI** can refine a
  search with a compatible model already installed in the browser.
  Every result still comes from a listing. Empty days stay empty.

See the [discovery guide](docs/discovery.md) for search examples and coverage limits.

## How it works

- **Today** shows up to two outings you can still reach. If none fit, it
  shows how many listings were within your travel limit.
- **Ahead** shows the top pick for each day in the
  [weekly forecast](docs/test-plans/week-ahead.md). Choose **Next 30 days**
  to [explore the calendar](docs/test-plans/month-ahead.md) or **How sure?**
  to read about [forecast confidence](docs/test-plans/check-confidence.md).
- **Plans** reserves time for weekly commitments and the trip there and back.
  **Household** lets you change answers and see how the next set of picks changes.

The Angular app asks the ASP.NET Core API for recommendations. A separate
[discovery job](backend/src/Oggio.Discovery) reads approved sources. The
API [ranks stored listings](backend/src/Oggio.Domain/Ranking.cs) in the
household’s time zone. Browsing recommendations sends no household details
to event publishers.

### Event sources

Coverage includes Toronto recreation, GTA music and community events,
Ottawa events, performing arts at mapped Canadian venues and library
programs in Toronto, Ottawa, Ajax, Brampton, Cambridge, Hamilton, Middlesex
County, Oakville and Waterloo. Some library subscriptions cover only their
next 500 sessions. Explore lists each area that has upcoming events. See
[event sources and attribution](docs/sources.md) for limits and licences.

The launcher checks for updates automatically. To ingest events without
restarting Oggio, run `./ingest` from the repository root. On Windows, use
`.\ingest.cmd` in PowerShell or Command Prompt. It runs the discovery job
once against the local database and skips feeds that are not due yet. The
running API reads the new listings.

```sh
./ingest                          # fetch every due source
./ingest --list                   # show the configured sources
./ingest --health                 # inspect stored health without fetching
./ingest --region Toronto         # only one region
./ingest --region "Greater Toronto"        # refresh local arena and concert listings
./ingest --lineup Mississauga              # read 14 days of sports and music
./ingest --lineup Mississauga --ages "7,11" --interests "Books,Science" --days 30 --prefer Sunday --travel 45
./ingest --region "Greater Toronto" --watch   # check again every two hours
```

`./ingest` passes these options to
`dotnet run --project backend/src/Oggio.Discovery`, which you can also run
directly. In development with SQLite, the default `--lineup` preset reads saved listings for
an adult aged 25–45 using a city or postal area. It shows games, tours and
headliners first, with Saturdays first in each section. Drive estimates are
capped at two hours. Prices do not affect the order. See
[sports and music coverage](docs/sources.md#sports-and-music) for details.

Add a preference to search across categories, ranked by fit within each
day. Use `--ages` for the group, `--interests` for a comma-separated list
or `all`, `--prefer` for preferred weekdays and `--days` for 1–30 days.
`--mode walk` defaults to 20 minutes and `--mode drive` to 120 minutes.
`--travel` accepts 1–240 minutes each way. Omitted ages and days use the
[preset](backend/src/Oggio.Infrastructure/catalog.json). The command reads
local data without saving a household. Your shell may retain arguments.

Check [source health](docs/sources.md#monitoring-coverage) with
`./ingest --health --region "Greater Toronto"`. A nonzero status flags
sources for review, including quiet ones outside their season.

A new listing can appear in Ahead after the first fetch. Today requires a
matching recheck on the household’s current local date. An empty database
produces no live picks.

## Operator transfers

`og` copies events between a local Oggio database and production. Install it with `./install-og.ps1` on Windows or `./install-og.sh` on macOS. `og --help` lists the commands, flags and exit codes.

```sh
og events export --local --output events.json
og events validate --input events.json
og events import --local --input events.json --dry-run
```

Production needs your own Microsoft Entra sign-in and a transfer role, and an import there needs `--confirm`. See [operator event transfers](docs/deployment.md#operator-event-transfers) for the setup and the [CLI designs](docs/detailed-designs/cli/README.md) for the behaviour.

`og events images` gives events pictures: from a file, from the picture the event's own listing publishes, or generated with Nano Banana (Google's Gemini image model). Pictures pass the same checks as an upload in Oggio Admin's Event Images and show there with where they came from. Generating needs a Gemini API key from [Google AI Studio](https://aistudio.google.com) in `GEMINI_API_KEY`. A dry run shows what a generation would cost without calling the model.

```sh
og events images set --local --event <id> --file poster.jpg --alt "Children at a winter market"
og events images fetch --local --missing-only --limit 50 --dry-run
og events images generate --production --missing-only --limit 20 --dry-run
```

In production, changing pictures needs the `oggio_image_writer` role and `--confirm`. See [Add pictures to events](docs/detailed-designs/cli/attach-event-images/README.md).

`og collections hero generate` makes a collection's hero with Nano Banana Pro from its name, tagline and description, checks it like an uploaded hero (at least 2400 × 1000 px) and saves it to the collection's draft with alt text. Families see it once the collection is published in Oggio Admin. A dry run shows the prompt and the cost (about US$0.13) without calling the model.

```sh
og collections hero generate --production --collection winter-weekends --dry-run
og collections hero generate --production --collection winter-weekends --keep-in-view bottom --confirm
```

In production, it needs the `oggio_collection_writer` role and `--confirm`. See [Generate a collection's hero](docs/detailed-designs/cli/generate-collection-hero/README.md).

## Privacy

A browser cookie gives access to the household without a sign-in. Anyone
using that browser profile can view or change the answers. Clearing the
cookie loses access and leaves the saved household on the server.

To erase it, choose **Household → Your data → Delete everything**, or open
**Privacy** during setup. Read [how Oggio handles household data](PRIVACY.md)
for details about storage, deletion, who receives information and on-device AI.

## Documentation

| Topic | Resources |
| --- | --- |
| Discovery | [Search and hosting](docs/discovery.md) · [Sources](docs/sources.md) · [Walkthrough](docs/test-plans/discovery.md) |
| Product | [User journeys and progress](docs/journeys.md) · [Requirements](docs/specs/L2.md) |
| Design | [Design system](docs/design-system/README.md) · [Screen mockups](docs/mocks/README.md) · [Accessibility](ACCESSIBILITY.md) |
| Engineering | [Architecture decisions](docs/decisions.md) · [Detailed designs](docs/detailed-designs/README.md) · [Azure deployment](docs/deployment.md) |
| Walkthroughs | [Scripts and slide decks](docs/videos/README.md) · [Build the journey films locally](tools/videos/README.md) |

### Testing household setup

After `./ci full`, run the [setup walkthrough](docs/test-plans/household-setup.md)
against the built Angular app and local API with a fresh SQLite database.

```sh
cd frontend
npx playwright test -c e2e/live.config.ts
```

### Reviewing Today

Follow [See today’s picks](docs/test-plans/see-todays-picks.md) to check
a recommendation, its source and retry behaviour. The
[expanded visual review](CONTRIBUTING.md#reviewing-today) compares the
app with the mockups at 20 viewport sizes in both themes.

## Contributing

We welcome bug reports, documentation fixes and code changes. Run `./ci`
from the repository root to build and test the project. See the
[contributing guide](CONTRIBUTING.md) for development and testing instructions
and the [code of conduct](CODE_OF_CONDUCT.md) for community expectations.

For help, see [Support](SUPPORT.md). Please [report security concerns privately](SECURITY.md).

## License

Oggio is available under the [MIT License](LICENSE).
[Third-party notices](THIRD_PARTY_NOTICES.md) cover bundled materials and data sources.
