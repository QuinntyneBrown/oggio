# Review Oggio Admin

Use the [separate Angular app](../admin.md) to check behaviour. The [offline gallery](../mocks/index.html) includes planned controls for publishing carousels and AI suggestions. These examples use fictional data. The older event and account screenshots predate the fourth navigation link.

### Search Events

In the [desktop view](admin-event-search.png) and [phone view in Dark](admin-event-search-phone.png), Animals, Painting, Books and Swimming match four events. Seashore safari matches two choices and appears once. Use Space to toggle an activity, remove a chip and reopen the URL. The tab counts and the applied query must agree after reload. Choosing All activities restores the lantern parade.

| Carousels in the sidebar | A saved Hand-picked draft |
| --- | --- |
| ![The four destinations and five drafts](admin-carousels.jpg) | ![Draft details, preview and history](admin-draft.jpg) |

The [phone view in Dark](admin-carousels-phone.jpg) shows the same four destinations in the bottom bar.

| [Sign in](../mocks/pages/admin-sign-in/default.html) | [Home page](../mocks/pages/admin-home-page/default.html) |
| --- | --- |
| ![Sign-in screen with the current pick](admin-sign-in.jpg) | ![Desktop preview and event chooser](admin-home.jpg) |

| [Event images](../mocks/pages/admin-event-images/selected.html) | [Admins](../mocks/pages/admin-admins/default.html) |
| --- | --- |
| ![Cover, other photos and crop previews](admin-images.jpg) | ![Admin directory in dark mode](admin-members.jpg) |

See the [shared event picker checks](event-picker/README.md) for carousel visibility, Welcome previews, visual filters, queries, personal searches and Ask.

## Acceptance checks

Use an isolated environment or the Playwright fixtures for publishing, invitations and removal. Start with an owner, an editor, a pending account, a live event, a different eligible event, a draft and an event without images.

| Requirement | Exercise | Expected result |
| --- | --- | --- |
| L2-113 | Open a protected URL without a session. Try an unlisted account, retry after a provider error, then sign in as the invited editor. | The initial and denied screens hide private content. Only the invited account reaches Events. Sign out and check a private deep link again. |
| L2-114 | At 320, 390, 767, 768, 1024 and 1280 px, use the keyboard to open Events, Carousels, Home page and Admins. Change appearance, open Account and press Escape. | All four links fit in the bottom tabs below 768 px and the sidebar from 768 px. Only one is current. New pages focus the heading. Escape returns focus to Account. The saved theme survives reload. |
| L2-114, L2-143 | Open image details and a saved carousel by direct link. Navigate to Admins, use Back and Forward, then reload. Repeat the direct links while signed out. | Events stays current on image details and Carousels on the editor. Signed-out visitors reach sign-in before any private request. |
| L2-115 | Search by a title, venue and organiser. Combine the search with each tab. Open a row menu by keyboard and try to publish a draft. | Counts, badges and empty feedback agree with the catalogue. The disabled publication action explains the issue. Clearing restores the list. |
| L2-353 | Open Sources with a failing, a degraded and a waiting source. Switch the chart between measures, 7 and 14 days, and By type. Open **Every day’s numbers**. Choose Retry, then Cancel. | The summary, chart and table agree. Every mark has its legend colour in both themes. Retry asks before it runs. |
| L2-354 | Filter to Failing, then query `failures > 1`. Save the query, reload and use it. Select two sources, one of them failed, and choose each button in the bar, then Cancel. Narrow the window. | The filter and query narrow the list together. The question names the sources. The rows become cards and nothing scrolls sideways. |
| L2-355 | Scroll down the list, filter it and open a failed source. Press Escape. Open it again, pause it, resume it and choose Retry now, then Cancel. Open its address in a new tab. | The drawer gives the reason, the facts and up to six runs. Closing it returns to the same place, filter and link. |
| L2-356 | Add a source from a page that links to a feed, read that feed, then preview, fill in the settings and approve it. Edit it, save a draft and restore the version before. Open `/jobs/new` as an editor. | Each step opens only when the one before it is done. The events and the flags match the publisher’s page. Approval waits for the permission statement. An editor cannot add a source. |
| L2-360 | Open a run from a source’s drawer, filter it to Failed and open **Every source’s numbers**. Choose **Show UTC**. Choose Retry, then Cancel, then run it and stay on the page. Open a run that does not exist. Open a run as an editor. | The headline, the figures and the list agree. The question names the sources. The page follows the new run until it ends. An editor has no Retry. |
| L2-116 | Compare a narrow and wide image editor. Upload both an unsuitable and a valid landscape photo. Save alt text, make a cover, delete a photo and undo. | Each file reports its actual result. The desktop panel and phone sheet show both crops. An undescribed cover and deleting the final described live cover are blocked. Undo restores the photo. |
| L2-117 | Preview a replacement at both sizes, discard, then confirm it. Reopen the family welcome page. Test a failed publication and an unavailable pick endpoint. | Only a confirmed success changes the pick. The preview matches Welcome. The previous selection survives a failed write. The original concert is available offline. |
| L2-118 | As an owner, try a duplicate, invite each role, cancel a pending invitation, and revoke an active account. Repeat as an editor. | Duplicate addresses are rejected. Pending invites offer delivery or a shareable link. Revocation blocks the next private request. Editors cannot manage access. |
| L2-119 | Run the image checks in [the verification workflow](../../.github/workflows/verify.yml). | Host-based deep links select the correct app. The family host cannot serve the private API, and the admin host cannot reach a household. |
| L2-143, L2-144 | As editor and owner, save and reopen Hand-picked, Automatic and Personal drafts. Try an empty title, reversed dates and missing placeholders. | Drafts keep their kind and appear in Drafts. The error summary takes focus. No invalid draft is saved. |
| L2-144, L2-145 | Choose published events across searches, reorder and remove one. Preview Free and each personal signal. | Hand-picked events keep their order. Automatic previews cover seven days. Personal previews use a fictional family. New on Oggio and Family favourites explain missing first-seen dates and scores. |
| L2-144, L2-150 | Leave a changed draft with Back or Sign out. Cancel, then test a failed save, a concurrent edit and an expired session. | Keep editing preserves the form. Retry resubmits it. A conflict keeps edits until Reload. Expiry closes the editor immediately. |

