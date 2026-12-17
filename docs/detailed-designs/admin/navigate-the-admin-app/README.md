# Navigate the admin app

## Overview

Editors and owners can open **Events**, **Sources**, **Carousels**, **Home page** and **Admins**, in that order. The **shell** surrounds every signed-in screen with the Oggio wordmark, Admin badge, navigation, account button and appearance control.

**Appearance** is the choice of Light, Dark or Auto. Auto follows the device. The **account panel** shows the signed-in email and the sign-out action.

## Description

With `Collections:Enabled` set, **Collections** joins after Carousels. A phone's bar then holds Events, Carousels, Collections, Home page and **More**, a menu with Sources and Admins. [Manage collections](../../collections/manage-collections/README.md#navigation) describes it. Without the setting the five destinations above stay as they are.

`Shell` renders once for the signed-in routes. `routerLinkActive` marks one link with `aria-current="page"`. Events stays current on `/events/:id/images`. [Sources](../../../admin-sources.md) stays current on `/jobs` and `/jobs/runs/:id`. Carousels stays current on the list at `/carousels`, the new draft at `/carousels/new` and the saved draft at `/carousels/:id`. Direct links, Back and Forward use the same routes. An unknown path opens Events. A missing draft offers a link back to Carousels.

The layout changes at 48rem (768 px).

| Part | Below 768 px | 768 px and wider |
|---|---|---|
| Navigation | Tabs fixed to the bottom edge, above the safe area | Links in a fixed sidebar |
| Brand | Top bar | Top of the sidebar |
| Account button | Avatar in the top bar | Avatar, name and email in the sidebar |
| Appearance | In the account panel | In the sidebar |

One `nav` and one account button serve both layouts. The template contains two appearance switches and CSS displays one, so assistive technology finds one radio group.

The account panel is a native `popover`. The button opens it with the pointer, Enter or Space. Escape or a click outside closes it. Escape returns focus to the button. The choice of appearance leaves the panel open.

`AppearanceSwitch` and `Appearance` come from the presentation library. `Appearance.set` writes `data-theme` on the document and stores `oggio.appearance`. A script in the page head applies the stored choice before the first paint. Auto removes both values and leaves the choice to CSS. Browser storage belongs to one origin, so `admin.oggio.ca` and `oggio.ca` keep separate choices.

The [carousel editor](../../../../frontend/projects/admin/src/app/carousel-editor.ts) supports Hand-picked, Automatic and Personal drafts. The first save replaces the new-draft URL with the saved draft’s URL. Back then returns to the preceding screen. The [admin walkthrough](../../../admin.md#drafting-a-carousel) describes preview coverage and the limits of draft editing.

The [route guard](../../../../frontend/projects/admin/src/app/carousel-editor-guard.ts) asks the editor before leaving unsaved changes. The shell runs the same check before voluntary sign-out. **Keep editing** cancels the action. **Discard changes** allows it. An expired session immediately closes the private screen.

`signOut` runs through `Action`, which disables the button during the request. A failure keeps the member signed in and shows "Couldn’t sign out. Please try again." in the panel. [Sign in and recover](../sign-in-and-recover/README.md) covers the session that follows.

**Implementation references** — [shell.ts](../../../../frontend/projects/admin/src/app/shell.ts) · [shell.html](../../../../frontend/projects/admin/src/app/shell.html) · [shell.scss](../../../../frontend/projects/admin/src/app/shell.scss) · [app.routes.ts](../../../../frontend/projects/admin/src/app/app.routes.ts) · [appearance.ts](../../../../frontend/projects/components/src/lib/appearance/appearance.ts) · [appearance-switch.ts](../../../../frontend/projects/components/src/lib/appearance/appearance-switch.ts)

**Acceptance tests** — [Navigation and appearance](../../../../frontend/e2e/specs/admin-access.spec.ts) · [Carousel routes and drafts](../../../../frontend/e2e/specs/admin-carousels.spec.ts) · [Local API journeys](../../../../frontend/e2e/live/admin.spec.ts)

**Mocks** — [Events](../../../mocks/pages/admin-events/default.html) · [Account panel](../../../mocks/pages/admin-events/account.html) · [Image details](../../../mocks/pages/admin-event-images/default.html) · [Carousels](../../../mocks/pages/admin-carousels/default.html) · [New carousel](../../../mocks/pages/admin-carousel/new.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-114`](../../../specs/L2.md#l2-114-admin-navigation-and-appearance) | `L1-025` | All four destinations shall work by direct link and browser history. Image details shall keep Events current and the draft editor shall keep Carousels current. Both layouts shall show the brand and account controls and remember appearance on the admin origin. |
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

Image details and saved drafts retain their parent destination through browser history.

![Behaviour — Move between destinations](diagrams/sequence-move-between-destinations.png)

### Behaviour — Choose an appearance

The control moves with the layout. The stored choice and the keyboard behaviour stay the same.

![Behaviour — Choose an appearance](diagrams/sequence-choose-an-appearance.png)
