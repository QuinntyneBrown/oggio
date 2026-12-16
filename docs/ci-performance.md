# CI performance log

Each entry records one change to the local `./ci` run or the GitHub workflow, with wall-clock times measured on a 12-core Windows workstation and on `ubuntu-latest`. Section 5 uses an 18-core Mac. The goal is a combined local plus GitHub time of two minutes or less.

| Iteration | Change | Local `./ci` | GitHub CI |
| --- | --- | --- | --- |
| Baseline | — | 1m48s | ~1m04s |
| 1 | Skip `npm ci` when `node_modules` was installed from the current `package-lock.json` | 1m14s | unchanged (always a fresh install) |
| 2 | Six local Playwright workers; three GitHub e2e shards that build in place | 56s | 42–47s |

## 1. Reuse a matching node_modules

`./ci install` ran `npm ci` every time, which deletes and reinstalls `node_modules` (47 s locally). It now stores the SHA-256 of `package-lock.json` in `node_modules/.ci-lock-hash` after a successful install and skips `npm ci` when the hash still matches. Changing the lockfile, or deleting `node_modules`, forces a clean install. GitHub runners start without `node_modules`, so they always install.

## 2. Spread the browser tests further

The 67 Playwright tests add up to about 145 s of test time, so the worker count sets the e2e wall clock. Locally `playwright.config.ts` now uses six workers (twelve caused timeouts under load). On GitHub, where a runner has four vCPUs, it uses four workers, and the `e2e` job runs as a three-way matrix with `--shard=N/3`. Each shard builds the app itself (about 5 s) instead of polling for and downloading the `frontend` job's artifact, so the artifact upload and the `actions: read` permission are gone. `./ci e2e` passes extra arguments through to Playwright.

Combined local plus GitHub time after iteration 2 is about 1m41s, under the two-minute goal.

## 3. Run affected checks locally and share one build

`./ci fast` picks checks from the changed files, runs them in parallel and skips any check whose inputs, command scripts and tool versions match its last pass. On the same workstation, 20 warm single-file edits (backend, Angular and design tokens) had a median of 10.7 s and a p95 of 12.6 s. An unchanged Angular rerun took 1.4 s. Limiting Vitest to four workers cut the time spent starting jsdom.

GitHub now builds the frontend once and shares it with the Playwright shards. This reverses the trade-off in iteration 2: the shards wait for the build, but use fewer runner minutes. A push to a pull request branch runs the checks once instead of twice. Pull requests also check changes to design tokens, licences and the notices script, which the earlier path filter missed. Every `main` commit runs the complete suite.

Section 4 has the measured results.

## 4. Results for issue #105

Measured on 14 and 15 December 2026. Wall time runs from the trigger to the last job. Queue time is the longest wait for a runner in a run.

| GitHub runs | Count | Median | p95 | Median job minutes | Longest queue |
| --- | --- | --- | --- | --- | --- |
| Pull requests before | 20 | 71 s | 77 s | 3.8 | 3 s |
| Pull requests after | 13 | 83 s | 109 s | 1.8 | 3 s |
| `main` before | 20 | 70 s | 91 s | 3.9 | 3 s |
| `main` after | 10 | 131 s | 155 s | 6.4 | 3 s |
| Full suite after, started by hand | 19 | 125 s | 155 s | 6.5 | 5 s |

Pull requests meet the three-minute target, because even the full suite does. They wait slightly longer than before but use about half the job minutes. The affected files differ between runs, so this is not a like-for-like comparison. `main` takes longer because it now also tests migrations on SQL Server and builds, tests and publishes the Azure image. One full run without npm, NuGet or Chromium caches took 120 s, so the caches make little difference to the total.

Clean local runs failed three times on a busy 16 GB workstation. Browser tests, and once a unit test, timed out while the browsers and unit tests ran together. The browser tests now start after the other checks, and the time limits are longer. The next clean run took 289 s and two warm runs took 150 s and 226 s. All three passed. The earlier order took 135 s when it passed.