## Phone layouts

| [Events](../mocks/pages/admin-events/default.html) | [Image details](../mocks/pages/admin-event-images/invalid.html) | [Invitation](../mocks/dialogs/admin-invite/editor.html) |
| --- | --- | --- |
| ![Events and bottom navigation](admin-phone.jpg) | ![Image editor with the alt-text warning](admin-photo.jpg) | ![Invitation with editor and owner choices](admin-invite.jpg) |

## Automated browser coverage

The [admin page objects](../../frontend/e2e/fixtures/admin-pages.ts) own navigation, locators, keyboard actions and dialogs. Both suites use these objects. Keep new interactions in the page objects and network or data setup in the fixtures. ESLint rejects common direct Playwright calls in admin specs.

| Requirement | Browser checks |
| --- | --- |
| L2-113, L2-114 | [Sign-in and navigation](../../frontend/e2e/specs/admin-access.spec.ts) exercise protected routes, loading, repeated denial, keyboard account switching, disabled or unavailable sign-in, expiry and return, every sign-in state in both themes, history, focus, responsive navigation, appearance and sign-out. Keyboard checks run on both sides of the 768 px layout change. Appearance checks confirm that Auto follows the device and the family app keeps its own choice. |
| L2-115, L2-117 | [Events and Home page](../../frontend/e2e/specs/admin-events.spec.ts), [activity search and shared views](../../frontend/e2e/specs/admin-event-search.spec.ts) and [the event list's design](../../frontend/e2e/specs/admin-events-design.spec.ts), [Home page's design](../../frontend/e2e/specs/admin-home-design.spec.ts) cover sizes, columns, blank rows, searches, filters, paging, retries, eligibility, menus, both previews, discarded changes, confirmation from either entry point and publication failures. |
| L2-353 | [The design of Sources](../../frontend/e2e/specs/admin-sources-design.spec.ts) covers the summary, chart, table, list of problems, columns and stacking, dark theme, an active run, and the empty and failed states. |
| L2-354 | [The list of sources](../../frontend/e2e/specs/admin-sources-list.spec.ts) covers the filters, the facts in a row, the columns at 1280 px, cards from 320 to 1024 px, selecting, mistakes in a query, saved queries and the dark theme. |
| L2-355 | [One source](../../frontend/e2e/specs/admin-source-drawer.spec.ts) covers the way in and back, the facts, the runs and their failure, the width from 320 to 1280 px, pause, resume, retry, approval, a source that has gone and the dark theme. |
| L2-356 | [Add a source](../../frontend/e2e/specs/admin-add-source.spec.ts) covers the four steps, going back, a page that links to feeds, events without a place, a source Oggio already has, editing, an editor, widths from 320 to 1280 px and the dark theme. |
| L2-360 | [One run](../../frontend/e2e/specs/admin-run.spec.ts) covers each outcome, the figures, the order and the filters, a run under way, a retry, a run of the score, an editor, UTC, the table, a failed load, a missing run, widths from 320 to 1440 px and the dark themes. |
| L2-116 | [Gallery](../../frontend/e2e/specs/admin-images.spec.ts) covers image selection, crops, alt text, cover changes, deletion and the one-minute Undo window. [Uploads](../../frontend/e2e/specs/admin-upload.spec.ts) exercise the file chooser, drag and drop, invalid files, progress, one announcement per result and retrying only the failed photo in a batch. |
| L2-118 | [Accounts](../../frontend/e2e/specs/admin-accounts.spec.ts) cover access by role, pending and active members, validation, keyboard submission, delivery, link copying, cancellation and removal. |
| L2-114, L2-143–L2-145, L2-150 | [Carousel checks](../../frontend/e2e/specs/admin-carousels.spec.ts) cover protected links, list filters, all three draft kinds, event selection, validation, retries, conflicts, unsaved changes, expiry and history. |
| L2-144, L2-146 | [Publishing checks](../../frontend/e2e/specs/admin-carousel-publishing.spec.ts) cover the confirmations, the live limit copy, pause and Undo, menu and drag order, focus, announcements, delete and restore, failed and stale actions, and publishing from the editor. [API checks](../../backend/tests/Oggio.Tests/AdminCarouselPublishTests.cs) follow each change into a household's next request. |
| L2-147 | [Suggestion checks](../../frontend/e2e/specs/admin-carousel-suggestions.spec.ts) cover the Suggested list, review in the editor with reasons, saving and publishing, Dismiss and Undo, progress and the one-minute rest, the unavailable message, the empty state, keyboard use, both narrow views and three appearances. [API checks](../../backend/tests/Oggio.Tests/AdminSuggestionTests.cs) run the nightly and on-request paths with a deterministic model. [Reply checks](../../backend/tests/Oggio.Tests/CarouselAdvisorTests.cs) cover the schema, text limits, covered and dismissed themes and the monthly budget. |
| L2-143, L2-148, L2-149 | [Top-up checks](../../frontend/e2e/specs/admin-carousel-top-ups.spec.ts) cover suggestions in Add events, Fill with suggestions, review and automatic modes, Add, Skip and Add all, the unavailable message, both narrow views and three appearances. [API checks](../../backend/tests/Oggio.Tests/AdminTopUpTests.cs) run matching and the nightly top-up with a deterministic model, the five-a-night cap, removed events, unsafe text and a switched-off model. |
| L2-113–L2-119, L2-143–L2-145 | [Local API journeys](../../frontend/e2e/live/admin.spec.ts) run both Angular builds with the ASP.NET API and a fresh SQLite database. They check signed-out links, host isolation, session persistence, sign-out, granting and cancelling access, and creating, editing and reopening all three kinds of carousel draft. They also follow an uploaded photo through publication and subsequent edits on Welcome, compare both previews, and check Discard, a failed change and the return to the original concert. |

