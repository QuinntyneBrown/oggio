# Navigate with the top bar

## Overview

The Today design replaces the sidebar with a header on every app page. From MD the header holds the wordmark, the four tabs as pills and a right slot. Below MD it holds the wordmark and the right slot, and the four tabs stay in the bottom bar. The right slot shows the date on Today and the avatar of a signed-in family (`L1-017`, `L1-028`). A household with no account sees no avatar.

The earlier decision that top navigation stayed a separate decision is reversed. The Oggio Admin shell keeps its sidebar.

## Description

`AppShell` renders its header (with `SidebarNavigation` laid out as pills) and `BottomNavigation` from one list of entries: Today, Ahead, Plans and Household. The header's `nav` is hidden below MD and the bottom `nav` is hidden from MD, so only one `nav` named Primary is exposed. The current entry carries `aria-current="page"`: from MD it is the lilac pill with a heavier icon stroke.

The right slot is filled by the page for the date and by `AccountEntry` for the avatar of a signed-in family. A footer from MD holds the household line and the appearance switch that the sidebar held. The header is sticky: it stays at the top while the page scrolls, and publishes its height as `--og-header-height` so sticky content and scroll padding sit below it. Incomplete setup shows the wordmark alone.

| Mock | States |
|---|---|
| Today | [default](../../../mocks/pages/today/default.html) · [signed in](../../../mocks/pages/today/signed-in.html) |
| Ahead | [default](../../../mocks/pages/ahead/default.html) |
| Plans | [default](../../../mocks/pages/plans/default.html) |
| Household | [default](../../../mocks/pages/household/default.html) |
| My account | [default](../../../mocks/pages/account/default.html) |

**Design system** — [Top navigation](../../../design-system/components/top-navigation.html) · [Bottom navigation](../../../design-system/components/bottom-navigation.html) · [App shell](../../../design-system/components/app-shell.html)

