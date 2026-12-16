# Sign in with Google

## Overview

A family that signed up (see [Sign up with Google](../sign-up-with-google/README.md)) returns to Oggio on any browser through the same Google account. Signing in opens the household that is attached to the account. Welcome offers the entry point, and the sign-in page handles every state that Google and Oggio can produce on the way.

**session** — signed-in period of one browser, ending after 30 idle days or 90 days from sign-in
**return address** — path of the page that the visitor came from, carried to sign-in and used after success
**no-account state** — sign-in outcome for an unknown Google subject with an unused verified email
**auth state** — what the page shows while waiting, after a response or when sign-in is unavailable
**sign-in city** — approximate city inferred once from the network address for this session, independent of the household’s home location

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

### Cold visits and the featured pick

On a direct visit to either route, the API serves `auth.html` with the same revalidation policy as `index.html`. The [build step](../../../../frontend/auth-entry.mjs) copies the Angular shell and adds a module preload for the fingerprinted `AuthPage` chunk. The router still runs the session guard before activating it. Welcome, Today and other routes keep the ordinary shell. Both entry documents use the same scripts, styles and content security policy.

Below 992 px the page creates no aside or image. On a wider screen it reserves the aside immediately and waits for the featured pick before requesting a photo. The browser chooses a width based on pixel density and the smaller of 46% of the viewport and 720 px, less 32 px of padding. The [photo endpoint](../../../../backend/src/Oggio.Api/Controllers/HomePickController.cs) crops the centre to one of six widths and a height rounded to 200 px steps, limited by the source dimensions. It encodes the preview as WebP, checks publication before serving an uploaded photo and leaves the full-size URL available for Welcome. The aside is decorative and excluded from the accessibility tree.

