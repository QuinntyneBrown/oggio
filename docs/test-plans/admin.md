# Review Oggio Admin

Use the [offline gallery](../mocks/index.html) or the [separate Angular app](../admin.md). The screenshots below show the production Angular build with fictional Magic Patterns data. Public examples use the original concert until an editor publishes a change.

| [Sign in](../mocks/pages/admin-sign-in/default.html) | [Home page](../mocks/pages/admin-home-page/default.html) |
| --- | --- |
| ![Sign-in screen with the current pick](admin-sign-in.jpg) | ![Desktop preview and event chooser](admin-home.jpg) |

| [Event images](../mocks/pages/admin-event-images/selected.html) | [Admins](../mocks/pages/admin-admins/default.html) |
| --- | --- |
| ![Cover, other photos and crop previews](admin-images.jpg) | ![Admin directory in dark mode](admin-members.jpg) |

## Acceptance checks

Use an isolated environment or the Playwright fixtures for publishing, invitations and removal. Start with an owner, an editor, a pending account, a live event, a different eligible event, a draft and an event without images.

| Requirement | Exercise | Expected result |
| --- | --- | --- |
| L2-113 | Open a protected URL without a session. Try an unlisted account, retry after a provider error, then sign in as the invited editor. | The initial and denied screens hide private content. Only the invited account reaches Events. Sign out and check a private deep link again. |
| L2-114 | At 320, 390, 768, 1024 and 1280 px, tab through the header, switch themes, open Account, close with Escape, and follow all three navigation links. | No horizontal page scroll. Controls remain reachable and focus is visible. The active destination and saved theme survive reload. |
| L2-115 | Search by a title, venue and organiser. Combine the search with each tab. Open a row menu by keyboard and try to publish a draft. | Counts, badges and empty feedback agree with the catalogue. The disabled publication action explains the issue. Clearing restores the list. |
| L2-116 | Compare a narrow and wide image editor. Upload both an unsuitable and a valid landscape photo. Save alt text, make a cover, delete a photo and undo. | Each file reports its actual result. The desktop panel and phone sheet show both crops. An undescribed cover and deleting the final described live cover are blocked. Undo restores the photo. |
| L2-117 | Preview a replacement at both sizes, discard, then confirm it. Reopen the family welcome page. Test a failed publication and an unavailable pick endpoint. | Only a confirmed success changes the pick. The preview matches Welcome. The previous selection survives a failed write. The original concert is available offline. |
| L2-118 | As an owner, try a duplicate, invite each role, cancel a pending invitation, and revoke an active account. Repeat as an editor. | Duplicate addresses are rejected. Pending invites offer delivery or a shareable link. Revocation blocks the next private request. Editors cannot manage access. |
| L2-119 | Run the image checks in [the verification workflow](../../.github/workflows/verify.yml). | Host-based deep links select the correct app. The family host cannot serve the private API, and the admin host cannot reach a household. |

## Phone layouts

| [Events](../mocks/pages/admin-events/default.html) | [Image details](../mocks/pages/admin-event-images/invalid.html) | [Invitation](../mocks/dialogs/admin-invite/editor.html) |
| --- | --- | --- |
| ![Events and bottom navigation](admin-phone.jpg) | ![Image editor with the alt-text warning](admin-photo.jpg) | ![Invitation with editor and owner choices](admin-invite.jpg) |

## Automated browser coverage

The [admin page objects](../../frontend/e2e/fixtures/admin-pages.ts) own navigation, locators, keyboard actions and dialogs. Both suites use these objects. Keep new interactions in the page objects and network or data setup in the fixtures. ESLint rejects common direct Playwright calls in admin specs.

| Requirement | Browser checks |
| --- | --- |
| L2-113, L2-114 | [Sign-in and navigation](../../frontend/e2e/specs/admin-access.spec.ts) exercise protected routes, loading, repeated denial, keyboard account switching, disabled or unavailable sign-in, expiry and return, every sign-in state in both themes, history, focus, responsive navigation, appearance and sign-out. Keyboard checks run on both sides of the 768 px layout change. Appearance checks confirm that Auto follows the device and the family app keeps its own choice. |
| L2-115, L2-117 | [Events and Home page](../../frontend/e2e/specs/admin-events.spec.ts) cover searches, filters, paging, retries, eligibility, menus, both previews, discarded changes, confirmation from either entry point and publication failures. |
| L2-116 | [Gallery](../../frontend/e2e/specs/admin-images.spec.ts) covers image selection, crops, alt text, cover changes, deletion and the one-minute Undo window. [Uploads](../../frontend/e2e/specs/admin-upload.spec.ts) exercise the file chooser, drag and drop, invalid files, progress, one announcement per result and retrying only the failed photo in a batch. |
| L2-118 | [Accounts](../../frontend/e2e/specs/admin-accounts.spec.ts) cover access by role, pending and active members, validation, keyboard submission, delivery, link copying, cancellation and removal. |
| L2-113 through L2-119 | [Local API journeys](../../frontend/e2e/live/admin.spec.ts) run both Angular builds with the ASP.NET API and a fresh SQLite database. They cover direct links while signed out, API access from the wrong site, cookie persistence and sign-out, granting and cancelling access, and the full path from uploading a photo to seeing it and subsequent edits on Welcome. They compare each preview with Welcome, and check Discard, a failed change and the return to the original concert. |

From the repository root with dependencies, Chromium and the .NET SDK installed, run

```sh
./ci build
./ci e2e admin
./ci e2e -c e2e/admin-local.config.ts
```

The first browser run uses an isolated API fixture for deterministic loading, errors and role changes. The second sends requests to the local server with the appropriate host header. It simulates Google consent and external responses, disables email and never contacts production. The [API tests](../../backend/tests/Oggio.Tests/AdminApiTests.cs) cover server rules such as verified identity, revocation and private photo access. [Host tests](../../backend/tests/Oggio.Tests/AdminHostTests.cs) verify the two sites remain separate. Check live Google access after DNS, the certificate and OAuth registration are in place.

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

**Not done:** real browser zoom has not been checked by hand for these states. The automated cells use 640 px as the effective viewport. Open each state in a 1280 px window at 200% zoom and press Tab through it before treating this as confirmed.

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

**Not done:** real browser zoom has not been checked by hand for these states. Open each in a 1280 px window at 200% zoom and press Tab through it before treating this as confirmed.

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

**Not done:** real browser zoom has not been checked by hand for these states. Open each in a 1280 px window at 200% zoom and press Tab through it before treating this as confirmed.

