## Shared picker review · 16 December 2026

[Event pick list](components/event-pick-list.html) now includes the filter sidebar, removable criteria, query suggestions, numbered choices, readiness and selection tray. The [source design in the mock guide](../mocks/README.md#shared-picker) uses a sun wash. Oggio uses its accent surface and existing contrast pairs. Since 17 December the picker fills the window with `.dialog--full`. No new token is needed. The example score cutoff is optional. Cover descriptions gate Welcome only.

## Tokens

- `tokens/tokens.css` is the source of truth; `tokens/tokens.json` is the DTCG export; `tokens/contrast-pairs.json` lists the checked pairs.
- `assets/components.css` is the product stylesheet. `assets/ds.css` and `assets/ds.js` only style these pages.

## Changing the system

Edit `tokens/tokens.css`, `assets/components.css` or `src/specs/`, then:

```sh
python docs/design-system/src/build.py
python .claude/skills/extracting-design-systems/scripts/tokens_to_json.py docs/design-system/tokens/tokens.css
python .claude/skills/extracting-design-systems/scripts/check_contrast.py docs/design-system/tokens/tokens.css
python .claude/skills/extracting-design-systems/scripts/check_design_system.py docs/design-system
```

The HTML pages and this README are generated; do not edit them by hand. The mocks link the tokens and components directly.

## Drift found in the mocks

| Mock | Issue | Resolution |
|---|---|---|
| Every page below 576px | `@media (min-width: 36rem) { .event …` in `ui.css` was never closed, so household rows, plan rows, month calendar, sheet and toast styling and the welcome additions applied only from 576px. | Brace closed. Phone layouts now match the intended design. |
| setup-travel/submitting | The disabled slider looked enabled. | Disabled style (45% opacity). |
| today/loading | (Caught while porting) `.only-md` must come after component display rules. | Utilities live at the end of `components.css`. |
| none | `.input--sm` and `--lg`, `.dialog__panel--lg` and `.skeleton--circle` were overridden by later rules and did nothing. | Modifiers now follow their base rule. |
| none | `.select` lost the padding that keeps text clear of its arrow. | Restored. |
| none | `.btn--lg` renders the same as the default button since buttons became 48px. | Kept as a marker for the page's main action. |
| none | Primary tints were `color-mix()` in component CSS. | Tokens `--color-bg-rail`, `-rail-hover`, `-row-hover`, `-bar`. |
| ahead/month | Early-look and verified dots were hard to see on the selected day (2.3:1). | All dots on the selected day use the on-accent colour; the day panel names the confidence. |
| submitting states | Disabled toggle chips and option cards looked enabled. | Disabled style (45% opacity). |
| none | `.event` was trapped inside the unclosed media block. | Applies at every width. |
| several | Literal sizes (15px copy, wordmark and welcome title sizes, column widths). | Type, size and layout tokens. |
| none | The two dark blocks differed: the system-preference block missed brand, solid-status and shadow overrides. | Identical blocks. |

## Changelog

**19 December 2026: carousels from tags and queries.** No token changed value and no contrast pair was added (L2-412 to L2-414).

- New [Carousel film card](components/carousel-film.html) and [Carousel restaurant card](components/carousel-place.html), built as `og-carousel-film` and `og-carousel-place`. Both are the event card's box, sizes, focus ring and tokens; their pill is the event card's Free label, now also named `.event-card__kind`.
- New [Tag and query source](components/tag-source.html): the editor parts of a carousel "From tags" or "From a query". `assets/admin.css` gained `.adm-tagchosen`, `.adm-tagpick`, `.adm-show`, `.adm-querysource` and `.adm-previewcount`.
- [Event carousel](components/event-carousel.html) can hold an event, a film and a restaurant in turn. [Carousel row](components/carousel-row.html) names the new kinds and the "Needs a tag" flag.

**19 December 2026: query suggestion.** No token changed value (L2-405).

- New [Query suggestion](components/query-suggestion.html): Ask in plain words, Write query, the suggested query in code type, Copy and Use query.
- `assets/admin.css` gained `.pick-ask-panel`, `.pick-ask-go`, `.pick-suggestion`, `.pick-code` and `.pick-done`. The icon set gained `copy` in the mocks and in `og-icon`. One contrast pair added: success text on the subtle background, 4.61:1 in light.

**18 December 2026: hide similar.** No token changed value and no page moved (L2-404).

- `assets/admin.css` gained the `adm-hide` section: titles to tick with their counts, and the condition they add. The dialog itself is [Dialog](components/dialog.html) with [Checkbox](components/checkbox.html); no component was added.

**18 December 2026: the Swipe view of Admin Events.** No token was added or changed value and no page moved (L2-407 to L2-411).

- Three components added for Oggio Admin: [View switch](components/view-switch.html), the “List” and “Swipe” radio group in the Events heading; [Swipe deck](components/swipe-deck.html), the tag bar, the progress line, the card with its stamps, the message, “Skip”, “Undo last swipe” and “Tag”, and the end of the round; and [Inline image control](components/inline-image.html), “Generate image” on a row and on the card with its preview, “Save image”, “Discard” and its alerts.
- `assets/admin.css` gained the `view-switch`, `swipe-deck` and `inline-image` sections. Every toggle and button in them is 44px high around a 32px pill; “Skip” and “Tag” are 56px. Below 992px the View switch shows its icons alone. On a row the image control is the last item of the tags line, so a row at rest keeps its height.
- The deck’s glow is one custom property, `--swipe-glow`, set from existing colour tokens by `data-glow` on the stage. The plain CSS drawing is what is documented; the graphics of L2-411 read the same tokens.
- One contrast pair added: the tag rule message on the tag bar (`--color-danger-fg` on `--color-bg-subtle`).

**18 December 2026: tag colours.** Twelve tokens added and no page moved (L2-398 to L2-400).

- `--color-tag-{sand,sun,leaf,sky,rose,ink}-bg` and `-fg`, in the light and the dark theme, each pair 4.5:1 or more. [Tag](components/tag.html) gained the Colours variant.
- `assets/admin.css` gained `.adm-tag--{colour}` and the `tag-manage` styles: the Manage tags list, colour swatches, the tag preview and the merge line.

**18 December 2026: tags.** No token changed value and no page moved (L2-391 to L2-395).

- Three components added for Oggio Admin: [Tag](components/tag.html), a staff label shown as a neutral chip; [Tag field](components/tag-field.html), a combobox that suggests tags in use; and [Tag filter](components/tag-filter.html), must-have and leave-out tags with “All of them” or “Any of them”.
- `assets/admin.css` gained the `tag`, `tag-list`, `tag-field`, `tag-filter` and `tag-finder` sections. Admin navigation gained “Tags” after Collections.

**17 December 2026: generated images.** No token changed value and no page moved (L2-363 to L2-367).

- Two components added. For Oggio Admin: [Generate image panel](components/generate-image-panel.html), the prompt, the two options, the change field and the note, at 4:3 for an event and 21:9 for a hero. For families: [Illustration label](components/illustration-label.html), the solid chip on a generated picture.
- [Image gallery](components/image-gallery.html) gained the “Generated” chip and the tile split into “Upload” over “Generate”. [Image details](components/image-details.html) gained the “Made with Nano Banana” box. [Hero picker](components/hero-picker.html) gained “Generate one”, the generating sheet and the chip in the library. [Photo gallery](components/photo-gallery.html) and [Collection hero](components/collection-hero.html) show where the label goes.
- `assets/admin.css` gained the `generate-image-panel` section and `assets/components.css` the `illustration-label` section. The photo gallery’s cover now sits in `.photo-gallery__frame`, so the label can be placed on it.
- `tokens/contrast-pairs.json` gained four pairs: accent text on the subtle and the sheet surfaces, the picked ring on the sheet, and a link in a sheet.
- Eight pages each gained the second do and don’t that `check_spec.py` asks for: [Similar events](components/similar-events.html), [Similar event card](components/similar-card.html), [Source list](components/source-list.html), [Source attention](components/source-attention.html), [Activity chart](components/activity-chart.html), [Source wizard](components/source-wizard.html), [Film feed](components/film-feed.html) and [Run report](components/run-report.html).

**17 December 2026: setup’s answers.** No token changed value and no page moved. The controls were measured against the design.

- [Chip group](components/chip-group.html): faith is now tiles of one size (`.chip-tiles`, `.chip--tile`), with the check at the right. They replace `.chip--lg` and `.chip-grid`, which no mock used.
- [Add button](components/add-button.html): 48px with a pale dashed edge, under the child cards and the weekly plans. Both used a solid tile.
- [Button](components/button.html): a tile has a field’s height and corners, because it stands beside one. [Divider](components/divider.html): “or” loses its rules from MD. [Status pill](components/status-pill.html): it takes the button’s place and size.
- [Choice card](components/choice-card.html), [Child card](components/child-card.html), [Age stepper](components/age-stepper.html), [Slider](components/slider.html) and [Reach figure](components/reach-figure.html): sizes, colours and gaps of the design.

**17 December 2026: Collections.** No token changed value and no page moved.

- Fourteen components added. For Oggio Admin: [More tab](components/more-tab.html), [Collection row](components/collection-row.html), [Collection editor](components/collection-editor.html), [Hero picker](components/hero-picker.html), [Section list](components/section-list.html), [Page preview](components/page-preview.html), [Collection source](components/source-panel.html) and [Email settings](components/email-settings.html). For families: [Collection hero](components/collection-hero.html), [Collection page](components/collection-page.html), [Collection carousel](components/collection-carousel.html), [Featured pick](components/featured-pick.html), [Signup box](components/signup-box.html) and [Collection email](components/collection-email.html). Share on a collection page opens the event page’s [Share sheet](components/share-sheet.html), which now shows a collection’s preview too.
- `assets/admin.css` gained the eight admin sections and `assets/components.css` the six family sections, each named after its component.
- Four shared rules changed:
  - The admin bottom navigation has five tabs: Events, Carousels, Collections, Home page and More. Its columns share the width but never get narrower than their label. This replaces the five-item rule added with Sources.
  - `.toast__body` gained `min-width: 0` and `overflow-wrap: anywhere`, so a long message wraps instead of pushing the close button out of a 320px toast.
  - `.adm-picks` and the children of an editor's form gained `min-width: 0`, so a long caption no longer widens the editor past a 320px screen.
  - `.adm-pending--wrap` lets the collection editor's three buttons keep their labels and wrap on a small phone. The Home page's publish bar is unchanged.
- `tokens/contrast-pairs.json` gained one pair: tab labels on the bottom navigation bar.

| Mock | Issue | Resolution |
|---|---|---|
| admin-collections (phone) | With Collections the admin bar would need six tabs. | Sources and Admins moved under More. |
| admin-collection | The design had no bar for a draft with nothing unsaved. | The bar stays, with Publish only (L2-330). |
| admin-collection-hero | The design's middle crop option was “center”. | “Middle”, to match Top and Bottom. |
| admin-collection/email | The design showed an open rate. | Not built: Oggio's emails carry no tracking (L2-339). |
| collection | The design laid the band at 75% ink over the photo. | The band is solid, so the name keeps its contrast on any picture. |
| collection | The standard focus ring is 1.6:1 on the ink signup box. | Inside the box the ring uses `--color-fg-inverse`. |

**17 December 2026: You may also like.** Two tokens added, `--carousel-card-similar` and `--carousel-card-similar-sm`, for the width of its cards (L1-036).

- Two components added from the [event mocks](../mocks/pages/event/default.html): [Similar events](components/similar-events.html), the row, and [Similar event card](components/similar-card.html).
- The row is the [Event carousel](components/event-carousel.html) with `.carousel--similar`. It replaces “More like this nearby”, so `.event-more__grid` and `.event-mini` are gone.

**17 December 2026: event pages.** No token changed. Six components added from the [event mocks](../mocks/README.md#event-pages) (L1-034).

- [Photo gallery](components/photo-gallery.html), [Fact list](components/fact-list.html), [Status banner](components/status-banner.html), [Action bar](components/action-bar.html), [Event panel](components/event-panel.html) and [Share sheet](components/share-sheet.html).
- [Event card](components/event-card.html) is now one link to the event page, with the organiser’s listing and Share beside it. `.event-link` makes a card’s title that link on a pick, an outing and an Explore result.
- The page layout is the `layout: event page` section of `components.css`. The Admin details page reuses the carousel editor’s form and adds `.adm-fieldset` to `admin.css`.
- Icons added: ban, bus, message-circle and more-horizontal.

**16 December 2026: remaining product styles.** No token or style changed and no page moved.

- Variants added for styles that had no specimen: form group on [Form layout](components/form-layout.html), range scale on [Slider](components/slider.html), grouped answers on [Row link](components/row-link.html) and the side panel on [Welcome screen](components/welcome-screen.html).
- [Layout](foundations/layout.html) lists the page templates.

**16 December 2026: Admin score.** No token, style or existing page changed.

- Three components added: [Score panel](components/score-panel.html), [Score factors](components/score-factors.html) and [Score swing notice](components/score-swing.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Admin roster.** No token, style or existing page changed.

- Two components added: [Member row](components/member-row.html) and [Role choice](components/role-choice.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Home page publishing.** No token, style or existing page changed.

- Three components added: [Home preview](components/home-preview.html), [Event chooser](components/event-chooser.html) and [Publish bar](components/publish-bar.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Event images.** No token, style or existing page changed.

- Two components added: [Image gallery](components/image-gallery.html) and [Image details](components/image-details.html). [File upload](components/file-upload.html) gained the photo drop button and queue.
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Sources.** No token, style or existing page changed.

- Four components added: [Source list](components/source-list.html), [Source attention](components/source-attention.html), [Activity chart](components/activity-chart.html) and [Source wizard](components/source-wizard.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Admin shell pieces.** No token, style or existing page changed.

- Four components added: [Admin logo](components/admin-logo.html), [Account menu](components/account-menu.html), [Status flag](components/status-flag.html) and [Admin back link](components/back-link-admin.html).
- `assets/admin.css` names their sections. Only comments were added.

**16 December 2026: Admin event imports.** No token changed value, no style changed and no page moved.

- Five components added from the import mocks: [File upload](components/file-upload.html), [Import progress](components/import-progress.html), [Import stats](components/import-stats.html), [Import table](components/import-table.html) and [Import checks](components/import-checks.html).
- One pattern added: [Importing events](patterns/imports.html). The dialog, notification, table, feedback and empty-state patterns now cite the import mocks.
- `assets/admin.css` names its import sections. Only comments were added.
- “With errors” and “Duplicate” use the status flag's neutral style.
- [Importing events](patterns/imports.html) also shows the file format help.

**15 December 2026: grouped onboarding components.** No token changed value. The one-question mocks were replaced by seven grouped screens, so every `sources` link to `setup-name`, `setup-home`, `setup-partner-*`, `setup-child-*`, `setup-cars` and `setup-travel` now points to `setup-about`, `setup-partner`, `setup-children`, `setup-driving` or `household-edit`.

- Six components added: [Choice card](components/choice-card.html), [Age stepper](components/age-stepper.html), [Person fields](components/person-fields.html), [Child card](components/child-card.html), [Reach figure](components/reach-figure.html) and [Edit answer](components/edit-answer.html). Their CSS is new sections of `assets/components.css`, with `form-group`, `range-scale` and `answers-group` beside them.
- [Onboarding shell](components/onboarding-shell.html): shows “n/m” after the progress bar below LG and “n of m” below the step list from LG. Only the answers scroll. Tab reaches Skip before Continue. Keep the polite count (`.onboard__live`) mounted before the first update.

**15 December 2026: carousel components extracted.** No token changed value and no page moved.

- Five components added from the carousel mocks: [Event card](components/event-card.html), and in a new group, Oggio Admin: [Carousel row](components/carousel-row.html), [Admin banner](components/admin-banner.html), [Suggestion card](components/suggestion-card.html), [Event pick list](components/event-pick-list.html) and [Carousel preview](components/carousel-preview.html).
- One pattern added: [Browsing more events](patterns/browsing.html), the section under today's picks and its See all page in every state.
- The event card's styles moved out of the Event carousel section of `assets/components.css` into their own `component: event-card` section. No rule changed.
- `assets/admin.css` now names its carousel sections (`component: carousel-row`, `admin-banner`, `suggestion-card`, `event-pick-list`, `carousel-preview`), so admin components get the same token table as the rest. One rule was added: `.adm-row:has(.adm-open[data-state="hover"])`, to show the hover state on a documentation page.
- `src/mockparts.py` lifts each specimen on these pages out of the built mock, so a specimen cannot drift from its mock. Rebuild the mocks before the design system when a carousel mock changes.
- Admin component pages load `assets/admin.css` after `components.css`. Their specimens sit in `.adm` with the app grid switched off.

**15 December 2026: Today carousels.** No existing token changed value and no page moved.

- One component added: [Event carousel](components/event-carousel.html) (the carousel, its wide size, the event card and the See all grid).
- `tokens/tokens.css` gained six tokens for the card widths and image ratio: `--carousel-card`, `-sm`, `-wide`, `-wide-sm`, `-end` and `--carousel-ratio`.
- `assets/components.css` gained the `event-carousel` section, which also holds the “Everything else on today” section and the back link.
- `assets/admin.css` gained the Carousels list, the AI suggestion cards, the carousel editor with its preview, and the Add events sheet. The admin bottom navigation has four tabs.

| Mock | Issue | Resolution |
|---|---|---|
| today/default | The design sets card widths, gaps and image ratios as Tailwind literals. | Carousel tokens and the spacing scale. |
| today/default | The design puts the price in the card's text line and nothing for the score. | The Oggio score sits on the photo's top-right corner, opposite the Free label. |
| today/default | Hidden text inside the scrolling track widened the page. | The track is the containing block for its content. |

**15 December 2026: Oggio score.** No token changed value and no page moved.

- Two components added: [Oggio score](components/oggio-score.html) (mark, badge and the Reviewed by Oggio pill) and [Score breakdown](components/score-breakdown.html) (score card and factor list).
- `assets/components.css` gained the `oggio-score` and `score-breakdown` sections, plus a `concept` section that lays out the score explainer page.
- `assets/admin.css` gained the score column, the event's Images and Score tabs, the score page, the held-change notice and the override sheet. The event list has one more column from LG.
- `tokens/contrast-pairs.json` gained 10 pairs for the marks, the score card, and the code panel.
- Dialogs, tables and lists, and notifications now cite the score mocks as sources.

| Mock | Issue | Resolution |
|---|---|---|
| score-concept | The design's code panel used fixed hex colours for the surface and syntax. | `--color-bg-inverse` and `--color-fg-inverse`; keywords are bold, comments dimmed. |
| admin-events (phone) | Image count and status ran together as “1Published”. | Each is its own item in the summary line. |

## Open issues in the mocks

Not changed; they are behaviour or content decisions.

- Sources shows Failed in the neutral flag, while imports show Failed in red.
- The Add a source steps mark the current step by its fill only.
- The import mocks use sample places in Sussex, England (Hove, Brighton) and prices in pounds; the product is for Ottawa.
- Toasts, including Undo, close after 4.5 s (a WCAG 2.2.1 risk).
- Invalid-field states say focus moves to the message, but `.field__error` cannot take focus.
- Failed remove and delete dialogs put focus on the destructive button.
- Delete household's busy state has no `aria-busy`, unlike Remove plan's.
- Busy buttons hide their "Saving…" label behind the spinner.
- Truncated plan titles and places rely on `title` only.
- Picks use 12-hour times and plan rows 24-hour times.

## Verification

Run on 13 December 2026:

- `check_mocks.py docs/mocks`: 26 screens, 128 mocks, 0 errors.
- Mock screenshots (128 mocks × 360, 768, 1280 px × light, dark) compared pixel by pixel with the old CSS plus the closing brace: the intended differences are the disabled slider, disabled chips and option cards while submitting, and calendar dots on the selected day.
- `check_contrast.py`: every pair passes in both themes.
- `check_design_system.py`: 0 errors, 0 warnings.
- Every documentation page opened at 360 and 1280 px in both themes: no sideways scroll, no failing live contrast ratio, no script errors.

Run on 15 December 2026, after the Oggio score update:

- `check_mocks.py docs/mocks`: 45 screens, 299 mocks, 0 errors, 0 warnings.
- `check_contrast.py`: 142 pairs pass in both themes.
- `check_design_system.py`: 0 errors, 0 warnings.
- The two new component pages and the index opened at 360 and 1280 px in both themes.

## Known limits

- Fonts are named, not shipped; system stacks stand in.
- `select`, `switch`, `table`, `menu`, `tabs`, `breadcrumb`, `pagination` and `tooltip` are core-set components no mock uses yet.
- The Angular app in `frontend/` has not adopted these styles.
- The carousel form layout (`.adm-editor`, `.adm-form`, kind and size choices) and the Add events sheet have no component pages; they compose [Form field](components/form-field.html), [Radio group](components/radio-group.html), [Dialog](components/dialog.html) and the pages above.

## Canadian theatres · December 2026

The [browsing pattern](patterns/browsing.html) adds a location-free film row and a [film detail](../mocks/pages/film/default.html). The [feed preview](../mocks/pages/admin-film-feed/default.html) shares the row. Films is the sixteenth interest. The Canadian design reuses existing colour, spacing and type tokens without changing their values.
