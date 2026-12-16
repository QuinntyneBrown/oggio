# Sign out

## Overview

Sign out ends the current browser session, removes its access to the account and returns the family to Welcome. The household cookie remains usable. If the browser has a separate anonymous household, it opens that household again. Other sessions stay signed in. Signing out of other devices belongs to a later feature.

**session** — the server record behind `__Host-oggio-session`, stored as a SHA-256 hash with an expiry and an ended time
**revoke** — mark a session ended so a copy of its cookie stops working at once
**client account data** — the name, email and photo address held in memory, in Cache Storage or in `sessionStorage`

The page that carries the button is in [View My Account](../view-my-account/README.md). The session itself is created in [Sign in with Google](../sign-in-with-google/README.md).

## Description

The [account page](../../../../frontend/projects/oggio/src/app/account/account.ts) offers Sign out in the normal section and beside Try again when the profile cannot load. The section reads “Your household stays saved. Sign back in with Google any time.” The secondary button has a log-out icon. It fills the section below 576 px and takes its natural width from 576 px.

Both buttons call the same action. The focused button shows “Signing out…” beside a spinner with `aria-busy="true"` and `aria-disabled="true"`. Repeated clicks and key presses are ignored. A hidden status announces “Signing out”. With reduced motion, static dots replace the spinner. Other page controls remain usable. `AccountPage.canLeave()` blocks shell navigation until the request finishes. After a refusal the visitor can use the tabs again.

The [account client](../../../../frontend/projects/api/src/lib/accounts-client.ts) sends an empty `POST /api/auth/sign-out` with a ten-second timeout. [CrossSiteGuard](../../../../backend/src/Oggio.Api/CrossSiteGuard.cs) rejects a foreign Origin or a cross-site Sec-Fetch-Site before any write. [SignOuts](../../../../backend/src/Oggio.Api/Accounts/AccountServices.cs) allows 30 attempts per client IP in a rolling minute. The next receives 429 and `Retry-After`. A non-empty body returns 413. Account responses carry `Cache-Control: no-store`.

[AuthController.SignOut](../../../../backend/src/Oggio.Api/Controllers/AuthController.cs) uses the hash of the presented session cookie. [AccountSession](../../../../backend/src/Oggio.Api/Accounts/AccountSession.cs) skips the normal session and household read for this POST. A missing profile or a renewal due on this request cannot block sign-out or issue a replacement cookie. [AccountStore.End](../../../../backend/src/Oggio.Api/Accounts/AccountStore.cs) revokes just that session. The server expires `__Host-oggio-session` and the readable `__Host-oggio-account` hint with `Max-Age=0` and their original attributes. It leaves `__Host-oggio` alone. An absent, unknown, expired or already ended session gets the same 204 response. A copied cookie no longer opens the account. [AccountLog](../../../../backend/src/Oggio.Api/Accounts/AccountLog.cs) records the time, result and a short hash salted for the server process, or “none” without a session. It omits the stored session hash, cookie value, Google subject, name and email.

**Shared devices.** The [subscription storage](../../../../backend/src/Oggio.Api/Accounts/PushSubscriptions.cs) in `AccountStore` associates each endpoint with its owning session. Each [subscription row](../../../../backend/src/Oggio.Infrastructure/AccountRow.cs) uses the SHA-256 hash of the endpoint as its key and the session hash as its foreign key. Sign out removes that session’s subscriptions before marking it ended in the same transaction. A failed session update rolls the removal back. If subscription removal itself fails, the server rolls back and retries revocation separately. Ended sessions are ineligible for delivery. A repeated sign-out can retry cleanup.

