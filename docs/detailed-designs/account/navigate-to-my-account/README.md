# Navigate to My Account

## Overview

The four tabs of the app are Today, Ahead, Plans and Household. A family that has signed in also needs a way to its account that does not become a fifth tab. The shell therefore shows an avatar at the end of the top navigation at every width (the Today design replaced the sidebar entry with the name and household line; see [Navigate with the top bar](../../experience/navigate-with-the-top-bar/README.md)). A household with no account sees no avatar and no prompt. Visiting `/account` without a session goes to sign-in and comes back.

**account entry** — the avatar link at the end of the top navigation (formerly also the avatar, name and household line at the foot of the sidebar, retired with it)
**signed-in shell** — the app shell for a browser with a valid session: four tabs and the account entry
**anonymous shell** — the same shell for a household with no account: four tabs, no entry
**return address** — the `?return=` path that sign-in uses to send the visitor back (L2-163)

The page behind the entry is in [View My Account](../view-my-account/README.md). The existing tabs are in [Navigate application tabs](../../experience/navigate-application-tabs/README.md) and the guard in [Guard routes and restore focus](../../experience/guard-routes-and-restore-focus/README.md).

## Description

The entry exists as `AccountEntry` in the app shell, with the `AccountAvatar` inside it, and the guard is in the app's routes ([entry](../../../../frontend/e2e/specs/account-entry.spec.ts), [guard](../../../../frontend/e2e/specs/account.spec.ts)). The other names in this section are proposals. Where a name below differs from the code, the code is right.

`AppShell` keeps its four tabs unchanged (L2-075 criterion 4). When `AccountStore.status` is `ready`, it renders `AccountEntry` in two places that are never visible together: below MD an avatar of 34 px inside a 44 px link named "My account", after the date in the top bar; from MD the 36 px avatar with the name and "{name}'s household · {place}" as one link at the foot of the sidebar, below the appearance switch and outside the "Primary" `nav` (L2-173). Its accessible name starts "My account:" so the visible text is part of it.

**Amended by the Today design:** the entry is now one place, the avatar link at the end of the right slot of `TopNavigation` at every width (L2-239). The sidebar entry with the name and household line, and its raised pill, are retired; the household line moved to the page footer. The paragraph above describes the earlier two-place design.

On `/account` the entry carries `aria-current="page"`: a 2 px ring on the avatar below MD, a raised outlined pill from MD, like the current tab. No tab is current. The avatar shows the Google photo when there is one and the first letter of the name otherwise, with a skeleton circle while the account loads so nothing shifts (L2-173 criterion 9, L2-174 criterion 7).

`AccountStore` makes one `GET /api/account` per page load and caches it in memory (L2-180). A 401, including a cookie that has expired, makes the status `anonymous`: no avatar and no error appears (L2-174 criterion 5). Visitors who are not signed in never request the account page's code or the endpoint's data beyond that one call.

`AccountGuard` runs on `/account`. With no session it redirects to `/sign-in?return=%2Faccount` before any account data is requested, and `ReturnAddress.parse` accepts the path because it names a route of the app (L2-163). After sign-in the visitor lands on `/account` with focus on the `h1`. A 401 while on the page goes to sign-in once and does not loop. `/account` opens even when setup is incomplete, so a signed-in family can always sign out, although the tabs and the entry stay hidden then (L2-174 criterion 6).

| Visitor | Shell | `/account` |
|---|---|---|
| Household with no account | Four tabs, household line, no avatar | Sign-in, then back to `/account` |
| Signed in, setup complete | Four tabs and the account entry | My Account |
| Signed in, setup incomplete | No tabs, no entry | My Account, for sign-out |
| Session ended while using the app | The entry disappears; nothing else moves | Sign-in once, then back |

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [Today, signed in](../../../mocks/pages/today/signed-in.html) · [Ahead, signed in](../../../mocks/pages/ahead/signed-in.html) · [Plans, signed in](../../../mocks/pages/plans/signed-in.html) · [Household, signed in](../../../mocks/pages/household/signed-in.html) · [My Account](../../../mocks/pages/account/default.html) · [Today, anonymous](../../../mocks/pages/today/default.html)

**Design system** — [Account entry](../../../design-system/components/account-entry.html) · [Account avatar](../../../design-system/components/account-avatar.html) · [App shell](../../../design-system/components/app-shell.html) · [Sidebar navigation](../../../design-system/components/sidebar-navigation.html) · [Bottom navigation](../../../design-system/components/bottom-navigation.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-173`](../../../specs/L2.md#l2-173-account-entry-in-the-app-shell) | `L1-017` | A signed-in family shall reach My Account from an avatar entry at the end of the top navigation, with a current state, 44 px targets and a name that contains its visible text. It is not a tab. |
| [`L2-174`](../../../specs/L2.md#l2-174-signed-in-and-anonymous-shell) | `L1-017` | A household with no account shall see four tabs and no avatar. A signed-in browser shall see the entry, which shall appear and disappear without moving anything else. |
| [`L2-175`](../../../specs/L2.md#l2-175-route-guard-for-my-account) | `L1-017` | A visitor with no session who opens `/account` shall go to sign-in with the return address `/account`, and a session that ends on the page shall do the same once. |
| [`L2-075`](../../../specs/L2.md#l2-075-tabs) | `L1-017` | The four tabs shall stay Today, Ahead, Plans and Household; the account is a fifth, avatar-only destination. |

## Diagrams

### System context

Signed-in families get an entry to their account; anonymous households keep the four tabs only.

![System context — Navigate to My Account](diagrams/c4-context.png)

### Containers

The shell makes one account read per page load.

![Containers — Navigate to My Account](diagrams/c4-container.png)

### Components

`AccountEntry` shows only when `AccountStore` is ready, and `AccountGuard` reads the same store.

![Components — Navigate to My Account](diagrams/c4-component.png)

### Class structure

The entry is part of the shell but not of its tab list.

![Class structure — Navigate to My Account](diagrams/class-structure.png)

### Behaviour — Reach My Account from the shell

The entry appears after the account is read, and the guard lets a signed-in visitor through.

![Behaviour — Reach My Account from the shell — Navigate to My Account](diagrams/sequence-reach-my-account-from-the-shell.png)

### Behaviour — An anonymous visitor opens /account

The guard sends the visitor to sign-in and no account data is shown.

![Behaviour — An anonymous visitor opens /account — Navigate to My Account](diagrams/sequence-an-anonymous-visitor-opens-account.png)
