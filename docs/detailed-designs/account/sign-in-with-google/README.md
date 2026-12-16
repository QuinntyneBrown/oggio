# Sign in with Google

## Overview

A family that signed up (see [Sign up with Google](../sign-up-with-google/README.md)) returns to Oggio on any browser through the same Google account. Signing in opens the household that is attached to the account. Welcome offers the entry point, and the sign-in page handles every state that Google and Oggio can produce on the way.

**session** — signed-in period of a browser, held in the `__Host-oggio-session` cookie for up to 30 days
**return address** — path of the page that the visitor came from, carried to sign-in and used after success
**no-account state** — sign-in outcome for an unknown Google subject with an unused verified email
**auth state** — what the page shows while waiting, after a response or when sign-in is unavailable

Accounts are optional. Sign-in never blocks Today, setup or an anonymous household.

## Description

The API side exists and is switched off until a Google client is configured: `AuthController`, `GoogleSignIn` and `AccountStore` ([checks](../../../../backend/tests/Oggio.Tests/AccountSignInTests.cs)). The page exists as `AuthPage` at `/sign-up` and `/sign-in` ([checks](../../../../frontend/e2e/specs/sign-in.spec.ts)). Welcome offers **Sign in** ([checks](../../../../frontend/e2e/specs/welcome-sign-in.spec.ts)).

`Welcome` shows a quiet "Sign in" button beside "Find events" from SM, and "I have an account · Sign in" under it on phones. Both are hidden while a household is being resumed. After sign-out, Welcome shows the message "You’re signed out. Your household is saved for next time." once (L2-159).

`AuthPage` shows the sign-in mode and the states of the following table. The `signedOut` guard sends a visitor with a live session to Today or to the question they stopped at (L2-152).

| Auth state | Cause | Button and message | Mock |
|---|---|---|---|
| default | None | "Sign in with Google" | [default](../../../mocks/pages/sign-in/default.html) |
| signing-in | The Google window is open | Busy, "Waiting for Google…" | [signing-in](../../../mocks/pages/sign-in/signing-in.html) |
| loading | Google answered, Oggio is finishing | Busy, "Signing you in…" | [loading](../../../mocks/pages/sign-in/loading.html) |
| cancelled | The window closed or access was denied | Ready, alert "The Google window closed before you finished. Try again when you’re ready." | [cancelled](../../../mocks/pages/sign-in/cancelled.html) |
| no-account | The Google subject is unknown and the verified email is unused | "Sign up with {email}" and "Use another Google account" | [no-account](../../../mocks/pages/sign-in/no-account.html) |
| error | Google failed, the attempt was invalid, the identity conflicted with another account or a deadline expired | Ready, alert "Google sign-in didn’t finish. Please try again." | [error](../../../mocks/pages/sign-in/error.html) |
| failing | Oggio failed to start or finish sign-in | Ready, alert "Couldn’t sign you in right now. Please try again in a moment." | [error layout](../../../mocks/pages/sign-in/error.html) |
| limited | Too many starts or callbacks | Ready, alert "Too many tries. Wait a minute, then try again." | [error layout](../../../mocks/pages/sign-in/error.html) |
| unconfigured | No Google client is configured | Disabled, alert "Google sign-in isn’t available yet. You can keep using Oggio without an account." Back still works. | [unconfigured](../../../mocks/pages/sign-in/unconfigured.html) |

`AuthController` checks `SignInStarts` and `SignInReturns` separately. Per client IP, 10 starts and 30 callbacks are allowed in 60 seconds. The next request gets 429 with `Retry-After` before any exchange with Google. API clients receive ProblemDetails. For a callback requesting HTML, `Refresh` takes the browser to `/sign-in?state=limited` without forwarding the code or state. An internal callback failure sends the browser to `/sign-in?state=failing`. The API client receives 500 with the same safe message (L2-158, L2-164).

`ReturnAddress.Sanitize` accepts only a path that begins with a single `/`, has no scheme, host, backslash or control character, is at most 256 characters and names a route. It drops `/sign-in`, `/sign-up` and `/auth/*` to avoid loops. Anything else sends the visitor to Today (L2-163).

`AccountStore.Take` consumes the unexpired attempt once, matching `state` and the browser’s `__Host-oggio-auth` cookie. A missing cookie, wrong state or replay prevents a call to Google. `GoogleSignIn` exchanges the code with its PKCE verifier and checks the ID token’s signature, issuer, audience, expiry, `nonce` and verified email. The exchange and any signing-key retrieval share a 10-second deadline (L2-168 criterion 4). The page allows 15 seconds for a pending request (L2-155). A retry creates a new state, nonce and verifier, even if the previous exchange failed.

