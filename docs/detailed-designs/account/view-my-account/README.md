# View My Account

## Overview

A family that has signed in (see [Sign in with Google](../sign-in-with-google/README.md)) needs one place that shows who is signed in and lets them leave. My Account is that page. This feature covers the page frame, its header, the "Sign-in" section, the endpoint that feeds them, the loading and failure states, the responsive layout and the Google photo. It deliberately stops at the frame: "Your morning pick", "Signed in on" and "Your data" are drawn in the mock so the page is whole, and later features specify and build them inside this frame.

**account** — optional record of one family member's Google identity, as defined in [Sign up with Google](../sign-up-with-google/README.md)
**account header** — the 72 px avatar, the name as the page `h1` and the email under it
**settings section** — a titled, hairline-ruled list of one-line rows, the unit the page is built from
**profile photo** — the address of the picture Google gave at sign-in, kept as an address only

Sign out is in [Sign out](../sign-out/README.md). The avatar entry and the guard for `/account` are in [Navigate to My Account](../navigate-to-my-account/README.md).

## Description

`AccountPage` exists at `/account` with its header, the Sign-in section and Sign out ([checks](../../../../frontend/e2e/specs/account.spec.ts)). The other names in this section are proposals. Where a name below differs from the code, the code is right.

`AccountPage` (family web app, lazy-loaded so Today does not carry it, L2-180) renders `/account` inside the app shell. It composes the `AccountHeader`, then the sections in the order of L2-169: "Sign-in", then the three sections of later features, with "Sign out" and "Your data" in a side column from LG (L2-178). Until the later features exist the product renders only "Sign-in" and "Sign out" (L2-169 criterion 4).

`AccountStore` holds the account in memory as a signal and loads it once per page load with `AccountApi.get()`. `AccountPage` shows a skeleton only when the read takes longer than 200 ms (L2-177), and an alert with "Try again" and "Sign out" when it fails with anything but 401. A 401 sends the visitor to sign-in once (L2-175).

`AccountController.Get` answers `GET /api/account` for the session's own account and returns `{ name, email, pictureUrl, createdAt }` and nothing else, with `Cache-Control: no-store` and `Vary: Cookie` (L2-176). No account id is accepted from the URL, so one family cannot read another's. It is logged by route, status and time only.

`AccountAvatar` draws the Google photo over the first letter of the name, so a slow or failed photo leaves the letter in place (L2-181). The `img` has fixed dimensions, `alt=""` and `referrerpolicy="no-referrer"`. The API keeps the picture address only when it is an `https` address on `googleusercontent.com` of at most 512 characters, and refreshes it at each sign-in. The content security policy allows that one image origin.

The "Sign-in" section shows the Google row with "{email} · since {date}", a "Manage on Google" link that opens `https://myaccount.google.com` in a new tab, and the note that Oggio has no password of its own (L2-170). Nothing on the page changes a name, email, photo or password.

| State | What the page shows |
|---|---|
| Default | Header, Sign-in, Sign out, and the sections later features add |
| With a Google photo | The same page with the photo in the header and the shell avatar |
| Loading | Skeleton circle and lines, headings in place, a hidden "Loading your account…" status |
| Error | "Couldn’t load your account." with Try again and Sign out |

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [Default](../../../mocks/pages/account/default.html) · [With a Google photo](../../../mocks/pages/account/with-photo.html) · [Loading](../../../mocks/pages/account/loading.html) · [Couldn’t load](../../../mocks/pages/account/error.html)

**Design system** — [Account avatar](../../../design-system/components/account-avatar.html) · [Account header](../../../design-system/components/account-header.html) · [Settings section](../../../design-system/components/settings-section.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-169`](../../../specs/L2.md#l2-169-my-account-page) | `L1-028` | My Account shall render in the app shell with the name as its `h1`, the email under it, and sections in a fixed order. This area builds only Sign-in and Sign out; later areas add the rest. |
| [`L2-170`](../../../specs/L2.md#l2-170-sign-in-section) | `L1-028` | The section shall show the Google row with the sign-up date, a Manage on Google link and the no-password note, and offer no control that changes the name, email, photo or password. |
| [`L2-176`](../../../specs/L2.md#l2-176-account-endpoint) | `L1-028` | `GET /api/account` shall return only the name, email, picture address and creation time of the session's own account, uncached. |
| [`L2-177`](../../../specs/L2.md#l2-177-my-account-while-loading-and-when-it-fails) | `L1-028` | The page shall show a skeleton only after 200 ms and an alert with Try again and Sign out when the read fails. |
| [`L2-178`](../../../specs/L2.md#l2-178-my-account-layout-from-xs-to-xl) | `L1-028` | The page shall use one column below LG, a 12-column grid from LG with 8 and 4 column regions, and shall not scroll sideways at 320 px or 200% zoom. |
| [`L2-179`](../../../specs/L2.md#l2-179-my-account-accessibility) | `L1-028` | The page shall have zero axe violations in both themes, one `h1`, named sections, 44 px targets and announce failures once. |
| [`L2-180`](../../../specs/L2.md#l2-180-my-account-performance) | `L1-028` | The page shall be lazy, add at most 8 KB gzipped, request the account once per page load and not be loaded for visitors who are not signed in. |
| [`L2-181`](../../../specs/L2.md#l2-181-account-photo) | `L1-028` | The photo shall be Google's, kept as an address, shown with a letter fallback, fetched without a referrer and deleted with the account. |

## Diagrams

### System context

Google gave the identity at sign-in. The browser fetches the photo from Google's image host without a referrer.

![System context — View My Account](diagrams/c4-context.png)

### Containers

The page reads one endpoint behind the session cookie.

![Containers — View My Account](diagrams/c4-container.png)

### Components

`AccountStore` is the one place that loads the account. `SessionAuthentication` turns the cookie into an account or a 401.

![Components — View My Account](diagrams/c4-component.png)

### Class structure

`AccountView` carries only what the page shows.

![Class structure — View My Account](diagrams/class-structure.png)

### Behaviour — Open My Account

The skeleton shows only if the read is slow.

![Behaviour — Open My Account — View My Account](diagrams/sequence-open-my-account.png)

### Behaviour — A failed load and its recovery

A failure offers Try again and Sign out. A 401 leaves the page once.

![Behaviour — A failed load and its recovery — View My Account](diagrams/sequence-a-failed-load-and-its-recovery.png)
