# Shared Admin event picker

[Issue 431](https://github.com/QuinntyneBrown/oggio/issues/431) · [Admin guide](../../admin.md#finding-events-for-a-carousel-or-welcome) · [Detailed design](../../detailed-designs/admin/choose-events/README.md) · [Design system](../../design-system/components/event-pick-list.html)

## How to reproduce

Run `./ci full` at the repository root. The browser suite uses a fixed catalogue. The local Admin journeys use Kestrel and SQLite with a test identity provider. No live publishing or customer records are involved.

From `frontend`, build Admin and run the following checks. The optional review directory receives screenshots. The automated Ask scenarios use controlled responses. The live check below runs separately.

```sh
npm run build:admin
PICKER_REVIEW=../.cache/picker npx playwright test e2e/specs/admin-picker.spec.ts
npx playwright test -c e2e/admin-local.config.ts
```

## Checks by criterion

The [browser scenarios](../../../frontend/e2e/specs/admin-picker.spec.ts) use the [picker page object](../../../frontend/e2e/pages/event-picker.ts). Each row gives the failure observed before implementation and the check after the change.

| L2 and criteria | Initial failure | Passing evidence |
| --- | --- | --- |
| 248.1–2 | Selection region missing | Numbered tray, Clear and Cancel. [Carousel scenarios](../../../frontend/e2e/specs/admin-carousels.spec.ts) check duplicate refusal, 30 plus one, retry, search, order and focus. |
| 248.3 | Choose event missing | Preview two choices and discard. [SQLite journeys](../../../frontend/e2e/live/admin.spec.ts) publish an uploaded cover, verify Welcome and retain its live pick on failure. |
| 248.4 | The tray obscured search at 200% zoom. Resizing left filters open. | Keyboard and axe in both themes, overflow at 320, 360, 576, 768, 992 and 1280 px. [Reflow](../../../frontend/e2e/specs/admin-carousels-reflow.spec.ts) checks short windows and automatic dark mode. |
| 249.1–3 | Admin returned no sample count. Refresh and the warning action were missing. | [Fixed clock and real API](../../../backend/tests/Oggio.Tests/AdminCarouselPublishTests.cs) check one of four qualifying, the omitted row, two replacements, three qualifying, the visible row, departure expiry and exclusion reasons. The family fixture has the same city, ages, travel limit and lunch plan. The picker test refreshes without losing any selection. |
| 249.4 | Confirmation omitted the household threshold | [Publish from both entry points](../../../frontend/e2e/specs/admin-carousel-publishing.spec.ts) checks the exact copy, cancellation and recovery. SQLite publishes a thin row and reads it back as Live. |
| 250.1–3 | Query absent. The field displayed Text while expecting a date. | Visual criteria produce the issue’s example query. Filters, Query and an approved simulated suggestion all return Family swim at 5 PM before Family skating at 5:30 PM, reversing catalogue order. [Query tests](../../../frontend/projects/admin/src/app/event-query.spec.ts) cover precedence, unknown vs zero, age, text, eligibility and 5,000 rows in under 200 ms. |
| 250.4 | No query validator | Invalid field leaves the last results intact. Invalid dates, times, operators, values, lengths and nesting fail at a named column. |
| 251.1–2 | No Saved searches action | Save, rename, reuse across both destinations, switch admin and delete. The SQLite journey reopens a carousel search on Home page and refuses the same coverless event. |
| 252.1–3 | No Ask mode | Simulated Prompt API success, refusal, absence, malformed output and cancellation during download or inference. Download progress and structured output first failed, then passed. The prompt is absent from captured request URLs and bodies. The proposed query changes nothing before Apply. |

## Review on 16 December 2026

The [mock gallery](../../mocks/index.html) passed its checker with 454 states. The review covered 87 affected states at 360, 768 and 1280 px in both themes. The design system passed 142 contrast pairs. All 12 new or updated diagrams rendered. The [carousel warning](warning-light.jpg) and its [dark version](warning-dark.jpg) were read with Guidepup’s virtual screen reader. It reported the fictional household, status, shortage and both buttons. A virtual reading does not verify VoiceOver speech.

## Live Chrome verification

On 16 December 2026, installed Chrome 159.0.8154.60 on macOS downloaded Gemini Nano v3 for a separate test profile. The Admin catalogue came from the [swim and skate fixture](../../../frontend/e2e/fixtures/admin-api.ts). The Prompt API, model download and inference were real. Chrome selected Nano for this session. The Gemma 4 entry remained unused.

With free-form output the model omitted `eligible = true` twice, leaving all four events. With an English session, structured output and examples, the approved suggestion matched the typed query on three consecutive runs. This checks the stated example. An editor still needs to review other proposals for missing conditions.

1. In a regular Chrome profile on localhost or HTTPS, open **Carousels → Add events → Ask**. Use a hand-picked carousel with an empty selection. Chrome may download a model the first time. Playwright’s default `--disable-features` list includes `OptimizationHints`, which made the API report unavailable on this machine.
2. Ask “Find free swimming or skating for the sample family today after 4 pm, within a 30-minute drive, earliest first.” Choose **Suggest query**. Compare the [editable proposal](ask-proposal.jpg) with the [manual query](../../admin.md#finding-events-for-a-carousel-or-welcome). All four events are still listed and the selection is empty.
3. Choose **Apply query**. The [result](ask-applied.jpg) shows Family swim at 5 PM then Family skating at 5:30 PM. Applying the typed query returns the same two rows in the same order. No event was selected and no search was saved or published.
4. Cancel and open **Home page → Choose event → Ask**. Ask for free events in Toronto today, earliest first. After approval the [home picker](ask-home.jpg) lists four results and keeps Lantern parade disabled because it lacks a cover.

## Picker screenshots

| [Carousel](events-Light.jpg) | [Home page](home-Dark.jpg) | [Phone](phone-Dark.jpg) |
| --- | --- | --- |
| ![Numbered choices in the shared picker](events-Light.jpg) | ![Single-choice picker with readiness in dark mode](home-Dark.jpg) | ![Collapsed filters at 320 px](phone-Dark.jpg) |
