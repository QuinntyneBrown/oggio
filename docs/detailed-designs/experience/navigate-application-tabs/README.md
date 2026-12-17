# Navigate application tabs

## Overview

The application shell keeps the four main destinations available after setup. The active link identifies the current screen.

A family that has signed in also has an avatar entry to My Account. It is not a tab: the four tabs and their order are unchanged. See [Navigate to My Account](../../account/navigate-to-my-account/README.md) (`L2-173`, `L2-174`).

## Description

`App` checks for a journey with `next === null`. The proposed navigation uses Today, Ahead, Plans and Household in that order. The route table maps the old forecast and commitments paths to canonical tab URLs while retaining the setup commitments route.

Angular router links use `aria-current="page"` on the active destination. One shared set of entries feeds the bottom navigation below MD and the top navigation from MD. The Today design replaces the sidebar with the top navigation; see [Navigate with the top bar](../navigate-with-the-top-bar/README.md) (`L2-238`, `L2-239`).

While the first page’s code and the household load, `App` shows [`og-header`](../../../../frontend/projects/components/src/lib/header/header.ts) alone. Its `place` comes from the route, or from the address before there is one, so the wordmark already has the size and place of the page to come: `shell` for the app pages, `welcome`, or `usual` for Explore, sign-up and sign-in, which use the same header themselves. [Opening checks](../../../../frontend/e2e/specs/opening.spec.ts) watch the wordmark in every frame (L2-075 criterion 5).

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) |
| Ahead | [default](../../../mocks/pages/ahead/default.html) |
| Plans | [default](../../../mocks/pages/plans/default.html) |
| Household | [default](../../../mocks/pages/household/default.html) |

**Implementation references** — [app.ts](../../../../frontend/projects/oggio/src/app/app.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-075`](../../../specs/L2.md#l2-075-tabs) | `L1-017` | Given setup is complete, when any app screen renders, then navigation offers "Today", "Ahead", "Plans" and "Household" in that order, at `/today`, `/ahead`, `/plans` and `/household`, with `aria-current="page"` on the active one. |

<details>
<summary>L2-075: Tabs · Implemented</summary>

1. Given setup is complete, when any app screen renders, then navigation offers "Today", "Ahead", "Plans" and "Household" in that order, at `/today`, `/ahead`, `/plans` and `/household`, with `aria-current="page"` on the active one.
2. Given setup is incomplete, when any page renders, then the tabs are not shown.
3. Given `/forecast` or `/commitments` is opened, when routed, then it redirects to `/ahead` or `/plans`.
4. Given a signed-in visitor (L2-174), when any app screen renders, then the four tabs are unchanged and a fifth, avatar-only destination, My Account, is reached from the avatar (L2-173), not from a tab. The tabs are the header's pills from MD and the bottom bar below MD (L2-238). A household with no account sees no avatar.
5. Given the first page is still opening, when the household has not answered yet, then the wordmark shows alone, with no tabs, no avatar and no Privacy. On the app pages, Welcome, Explore, sign-up and sign-in it has the size and place the page gives it, so it does not move when the page arrives. Only a finished household without an account that opens `/` sees it move, once, to its place on Today: until the household answers, nothing tells it from a first visit. A page that places the wordmark itself shows it once.

</details>

## Diagrams

### System context

A completed household has four persistent destinations.

![System context — Navigate application tabs](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `App`, `FamilyClient` and `Router`.

![Containers — Navigate application tabs](diagrams/c4-container.png)

### Components

`App` reads the journey before exposing tab links and tracks the canonical route.

![Components — Navigate application tabs](diagrams/c4-component.png)

### Class structure

The active route determines which link receives the current-page attribute.

![Class structure — Navigate application tabs](diagrams/class-structure.png)

### Behaviour — Change tabs

An existing bookmark reaches the equivalent canonical route.

![Behaviour — Change tabs — Navigate application tabs](diagrams/sequence-change-tabs.png)
