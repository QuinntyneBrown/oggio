# Navigate the admin app

## Overview

Oggio Admin has three destinations: **Events**, **Home page** and **Admins**. The **shell** is the frame around every signed-in screen. It holds the navigation, the account button and the appearance control.

A **destination** is a top-level screen. Event images belong to Events and keep that destination current. **Appearance** is the choice of Light, Dark or Auto. Auto follows the device. The **account panel** shows the signed-in email and the sign-out action.

## Description

`Shell` (`shell.ts`, `shell.html`) renders once for the signed-in routes. `routerLinkActive` marks the current destination with `aria-current="page"`. The Events link also matches `/events/:id/images`, so it stays current on image details. Direct links, Back and Forward pass through the same routes. An unknown path opens Events.

The layout changes at 48rem (768 px):

| Part | Below 768 px | 768 px and wider |
|---|---|---|
| Navigation | Tabs fixed to the bottom edge, above the safe area | Links in a fixed sidebar |
| Brand | Top bar | Top of the sidebar |
| Account button | Avatar in the top bar | Avatar, name and email in the sidebar |
| Appearance | In the account panel | In the sidebar |

One `nav` and one account button serve both layouts. The template contains two appearance switches and CSS displays one, so assistive technology finds one radio group.

The account panel is a native `popover`. The button opens it with the pointer, Enter or Space. Escape or a click outside closes it. Escape returns focus to the button. The choice of appearance leaves the panel open.

`AppearanceSwitch` and `Appearance` come from the presentation library. `Appearance.set` writes `data-theme` on the document and stores `oggio.appearance`. A script in the page head applies the stored choice before the first paint. Auto removes both values and leaves the choice to CSS. Browser storage belongs to one origin, so `admin.oggio.ca` and `oggio.ca` keep separate choices.

`signOut` runs through `Action`, which disables the button during the request. A failure keeps the member signed in and shows "Couldn’t sign out. Please try again." in the panel. [Sign in and recover](../sign-in-and-recover/README.md) covers the session that follows.

**Implementation references** — [shell.ts](../../../../frontend/projects/admin/src/app/shell.ts) · [shell.html](../../../../frontend/projects/admin/src/app/shell.html) · [shell.scss](../../../../frontend/projects/admin/src/app/shell.scss) · [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts) · [appearance.ts](../../../../frontend/projects/components/src/lib/appearance/appearance.ts) · [appearance-switch.ts](../../../../frontend/projects/components/src/lib/appearance/appearance-switch.ts)

**Acceptance tests** — [admin-access.spec.ts](../../../../frontend/e2e/specs/admin-access.spec.ts)

**Mocks** — [Events](../../../mocks/pages/admin-events/default.html) · [Account panel](../../../mocks/pages/admin-events/account.html) · [Image details](../../../mocks/pages/admin-event-images/default.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-114`](../../../specs/L2.md#l2-114-admin-navigation-and-appearance) | `L1-025` | Every signed-in screen shall show the Oggio wordmark, Admin badge and current destination. The layout shall use bottom tabs below 768 px and a sidebar from 768 px. Appearance shall remain available in both and persist on the admin origin. |
| [`L2-080`](../../../specs/L2.md#l2-080-dark-theme) | `L1-018` | The shell shall support the dark theme. |
| [`L2-087`](../../../specs/L2.md#l2-087-focus-and-dialogs) | `L1-020` | Navigation shall move focus to the screen title. The account panel shall return focus to its button. |

## Diagrams

### System context

Admin and the family app are separate sites with separate appearance choices.

![System context — Navigate the admin app](diagrams/c4-context.png)

### Containers

Navigation runs in the browser. The API supplies the session and ends it.

![Containers — Navigate the admin app](diagrams/c4-container.png)

### Components

The shell composes shared controls from the presentation library.

![Components — Navigate the admin app](diagrams/c4-component.png)

### Class structure

Both switches read the same `Appearance` service, so a resize across 768 px keeps the choice.

![Class structure — Navigate the admin app](diagrams/class-structure.png)

### Behaviour — Move between destinations

Image details and browser history keep the matching destination current.

![Behaviour — Move between destinations](diagrams/sequence-move-between-destinations.png)

### Behaviour — Choose an appearance

The control moves with the layout. The stored choice and the keyboard behaviour stay the same.

![Behaviour — Choose an appearance](diagrams/sequence-choose-an-appearance.png)