**Implementation references** — [app.ts](../../../../frontend/projects/oggio/src/app/app.ts) · [bottom-navigation](../../../../frontend/projects/components/src/lib/bottom-navigation) · [sidebar-navigation](../../../../frontend/projects/components/src/lib/sidebar-navigation)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-238`](../../../specs/L2.md#l2-238-top-navigation) | `L1-017` | Given MD or wider, when any app page renders, then a header runs across the page above the content: the wordmark ("oggi" and its ring) at the left at 30 px, a `nav` named "Primary" centred with the four tabs as pills, and a right slot (L2-239). A hairline under the header runs full width. The content is at most 1280 px wide and centred; the header lines up with it. There is no sidebar. |
| [`L2-239`](../../../specs/L2.md#l2-239-top-navigation-right-slot-and-footer) | `L1-017` | Given Today, when it renders at any width, then the right slot shows the local date as "Tuesday 15 December" (soft text colour, 15 px, one line), as the design draws it. Given any other app page, the right slot shows nothing but the avatar when signed in (the date is Today's own context). |

<details>
<summary>L2-238: Top navigation · Implemented</summary>

The [Today design](https://www.magicpatterns.com/os/anzSCvfTRBBvq1AtPXcDBE?file=an5wLnzbcBZQdSnfbTf9ej) replaces the sidebar with a header. The four tabs are the same: Today, Ahead, Plans, Household, in that order, with the same icons (home, calendar, repeat, users).

1. Given MD or wider, when any app page renders, then a header runs across the page above the content: the wordmark ("oggi" and its ring) at the left at 30 px, a `nav` named "Primary" centred with the four tabs as pills, and a right slot (L2-239). A hairline under the header runs full width. The content is at most 1280 px wide and centred; the header lines up with it. There is no sidebar.
2. Given a tab, when it renders, then it is an 18 px icon and its label in a pill with 16 px side padding and a 40 px minimum height. The current tab has `aria-current="page"`, the lilac surface (`--color-bg-accent-soft`), the strong text colour and a heavier icon stroke; the others use the soft text colour and take a 60% tint of the lilac on hover. Nothing else marks the current tab: it is never colour alone, because the stroke and `aria-current` also change.
3. Given XS or SM, when any app page renders, then the header shows only the wordmark at the left and the right slot (L2-239) at the right, and the four tabs are in the bottom bar (L2-082), which is unchanged: icons at 24 px, labels at 13 px, the current one in the strong colour with a heavier stroke, respecting `env(safe-area-inset-bottom)`. The header's `nav` is not in the page below MD, so one `nav` named "Primary" is ever present.
4. Given any width, when the page scrolls, then the header stays pinned to the top of the viewport on the canvas colour, and the content scrolls under it. Sticky content below it (a notice, the Household and Plans side panels) and scrolled-to targets sit below the header, not under it. The bottom bar below MD stays fixed.
5. Given the wordmark, when it is activated, then it opens Today and the focus moves to Today's `h1` (L2-076). Its accessible name is "Oggio, Today".
6. Given a keyboard, when Tab is pressed, then the order is the skip link, the wordmark, the four tabs in order, the right slot (the avatar when signed in), then the page. Below MD it is the skip link, the wordmark, the avatar, the page, then the bottom bar.
7. Given a width change across MD, when the page resizes, then the current tab, scroll position and focus are kept and only the surface changes.
8. Given setup is incomplete, when any page renders, then the header shows the wordmark alone and no tabs (L2-075 criterion 2).
9. Given the tabs and the wordmark, when measured, then each target is at least 44 px high with a visible focus ring of at least 3:1 contrast on every side (L2-089), and text meets 4.5:1 in light and dark.
10. Given a household with no account and a household with one, when the shell renders, then both show the same four tabs; only the right slot differs (L2-239).
11. Given the removed sidebar, when a screen renders from MD, then the household line and the appearance switch it held show in the page footer (L2-239 criterion 3).

</details>

<details>
<summary>L2-239: Top navigation, right slot and footer · Gap in the spec baseline</summary>

1. Given Today, when it renders at any width, then the right slot shows the local date as "Tuesday 15 December" (soft text colour, 15 px, one line), as the design draws it. Given any other app page, the right slot shows nothing but the avatar when signed in (the date is Today's own context).
2. Given a signed-in visitor, when any app page renders, then the avatar of L2-173 sits at the end of the right slot at every width, as a link named "My account" to `/account`, after the date on Today. The sidebar entry with the name and household line (L2-173 criterion 2) is gone.
3. Given MD or wider, when any app page renders, then a quiet footer under the content shows "{name}'s household · {place}" and the compact Light, Dark and Auto switch of L2-080, at the end of the page, within the content width. Below MD the footer is not shown, as before: Household holds the appearance switch there (L2-080). The design draws neither; they moved here because they had no other home. This is an assumption open to change.
4. Given a household with no account (L1-015), when any app page renders, then the header shows no avatar and no prompt to sign in, and the footer shows the household line and the switch only (L2-174).
5. Given the visitor is on `/account`, when the header renders, then no tab is current and the avatar carries `aria-current="page"` and a 2 px accent ring with a 2 px offset.

</details>

## Diagrams

### System context

The household moves between the four tabs from one header or one bottom bar.

![System context — Navigate with the top bar](diagrams/c4-context.png)

### Containers

Navigation is presentation. The shell reads the journey and the account state to decide what to show.

![Containers — Navigate with the top bar](diagrams/c4-container.png)

### Components

`AppShell` renders `TopNavigation` and `ShellFooter` from MD and `BottomNavigation` below MD; the avatar appears only for a signed-in family.

![Components — Navigate with the top bar](diagrams/c4-component.png)

### Class structure

Both navigations take one list of tabs, so their order and labels cannot differ.

![Class structure — Navigate with the top bar](diagrams/class-structure.png)

### Behaviour — Show the header for the viewport

A width change across MD swaps the surface and keeps the current tab, the scroll position and the focus.

![Behaviour — Show the header for the viewport — Navigate with the top bar](diagrams/sequence-show-the-header-for-the-viewport.png)
