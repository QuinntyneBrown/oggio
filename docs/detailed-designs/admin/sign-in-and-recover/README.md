# Sign in and recover

## Overview

Oggio Admin admits only accounts that an owner has invited. Sign-in uses Google, so Oggio stores no password. This feature covers the path into Admin and the way back after a rejected account, an expired session or a failed check.

The **admin list** is the directory of invited accounts. **Admission** is the server's decision that a Google account is on that list. The **first use** of an invitation binds it to the Google account identifier. A **session** is the signed-in period, held in a browser cookie for up to 8 hours.

## Description

`requireAdmin` (`app.routes.ts`) runs before each private view. It reads `GET /api/admin/session`. Without a member it opens `/sign-in`. If the check fails it opens `/sign-in?state=unavailable`. No private component or data loads in either case.

`SignIn` (`sign-in.ts`, `sign-in.html`) shows one action and a message chosen by the `state` parameter and the session:

| State | Cause | Action | Evidence |
|---|---|---|---|
| Loading | The session check is in progress | Disabled | `keeps Google disabled while checking` |
| Default | No session | Continue with Google | `guards deep links` |
| Waiting | The browser is leaving for Google | Busy | `guards deep links` |
| `error` | Google or the callback failed | Continue with Google | `explains denied and failed sign-in` |
| `denied` | The account is not admitted | Use another Google account | `recovers from rejected accounts` |
| `expired` | A private request returned 401 | Continue with Google | `signs in again after expiry` |
| `signed-out` | The member signed out | Continue with Google | `navigates, remembers dark mode and signs out` |
| Unavailable | The session check failed | Try again | `fails closed when a protected route` |
| Unconfigured | Google credentials or the owner address are missing | Disabled | `explains denied and failed sign-in` |

The `/sign-in` screen repeats the session check. A signed-in member goes to Events. The `pageshow` listener clears the waiting state when the browser restores the page from its history cache.

`AdminServices.AddOggioAdmin` configures Google with PKCE and the account chooser. `OnTicketReceived` accepts only a verified email and calls `AdminDirectory.Admit`:

| Condition | Result |
|---|---|
| Pending invitation for the email | Admit and bind the Google identifier |
| Active member with the same identifier | Admit and update the last sign-in |
| Same email with a different identifier | Deny |
| Empty directory and the configured owner address | Create the first owner |
| Any other account | Deny |

A denial clears any current session. The API protects the rejected email in a `__Host-oggio-denied` cookie for 2 minutes. The session endpoint returns the email once and deletes the cookie, so the address never appears in the URL.

An admitted session uses the `__Host-oggio-admin` cookie, which is secure, HTTP-only and limited to the host. The cookie holds only the member identifier. `OnValidatePrincipal` looks up the member on each request, so removal ends access on the next one.

The `expired` interceptor (`main.ts`) handles a 401 during a session. It clears the member and replaces the current history entry with sign-in. After sign-out, Back reaches the guard again and the guard finds no member.

**Implementation references** — [sign-in.ts](../../../../frontend/projects/admin/src/app/sign-in.ts) · [sign-in.html](../../../../frontend/projects/admin/src/app/sign-in.html) · [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts) · [main.ts](../../../../frontend/projects/admin/src/main.ts) · [AdminServices.cs](../../../../backend/src/Oggio.Api/Admin/AdminServices.cs) · [AdminDirectory.cs](../../../../backend/src/Oggio.Api/Admin/AdminDirectory.cs) · [AdminAccountsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminAccountsController.cs)

**Acceptance tests** — [admin-access.spec.ts](../../../../frontend/e2e/specs/admin-access.spec.ts) covers the screen states. [AdminApiTests.cs](../../../../backend/tests/Oggio.Tests/AdminApiTests.cs) covers verified identity, first use, the single owner bootstrap and revocation.

**Mocks** — [Sign in](../../../mocks/pages/admin-sign-in/default.html) · [Denied](../../../mocks/pages/admin-sign-in/denied.html) · [Expired](../../../mocks/pages/admin-sign-in/expired.html) · [Signed out](../../../mocks/pages/admin-sign-in/signed-out.html) · [Unconfigured](../../../mocks/pages/admin-sign-in/unconfigured.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-113`](../../../specs/L2.md#l2-113-admin-sign-in-and-sessions) | `L1-025` | Signed-out visitors shall arrive at `/sign-in`. The server shall admit only verified accounts on the admin list and bind first use to the Google identifier. A denied visitor shall be able to switch accounts. Expired, revoked and signed-out sessions shall return to sign-in. |
| [`L2-086`](../../../specs/L2.md#l2-086-automated-accessibility-checks) | `L1-020` | Each sign-in state shall have zero axe violations in light and dark themes. |

## Diagrams

### System context

Google verifies the account. Oggio decides whether that account has access.

![System context — Sign in and recover](diagrams/c4-context.png)

### Containers

The API completes the Google exchange and sets the cookie. The web app never handles a Google token.

![Containers — Sign in and recover](diagrams/c4-container.png)

### Components

The guard, the sign-in screen and the interceptor share the session signal in `AdminApi`.

![Components — Sign in and recover](diagrams/c4-component.png)

### Class structure

`Session` carries the member, the configuration state and a denied address that the API returns once.

![Class structure — Sign in and recover](diagrams/class-structure.png)

### Behaviour — Sign in after a rejected account

The same exchange handles a rejected account and the next attempt.

![Behaviour — Sign in after a rejected account](diagrams/sequence-sign-in-after-a-rejected-account.png)

### Behaviour — Expire and sign out

Both endings return to sign-in, and Back cannot reopen a private view.

![Behaviour — Expire and sign out](diagrams/sequence-expire-and-sign-out.png)
