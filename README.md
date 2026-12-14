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
  <img src="docs/videos/assets/wide-today.png" alt="Oggio’s Today screen showing a library storytime after ballet, a second outing and the next four days">
</picture>

## Local use

Install [Node.js 24](https://nodejs.org/) with npm 11 and the
[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) specified in
[global.json](global.json). The local app uses SQLite. You can try it with
sample listings without an Azure account or access to event feeds.

Clone the repository once if you haven't already.

```sh
git clone https://github.com/QuinntyneBrown/oggio.git
cd oggio
```

On macOS or Linux, start Oggio from the repository root.

```sh
./start
```

It installs missing frontend dependencies, builds the API, starts both
servers and opens Oggio in a dedicated Chrome window. If Chrome is missing,
Playwright installs Chromium. The first run can take a few minutes.

Run `./start` again to replace this checkout’s previous servers and browser.
The launcher prefers ports 4200 and 5080, automatically selects free ports
when needed and prints the addresses. Use the window it opens to keep your
household in the same browser profile across runs.

To close the dedicated browser and stop both servers, run the following
from the same directory.

```sh
./stop
```

Other browser profiles and unrelated services stay open. Logs and the
development browser profile live in the ignored `.oggio/` directory.
See [manual setup](SUPPORT.md#manual-setup) to run the services separately.

### Try sample outings

In the browser, try a fictional household.

1. Enter a first name, choose **Just me** and skip the optional faith question.
2. Enter **Toronto**, choose **One** car and keep the 25-minute travel limit.
3. Skip regular plans. Open **Ahead → Next 30 days** and expand tomorrow’s date.

You should see **Family splash** and **Songs in the park**, both marked
**Sample only**. Today can be empty once the departure times have passed.

## How it works

- **Today** shows up to two outings you can still reach. If none fit, it
  shows how many listings were within your travel limit.
- **Ahead** shows the top pick for each of the next seven days. Switch to
  **Next 30 days** to see more options or select **How sure?** to read about
  forecast confidence.
- **Plans** reserves time for weekly commitments and the trip there and back.
  **Household** lets you change answers and see how the next set of picks changes.

The Angular app asks the ASP.NET Core API for recommendations. A separate
[discovery job](backend/src/Oggio.Discovery) reads approved calendars. The
API [ranks stored listings](backend/src/Oggio.Domain/Ranking.cs) in the
household’s time zone. Browsing recommendations sends no household details
to event publishers.

### Public calendars

Coverage includes all-ages swims and skates in Toronto and selected Ottawa
Public Library storytimes. See [event sources and attribution](docs/sources.md)
for coverage, refresh intervals and exclusions.

To use public listings, run `Samples=false ./start`. Run the
following from the repository root to list configured sources, then fetch
feeds that are due for a refresh.

```sh
dotnet run --project backend/src/Oggio.Discovery -- --list
dotnet run --project backend/src/Oggio.Discovery
```

A new listing can appear in Ahead after the first fetch. Today requires a
matching recheck on the household’s current local date. An empty database
produces no live picks.

## Privacy

A browser cookie gives access to the household without a sign-in. Anyone
using that browser profile can view or change the answers. Clearing the
cookie loses access and leaves the saved household on the server.

To erase it, choose **Household → Your data → Delete everything**, or open
**Privacy** during setup. Read [how Oggio handles household data](PRIVACY.md)
for details about storage, deletion and optional on-device rephrasing.

## Documentation

| Topic | Resources |
| --- | --- |
| Product | [User journeys and progress](docs/journeys.md) · [Requirements](docs/specs/L2.md) |
| Design | [Design system](docs/design-system/README.md) · [Screen mockups](docs/mocks/README.md) · [Accessibility](ACCESSIBILITY.md) |
| Engineering | [Architecture decisions](docs/decisions.md) · [Detailed designs](docs/detailed-designs/README.md) · [Azure deployment](docs/deployment.md) |
| Walkthroughs | [Scripts and slide decks](docs/videos/README.md) · [Build the journey films locally](tools/videos/README.md) |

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
