# Review Canadian theatrical releases

These captures show the Angular production builds with fictional data for 11 July 2026. The Lighthouse Fox poster comes from the [design fixture](../licenses/tmdb.md). The token suffix is fictional.

| Today without a local venue | Film with optional search |
|---|---|
| ![A single film on Today](films-today.jpg) | ![Film details in dark mode](film.jpg) |

![The feed settings beside the films of the next 30 days in Admin](film-feed.jpg)

## Acceptance checks

| Requirement | Exercise | Expected result |
|---|---|---|
| L2-277 | Return the same ID on both Canadian lists. Include US, digital, limited and general dates. Repeat with a rate limit. | One opening on the earliest Canadian cinema date. Only the API receives a bearer. The last success stays until the next good read. |
| L2-278 | Select Films and a five-minute walk without any local events. Try a 14A opening with siblings aged 15 and 14, then change 14 to 13. | Today offers the opening only in the first household. There is no invented venue, distance or time. |
| L2-279 | Open a film by keyboard, enter a place with an ampersand, return to Today and repeat with search disabled. | The encoded search opens only on request. When disabled there is no place field or external link. No plan changes. |
| L2-280 | As owner, connect, lower the ceiling, save, run again and pause. As editor, inspect the same source. | Preview changes before saving. Run now works after saving. A failed refresh says that films stay until the next good read. A paused feed disappears from Today. Editors can view settings only. |

Run the backend checks from the repository root with `dotnet test backend/tests/Oggio.Tests --filter FullyQualifiedName~Film`. From `frontend`, build both apps and run `npx playwright test films.spec.ts` and `npm run test:catalog`. These tests use fixtures. For a live refresh follow the [operator guide](../admin-sources.md#canadian-films).
