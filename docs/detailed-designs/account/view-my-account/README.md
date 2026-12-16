# View My Account

## Overview

A family that has signed in (see [Sign in with Google](../sign-in-with-google/README.md)) needs one place that shows who is signed in and lets them leave. My Account is that page. This feature covers the page frame, its header, the "Sign-in" section, the endpoint that feeds them, the loading and failure states, the responsive layout and the Google photo. The complete mock also illustrates later sections.

**account** — optional record of one family member's Google identity, as defined in [Sign up with Google](../sign-up-with-google/README.md)
**account header** — the 72 px avatar, the name as the page `h1` and the email under it
**settings section** — a titled, hairline-ruled list of one-line rows, the unit the page is built from
**profile photo** — the address of the picture Google gave at sign-in, kept as an address only

Sign out is in [Sign out](../sign-out/README.md). The avatar entry and the guard for `/account` are in [Navigate to My Account](../navigate-to-my-account/README.md).

## Description

The lazy [AccountPage](../../../../frontend/projects/oggio/src/app/account/account.ts) renders at `/account` inside `AppShell`. The header, “Sign-in” and “Sign out” work before and after setup. A finished household also sees the four tabs. “Your morning pick”, “Signed in on” and “Your data” belong to later work.

The [account client](../../../../frontend/projects/api/src/lib/accounts-client.ts) shares one `identify()` request and one in-memory account signal between the route guard, shell and page. Ordinary navigation reuses a successful result. A failed read is shared until a retry or a new navigation. On a direct visit, the guard checks the session before displaying any account content (L2-175). After 200 ms a pending direct visit shows only the generic “Loading…” indicator. A 401 redirects without asking for the household. During a retry or session check on an open page, the header and Google row reserve their space at once. The visually hidden status reads “Loading your account…”. A read still pending after 200 ms shows the 72 px circle and placeholder lines. A faster read shows no skeleton. The Sign-in and Sign out headings remain in place. A missing session clears the profile and returns to sign-in once. [Navigate to My Account](../navigate-to-my-account/README.md#description) covers a restored tab and a change of session.

If the read fails offline or returns an error other than 401, “My account” remains the page heading. One alert reads “Couldn’t load your account.” and “Nothing has changed. Try again, or sign out if that’s what you came to do.” Try again starts a fresh read with the same timing. [Sign out](../sign-out/README.md) works even without a profile. The page never fills in a cached name, email or photo.

The [account endpoint](../../../../backend/src/Oggio.Api/Controllers/AccountController.cs) uses `AccountSession.Current` and `AccountStore.Find` to select the owner. No path, query or body value selects an account. A 200 returns exactly `name`, `email`, nullable `pictureUrl` and ISO-8601 `createdAt`. A missing or invalid session returns 401 ProblemDetails without setting a cookie. Both responses carry `Cache-Control: no-store` and `Vary: Cookie`. Request traces include route, status and duration and omit the profile. The title stays “My account · Oggio”.

[Export status](../../../specs/L2.md#l2-213-requesting-the-export-and-its-job) is the only planned addition to this response. When export ships, the same read will also carry `export` with `status` and `requestedAt` (L2-213.9). Until then the property is absent.

The name is the trimmed Google name or the part of the email before “@”. The “Sign-in” section shows a decorative four-colour G, “Google” and “{email} · since {date}”. The local creation date reads “June 2” this year and “June 2, 2025” for a previous year. Below 576 px, “Manage on Google” sits on a separate line. From 576 px it sits at the end of the row. The arrow and the accessible suffix “(opens in a new tab)” identify the link to `https://myaccount.google.com`. It uses `target="_blank"` and `rel="noopener noreferrer"`. The note reads “Oggio has no password of its own. Your name and photo come from Google — change them there.” Oggio provides no profile editor, password or other sign-in method.

The [avatar](../../../../frontend/projects/components/src/lib/account-avatar/account-avatar.ts) reserves a 72 px circle in the header and a 34 or 36 px circle in the shell. The uppercase initial stays in place while the photo loads. A successful image covers the letter with a circular crop. A missing, failed or late image leaves the letter visible. Each new address has its own three-second limit. The decorative image uses explicit dimensions, `alt=""`, `decoding="async"` and `referrerpolicy="no-referrer"`. The family image policy permits only local content, inline data and `https://*.googleusercontent.com`. The image request goes directly to Google. No Google script runs.

Each verified sign-in refreshes the name and picture address. The API validates the address on receipt and before returning a stored value. Only well-formed HTTPS addresses on `googleusercontent.com` or its subdomains pass. The limit is 512 characters. Credentials and nonstandard ports are rejected. The account stores the address in `AccountRow.PictureUrl` and no image file. A pending identity for an unknown subject is temporary (L2-157). Registration removes other pending choices for that subject in the same transaction. Unrelated choices remain available. The [storage test](../../../../backend/tests/Oggio.Tests/AccountDetailsTests.cs) removes the owner and sessions in SQLite and checks that the address is gone. The account deletion flow remains separate work under L2-218.

| State | What the page shows |
|---|---|
| Default | Header, Sign-in, Sign out, and the sections later features add |
| With a Google photo | The same page with the photo in the header and the shell avatar |
| Loading | Skeleton circle and lines, headings in place, a hidden "Loading your account…" status |
| Error | "Couldn’t load your account." with Try again and Sign out |

The [My Account test plan](../../../test-plans/my-account.md) maps the Google row, route guard, account response and photo to numbered criteria. The [loading and failure cases](../../../test-plans/my-account.md#loading-and-retrying-a-profile) cover L2-177, including sign-out from the error view.

**Mocks** — [Default](../../../mocks/pages/account/default.html) · [With a Google photo](../../../mocks/pages/account/with-photo.html) · [Loading](../../../mocks/pages/account/loading.html) · [Couldn’t load](../../../mocks/pages/account/error.html)

**Design system** — [Account avatar](../../../design-system/components/account-avatar.html) · [Account header](../../../design-system/components/account-header.html) · [Settings section](../../../design-system/components/settings-section.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-169`](../../../specs/L2.md#l2-169-my-account-page) | `L1-028` | My Account shall render in the app shell with the name as its `h1`, the email under it, and sections in a fixed order. This area builds only Sign-in and Sign out; later areas add the rest. |
| [`L2-170`](../../../specs/L2.md#l2-170-sign-in-section) | [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | The section shall show the Google row with the sign-up date, a Manage on Google link and the no-password note, and offer no control that changes the name, email, photo or password. |
| [`L2-176`](../../../specs/L2.md#l2-176-account-endpoint) | [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | `GET /api/account` shall return only the name, email, picture address and creation time of the session's own account, uncached. |
| [`L2-177`](../../../specs/L2.md#l2-177-my-account-while-loading-and-when-it-fails) | [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | The page shall show a skeleton only after 200 ms and an alert with Try again and Sign out when the read fails. |
| [`L2-178`](../../../specs/L2.md#l2-178-my-account-layout-from-xs-to-xl) | `L1-028` | The page shall use one column below LG, a 12-column grid from LG with 8 and 4 column regions, and shall not scroll sideways at 320 px or 200% zoom. |
| [`L2-179`](../../../specs/L2.md#l2-179-my-account-accessibility) | `L1-028` | The page shall have zero axe violations in both themes, one `h1`, named sections, 44 px targets and announce failures once. |
| [`L2-180`](../../../specs/L2.md#l2-180-my-account-performance) | `L1-028` | The page shall be lazy, add at most 8 KB gzipped, request the account once per page load and not be loaded for visitors who are not signed in. |
| [`L2-181`](../../../specs/L2.md#l2-181-account-photo) | [`L1-028`](../../../specs/L1.md#l1-028-optional-family-accounts) | The photo shall be Google's, kept as an address, shown with a letter fallback, fetched without a referrer and deleted with the account. |

## Diagrams

### System context

Google gave the identity at sign-in. The browser fetches the photo from Google's image host without a referrer.

![System context — View My Account](diagrams/c4-context.png)

### Containers

The page reads one endpoint behind the session cookie.

![Containers — View My Account](diagrams/c4-container.png)

### Components

`AccountsClient` shares the response. `AccountSession` resolves the cookie and `AccountController` selects the matching profile.

![Components — View My Account](diagrams/c4-component.png)

### Class structure

The client’s `Account` carries only the four public profile fields. The server keeps the subject and account key.

![Class structure — View My Account](diagrams/class-structure.png)

### Behaviour — Open My Account

The guard and page share the read. The photo can arrive after the header without moving the text.

![Behaviour — Open My Account — View My Account](diagrams/sequence-open-my-account.png)

### Behaviour — A failed load and its recovery

A restored page checks the session again. Another window can also trigger this check by signing in with Google, accepting a pending choice or signing out. Only responses for the current session can update the name, photo and household. If a sign-out fails after a tab switch, the page rechecks the current account. A concurrent 401 takes the visitor to sign-in once. Other read failures offer Try again and Sign out.

![Behaviour — A failed load and its recovery — View My Account](diagrams/sequence-a-failed-load-and-its-recovery.png)