`AccountStore.Match` checks the verified Google subject (`sub`) with sign-up disabled. An exact match refreshes the verified email, name and optional [validated photo address](../../../specs/L2.md#l2-181-account-photo) and records the sign-in time. A new or changed email is checked against other accounts without regard to case in the same transaction. An email belonging to another subject or a database result with a different subject sets `AccountMatch.Conflict`. The server logs `identity`, redirects to `/sign-in?state=error` and issues no session. It never links accounts by email.

The API discards all Google tokens. `AccountStore.Match` calls `AuthController.Open` inside the same transaction as the profile update. The household selection and session must succeed before the transaction commits. `AccountMatch.Opened` then supplies the next page and cookie values. `AuthController.SetCookies` sets `__Host-oggio-session` (HttpOnly, Secure, SameSite=Lax, Path=/, no Domain, 30 days). Only the SHA-256 of the value is stored (L2-162). The same call sets the account's `__Host-oggio` household cookie when the browser has none.

For an unknown subject with an unused email, `AccountStore.Hold` keeps a `PendingIdentityRow` on the server for 10 minutes. The browser returns to `/sign-in?state=no-account`. Choosing “Sign up with {email}” [checks the identity again](../sign-up-with-google/README.md) before creating an account. The page reads the email from the pending identity, never from the URL. Leaving the choice unmade sends `POST /api/auth/pending/discard` as a beacon. The API deletes the identity on receipt. If the request never arrives, the identity expires and a later sign-in attempt clears the expired row (L2-157).

When the browser already holds a different anonymous household, the account’s household opens and the anonymous one stays in place. Deleting the account’s household leaves the account signed in with no household. Starting over creates a fresh household for the account. The original anonymous one reopens on sign-out (L2-160).

Writes to `/api/auth/*` use the same-origin checks of L2-091. Every response from the sign-in and callback endpoints sends `Cache-Control: no-store`. Logs record the operation name only, never the code, token, email or name (L2-094).

**Acceptance tests** — [Google callback, failure and retry cases](../../../test-plans/google-sign-in.md) cover the API, logs and browser. The `limited` and `failing` states reuse the existing alert and button. The mocks and design system need no new layout or component.

**Mocks** — [Sign in](../../../mocks/pages/sign-in/default.html) · [Welcome](../../../mocks/pages/welcome/default.html) · [Signed out](../../../mocks/pages/welcome/signed-out.html)

**Design system** — [Auth page](../../../design-system/components/auth-page.html) · [Google button](../../../design-system/components/google-button.html) · [Welcome screen](../../../design-system/components/welcome-screen.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-154`](../../../specs/L2.md#l2-154-sign-in-with-google) | `L1-028` | A verified Google identity with an account shall sign in, return to the return address and open the account's household. An identity with no account shall create none. |
| [`L2-155`](../../../specs/L2.md#l2-155-waiting-for-google-and-finishing) | `L1-028` | The button shall be busy, disabled and announced once while Google is open and while Oggio finishes. A second activation shall start no second attempt. |
| [`L2-156`](../../../specs/L2.md#l2-156-google-closed-before-finishing) | `L1-028` | A closed or denied Google window shall show an alert with `role="alert"` and a ready button. |
| [`L2-157`](../../../specs/L2.md#l2-157-no-account-for-that-email) | `L1-028` | An unknown email shall show the no-account state with "Sign up with {email}" and "Use another Google account". The held identity shall expire in 10 minutes. |
| [`L2-158`](../../../specs/L2.md#l2-158-google-unavailable-or-sign-in-failed) | `L1-028` | Each failure shall show one plain message, shall not name the check that failed and shall leave the household usable. |
| [`L2-159`](../../../specs/L2.md#l2-159-entry-points-on-welcome) | `L1-028` | Welcome shall offer "Sign in" on first visits and the signed-out message once after sign-out. |
| [`L2-161`](../../../specs/L2.md#l2-161-google-authorization-code-flow) | `L1-028` | The server shall use the authorization code flow with PKCE, `state` and `nonce`, request only `openid email profile`, and keep no Google token. |
| [`L2-162`](../../../specs/L2.md#l2-162-sign-in-session) | `L1-028` | The session cookie shall be `__Host-` prefixed, HttpOnly, Secure and SameSite=Lax, and no secret shall reach browser storage or a URL. |
| [`L2-163`](../../../specs/L2.md#l2-163-return-address) | `L1-028` | The return address shall be a same-site path or be dropped. |
| [`L2-164`](../../../specs/L2.md#l2-164-sign-in-abuse-limits) | `L1-028` | Sign-in starts and callbacks shall be rate limited per client IP, and refusals shall return 429 with `Retry-After`. |
| [`L2-167`](../../../specs/L2.md#l2-167-sign-in-accessibility) | `L1-028` | Every state shall have zero axe violations, 44 px targets, a visible focus ring and announced alerts. |
| [`L2-168`](../../../specs/L2.md#l2-168-sign-in-performance) | `L1-028` | Sign-in shall meet its Largest Contentful Paint, bundle and API response budgets and shall time out Google after 10 s. |

## Diagrams

### System context

Google verifies the person. Oggio decides which account and household open.

![System context — Sign in with Google](diagrams/c4-context.png)

### Containers

The API holds every secret of the flow. The web app reads only the session state.

![Containers — Sign in with Google](diagrams/c4-container.png)

### Components

`AuthController` applies the rate limit and the return address check before it calls Google.

![Components — Sign in with Google](diagrams/c4-component.png)

### Class structure

`AccountStore` consumes an `AuthAttemptRow` once. After `AccountStore.Match`, the API either sends the new session cookie, holds a `PendingIdentityRow` or reports a generic failure.

![Class structure — Sign in with Google](diagrams/class-structure.png)

### Behaviour — Sign in and open the household

A returning subject opens its household. An unknown subject with an unused email can choose to sign up. An identity conflict returns to the sign-in page with the generic error.

![Behaviour — Sign in and open the household](diagrams/sequence-sign-in-and-open-the-household.png)

### Behaviour — Recover from a failed attempt

A rate limit, a closed window, a failed check and a server failure return to a ready button.

![Behaviour — Recover from a failed attempt](diagrams/sequence-recover-from-a-failed-attempt.png)
