# Contributing to Oggio

A useful contribution might be a clearer setup step, a reproducible bug, a
keyboard fix or a new test for a family’s schedule. Please follow the
[code of conduct](CODE_OF_CONDUCT.md) in issues, pull requests and reviews.

## Before you start

- [Search existing issues](https://github.com/QuinntyneBrown/oggio/issues).
  For a larger change, describe the problem and an example of the expected
  behaviour so others can help shape the solution.
- For a bug, include steps with a fictional household. [Support](SUPPORT.md)
  explains which details help reproduce a pick.
- Send suspected vulnerabilities and private data exposures through the
  [security reporting process](SECURITY.md).

## Set up a checkout

Fork the repository, clone your fork and create a branch from `main`.
Use the [local setup instructions](README.md#local-use) to run the API and
Angular app with public calendar data. The commands below run from the repository root
in Bash. The SDK resolver also checks the ignored `.dotnet/` directory.

| If you are changing… | Start here |
| --- | --- |
| Screens and navigation | [Angular app](frontend/projects/oggio/src/app) and [feature libraries](frontend/projects) |
| Reusable controls | [Component guide](frontend/projects/components/README.md) and [design system](docs/design-system/README.md) |
| Scheduling and recommendations | [Domain rules](backend/src/Oggio.Domain) and [outing queries](backend/src/Oggio.Application/Outings) |
| HTTP controllers and storage | [API controllers](backend/src/Oggio.Api/Controllers) and [infrastructure](backend/src/Oggio.Infrastructure) |
| Public calendars | [Discovery job](backend/src/Oggio.Discovery) and [source requirements](docs/sources.md) |

Follow the [editor settings](.editorconfig) and nearby code. For Angular
changes, read the [frontend conventions](frontend/AGENTS.md). Keep a dependency
change and the corresponding lockfile update together.

## Run the checks

Before you open a pull request, run the essential checks. On Windows, use
`.\ci.cmd` in PowerShell in place of `./ci`.

```sh
./ci
```

This compares your files with `origin/main` and runs only the checks they
affect: the backend build and xUnit, ESLint and TypeScript, Vitest, the two app
builds, traceability and the [core browser journeys](tools/checks.mjs). It also
runs any browser spec you edited. An edit to one app skips the other's checks,
and a backend edit skips the core journeys. Unchanged results are reused, and a computer
with fewer processors or less memory runs fewer checks at once. To compare with
another commit, use `./ci essential HEAD`. `./ci fast` leaves out the core journeys
and adds the dependency audit and the calendar build.

[GitHub Actions](.github/workflows/ci.yml) runs the complete browser suite, the
dependency audit, coverage and the live API journeys. To run the complete suite
on your own computer, use

```sh
./ci full
```

It needs a fast computer. Stages that do not depend on each other run together,
so their output can interleave. Look for the `✓` and `✗` lines. Playwright
serves the apps on ports `4782` to `4788` and uses local fixtures. The API and
Angular development servers are unnecessary for these checks.

Use `./ci --clean` to delete installed packages, build output and saved results
first. When you add a build input, list it in
[`tools/checks.mjs`](tools/checks.mjs). The
[performance log](docs/ci-performance.md) records the timings.

For a focused run, use the relevant stages in the order shown.

| Scope | Commands |
| --- | --- |
| Backend build and xUnit | `./ci backend` |
| Frontend lint, type checks and Vitest | `./ci install` then `./ci check` |
| Family queries and occurrence comparison | `./ci families` |
| Local start and stop commands | `node --test tools/local.test.mjs` with a desktop session or `xvfb-run -a node --test tools/local.test.mjs` on headless Linux |
| Browser tests from a fresh checkout | `./ci install`, `./ci browsers`, `./ci build`, then `./ci e2e` |

Repeat `./ci build` after changing the app and before rerunning browser tests.
Coverage reports go to `backend/tests/Oggio.Tests/TestResults/` and
`frontend/coverage/oggio/`. For a documentation change, preview the rendered
Markdown, follow its links and try the instructions you changed.

### Reviewing Today

After `./ci build`, run the expanded visual and accessibility checks.

```sh
cd frontend
TODAY_REVIEW=1 npm run e2e -- today-visual
```

The [visual tests](frontend/e2e/specs/today-visual.spec.ts) use
[fixed household and listing data](frontend/e2e/fixtures/today.ts) to
compare each [Today screen](docs/mocks/pages/today/default.html) and
[notification](docs/mocks/notifications/today-toast/success.html) with its
HTML mockup. They compare full-page screenshots at 20 viewport sizes in
light and dark themes and run axe at 360 and 1280 pixels. Inspect the
paired images in `docs/mocks/.cache/today-review/` when a comparison fails.

## Test the change

- For a ranking or scheduling fix, add a case with a fixed clock, household
  time zone and listings. Include the boundary that changes the result,
  such as the last minute a family can leave for an outing.
- For a screen change, check keyboard focus, reflow and both themes. Use the
  [accessibility checklist](ACCESSIBILITY.md#reviewing-a-change) and link
  the relevant [acceptance criteria](docs/specs/L2.md) in the test.
- For a database migration, keep the previous release working. Add columns and
  tables first and remove old ones in a later release. Grant access to a new
  table in [`permissions.sql`](infra/permissions.sql), then run the setup script.
- For a new feed, document its terms, attribution and venue coverage in
  [event sources](docs/sources.md). Test the adapter with a small fixture in
  [the test project](backend/tests/Oggio.Tests/Fixtures) so CI stays independent
  of the publisher. For a browser source, test the parser, allowed origin,
  attribution, cancellation and failure states using the
  [discovery walkthrough](docs/test-plans/discovery.md). Keep saved pages,
  real feeds, household records and model simulations out of app assets.

## Open a pull request

GitHub runs the checks for pull requests and `main`, not for other branch pushes.
Open a draft pull request to check unfinished work.

Target `main`. Explain the user-visible change, link any related issue and
list the checks you ran. For visual changes, include a screenshot with
fictional data. Leave out local databases, cookies, credentials and generated
test output. Merging to `main` releases the change. See the
[deployment guide](docs/deployment.md).

By contributing, you agree to make your contribution available under the
project’s [MIT License](LICENSE). Keep applicable
[third-party notices](THIRD_PARTY_NOTICES.md) with any material you reuse.