## 5. Overlap the stages of the full run

The browser suite had grown from 67 tests to 1,245, and the full run still did most of its work in turn. Measured on 16 December 2026 on an 18-core, 24 GB Mac with packages, Chromium and .NET output already in place.

| Full run, now `./ci full` | Time |
| --- | --- |
| Before | about 215 s: 176 s up to the end of the Chromium suite, then 25 s of family journeys and 14 s of Admin journeys, timed separately |
| After | 89 s |

Before this change merged, `main` gained about 90 Chromium tests and 6 family journeys. Two more runs with those took 109 s and 108 s. The earlier script was not timed against the larger suite.

- **Stages overlap.** The trace check, family tests, three builds, lint and unit tests start together. The Chromium suite still waits for the unit tests, for the reason in section 4.
- **The live journeys run beside the Chromium suite.** The Admin journeys use ports 4787 and 4788 in place of 4782 and 4783. Both live suites wait for `dotnet test`, because coverage rewrites assemblies that their hosts load.
- **Playwright workers follow the machine.** Local runs use two thirds of the logical processors, with at least 2 GB of memory for each worker. That gives 12 workers on this Mac and 8 on a 12-core, 16 GB workstation. On this Mac 18 workers saved 4 s over 14, and one run with 14 failed a focus check that passed at 10, 12 and 18. GitHub still uses four.
- **Each axe scan stays in its page.** The default mode opens a second page and loads axe again to finish each report. The apps have no frames, so the scan can finish in place and build only the violations. On a page that breaks 12 rules, both modes reported the same violations. A sample of 108 tests took 13% less test time.

No check was removed, and a failed check no longer hides the live journeys' results. Each line of the summary gives the stage's own time and the time since the start.

Eight Chromium tests fail on macOS with or without this change, in `choices`, `field-errors` and `plan-editor`. They press Home, End or arrow keys in form fields and pass on GitHub's Linux runners. A full run on a Mac therefore still ends in a failure.

The 20-minute runs reported on another computer have not been measured with this change.

## 6. Keep the default run to the essentials

A slower computer gains little from overlap, so `./ci` and `ci.cmd` now do less. They run the affected checks, reuse saved results and finish with 45 core browser tests in place of the complete suite. GitHub still runs every check before a merge, and `./ci full` runs the complete suite locally.

| Run | 18-core Mac | Simulated small computer |
| --- | --- | --- |
| Every essential check, with no saved results | 41 s | 195 s |
| After one frontend edit | not timed | 78 s |
| Nothing changed | 0.3 s | not timed |

The small computer is the same Mac told that it has four processors and 8 GB, with every process at background priority. It is a guide, not a measurement of real hardware. Packages and Chromium were already installed.

- **Left to GitHub and `./ci full`:** the other browser specs, the live API journeys, coverage and the calendar build. The dependency audit runs locally only when a package file changes.
- **Heavy checks take turns.** One runs at a time for every four processors and 8 GB of memory. Vitest uses at most half the processors.
- **Unknown files no longer start the complete suite.** They run every essential check.

A fault that only the other browser specs can find now appears on the pull request and not on your computer. On the small computer the backend takes 106 of the 195 seconds.

## 7. Stop the test hosts watching their settings

The backend tests were the longest essential check. Over a third of their processor time was spent in the operating system, mostly because every test host watched its settings files for changes.

| Measurement | Before | After |
| --- | --- | --- |
| xUnit on the 18-core Mac | 24 s | 8–9 s |
| xUnit on the simulated small computer | 88–95 s | 29–48 s |
| Every essential check on the Mac | 41 s | 20 s |
| Every essential check on the simulated small computer | 195 s | 133–141 s |

- **No settings watchers.** The [test project](../backend/tests/Oggio.Tests/TestHosts.cs) turns them off before any host starts. This gave most of the gain.
- **No profile-guided compilation.** The suite ends before that extra work pays off.
- **One migrated database.** The migrations run once for each test process, and the [account, admin, session and calendar cache hosts](../backend/tests/Oggio.Tests/TestDatabase.cs) start from a copy. This saved about a fifth of what was left. The migration tests still apply the migrations themselves.

