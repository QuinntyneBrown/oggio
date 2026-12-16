# Sign out

## Overview

A signed-in family needs to be able to end the session on the browser in front of them. Sign out revokes that session on the server, clears its cookie and the account values the page held, and returns the family to Welcome with a short message. The household is not touched: the browser's household cookie still opens it, so signing out never loses an answer. Signing out of other devices belongs to a later feature.

**session** — the server record behind `__Host-oggio-session`, stored as a SHA-256 hash with an expiry and an ended time
**revoke** — mark a session ended so a copy of its cookie stops working at once
**client account data** — the name, email and photo address held in memory, in Cache Storage or in `sessionStorage`

The page that carries the button is in [View My Account](../view-my-account/README.md). The session itself is created in [Sign in with Google](../sign-in-with-google/README.md).

## Description

`POST /api/auth/sign-out` exists ([checks](../../../../backend/tests/Oggio.Tests/AccountSessionTests.cs)). The Sign out section exists on `AccountPage` at `/account`, and Welcome shows the message once ([checks](../../../../frontend/e2e/specs/account.spec.ts)). Where a name below differs from the code, the code is right.

`AccountPage` shows the "Sign out" section: the line "Your household stays saved. Sign back in with Google any time." and a secondary button (L2-171). Activating it sets the button to "Signing out…", disabled and `aria-busy="true"`, keeps focus on it and announces "Signing out" once.

`AuthApi.signOut()` sends `POST /api/auth/sign-out` with no body and a 10-second timeout. It is never a link or a GET, so another site cannot sign a family out (L2-172). `OriginCheck` refuses a request whose `Origin` is not the app's, or whose `Sec-Fetch-Site` is `cross-site`, with 403, as L2-162 criterion 5 does for every `/api/auth/*` write.

`AuthController.SignOut` calls `SessionService.Revoke`, which sets `EndedAt` on the session found by the hash of the cookie, and clears `__Host-oggio-session` with `Max-Age=0` and the same attributes. A missing, expired or already ended session is not an error: the answer is still 204 and the cookie is cleared again, so signing out twice is harmless. Every account response carries `Cache-Control: no-store`. The log line holds a salted hash of the session and the result, never an email or name.

On 204, or on 401 for a session that had already ended, `ClientAccountCleaner.clear()` empties `AccountStore`, removes account entries from Cache Storage and `sessionStorage`, and the router goes to `/`, where Welcome shows "You’re signed out. Your household is saved for next time." once (L2-159). The back button then meets the route guard instead of a cached My Account (L2-171 criterion 5).

On a network failure or a timeout the page stays, the button is ready again and an alert reads "Couldn’t sign you out. Please try again." The family is still signed in.

| Outcome | Result |
|---|---|
| 204 | Cleaned, Welcome with the signed-out message |
| 401, session already ended | The same as 204 |
| 403, cross-site | Nothing changes; the page shows the failure message |
| Timeout or network error | Stay on My Account, failure message, button ready |
| 429 | The failure message; `Retry-After` is honoured |

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [My Account](../../../mocks/pages/account/default.html) · [Signing out](../../../mocks/pages/account/signing-out.html) · [Sign-out failed](../../../mocks/pages/account/sign-out-failed.html) · [Couldn’t load, with Sign out](../../../mocks/pages/account/error.html) · [Welcome, signed out](../../../mocks/pages/welcome/signed-out.html)

**Design system** — [Button](../../../design-system/components/button.html) · [Settings section](../../../design-system/components/settings-section.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-171`](../../../specs/L2.md#l2-171-sign-out) | `L1-028` | The button shall go busy, then return the family to Welcome with the signed-out message, or stay with a clear failure message and a ready button. |
| [`L2-172`](../../../specs/L2.md#l2-172-sign-out-security) | `L1-028` | Sign out shall be a same-origin POST that revokes the session on the server, clears the cookie, clears client account data, is idempotent, uncached and logged without personal data. |
| [`L2-159`](../../../specs/L2.md#l2-159-entry-points-on-welcome) | `L1-028` | Welcome shall show the signed-out message once after a sign-out. |

## Diagrams

### System context

Sign out is entirely between the family and Oggio; Google is not called.

![System context — Sign out](diagrams/c4-context.png)

### Containers

One POST to the API marks the session ended in the database.

![Containers — Sign out](diagrams/c4-container.png)

### Components

`OriginCheck` runs before the controller; the browser cleans its own copies only after the answer.

![Components — Sign out](diagrams/c4-component.png)

### Class structure

A `Session` is ended, not deleted, so a copied cookie is refused at once.

![Class structure — Sign out](diagrams/class-structure.png)

### Behaviour — Sign out

The cookie is cleared by the server and the account values by the browser.

![Behaviour — Sign out — Sign out](diagrams/sequence-sign-out.png)

### Behaviour — Sign out when it does not finish

A failure keeps the family signed in. A session that had already ended is treated as success.

![Behaviour — Sign out when it does not finish — Sign out](diagrams/sequence-sign-out-when-it-does-not-finish.png)
