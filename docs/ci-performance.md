# CI performance log

Each entry records one change to the local `./ci` run or the GitHub workflow, with wall-clock times measured on a 12-core Windows workstation and on `ubuntu-latest`. The goal is a combined local plus GitHub time of two minutes or less.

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
