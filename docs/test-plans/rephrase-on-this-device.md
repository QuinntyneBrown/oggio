# Rephrase on this device

The [walkthrough](../videos/29-rephrase-on-this-device/README.md) starts on Today with two picks. The [browser checks](../../frontend/e2e/specs/rephrase.spec.ts) simulate browser model states, so they run without installing a model. The [unit tests](../../frontend/projects/today/src/lib/local-reasons.spec.ts) cover validation and session cleanup.

| Criterion | Check |
|---|---|
| [L2-073](../specs/L2.md#l2-073-rephrase-availability) 1 | In a secure context with English available, **Rephrase on this device** appears beside the lead reason. Activate it and check for “Reworded on this device”. The second pick and the listing details stay unchanged. The browser loads the local rewrite code on demand. No rewrite request leaves the device. |
| L2-073 2 | With the API missing or the context insecure, the button stays hidden and the rewrite code stays unloaded. |
| L2-073 3 | If availability changes to downloadable or downloading between display and activation, the original wording remains. The app never creates a session that could trigger a download. |
| [L2-074](../specs/L2.md#l2-074-rephrase-safeguards) 1 | Reject empty text, replies over 135 characters, carriage returns, line feeds, angle brackets, altered or reordered digit groups and a missing whole travel word. The original reason stays in place. |
| L2-074 2 | Leave the prompt unanswered. After six seconds the original reason remains, “Local wording is unavailable.” appears as a status message and the control is enabled again. The session is released. |

From `frontend`, run the following checks.

~~~sh
npm run ng -- test today --watch=false
npm run build
npm run e2e -- rephrase.spec.ts
~~~