From the repository root with dependencies, Chromium and the .NET SDK installed, run

```sh
./ci build
./ci e2e admin
./ci e2e -c e2e/admin-local.config.ts
```

The first browser run uses an isolated API fixture for deterministic loading, errors and role changes. The second sends requests to the local server with the appropriate host header. It simulates Google consent and external responses, disables email and never contacts production. The [API tests](../../backend/tests/Oggio.Tests/AdminApiTests.cs) cover server rules such as verified identity, revocation and private photo access. [Host tests](../../backend/tests/Oggio.Tests/AdminHostTests.cs) verify the two sites remain separate. Check live Google access after DNS, the certificate and OAuth registration are in place.

[Draft API tests](../../backend/tests/Oggio.Tests/AdminCarouselTests.cs) check storage, permissions, validation, history and conflicting edits. [Preview tests](../../backend/tests/Oggio.Tests/CarouselPreviewTests.cs) check event order, all eight rules, six signals, weekend boundaries and empty results. Run both with the [focused API checks](../admin.md#storage-and-boundaries).

## Small screens and zoom: sign-in and access

[admin-access-reflow.spec.ts](../../frontend/e2e/specs/admin-access-reflow.spec.ts) opens each state at 320 px wide (640 px tall) and at 640 × 400, which stands in for 200% zoom of a 1280 px window, in Light, Auto-dark and explicit Dark. That is 18 cells (2 sizes × 3 appearances × 3 tests), and all pass.

| State | Actions that must show in full |
|---|---|
| Sign-in, and after denied, error, expired and signed-out | Continue with Google, or Use another Google account |
| Member list with a long pending invitation | Invite admin, Remove, Resend, Cancel invite, and the member dates |
| Account menu | Sign out |
| Invitation with an invalid address, and for an existing admin | Google account email, Cancel |
| Removal confirmation | Remove access, Cancel |
| Roster that cannot load | Try again |

The page does not scroll sideways, no text is cut off, each action takes focus and then shows in full with nothing over it, and axe finds no violations. The test fails if a member date is hidden.

**Found and fixed:** at 200% zoom, the signed-out toast covered the bottom of the Continue with Google button. The sign-in page now leaves room below its content while the toast shows, and Admin's scroll padding keeps a focused control clear of a toast. The same run found the served Admin build was older than the source, so a stale `dist/admin` hid the member dates on narrow screens; rebuild with `npm run build:admin` before running browser tests.

**Real zoom:** these checks also pass at the browser's own 200% zoom, [run by a script](small-screens.md#real-browser-zoom). A person has not yet gone through them by hand.

## Small screens and zoom: image management

[admin-images-reflow.spec.ts](../../frontend/e2e/specs/admin-images-reflow.spec.ts) opens each state at 320 px wide (640 px tall) and at 640 × 400, which stands in for 200% zoom of a 1280 px window, in Light, Auto-dark and explicit Dark. That is 18 cells (2 sizes × 3 appearances × 3 tests), and all pass.

| State | Must show in full, or be reachable by scrolling |
|---|---|
| Empty gallery | Upload images |
| Upload dialog with a long file name and a rejected file | Cancel, Remove, Add images, the file name and its error |
| Upload in progress | The progress bar, with the file name |
| Failed batch | The long file name, its error, Remove, Done |
| Populated gallery with a missing alt text warning | Add more, a photo tile, the warning |
| Image details | Alt text (at its 140-character limit), Make cover, Save alt text, the phone and wide crop previews |
| Delete confirmation, then Undo | Delete image, Keep it, Undo |

The page does not scroll sideways, no text is cut off, actions take focus and show in full, and axe finds no violations.

**Found and fixed:**
- A long file name in the upload list was cut off with an ellipsis, so a person could not tell which file an error belonged to. It now wraps.
- At 200% zoom the wide cover tile was taller than the screen and could not be seen whole. Tiles are now capped to the screen height.
- The text check treated the page behind an open dialog as a clipping box. It now ignores it, because the dialog scrolls itself.

**Note:** on a short screen the Alt text field is partly below the fold when details open. The test scrolls it to the middle first, as a person would; it is reachable but not in full view on opening.

**Real zoom:** these checks also pass at the browser's own 200% zoom, [run by a script](small-screens.md#real-browser-zoom). A person has not yet gone through them by hand.

## Small screens and zoom: event curation

[admin-curation-reflow.spec.ts](../../frontend/e2e/specs/admin-curation-reflow.spec.ts) opens each state at 320 px wide (640 px tall) and at 640 × 400, which stands in for 200% zoom of a 1280 px window, in Light, Auto-dark and explicit Dark. That is 24 cells (2 sizes × 3 appearances × 4 tests), and all pass.

| State | Must show in full |
|---|---|
| Events catalogue, with each filter tab and its count | Search, All, row actions, publication status |
| Row menu | Manage images, Put on the home page |
| Home page, with the Desktop and Phone crop selector | Desktop, Phone, the live choice |
| Staged pick | Discard, Put it live |
| Publishing confirmation, from Events and from Home page, and after a failed publish | Put it live, Cancel, Close, the error |

The page does not scroll sideways, no text is cut off, actions take focus and show in full, and axe finds no violations.

**Found and fixed:**
- At 320 px the Drafts filter and its count ran past the edge of a sideways-scrolling strip. The Admin filter tabs now wrap.
- A listing's date and venue were cut off with an ellipsis in the Events and Home page lists. They now wrap.

**Real zoom:** these checks also pass at the browser's own 200% zoom, [run by a script](small-screens.md#real-browser-zoom). A person has not yet gone through them by hand.

