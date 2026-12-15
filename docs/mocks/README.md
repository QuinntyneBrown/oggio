# Oggio mocks

Static HTML for every Oggio page, dialog and notification in every state.
Open [`index.html`](index.html) from disk; nothing needs a server or network.

The mocks follow three sources, in this order:

- **Requirements:** [`docs/specs/L1.md`](../specs/L1.md) and [`L2.md`](../specs/L2.md). Copy shown in quotes in L2 is used verbatim. The *Decisions* table at the end of L2 settles conflicts between the design and the code. Every mock names the L2 requirements it serves (`<meta name="mock:requirements">` and `manifest.json`).
- **Design:** the Magic Patterns project *Oggio*, design “Landing” (Welcome, About You, Partner, Children, Faith, Location, Driving, Regular Plans, Today, Ahead, Plans, Household) and its Logo Sheet. The layout, palette, type, “oggi◉” wordmark, four-tab shell, sheets and dialogs come from the design.
- **Implementation:** the Angular app in `frontend/` and the API in `backend/`. These supply behaviour the specs leave open: the time and price formats, the travel model, Ottawa licence attribution, rephrasing on the device, `/unavailable`, and the error copy.

## Cast and catalog

<!--
Reuse these in every new mock so a reviewer can follow one story.
Today: Saturday 13 June 2026, about 8:40 AM, Ottawa (America/Toronto).
-->