The [acceptance checks](../../../test-plans/google-sign-in.md#entry-accessibility-and-speed) distinguish local timings and the aggregate Google exchange measurement. The screen copy, design tokens, mocks, session model and sequence diagrams stay the same.

### Waiting, cancellation and retry

`AuthPage` sets `keepFocus` on the Google and pending sign-up buttons. A spinner replaces the G and the cursor indicates progress. `aria-busy="true"` and `aria-disabled="true"` describe the wait. The handler ignores repeat activation by click, Enter or Space. A polite `role="status"` region announces “Waiting for Google” or “Signing you in” once per state. The mode link stays available. Switching mode clears the alert and ignores a late answer from the old page (L2-155).

Google returns `access_denied` on cancellation. Back also restores a ready button, whether the browser reloaded the page or kept it in the back-forward cache. A single `role="alert"` message appears below the button. Retrying clears the message and starts a new attempt (L2-156).

`AuthController` checks `SignInStarts` and `SignInReturns` separately. Per client IP, 10 starts and 30 callbacks are allowed in 60 seconds. The next request gets 429 with `Retry-After` before any exchange with Google. API clients receive ProblemDetails. For a callback requesting HTML, `Refresh` takes the browser to `/sign-in?state=limited` without forwarding the code or state. An internal callback failure sends the browser to `/sign-in?state=failing`. Failures after validation keep the encoded destination. The API client receives 500 with the same safe message (L2-158, L2-164).

### Returning to a page

The family app’s `returnAddress` and the API’s `ReturnAddress.Sanitize` each validate the requested destination. The decoded `return` value starts with one `/`, names a recognised app route and fits in 256 characters. A scheme, host, raw space, backslash, control character, malformed escape or encoded route path disqualifies it. `/sign-in`, `/sign-up` and `/auth/*` would loop and are dropped. A complete household with no accepted destination opens Today (L2-163).

The API stores the validated path with the attempt. After a valid callback, cancellation, a Google error or the no-account choice keeps the destination as an encoded `return` parameter. An untrusted attempt supplies no return address. The Google authorization request omits the return path. The retry URL omits the Google code and state.

A page that requires a complete household waits for setup. For example, a request for `/plans` can resume at `/setup/about?return=%2Fplans`. `ReturnAddress.Carry` encodes the destination on the redirect. The route guard, `Wizard`, `SetupGroup` and `Plans` use `setupDestination` to preserve it through previous groups, reloads and the remaining answers. A pending household edit resumes at the saved edit route. The last answer opens the requested page, including its query and fragment. My Account, Explore, the terms, the privacy policy and the unavailable page open even while setup is incomplete (L2-154, L2-163, L2-174).

### Matching the Google identity

`AccountStore.Take` matches `state` and the browser’s `__Host-oggio-auth` cookie. Only the callback that deletes the matching row can use the unexpired attempt. A valid cancellation deletes the attempt, expires the attempt cookie and retains no pending identity. A missing cookie, wrong state or replay prevents a call to Google. `GoogleSignIn` exchanges the code with its PKCE verifier and checks the ID token’s signature, issuer, audience, expiry, `nonce` and verified email. The exchange and any signing-key retrieval share a 10-second deadline (L2-168 criterion 4). The page allows 15 seconds for a pending request (L2-155). A retry creates a new state, nonce and verifier, even if the previous exchange failed.

`AccountStore.Match` checks the verified Google subject (`sub`) with sign-up disabled. An exact match refreshes the verified email, name and optional [validated photo address](../../../specs/L2.md#l2-181-account-photo) and records the sign-in time. A new or changed email is checked against other accounts without regard to case in the same transaction. An email belonging to another subject or a database result with a different subject sets `AccountMatch.Conflict`. The server logs `identity`, redirects to `/sign-in?state=error` and issues no session. It never links accounts by email.

The API discards all Google tokens. `AccountStore.Match` calls `AuthController.Open` inside the same transaction as the profile update. A failure opening the household or issuing the session rolls back that update. `AccountMatch.Opened` then supplies the next page and cookie values. `AuthController.SetCookies` sets `__Host-oggio-session` (HttpOnly, Secure, SameSite=Lax, Path=/, no Domain, 30 days). Only the SHA-256 of the value is stored (L2-162). The same call sets the account's `__Host-oggio` household cookie when the browser has none.

### An identity without an account

For an unknown subject with an unused verified email, `AccountStore.Hold` keeps a `PendingIdentityRow` on the server for up to 10 minutes. A fresh HttpOnly cookie binds that choice to the browser, independent of time already spent at Google. The browser returns to `/sign-in?state=no-account` with the optional encoded return address. `GET /api/auth/state` supplies `pendingEmail`, `pendingExpiresInMs` and `pendingVersion` for that browser. The version is a string and the remaining lifetime is a number of milliseconds. All three fields are null when no valid choice remains. Reading the state never extends the deadline (L2-157).

Tabs share the HttpOnly cookie. A later sign-in can replace it while an older tab still shows the first email. `pendingVersion` identifies the choice displayed in that tab. `AuthController.Version` hashes a fixed prefix and the stored cookie hash together with SHA-256. The resulting version differs from both the cookie and its stored hash. The version alone grants no access. `AuthPage` keeps it in memory only and offers no choice without it.

| Action | Request | Result if the version is missing or stale |
|---|---|---|
| [Sign up with {email}](../sign-up-with-google/README.md) | `POST /api/auth/pending/accept` with JSON `{ "pendingVersion": "…" }` | HTTP 410. No account or session opens. |
| Use another Google account | `POST /api/auth/google/start` with `another: true` and `pendingVersion` alongside the mode and destination | HTTP 410. The account chooser stays closed. |
| Back, the wordmark or leaving the page | `POST /api/auth/pending/discard` by beacon with the same JSON as acceptance | HTTP 204. The newer choice stays available. |

`AuthController.PendingBrowser` checks the supplied version against the current cookie before acting. `AccountsClient` sends the version as JSON, including an `application/json` blob for the discard beacon. A matching acceptance consumes the identity once without another trip to Google. A matching chooser request drops it and asks Google to offer other accounts. A fresh sign-in starts without a version. An HTTP 410 clears the old email and shows the generic failure. Neither an old action nor a late beacon can change the newer choice.

If the visitor leaves during the state request, the page can discard only the version from that original reply. If the reply never reaches the page, server expiry clears the identity.

`AuthPage` subtracts the request time from `pendingExpiresInMs`. At expiry it clears the email and actions and focuses the regular sign-in button. A late acceptance returns HTTP 410. The API enforces the deadline independently of the page timer. The `ExpirePendingIdentities` service deletes expired records directly from `FamilyDb` even if the beacon never reaches the server.

### Sessions and household access

`AccountStore.Issue` creates a fresh 256-bit random cookie value and ends the session it replaces, including when the account changes. `AccountStore.Resume` renews an active session at most once every five minutes. It enforces 30 days of inactivity and a 90-day maximum. An expired, revoked or unknown session returns 401 from `/api/account`. The household cookie remains usable (L2-162).

`DeviceName.From` derives the browser family and system. `DeviceCity.From` estimates the sign-in city once using `MaxMind.Db` and local [DB-IP City Lite](https://db-ip.com/db/download/ip-to-city-lite) data. The [deployment settings](../../../deployment.md#family-accounts) name the directory holding the IPv4 and IPv6 files via `Accounts:CityDatabase`. The container uses `/app/cities`. The lookup sends no address to a remote service. A private or unknown address or unavailable file gives a null city. The session stores no address, coordinates or raw user-agent string. Renewing it leaves the city unchanged. The [device list](../list-signed-in-devices/README.md) is a separate planned feature.

When the browser already holds a different anonymous household, the account’s household opens and the anonymous one stays in place. Deleting the account’s household leaves the account signed in with no household. Starting over creates a fresh household for the account. The original anonymous one reopens on sign-out (L2-160).

Writes to `/api/auth/*` use the same-origin checks of L2-091. Every response from the sign-in and callback endpoints sends `Cache-Control: no-store`. Logs record the operation name only, never the code, token, email or name (L2-094).

**Acceptance tests** — [Returning after setup](../../../test-plans/google-sign-in.md#verify-sign-in-and-return), [waiting and retry](../../../test-plans/google-sign-in.md#verify-waiting-and-cancellation), [the pending choice](../../../test-plans/google-sign-in.md#verify-the-no-account-choice) and [session properties](../../../test-plans/google-sign-in.md#verify-the-session) cover the app and API. The `limited` and `failing` states reuse the existing alert and button.

The [browser and tab tests](../../../../frontend/e2e/live/family-sign-in.spec.ts) use [FamilyBrowser](../../../../frontend/e2e/live/FamilyBrowser.cs) on port 4786. This test-only Kestrel host runs the [AccountSite fixture](../../../../backend/tests/Oggio.Tests/AccountSite.cs) against SQLite. Playwright intercepts the Google page while the real controller handles the callback. The two contexts have independent cookies. One resumes the other’s unfinished household and opens the requested page after completing setup. Separate tests open two tabs in one context and verify that the older tab cannot accept, replace or discard the newer choice.

**Mocks** — [Sign in](../../../mocks/pages/sign-in/default.html) · [Welcome](../../../mocks/pages/welcome/default.html) · [Signed out](../../../mocks/pages/welcome/signed-out.html)

**Design system** — [Auth page](../../../design-system/components/auth-page.html) · [Google button](../../../design-system/components/google-button.html) · [Welcome screen](../../../design-system/components/welcome-screen.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-154`](../../../specs/L2.md#l2-154-sign-in-with-google) | `L1-028` | A returning Google subject shall open its household and resume unfinished setup. Sign-in alone shall create no account. |
| [`L2-155`](../../../specs/L2.md#l2-155-waiting-for-google-and-finishing) | `L1-028` | The busy button shall keep focus, ignore repeat activation and announce each state once. Finishing shall time out after 15 seconds. |
| [`L2-156`](../../../specs/L2.md#l2-156-google-closed-before-finishing) | `L1-028` | Closing or denying Google sign-in shall restore a ready, focused button and one alert. Retrying or switching modes shall clear the alert. |
| [`L2-157`](../../../specs/L2.md#l2-157-no-account-for-that-email) | `L1-028` | A new subject with an unused verified email shall offer “Sign up with {email}” and “Use another Google account”. The held identity shall expire in 10 minutes. |
| [`L2-158`](../../../specs/L2.md#l2-158-google-unavailable-or-sign-in-failed) | `L1-028` | Each failure shall show one plain message, shall not name the check that failed and shall leave the household usable. |
| [`L2-159`](../../../specs/L2.md#l2-159-entry-points-on-welcome) | `L1-028` | Welcome shall offer "Sign in" on first visits and the signed-out message once after sign-out. |
| [`L2-161`](../../../specs/L2.md#l2-161-google-authorization-code-flow) | `L1-028` | The server shall use the authorization code flow with PKCE, `state` and `nonce`, request only `openid email profile`, and keep no Google token. |
| [`L2-162`](../../../specs/L2.md#l2-162-sign-in-session) | `L1-028` | Sign-in shall replace the session, store only a hash of its cookie value and record a device name and city when known. The cookie shall be host-only, HttpOnly, Secure and SameSite=Lax. |
| [`L2-163`](../../../specs/L2.md#l2-163-return-address) | `L1-028` | Only a validated app route shall survive sign-in. Setup shall preserve that destination until the last answer. |
| [`L2-164`](../../../specs/L2.md#l2-164-sign-in-abuse-limits) | `L1-028` | Sign-in starts and callbacks shall be rate limited per client IP, and refusals shall return 429 with `Retry-After`. |
| [`L2-167`](../../../specs/L2.md#l2-167-sign-in-accessibility) | `L1-028` | Every state shall have zero axe violations, 44 px targets, a visible focus ring and announced alerts. |
| [`L2-168`](../../../specs/L2.md#l2-168-sign-in-performance) | `L1-028` | Sign-in shall meet its Largest Contentful Paint, bundle and API response budgets and shall time out Google after 10 s. |

## Diagrams

### System context

Google verifies the person. Oggio decides which account and household open.

![System context — Sign in with Google](diagrams/c4-context.png)

### Containers

The API exchanges the code and reads the city database locally. The web app receives the pending email only while the choice is valid.

![Containers — Sign in with Google](diagrams/c4-container.png)

### Components

Both the app and API validate the return address. `AuthController` checks limits before contacting Google. `DeviceCity` runs once per new session.

![Components — Sign in with Google](diagrams/c4-component.png)

### Class structure

`AccountStore.Take` conditionally deletes the browser’s matching `AuthAttemptRow` before any token exchange. After `AccountStore.Match`, the API either sends the new session cookie, holds a `PendingIdentityRow` or reports a generic failure.

![Class structure — Sign in with Google](diagrams/class-structure.png)

### Behaviour — Sign in and open the household

A returning subject opens its household. An unknown subject with an unused email can choose to sign up. An identity conflict returns to the sign-in page with the generic error.

![Behaviour — Sign in and open the household](diagrams/sequence-sign-in-and-open-the-household.png)

### Behaviour — Resume setup and return

The app carries the requested page through setup and follows it after the last answer. My Account remains available throughout.

![Behaviour — Resume setup and return](diagrams/sequence-resume-setup-and-return.png)

### Behaviour — Resolve the no-account choice

The server checks the choice shown in the current tab against the cookie shared across tabs. The page removes both choices at expiry, even when the tab stays open.

![Behaviour — Resolve the no-account choice](diagrams/sequence-resolve-the-no-account-choice.png)

### Behaviour — Recover from a failed attempt

A rate limit, a closed window, a failed check and a server failure return to a ready button.

![Behaviour — Recover from a failed attempt](diagrams/sequence-recover-from-a-failed-attempt.png)
