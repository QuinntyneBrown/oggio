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

Run `./ci build` then `./ci e2e admin` from the repository root with dependencies and Chromium installed. The [API tests](../../backend/tests/Oggio.Tests/AdminApiTests.cs) simulate Google’s external responses. Verify live Google access separately after the registrar, certificate and OAuth client are configured.