| | |
|---|---|
| **You** | Maya |
| **Who’s at home** | Me, a partner and kids |
| **Partner** | Luca, 38 · Live music, Cooking, Cycling |
| **Children** | Leo, 8 · Dinosaurs, Lego, Swimming. Ada, 5 · Animals, Painting, Dancing |
| **Faith** | Catholic |
| **Where you live** | Ottawa. Stored as rounded coordinates; the typed text is discarded. |
| **Getting about** | One car · up to 25 min (the slider’s default) |
| **Weekly plans** | Swimming: Leo, Tue 16:00–17:00, Plant Recreation Centre. Ballet: Ada, Sat 09:00–10:00, Studio Mouvement. Mass: Everyone, Sun 10:00–11:15, St Brigid’s. |
| **Landing featured pick** | [Charlie Brown Christmas](https://www.destinationtoronto.com/events/charlie-brown-christmas-2-00-p-m-6b00052313e5df14b4361977) (Sullivan-Parker-Kettlewell Trio), Hugh’s Room Live, Toronto, Sat 19 Dec 2026, 2:00 PM – 3:30 PM, From $16.37. Hero image at `assets/charlie-brown-christmas.jpg`. |
| **Today’s picks** | Animal tales storytime, Rockcliffe Park branch, 11:00 AM – 11:45 AM, 6 min drive, Free. Reason: “Ada loves animals, a 6-minute drive away. It starts after Ada’s Ballet.” Dinosaur dig and Lego build, Main branch, 2:00 PM – 3:30 PM, 14 min drive, Free. |
| **Coming up** | Sun: Sunday songs and stories (Likely, after Mass). Mon: a day at home. Tue: Lego builders (Likely, after Swimming). Wed: Pyjama storytime (Likely). Fri: Family movie night (Early look). |
| **Edge household** | Anastasia-Marguerite, alone, Toronto, no car (20 min on foot), faith not shared |
| **Sample (Development only)** | Family splash, Community pool, labelled “Sample only”, with no listing page |

Reasons follow L2-048. Pick times use `h:mm AM – h:mm PM` or “· end unlisted”. Prices are `Free`, `$6` or `Check price`. Plan times are 24-hour (L2-025, L2-027).

## How to open and review

- `index.html` is the gallery: every screen, with links to each state and its requirement IDs.
- Each mock has a bar listing its sibling states, a theme toggle and a × that hides the mock chrome. The bar sits at the top on questions and dialogs and at the bottom elsewhere. Press `t` to switch theme.
- The product’s own Appearance switch (L2-109: sidebar, setup panel, Household) drives the same theme, and adds Auto.
- Add `?theme=dark` or `?theme=light` to force a theme. Add `?chrome=0` to hide the bar and notes for screenshots.
- Buttons that open a dialog or the next question link to that mock (`data-mock-href`). Escape on a dialog returns to its page, except while it is busy.
- Breakpoints are the L2 viewport classes: XS < 576, SM ≥ 576, MD ≥ 768, LG ≥ 992, XL ≥ 1200 px. Review at 390×844, 768×1024, 1024×768 and 1440×900:
  - Below MD, phones get bottom tabs and dialogs open as bottom sheets. One column with a 20 px gutter; the main button of a question is full width in a sticky footer and Back shows only the arrow.
  - From MD there is a sidebar, Today shows *Coming up*, and Welcome places the featured event details and primary action side by side while hiding its sticky mobile footer. Questions sit in the middle of the space above the footer, and the footer buttons sit side by side, each at least 220 px wide.
  - From LG, questions use the split view with the step list and “{n} of 7”: a left panel (38%, at most 520 px) and a question pane whose content block grows to 768 px.
  - From XL, app pages that have something to put beside their main content use the 12-column grid: a main region of 8 columns and a side region of 4 (`.page-grid`, `--layout-region-main`, `--layout-region-side`).
- Space rules, checked at the four sizes above: from LG no blank side gutter is wider than 20% of the viewport and the content (panel or sidebar plus pane) spans at least 60% of the width; at MD the content does not hug the top over an empty bottom half; at every size the main action and any skip link are visible without scrolling, and nothing scrolls sideways at 320 px.

## Structure

```
docs/mocks/
  index.html          gallery (generated by check_mocks.py --write)
  manifest.json       screens, states, requirement IDs, reasons for states that cannot happen (generated by src/build.py)
  assets/tokens.css   imports ../design-system/tokens/tokens.css (pages link that and
                      ../design-system/assets/components.css directly)
  assets/mock.css     mock bar and notes (not product UI)
  assets/mock.js      theme, chrome and mock navigation
  src/build.py        writes every page, dialog and notification from one cast and one set of chrome
  pages/ dialogs/ notifications/
```

To change a mock, edit `src/build.py` (content) or the [design system](../design-system/README.md) (look), then:

```sh
python3 docs/mocks/src/build.py
python3 .claude/skills/writing-html-mocks/scripts/check_mocks.py docs/mocks --write
python3 .claude/skills/writing-html-mocks/scripts/screenshot_mocks.py docs/mocks   # PNGs in docs/mocks/.cache/ (ignored)
```

## Open questions and assumptions

Settled by the L2 *Decisions* table, and followed here:
- one question per screen
- “Who’s at home?”
- the 5–60 minute slider for everyone
- the fixed faith list
- the 15 design interests
- Today · Ahead · Plans · Household
- a Monday-first 30-day grid
- “Who goes” and “Where” on plans
- confirm-then-Undo on removal
- Welcome with first-visit, resume and deleted states

Still open:

1. **Colour contrast against the spec palette.** The tokens follow the navy-and-violet palette (`L2-078`). All foreground/background pairs, including the violet brand-accent button (`--color-brand-accent`) and date tile (`--color-fg-accent` on `--color-accent-subtle`), pass WCAG 2.2 AA (`check_contrast.py`) in both light and dark themes.
2. **Lead copy the specs leave open.** L2 gives no lead line for `home`, `partner-*`, `child*-*` or `travel`, and no heading for `travel` (only its label). The mocks use:
   - `home`: “We’ll only ask about the people who live with you.”
   - `travel`: the heading “How far would you go?” and the lead “We’ll never pick anything further than this.”
   - partner and child questions: short leads of the same kind.
3. **Interests help text.** The group is labelled “What {name} enjoys” with “Pick any”, though at least one choice is required (a Decisions assumption).
4. **Section numbers.** The LG step list shows 7 sections (About you, Your partner, Children, Faith, Where you live, Getting about, Weekly plans). The header counts sections (“6 of 7”), not questions, because the question total changes with the household. Partner and Children drop out when the household has no partner or no kids.
5. **Plans error copy.** L2 has no copy for a failed plan save, load or removal. The mocks use the app’s “Couldn’t update your plans. Please try again.”
6. **Ahead with no picks at all.** L2-041 shows “A day at home” on each row. When all seven days are empty, the mocks show one explanation card instead of seven identical rows.
7. **Photos.** L2-033 allows a listing image when the source has one. The Welcome landing page displays the featured event photograph (`assets/charlie-brown-christmas.jpg`) with descriptive `alt` text; Today’s Ottawa Public Library mocks keep the brand illustration with empty `alt`.
8. **Household load failure.** L2 gives no error copy for Household. The mocks use “Couldn’t load your answers.” and keep *Delete everything* available.
9. **No accounts.** There is no sign-in, password reset, notification centre or settings page beyond Household; households are cookie-only (L1-015). Unknown routes go to Today (L2-076), so there is no 404 page.
10. **Fonts.** Fredoka and DM Sans are named in the tokens but not downloaded, so the mocks open offline. System rounded and sans fonts stand in.
11. **Requirements without a screen.** L2-044 to L2-047, L2-049 to L2-051, L2-054 to L2-060, L2-063, L2-067 to L2-069 and L2-090 onward cover ranking, discovery, security, performance and tests. Where those rules surface (reasons, labels, honest times), the screens that show them carry the IDs. A 409 conflict (L2-069), a 429 rate limit (L2-092) and “Check your answer.” (L2-093) reach the visitor through the save-error states: the ProblemDetails detail is shown and the answer is kept (L2-010.2). L2 sets no copy for 409 or 429.

<!-- coverage:start -->

Legend: ✅ mock exists · ➖ not applicable (reason in manifest) · ❌ missing

### Pages

| Screen | default | loading | empty | error | resume | deleted | invalid | submitting | more | next | household | limit | locating | located | denied | unsupported | saved | walk | one | sample | rephrasing | rephrased | edge | month | outings | outings-scrolled | Requirements |
|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|---|
| Welcome (`welcome`) | [✅](pages/welcome/default.html) | [✅](pages/welcome/loading.html) | ➖ | [✅](pages/welcome/error.html) | [✅](pages/welcome/resume.html) | [✅](pages/welcome/deleted.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-001`, `L2-002`, `L2-003`, `L2-004`, `L2-071`, `L2-078`, `L2-079`, `L2-083`, `L2-084` |
| Setup · First name (`setup-name`) | [✅](pages/setup-name/default.html) | [✅](pages/setup-name/loading.html) | [✅](pages/setup-name/empty.html) | [✅](pages/setup-name/error.html) |  |  | [✅](pages/setup-name/invalid.html) | [✅](pages/setup-name/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-012`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Who’s at home (`setup-home`) | [✅](pages/setup-home/default.html) | [✅](pages/setup-home/loading.html) | ➖ | [✅](pages/setup-home/error.html) |  |  | [✅](pages/setup-home/invalid.html) | [✅](pages/setup-home/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-007`, `L2-013`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Partner’s name (`setup-partner-name`) | [✅](pages/setup-partner-name/default.html) | [✅](pages/setup-partner-name/loading.html) | [✅](pages/setup-partner-name/empty.html) | [✅](pages/setup-partner-name/error.html) |  |  | [✅](pages/setup-partner-name/invalid.html) | [✅](pages/setup-partner-name/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-012`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Partner’s age (`setup-partner-age`) | [✅](pages/setup-partner-age/default.html) | [✅](pages/setup-partner-age/loading.html) | ➖ | [✅](pages/setup-partner-age/error.html) |  |  | [✅](pages/setup-partner-age/invalid.html) | [✅](pages/setup-partner-age/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-014`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Partner’s interests (`setup-partner-interests`) | [✅](pages/setup-partner-interests/default.html) | [✅](pages/setup-partner-interests/loading.html) | ➖ | [✅](pages/setup-partner-interests/error.html) |  |  | [✅](pages/setup-partner-interests/invalid.html) | [✅](pages/setup-partner-interests/submitting.html) | [✅](pages/setup-partner-interests/more.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-015`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Child’s name (`setup-child-name`) | [✅](pages/setup-child-name/default.html) | [✅](pages/setup-child-name/loading.html) | [✅](pages/setup-child-name/empty.html) | [✅](pages/setup-child-name/error.html) |  |  | [✅](pages/setup-child-name/invalid.html) | [✅](pages/setup-child-name/submitting.html) |  | [✅](pages/setup-child-name/next.html) | [✅](pages/setup-child-name/household.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-012`, `L2-016`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Child’s age (`setup-child-age`) | [✅](pages/setup-child-age/default.html) | [✅](pages/setup-child-age/loading.html) | ➖ | [✅](pages/setup-child-age/error.html) |  |  | [✅](pages/setup-child-age/invalid.html) | [✅](pages/setup-child-age/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-014`, `L2-016`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Child’s interests (`setup-child-interests`) | [✅](pages/setup-child-interests/default.html) | [✅](pages/setup-child-interests/loading.html) | ➖ | [✅](pages/setup-child-interests/error.html) |  |  | [✅](pages/setup-child-interests/invalid.html) | [✅](pages/setup-child-interests/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-015`, `L2-016`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Another child (`setup-child-more`) | [✅](pages/setup-child-more/default.html) | [✅](pages/setup-child-more/loading.html) | ➖ | [✅](pages/setup-child-more/error.html) |  |  | ➖ | [✅](pages/setup-child-more/submitting.html) |  |  |  | [✅](pages/setup-child-more/limit.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-007`, `L2-016`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Faith (`setup-faith`) | [✅](pages/setup-faith/default.html) | [✅](pages/setup-faith/loading.html) | [✅](pages/setup-faith/empty.html) | [✅](pages/setup-faith/error.html) |  |  | ➖ | [✅](pages/setup-faith/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-017`, `L2-018`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Where you live (`setup-location`) | [✅](pages/setup-location/default.html) | [✅](pages/setup-location/loading.html) | [✅](pages/setup-location/empty.html) | [✅](pages/setup-location/error.html) |  |  | [✅](pages/setup-location/invalid.html) | [✅](pages/setup-location/submitting.html) |  |  |  |  | [✅](pages/setup-location/locating.html) | [✅](pages/setup-location/located.html) | [✅](pages/setup-location/denied.html) | [✅](pages/setup-location/unsupported.html) | [✅](pages/setup-location/saved.html) |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-019`, `L2-020`, `L2-021`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Cars (`setup-cars`) | [✅](pages/setup-cars/default.html) | [✅](pages/setup-cars/loading.html) | ➖ | [✅](pages/setup-cars/error.html) |  |  | ➖ | [✅](pages/setup-cars/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-022`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · How far (`setup-travel`) | [✅](pages/setup-travel/default.html) | [✅](pages/setup-travel/loading.html) | ➖ | [✅](pages/setup-travel/error.html) |  |  | ➖ | [✅](pages/setup-travel/submitting.html) |  |  |  |  |  |  |  |  |  | [✅](pages/setup-travel/walk.html) |  |  |  |  |  |  |  |  | `L2-005`, `L2-023`, `L2-024`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Setup · Weekly plans (`setup-plans`) | [✅](pages/setup-plans/default.html) | [✅](pages/setup-plans/loading.html) | [✅](pages/setup-plans/empty.html) | [✅](pages/setup-plans/error.html) |  |  | ➖ | [✅](pages/setup-plans/submitting.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-005`, `L2-025`, `L2-028`, `L2-030`, `L2-006`, `L2-008`, `L2-009`, `L2-010`, `L2-078`, `L2-082`, `L2-083`, `L2-084`, `L2-085`, `L2-087`, `L2-088`, `L2-089`, `L2-109` |
| Today (`today`) | [✅](pages/today/default.html) | [✅](pages/today/loading.html) | [✅](pages/today/empty.html) | [✅](pages/today/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/today/one.html) | [✅](pages/today/sample.html) | [✅](pages/today/rephrasing.html) | [✅](pages/today/rephrased.html) | [✅](pages/today/edge.html) |  |  |  | `L2-011`, `L2-032`, `L2-033`, `L2-034`, `L2-035`, `L2-036`, `L2-037`, `L2-039`, `L2-048`, `L2-052`, `L2-061`, `L2-062`, `L2-073`, `L2-074`, `L2-084`, `L2-075`, `L2-076`, `L2-078`, `L2-079`, `L2-080`, `L2-082`, `L2-083`, `L2-085`, `L2-086`, `L2-089`, `L2-109` |
| Ahead (`ahead`) | [✅](pages/ahead/default.html) | [✅](pages/ahead/loading.html) | [✅](pages/ahead/empty.html) | [✅](pages/ahead/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/ahead/month.html) | [✅](pages/ahead/outings.html) | [✅](pages/ahead/outings-scrolled.html) | `L2-011`, `L2-040`, `L2-041`, `L2-042`, `L2-043`, `L2-050`, `L2-053`, `L2-110`, `L2-111`, `L2-112`, `L2-075`, `L2-076`, `L2-078`, `L2-079`, `L2-080`, `L2-082`, `L2-083`, `L2-085`, `L2-086`, `L2-089`, `L2-109` |
| Plans (`plans`) | [✅](pages/plans/default.html) | [✅](pages/plans/loading.html) | [✅](pages/plans/empty.html) | [✅](pages/plans/error.html) |  |  |  |  |  |  |  | [✅](pages/plans/limit.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-025`, `L2-026`, `L2-027`, `L2-028`, `L2-029`, `L2-031`, `L2-075`, `L2-076`, `L2-078`, `L2-079`, `L2-080`, `L2-082`, `L2-083`, `L2-085`, `L2-086`, `L2-089`, `L2-109` |
| Household (`household`) | [✅](pages/household/default.html) | [✅](pages/household/loading.html) | ➖ | [✅](pages/household/error.html) |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | [✅](pages/household/edge.html) |  |  |  | `L2-018`, `L2-064`, `L2-065`, `L2-066`, `L2-072`, `L2-075`, `L2-076`, `L2-078`, `L2-079`, `L2-080`, `L2-082`, `L2-083`, `L2-085`, `L2-086`, `L2-089`, `L2-109` |
| Unavailable (`unavailable`) | [✅](pages/unavailable/default.html) | ➖ | ➖ | ➖ |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  |  | `L2-076`, `L2-077`, `L2-078`, `L2-085` |

### Dialogs

| Screen | default | busy | invalid | edit | failed | Requirements |
|---|---|---|---|---|---|---|
| Add or change a plan (`plan-editor`) | [✅](dialogs/plan-editor/default.html) | [✅](dialogs/plan-editor/busy.html) | [✅](dialogs/plan-editor/invalid.html) | [✅](dialogs/plan-editor/edit.html) | [✅](dialogs/plan-editor/failed.html) | `L2-025`, `L2-026`, `L2-028`, `L2-029`, `L2-049`, `L2-081`, `L2-087`, `L2-088`, `L2-089` |
| Remove plan (`remove-plan`) | [✅](dialogs/remove-plan/default.html) | [✅](dialogs/remove-plan/busy.html) | ➖ |  | [✅](dialogs/remove-plan/failed.html) | `L2-028`, `L2-081`, `L2-087`, `L2-088`, `L2-089` |
| Delete household (`delete-household`) | [✅](dialogs/delete-household/default.html) | [✅](dialogs/delete-household/busy.html) | ➖ |  | [✅](dialogs/delete-household/failed.html) | `L2-070`, `L2-071`, `L2-081`, `L2-087`, `L2-088`, `L2-089` |
| How sure are we? (`how-sure`) | [✅](dialogs/how-sure/default.html) | ➖ | ➖ |  |  | `L2-043`, `L2-081`, `L2-087`, `L2-088`, `L2-089` |

### Notifications

| Screen | info | success | warning | danger | with-action | stacked | Requirements |
|---|---|---|---|---|---|---|---|
| Today message (`today-toast`) | [✅](notifications/today-toast/info.html) | [✅](notifications/today-toast/success.html) | [✅](notifications/today-toast/warning.html) | ➖ |  |  | `L2-029`, `L2-030`, `L2-038`, `L2-074`, `L2-081`, `L2-088` |
| Plan message (`plan-toast`) | [✅](notifications/plan-toast/info.html) | [✅](notifications/plan-toast/success.html) | ➖ | ➖ | [✅](notifications/plan-toast/with-action.html) | [✅](notifications/plan-toast/stacked.html) | `L2-028`, `L2-029`, `L2-081`, `L2-088` |

<!-- coverage:end -->
