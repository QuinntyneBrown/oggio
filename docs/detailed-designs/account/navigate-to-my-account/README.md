# Navigate to My Account

## Overview

The four tabs of the app are Today, Ahead, Plans and Household. A family that has signed in also needs a way to its account that does not become a fifth tab. The shell shows an avatar link once setup is complete. [Navigate with the top bar](../../experience/navigate-with-the-top-bar/README.md) defines its placement on Today. A household with no account sees no avatar and no prompt. Visiting `/account` without a session goes to sign-in and comes back.

**account entry** — the avatar link named “My account” outside the four tabs
**signed-in shell** — the app shell for a browser with a valid session: four tabs and the account entry
**anonymous shell** — the same shell for a household with no account: four tabs, no entry
**return address** — the `?return=` path that sign-in uses to send the visitor back (L2-163)

The page behind the entry is in [View My Account](../view-my-account/README.md). The existing tabs are in [Navigate application tabs](../../experience/navigate-application-tabs/README.md) and the guard in [Guard routes and restore focus](../../experience/guard-routes-and-restore-focus/README.md).

## Description

The [app](../../../../frontend/projects/oggio/src/app/app.html) passes the signed-in name and picture address from `AccountsClient.account` to `AppShell`. The shell wraps `AccountAvatar` in a 44 px [AccountEntry](../../../../frontend/projects/components/src/lib/account-entry/account-entry.ts) link named “My account”. On `/account` this link carries `aria-current="page"` and none of the four tabs is current. An initial or a loading circle reserves the photo’s space. Anonymous households see no entry.

Today places the 34 px avatar after the date in its top navigation. Other pages still use the 34 px phone header and the 36 px sidebar avatar at wider widths. The [top navigation design](../../experience/navigate-with-the-top-bar/README.md) and the signed-in mocks show the intended common header as those pages move to it (L2-239). Setup hides the tabs and avatar. A signed-in family can still open `/account` and sign out.

The [routes](../../../../frontend/projects/oggio/src/app/app.routes.ts) resolve `/account/` and paths under `/account` to `/account`. Other unknown paths retain the L2-076 fallback. The `signedIn` guard asks `AccountsClient.identify()` before entering the lazy page. Without the readable account hint, the browser makes no profile request. A hint allows one identity check. Only the server’s session cookie can authorize it. A missing identity leads to `/sign-in?return=%2Faccount` with no account content or error.

After Google sign-in the validated [return address](../sign-in-with-google/README.md#description) brings the visitor straight back to My Account, even if setup is incomplete (L2-163.4). The name heading receives focus on arrival. For a signed-in browser the `signedOut` guard sends visits to `/sign-in` and `/sign-up` to Today or the current setup step.

The shell, guard and page share one read during normal navigation. A failed read stays shared on the same page. An explicit retry or the next navigation can start a fresh read.

When the account page becomes hidden or receives `pagehide`, it clears both the profile and household in memory. Earlier responses, including a late 401, cannot overwrite the next read. On visibility or `pageshow`, it checks once and restores the household after a successful read. A missing hint skips the request. If the visitor opened Google settings, the link takes focus again on return. A 401 clears the account and sends the browser to sign-in once, without revealing why. An independent household cookie remains available after the session ends. A successful [sign-out](../sign-out/README.md) clears in-memory account and household state and opens Welcome.

Two windows can open sign-in before either finishes. The second window can replace the first session without signing out. The account hint can stay set throughout. Where `BroadcastChannel` is available, a Google return with a session hint, acceptance of a pending sign-up and sign-out each send `null` on the same-origin `oggio-account` channel. The message carries no identity or session data. A visible My Account window clears the previous details and checks the current session immediately. A hidden page checks when shown. An already open sign-in page can still finish its own choice.

The [household client](../../../../frontend/projects/api/src/lib/family-client.ts) and account client each mark requests with the current generation. Invalidating a session advances both generations, even when the first household read is still pending. A late profile or household response from an earlier session cannot overwrite the new state. This includes an old 401 and the household returned after opening or saving. The shell stays on the current route, drops the old avatar and refreshes the household when needed.

| Visitor | Shell | `/account` |
|---|---|---|
| Household with no account | Four tabs, household line, no avatar | Sign-in, then back to `/account` |
| Signed in, setup complete | Four tabs and the account entry | My Account |
| Signed in, setup incomplete | No tabs, no entry | My Account, for sign-out |
| Session replaced in another window | The new member’s avatar and household | The current member’s details only |
| Session ended while using the app | The entry disappears without moving the tabs | Sign-in once, then back |

The [My Account test plan](../../../test-plans/my-account.md#opening-and-restoring-my-account) maps the guard to L2-175. [Shell checks](../../../../frontend/e2e/specs/account-entry.spec.ts) exercise the avatar before and after setup.

**Mocks** — [Today, signed in](../../../mocks/pages/today/signed-in.html) · [Ahead, signed in](../../../mocks/pages/ahead/signed-in.html) · [Plans, signed in](../../../mocks/pages/plans/signed-in.html) · [Household, signed in](../../../mocks/pages/household/signed-in.html) · [My Account](../../../mocks/pages/account/default.html) · [Today, anonymous](../../../mocks/pages/today/default.html)

**Design system** — [Account entry](../../../design-system/components/account-entry.html) · [Account avatar](../../../design-system/components/account-avatar.html) · [App shell](../../../design-system/components/app-shell.html) · [Sidebar navigation](../../../design-system/components/sidebar-navigation.html) · [Bottom navigation](../../../design-system/components/bottom-navigation.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-173`](../../../specs/L2.md#l2-173-account-entry-in-the-app-shell) | `L1-017` | A signed-in family shall reach My Account from an avatar entry at the end of the top navigation, with a current state, 44 px targets and a name that contains its visible text. It is not a tab. |
| [`L2-174`](../../../specs/L2.md#l2-174-signed-in-and-anonymous-shell) | `L1-017` | A household with no account shall see four tabs and no avatar. A signed-in browser shall see the entry, which shall appear and disappear without moving anything else. |
| [`L2-175`](../../../specs/L2.md#l2-175-route-guard-for-my-account) | [`L1-017`](../../../specs/L1.md#l1-017-app-shell-and-navigation), [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | A visitor with no session who opens `/account` shall go to sign-in with the return address `/account`, and a session that ends on the page shall do the same once. |
| [`L2-075`](../../../specs/L2.md#l2-075-tabs) | `L1-017` | The four tabs shall stay Today, Ahead, Plans and Household; the account is a fifth, avatar-only destination. |

## Diagrams

### System context

Signed-in families get an entry to their account; anonymous households keep the four tabs only.

![System context — Navigate to My Account](diagrams/c4-context.png)

### Containers

Ordinary navigation shares one read when the account hint is present.

![Containers — Navigate to My Account](diagrams/c4-container.png)

### Components

The app supplies the account to the shell. The `signedIn` guard reads the same `AccountsClient`.

![Components — Navigate to My Account](diagrams/c4-component.png)

### Class structure

The entry is part of the shell but not of its tab list.

![Class structure — Navigate to My Account](diagrams/class-structure.png)

### Behaviour — Reach My Account from the shell

The entry appears after the account is read, and the guard lets a signed-in visitor through.

![Behaviour — Reach My Account from the shell — Navigate to My Account](diagrams/sequence-reach-my-account-from-the-shell.png)

### Behaviour — An anonymous visitor opens /account

The guard skips the call for a browser with no hint and checks a stale hint once. Neither path shows a profile.

![Behaviour — An anonymous visitor opens /account — Navigate to My Account](diagrams/sequence-an-anonymous-visitor-opens-account.png)