The same 2,006 tests ran before and after. In one of 11 runs on the simulated small computer the backend check failed. The output was not kept, and ten more runs passed.

## 8. Check only the app that changed

An edit to a family screen also rebuilt Admin, ran its unit tests and opened it in a browser. Admin imports only the `api` and `components` libraries, so the build, unit and core browser checks are now separate for each app. The core browser specs answer API calls themselves, so a backend edit no longer runs them.

| One edit, on the simulated small computer | Time |
| --- | --- |
| Family screen | 56 s, down from 78 s |
| Admin screen | 45 s |
| Backend | 49–54 s |
| Shared component | 83 s |

Each edit was timed once. The Admin run also includes a first family build. A [check](../tools/ci.test.mjs) fails if Admin, `api` or `components` starts importing another library, because the split would then miss changes. GitHub still runs both apps' unit tests and builds whenever either changes.

## 9. Stop the test databases waiting for the disk

On GitHub's Windows runner the backend tests took 44–48 s, and 27 s with the temporary folder on its other disk. SQLite waits for the disk after every commit, and hundreds of tests each write their own file.

The account, admin, session and calendar cache hosts now open their [test databases](../backend/tests/Oggio.Tests/TestDatabase.cs) with `synchronous = OFF`. Only a power cut could lose that data, and each file lasts for one test. The app's own databases are unchanged.

| xUnit on the Windows runner | Time |
| --- | --- |
| Before | 44–48 s |
| After | 34 s |
| 200 timed Google returns, before | 18 s |
| 200 timed Google returns, after | 5 s |

That runner has real-time virus scanning turned off. A computer that scans each file may gain more or less.

This work also found the cause of an occasional backend failure. `AccountSite.StoredBytes` reads the database file directly, and the read fails while SQLite holds a brief lock. With three suites running at once it failed in 4 of 91 runs. It now tries again for up to two seconds, and did not fail in the next 54. Three of those 54 runs failed in other tests, all within seconds of the Mac waking from hibernation.

## 10. Measure single edits on Windows

The small computer in sections 6 to 8 was a simulation. These are times for `./ci essential HEAD` on GitHub's Windows runner, which has four processors and 16 GB. Packages were installed and earlier results saved, except where noted.

| One edit | Time |
| --- | --- |
| Documentation | 0.5 s |
| Admin screen | 32 s |
| Family screen | 35 s |
| Shared component | 54 s |
| Backend | 62 s |
| Family screen, first run, including `npm ci` | 70 s |
| Backend, first run, including the first build | 106 s |

The family edit was then repeated twice with each limit on how many heavy checks run together.

| Checks together | Family screen |
| --- | --- |
| 1 | 35–36 s |
| 2 | 30 s |
| 3 | 31–33 s |

The limit is now one check for every two processors and 8 GB of memory, in place of every four processors. This computer gets two. A computer with 8 GB still runs one at a time.

## 11. Check the legal pages when their text changes

An edit to `PRIVACY.md` broke the privacy page's browser spec on `main`. The essential checks had run the core journeys, but not the spec that reads that page. An edit to `PRIVACY.md` or `TERMS.md` now runs it too.

## 12. Leave the scale tests to GitHub

Ten backend tests repeat a request a hundred times or more, or rank 25,000 listings. They judge speed only with `OGGIO_PERF=1`, so in a normal run they mostly repeat work that other tests check once. On GitHub's Windows runner the ranking test alone took 20 s of a suite that ran for about 50 s.

These tests now carry `[Trait("Category", "Scale")]`. `./ci` and `./ci fast` skip them. GitHub and `./ci full` still run them. On the simulated small computer xUnit took 41–49 s without them and 55–56 s with them.

Tag a new test the same way when it exists to measure speed or volume.

Changes to the garbage collector, tiered compilation and the number of xUnit threads made no difference beyond the normal variation between runs.
