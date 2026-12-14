# CI performance log

Each entry records one change to the local `./ci` run or the GitHub workflow, with wall-clock times measured on a 12-core Windows workstation and on `ubuntu-latest`. The goal is a combined local plus GitHub time of two minutes or less.

| Iteration | Change | Local `./ci` | GitHub CI |
| --- | --- | --- | --- |
| Baseline | — | 1m48s | ~1m04s |
| 1 | Skip `npm ci` when `node_modules` was installed from the current `package-lock.json` | 1m14s | unchanged (always a fresh install) |

## 1. Reuse a matching node_modules

`./ci install` ran `npm ci` every time, which deletes and reinstalls `node_modules` (47 s locally). It now stores the SHA-256 of `package-lock.json` in `node_modules/.ci-lock-hash` after a successful install and skips `npm ci` when the hash still matches. Changing the lockfile, or deleting `node_modules`, forces a clean install. GitHub runners start without `node_modules`, so they always install.
