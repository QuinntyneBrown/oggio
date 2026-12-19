# Swipe through events

[Issue 772](https://github.com/QuinntyneBrown/oggio/issues/772) · [Events design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=wE29xa2zP5EaRRw46wkpkE) (`view`, `swipeTags`)

## Overview

The **Events** screen of Oggio Admin lists every event an editor can curate ([Find an event](../find-an-event/README.md)). Reviewing and tagging many events from that list is slow: each row is small, and a tag or an image takes several presses.

**Swipe** is a second view of the same screen. It shows the events of the list one at a time as a large **card**. A **swipe** is one decision about the top card: right or left. A right swipe adds the **picked tags**, the tags pressed in the **tag bar** above the card, saves them and shows the next event. A left swipe skips the event. The **deck** is the ordered set of events being swiped, taken from the list as it is searched and filtered. **Undo** goes back one swipe and takes off exactly what that swipe added.

Events with no image, or a poor one, turn up during the same pass. The **image control** generates a picture for one event in place, on a row of the list and on the card, shows it as a **preview**, and stores it only on "Save image".

The card effects are drawn by a **stage**: a canvas behind the card that uses Three.js on WebGPU, on WebGL, or is replaced by plain CSS. All text and buttons are ordinary page content.

The same view and the same image control serve Restaurants ([issue 775](https://github.com/QuinntyneBrown/oggio/issues/775)) and Films ([issue 776](https://github.com/QuinntyneBrown/oggio/issues/776)), so the parts below know an **item** with a title, lines, tags and a picture, not an event.

## Description

### The parts

| Part | File in `frontend/projects/admin/src/app` | What it does |
|---|---|---|
| `Events` | `events.ts`, `events.html` | Holds the "View" switch, deals the deck from `results`, turns a row into a `SwipeItem`, and writes saved tags and images into `EventList`. |
| `Deck` | `swipe/deck.ts` | The deck as signals: the order, the position, the history of swipes and the tallies. No DOM and no requests. |
| `SwipeView` | `swipe/swipe-view.ts`, `.html`, `.scss` | The tag bar, the progress line, the stage, the card, the buttons and the messages. Saves tags through a function the page gives it. |
| `SwipeCard` | `swipe/swipe-card.ts` | The top card. Follows a drag, shows the stamps, and plays the fly-off and the return. |
| `swipeKey` | `swipe/swipe-keys.ts` | Reads a key press and the focused element, and answers `left`, `right`, `undo` or nothing. |
| `InlineImages` | `swipe/inline-images.ts` | The image work of the page: one state per item, held outside the rows and the card. |
| `InlineImage` | `swipe/inline-image.ts` | The buttons and the alert of the image control. |
| `createStage` | `swipe/stage.ts` | The Three.js stage. Loaded with `import()` when Swipe first opens. |

`SwipeItem` is `{ id, title, image, lines, tags, status, prompt }`. `Events` builds one from an `eventRow`: the cover, "{day} {date} · {time}", the venue, the event's tags from `tagsOf`, and "Published" or "Draft".

### The deck

`Events.view` is `list` or `swipe`. It is read from `view` in the address and written back with the search, as `show`, `q` and `query` are. The switch is two native radio buttons in a `radiogroup` named "View", so the arrow keys move between them; `og-segmented-control` is a tab list and would say the wrong thing. Below 992 px each shows its icon alone and keeps its name. Both views sit inside the same `og-tabs` and `og-load-state`, so loading, a failed load and "No events match" are the list's own states in either view. While the list loads in Swipe, `og-load-state` shows one blank card.

`Events.deckKey` is a string made of the search words, the tab, the applied query and the tag filter. `SwipeView` deals `Deck` from the IDs of `results` when the key changes and when the list first has rows, and not when `results` changes for any other reason. A tag saved by a swipe may take an event out of `results`, for example under `NOT tag = "Date Night"`; the deck keeps it. Each card is looked up by ID in every row of the list, so a card shows the tags and the cover as they are now.

`Deck` holds `order`, `at` and `history`. Each history entry is `{ id, direction, added }`. `step` appends an entry and moves on. `back` removes the last entry and returns it. `restart` clears the history and goes to the first card. The progress line reads from it: "{at + 1} of {order.length}", the bar at `at / order.length`, and "{tagged} tagged · {skipped} skipped", where tagged counts entries that added a tag and skipped counts left swipes. Past the last card the stage shows the end of the round.

Only the top card and the two after it are rendered. Nothing is requested while swiping: `EventList` read every event when the page opened (L2-403).

"Details" on the card opens the event's details page. `Events.remember` already records the opened event (L2-402). On return with `view=swipe`, `SwipeView` starts the deck at that event.

When the event came from a listing, `AdminEvent.Url` carries the organiser's link from `Listing.Url`, and the list gives it as `url`. `Events.swipeItems` passes it on as `SwipeItem.site` when it is an `http` or `https` address, and `SwipeCard` shows "Organiser site" before "Details", opening it in a new tab with `rel="noopener noreferrer"`. The sample event and an editor's event without a link have none, and no link shows. As with "Details", a press on the link is the link's and never starts a drag (L2-407 criterion 11, [issue 795](https://github.com/QuinntyneBrown/oggio/issues/795)).

### Tagging

The tag bar lists `TagCatalogue.tags`, the tags in use, most used first, as toggle buttons with `aria-pressed`. A pressed tag takes its colour from `og-tag`. `Events.swipeTags` holds the picked tags, so they survive a change of view. "New tag" runs `cleanTag` and `tagProblem` from `@oggio/components`: valid text joins the bar pressed, text that matches a tag in use presses that tag, and invalid text shows the rule it broke.

A right swipe with picked tags works out `added`, the picked tags the event does not carry (`hasTag`). With none to add, nothing is sent and the message reads "Already tagged {A, B}". Otherwise `SwipeView` starts the save and the fly-off together and waits for both:

- Saved: `Events.retag` writes the stored tags into the event's facts, as a row's Tags field does (L2-406). `Deck.step` records `added`. The message reads "Tagged {A, B}" with "Undo". `TagCatalogue.reload` picks up a tag that is new.
- Failed: the card returns to the middle, `Deck` does not move, and an alert reads "Tags weren’t saved. Try again."

The save is `PUT /api/admin/tags/event/{id}` with the event's tags and `added`. It replaces the set, as every other tag save does.

A right swipe with no picked tag and a left swipe call `Deck.step` with nothing added. The first also sets the bar to "Pick tags first. A right swipe only moves on." and shakes it once.

Undo calls `Deck.back`. When the entry added tags, `SwipeView` first saves the event's tags without them; only when that succeeds does the deck go back, and the message reads "Removed {A, B}". When the save fails the deck stays and the alert reads "Couldn’t undo. Try again."

Messages show in the stage, above the card, in a `role="status"` region. Failures use `role="alert"`.

### Ways to swipe

`SwipeCard` listens for pointer events on the card. A sideways drag moves and turns the card with a CSS transform; `touch-action: pan-y` leaves vertical scrolling to the browser. On release, 120 px or a speed over 650 px a second is a swipe. Less returns the card. The stamps fade in with the distance. A press that starts on a button, a link or the image control never starts a drag.

"Skip", "Undo last swipe" and "Tag …" call the same `swipe` and `undo` as a drag. `swipe(direction)` asks `SwipeCard.fly`, which resolves when the card has left, at once with reduced motion. One flag, `busy`, is set from the start of a swipe to the end of its save and motion; while it is set, swipes and undo return without doing anything.

`SwipeView` listens for `keydown` on the document while it is shown. `swipeKey` answers nothing when Ctrl, Alt or Meta is held, and when the focused element is, or is inside, an `input`, `textarea`, `select`, an editable element, a `radiogroup`, a `tablist`, a `menu`, a `listbox`, a `dialog` or `[data-no-swipe-keys]`, which the image control carries. Otherwise `<`, `,` and Left Arrow are `left`; `>`, `.` and Right Arrow are `right`; `u` and `U` are `undo`.

The line that explains the keys is hidden with `@media (hover: none)`.

### An image in place

`InlineImages` belongs to the page, not to a row. Rows of the list are created and destroyed by `VirtualRows` as the page scrolls, and the card is replaced at each swipe, so neither can own work that outlives them. It keeps a map from item ID to a state:

| Phase | Shown |
|---|---|
| `idle` | "Generate image" or "Regenerate image" |
| `generating` | "Generating…", disabled, and a veil over the picture |
| `preview` | The picture in place, "Save image" and "Discard" |
| `saving` | "Save image" shows it is working and "Discard" is disabled |
| `saved` | "Image saved" for 2.5 seconds beside the generate button, then `idle` |

Any phase may carry an `error`, shown as an alert under the buttons until the next press.

The store knows nothing of events. The page gives the control an `InlineSource` with two functions. `Events.imageSource.make(prompt)` posts the prompt to `POST /api/admin/generated-images` with `kind: "event"` and `count: 1` and answers the one option. `keep(id, picture)` posts it to `POST /api/admin/events/{id}/images/generated` with `cover: true`; the answer is the event, which `EventList.update` puts in the list without reading it again. `generate(id, make)` keeps what `make` answers as the preview, and `save(id, keep)` keeps the preview. `drop(id)` forgets an item's preview and ignores a picture still on its way: "Discard" calls it, and `SwipeView` calls it when a card is swiped away. Each piece of work is numbered, so an answer to work that was dropped changes nothing. `clear()` drops every preview; `Events` calls it when the view changes. Leaving the page destroys the store.

`InlineImage` shows the buttons for one item and carries `data-no-swipe-keys`. `SwipeCard` starts no drag from a press inside it. While it works, the generate button is marked `aria-disabled` and not disabled, so it keeps the focus. It moves focus to "Save image" when the preview arrives and to the generate button after a save or a discard. The row and the card read the same state to draw the veil and the preview in the picture's place.

The control shows only when the session reports `imageGeneration` (L2-366 criterion 1).

On the server, `AdminGeneratedImagesController.Asked` gains `Count`. `GeneratedImages.Generate` sends one request to the model for 1 and two for 2 or none, and refuses any other value with 400. The limits count one request either way. `AdminEventsController.UseGenerated` gains `Cover`. With it, the image's alt text is the model's sentence, or "Illustration for {title}" cut to 140 characters when the model wrote none, and the image becomes the cover. Without it the action behaves as before.

### Graphics

`SwipeView` renders the card, the stamps, the two cards behind and a glow with CSS first. After its first render it imports `stage.ts`, which the bundler places in its own chunk with Three.js, and calls `createStage(host, { reduced })`. `createStage` first asks `capable()` what the browser can draw with: `webgpu` when `navigator.gpu` gives an adapter that is not a fallback adapter, `webgl` when a WebGL 2 context can be made with `failIfMajorPerformanceCaveat` and its renderer is not a software one (SwiftShader, llvmpipe), and nothing otherwise. With nothing it rejects before Three.js is imported, so that browser never downloads it. Software rendering is refused because it makes the whole page slow and the CSS looks nearly the same. Otherwise it imports Three.js, builds a `WebGPURenderer`, with `forceWebGL` for `webgl`, and waits for `init()`. It rejects when neither backend starts or 5 seconds pass; a stage that finishes starting after those 5 seconds is disposed at once. On success the stage element's `data-renderer` becomes `webgpu` or `webgl`, the CSS stack and the card's own glow stand down, and the canvas draws them. On failure it stays `css`. When the browser takes the context or the device away after the start, or frames stay later than 50 ms for about two seconds, the stage calls `lost`, and `SwipeView` disposes it and goes back to `css`. Either way the stage element then carries `data-stage="ready"`, so a check can wait for the outcome.

The canvas is the first child of the stage, behind the DOM card. It draws three things:

- **The stack.** One rounded shape per upcoming card with its picture as a texture, placed by the same `slot` rule the CSS stack uses: 5% smaller and 12 px higher for each place back. A picture that cannot be loaded leaves the shape the paper colour.
- **The glow.** One plane with a radial falloff. Its colour moves from the brand accent to the colour of the first picked tag as the card goes right, green with no picked tag, and to red as it goes left. The CSS glow follows the same rule, and the stage element names the token in `data-glow` while the card is dragged.
- **The burst.** 140 instanced particles thrown from the card's edge in the colours of the tags a swipe added. `data-bursts` on the stage element counts them.

Nothing in the scene writes depth, so each mesh has a fixed draw order: the glow, then the cards from the deepest forward, then the particles.

`SwipeView` tells the stage what it needs through the `Stage` interface: `layout` when the stage or the card changes size, `setDrag` from the card's `moved` output, `setPointer` as the pointer crosses the stage, `setStack` when the deck moves and `burst` after a tagging swipe is saved.

Colours are read from the page's CSS tokens (`--color-brand-accent`, `--color-success-fg`, `--color-danger-fg`, `--color-bg-surface`, `--color-bg-subtle`, `--color-border-default` and the `--color-tag-*` pairs) by resolving each on a hidden element, so the dark theme follows. They are read again when the theme changes under an open page. The canvas is `aria-hidden`, has `tabindex="-1"` and `pointer-events: none`. A card's texture is disposed when the card leaves the stack, so a long pass holds three pictures at most. The render loop stops and every geometry, material and texture is disposed when `SwipeView` is destroyed. The pixel ratio is at most 2.

A released card moves with a spring: the CSS `linear()` easing overshoots and settles, back to rest or off the stage. With `prefers-reduced-motion: reduce`, `SwipeCard` does not tilt or fly, the stage eases nothing, the camera does not follow the pointer, no burst plays, and the change of view is not animated. Otherwise the change between List and Swipe uses `document.startViewTransition` where the browser has it.

### Decisions

| Question in the issue | Decision |
|---|---|
| What prompt does the image control use, and how many options? | The prompt the Images page drafts (L2-364 criterion 2), unseen. One option. Editing the prompt, two options and "Change something" stay on the Images page. |
| Where does the alt text come from? | The model's sentence, as for any generated image. Without one, "Illustration for {title}", so the picture can be the cover. |
| What happens to the earlier image? | It stays in the gallery. The new picture becomes the cover. |
| Can several rows generate at once? | Yes. Each item has its own state. The server's limits of 3 a minute and 40 a day apply and are shown when reached. |
| What happens to an unsaved preview? | It is dropped, without a warning, when its card is swiped away, the view is switched or the page is left. Scrolling keeps it. The draft expires on the server after an hour. |
| How does Swipe load a long list? | It does not load: it walks the list the page already holds and renders three cards. |
| Can the tag bar create a tag? | Yes, with "New tag". The tag exists once a swipe puts it on an event. |
| When is Three.js loaded? | On the first opening of Swipe, as a separate chunk. `three` is pinned to the design's 0.170.0. |
| What do a touch screen and a narrow window show? | The same view. The card is at most 380 px wide, the drag works with a finger, the buttons are 56 px high, and the line about keys is hidden. |

**Mocks** — [List with the “View” switch](../../../mocks/pages/admin-events/default.html) · [Swipe](../../../mocks/pages/admin-events/swipe.html) · [Tags picked](../../../mocks/pages/admin-events/swipe-tags.html) · [New tag](../../../mocks/pages/admin-events/swipe-new-tag.html) · [Tag too long](../../../mocks/pages/admin-events/swipe-new-tag-invalid.html) · [Nothing picked](../../../mocks/pages/admin-events/swipe-nudge.html) · [Dragged right](../../../mocks/pages/admin-events/swipe-drag-right.html) · [One tag](../../../mocks/pages/admin-events/swipe-drag-one.html) · [Next](../../../mocks/pages/admin-events/swipe-drag-next.html) · [Dragged left](../../../mocks/pages/admin-events/swipe-drag-left.html) · [Tagged](../../../mocks/pages/admin-events/swipe-tagged.html) · [Already tagged](../../../mocks/pages/admin-events/swipe-already.html) · [Undone](../../../mocks/pages/admin-events/swipe-undone.html) · [Save failed](../../../mocks/pages/admin-events/swipe-save-failed.html) · [Undo failed](../../../mocks/pages/admin-events/swipe-undo-failed.html) · [Last card, no image](../../../mocks/pages/admin-events/swipe-no-image.html) · [End of the round](../../../mocks/pages/admin-events/swipe-end.html) · [Started again](../../../mocks/pages/admin-events/swipe-again.html) · [Needs images](../../../mocks/pages/admin-events/swipe-needs.html) · [Loading](../../../mocks/pages/admin-events/swipe-loading.html) · [Failed load](../../../mocks/pages/admin-events/swipe-error.html) · [No match](../../../mocks/pages/admin-events/swipe-no-results.html) · [No events](../../../mocks/pages/admin-events/swipe-empty.html)

**Image control mocks** — on a row: [Generating](../../../mocks/pages/admin-events/image-generating.html) · [Preview](../../../mocks/pages/admin-events/image-preview.html) · [Saving](../../../mocks/pages/admin-events/image-saving.html) · [Saved](../../../mocks/pages/admin-events/image-saved.html) · [Declined](../../../mocks/pages/admin-events/image-refused.html) · [Limit](../../../mocks/pages/admin-events/image-limit.html) · [Failed](../../../mocks/pages/admin-events/image-failed.html) · [Expired](../../../mocks/pages/admin-events/image-expired.html) · [Save failed](../../../mocks/pages/admin-events/image-save-failed.html) · [Several rows](../../../mocks/pages/admin-events/image-several.html) · [Not set up](../../../mocks/pages/admin-events/image-unavailable.html). On the card: [Generating](../../../mocks/pages/admin-events/swipe-image-generating.html) · [Preview](../../../mocks/pages/admin-events/swipe-image-preview.html) · [Saving](../../../mocks/pages/admin-events/swipe-image-saving.html) · [Saved](../../../mocks/pages/admin-events/swipe-image-saved.html) · [Declined](../../../mocks/pages/admin-events/swipe-image-refused.html) · [Limit](../../../mocks/pages/admin-events/swipe-image-limit.html) · [Failed](../../../mocks/pages/admin-events/swipe-image-failed.html) · [Expired](../../../mocks/pages/admin-events/swipe-image-expired.html) · [Save failed](../../../mocks/pages/admin-events/swipe-image-save-failed.html).

**Design system** — [View switch](../../../design-system/components/view-switch.html) · [Swipe deck](../../../design-system/components/swipe-deck.html) · [Inline image control](../../../design-system/components/inline-image.html). The mocks and these pages show the plain CSS drawing of the stage; [design parity](../../../design-parity.md#kept-different-on-purpose) records that and the other differences from the Magic Patterns design.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-407`](../../../specs/L2.md#l2-407-swipe-through-the-admin-events-list) | `L1-025` | The Events page shall offer a Swipe view that shows the events of the list one at a time as a card, with progress and an end of the round. |
| [`L2-408`](../../../specs/L2.md#l2-408-tag-events-by-swiping) | `L1-040` | A right swipe shall add the picked tags to the event and save them; a left swipe shall change nothing; Undo shall take off exactly what a swipe added. |
| [`L2-409`](../../../specs/L2.md#l2-409-ways-to-swipe-a-card) | `L1-025` | A card shall be swiped by a drag, by a button and by a key, and the keys shall do nothing while focus is in a field or a control that uses them. |
| [`L2-410`](../../../specs/L2.md#l2-410-generate-an-events-image-in-place) | `L1-025` | A row of the list and the Swipe card shall generate a picture for an event, preview it in place and store it only on "Save image". |
| [`L2-411`](../../../specs/L2.md#l2-411-swipe-graphics-and-motion) | `L1-025` | The card effects shall be drawn with WebGPU, with WebGL or with CSS, whichever starts, and shall respect reduced motion. |

## Diagrams

### Components

`Events` owns the list and gives the Swipe parts what they need. The stage is the only part that loads Three.js.

![Components](diagrams/c4-component.png)

### Class structure

`Deck` and `InlineImages` hold state and know nothing of the DOM. `SwipeView` joins them to the card, the stage and the two APIs.

![Class structure](diagrams/class-structure.png)

### Behaviour — Swipe right to tag

The save and the fly-off run together. The deck moves only when the save succeeds.

![Swipe right to tag](diagrams/sequence-swipe-right.png)

### Behaviour — Undo a swipe

Undo saves first and goes back second, so a failed save leaves the deck where it is.

![Undo a swipe](diagrams/sequence-undo.png)

### Behaviour — Generate an image in place

The preview lives in the page's `InlineImages` until "Save image" stores it on the event.

![Generate an image in place](diagrams/sequence-generate-in-place.png)

### Behaviour — Start the graphics

CSS draws first. The stage replaces it when a Three.js backend starts.

![Start the graphics](diagrams/sequence-start-graphics.png)
