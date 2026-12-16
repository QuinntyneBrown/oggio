# Small screens and zoom

Covers [L2-080](../specs/L2.md#l2-080-dark-theme), [L2-085](../specs/L2.md#l2-085-reflow) and [L2-086](../specs/L2.md#l2-086-automated-accessibility-checks) across both apps.

Each state is opened at 320 × 640 and 640 × 400 px, in Light, Auto-dark and Dark. The second size is a 1280 × 800 window at 200%. The page must not scroll sideways or cut off text. Each control that is checked takes focus and then shows in full. Axe finds no violations.

| Screen | States | Check | Details |
|---|---|---|---|
| Welcome, Unavailable | First visit, return, failed Start over, deleted, unavailable | [welcome-reflow](../../frontend/e2e/specs/welcome-reflow.spec.ts) | [Setup](household-setup.md#small-screens-and-zoom) |
| Setup text | Name, ages, city, device location, errors | [setup-text-reflow](../../frontend/e2e/specs/setup-text-reflow.spec.ts) | [Setup](household-setup.md#name-age-and-location-questions) |
| Setup choices | Home, another child, interests, faith, cars, travel, errors | [setup-choice-reflow](../../frontend/e2e/specs/setup-choice-reflow.spec.ts) | [Setup](household-setup.md#choice-and-travel-questions) |
| Today | Two picks, one pick, long text, loading, failed, quiet day, rephrasing, rephrased, each message | [today-reflow](../../frontend/e2e/specs/today-reflow.spec.ts) | This page |
| Ahead | Week, month, How sure?, loading, failed, quiet | [ahead-reflow](../../frontend/e2e/specs/ahead-reflow.spec.ts) | [Week ahead](week-ahead.md#small-screens-and-zoom) |
| Outing search | Results, filters, no matches, no on-device search | [search-reflow](../../frontend/e2e/specs/search-reflow.spec.ts) | [Discovery](discovery.md#search-on-small-screens-and-under-zoom) |
| Public calendars | Picker, failures, partial and empty results, files | [calendars-reflow](../../frontend/e2e/specs/calendars-reflow.spec.ts) | [Discovery](discovery.md#public-calendars-on-small-screens-and-under-zoom) |
| Plans, last setup question | Empty, list, full list, editor, errors, removal, Undo, loading, failed, setup with and without plans | [plans-reflow](../../frontend/e2e/specs/plans-reflow.spec.ts) | [Weekly plans](weekly-plans.md) |
| Household | Answers, edit, deletion, failed and pending deletion | [household-reflow](../../frontend/e2e/specs/household-reflow.spec.ts) | [Change an answer](change-an-answer.md) |
| Admin access | Sign-in states, account menu, members, invitation, removal | [admin-access-reflow](../../frontend/e2e/specs/admin-access-reflow.spec.ts) | [Admin](admin.md) |
| Admin events and home page | List, menu, failed, no match, preview, publishing | [admin-curation-reflow](../../frontend/e2e/specs/admin-curation-reflow.spec.ts) | [Admin](admin.md) |
| Admin images | Empty, upload, gallery, details, deletion, Undo | [admin-images-reflow](../../frontend/e2e/specs/admin-images-reflow.spec.ts) | [Admin](admin.md) |

## Real browser zoom

From `frontend`, after `npm run build` and `npm run build:admin`:

```sh
npm run e2e:zoom
```

This repeats every 200% zoom check in a visible 1280 px window with the browser's own zoom set to 200%. It opens windows while it runs, so CI does not run it. Run it after changing a layout.

**15 December 2026:** all 177 checks passed in Chromium 160 on Windows. The first run found that a window's scrollbar left too little room for two area names in the public calendar picker. The fields now move to one column sooner.

A script presses the keys. A person has not yet gone through the screens at 200% zoom, and the [announcements walkthrough](announcements.md) still needs a screen reader. [ACCESSIBILITY.md](../../ACCESSIBILITY.md) lists what to try by hand.