`SavePush` validates the endpoint and keys. Refreshing an endpoint transfers ownership to the session that refreshed it. An account keeps at most ten endpoints. `ActivePush` selects subscriptions for live sessions of the requested account. No push service is contacted. Registration from the browser, the Notifications switch and delivery are separate work. The [test plan](../../../test-plans/my-account.md#shared-device-subscriptions) describes the later end-to-end check.

**Browser cleanup.** A 204 or an already-ended 401 clears the in-memory profile and stale household view. [clearAccountData](../../../../frontend/projects/api/src/lib/account-storage.ts) removes `oggio.account`, `draft.account` and their dotted descendants from `sessionStorage`. In each cache it removes same-origin `/api/account` and `/api/auth` responses, their subpaths and the known profile photo. It preserves unrelated entries, including `/api/household`, `/api/accounting` and plan drafts. Account paths on other origins are untouched. If storage is unavailable, sign-out still completes. A [session change](../navigate-to-my-account/README.md#description) tells other open windows to discard stale profile data. Each tab clears its own session storage. No account detail travels in the message.

The [router](../../../../frontend/projects/oggio/src/app/app.routes.ts) passes `signed-out` as transient navigation information to [Welcome](../../../../frontend/projects/oggio/src/app/welcome/welcome.ts). The message “You’re signed out. Your household is saved for next time.” appears once and leaves on dismiss, after six seconds or on reload. Back to My Account meets the guard and goes to `/sign-in?return=%2Faccount`. The household can still resume from Welcome.

| Outcome | Result |
|---|---|
| 204 or an already-ended 401 | Clear account data and go to Welcome. |
| 403, 413 or 429 | Refuse the request without revoking a session. The page offers another attempt. |
| Network failure, other server error or ten-second timeout | Stay on My Account and enable the button. One inline alert reads “Couldn’t sign you out. Please try again.” |
| Session changed during a failed attempt | Check the current session before showing details. A concurrent profile 401 takes the visitor to sign-in once. |

The [My Account test plan](../../../test-plans/my-account.md#signing-out-of-this-browser) maps the button, API, audit, subscriptions and retained household to L2-171 and L2-172. The [live test](../../../../frontend/e2e/live/family-sign-out.spec.ts) signs out from a failed profile read with another browser still signed in.

**Mocks** — [My Account](../../../mocks/pages/account/default.html) · [Signing out](../../../mocks/pages/account/signing-out.html) · [Sign-out failed](../../../mocks/pages/account/sign-out-failed.html) · [Couldn’t load, with Sign out](../../../mocks/pages/account/error.html) · [Welcome, signed out](../../../mocks/pages/welcome/signed-out.html)

**Design system** — [Button](../../../design-system/components/button.html) · [Settings section](../../../design-system/components/settings-section.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-171`](../../../specs/L2.md#l2-171-sign-out) | [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | Sign out shall end this browser’s session and retire its push subscriptions while preserving the household and other sessions. The button shall indicate progress and offer another attempt on failure. |
| [`L2-172`](../../../specs/L2.md#l2-172-sign-out-security) | [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | Sign out shall be a same-origin POST that revokes the session on the server, clears the cookie, clears client account data, is idempotent, uncached and logged without personal data. |
| [`L2-159`](../../../specs/L2.md#l2-159-entry-points-on-welcome) | `L1-028` | Welcome shall show the signed-out message once after a sign-out. |

## Diagrams

### System context

Sign out calls Oggio only.

![System context — Sign out](diagrams/c4-context.png)

### Containers

One POST retires this session’s subscriptions and marks the session ended in the database.

![Containers — Sign out](diagrams/c4-container.png)

### Components

`CrossSiteGuard` runs before the controller. The browser clears account data after a successful response.

![Components — Sign out](diagrams/c4-component.png)

### Class structure

`AccountSessionRow.EndedAt` prevents reuse of a copied cookie. The subscription references the owning session.

![Class structure — Sign out](diagrams/class-structure.png)

### Behaviour — Sign out

The cookie is cleared by the server and the account values by the browser.

![Behaviour — Sign out — Sign out](diagrams/sequence-sign-out.png)

### Behaviour — Sign out when it does not finish

A failed attempt leaves the action available. A repeated request for an ended session succeeds.

![Behaviour — Sign out when it does not finish — Sign out](diagrams/sequence-sign-out-when-it-does-not-finish.png)
