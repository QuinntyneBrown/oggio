# Manage admin access

## Overview

The **Admins** screen lists who can sign in to Oggio Admin. Sign-in uses Google, and only accounts in this directory gain access.

An **editor** curates events and photos. An **owner** can also invite and remove members. A **pending** member has an invitation and has not signed in. An **active** member has signed in at least once, which binds the directory entry to one Google account.

Every member can read the directory. Only owners see and use the controls that change it.

## Description

`Admins` (`admins.ts`, `admins.html`) loads the roster and renders a row per member. A row shows the name, email, role or "Invited" chip, and one time. An active member shows the last sign-in. A pending member shows the invitation date.

`DirectoryEntry.Describe` formats that time on the server:

| Member | Time shown |
|---|---|
| Pending | `Invited 1 Jun`, in Toronto time |
| Active, under 2 minutes | `Now` |
| Active, under 1 hour | `12 min ago` |
| Active, under 1 day | `3 h ago` |
| Active, older | `1 Jun`, in Toronto time |

The row shows the same facts at every width. The layout changes at 65rem (1040 px):

| Width | Time | Actions |
|---|---|---|
| Below 1040 px | Own line, labelled "Last signed in:" for an active member | Own line |
| 1040 px and wider | "Last signed in" column | Last column |

A long name or email wraps inside the person column and leaves the time and actions in view.

The invitation form accepts a valid email of up to 254 characters that the roster does not contain. The role starts as Editor. `Action` (`admin-api.ts`) blocks a second submission while one runs and keeps the form open after a failure.

`AdminAccountsController` applies the rules again on the server. Each change requires an owner and the `X-Oggio-Admin` header. `Invitations.Send` runs before `AdminDirectory.Invite`, so a relay failure leaves no pending entry. Without a relay, the screen says "Access granted" and offers "Copy link" in place of "Resend".

`AdminDirectory` stores all entries in one `AdminDocument`. It rejects removal of the current account and removal of the last active owner. Cookie validation calls `AdminDirectory.Current` on each authenticated request, so removal takes effect on the next one. The row and its button disappear, and keyboard focus moves to the page title. Photos keep the uploader name recorded with each image.

**Implementation references** — [admins.ts](../../../../frontend/projects/admin/src/app/admins.ts) · [admins.html](../../../../frontend/projects/admin/src/app/admins.html) · [admins.scss](../../../../frontend/projects/admin/src/app/admins.scss) · [admin-api.ts](../../../../frontend/projects/admin/src/app/admin-api.ts) · [AdminAccountsController.cs](../../../../backend/src/Oggio.Api/Controllers/AdminAccountsController.cs) · [AdminDirectory.cs](../../../../backend/src/Oggio.Api/Admin/AdminDirectory.cs) · [Invitations.cs](../../../../backend/src/Oggio.Api/Admin/Invitations.cs)

**Acceptance tests** — [admin-accounts.spec.ts](../../../../frontend/e2e/specs/admin-accounts.spec.ts) · [AdminApiTests.cs](../../../../backend/tests/Oggio.Tests/AdminApiTests.cs)

**Mocks** — [Owner view](../../../mocks/pages/admin-admins/default.html) · [Editor view](../../../mocks/pages/admin-admins/read-only.html) · [Without email delivery](../../../mocks/pages/admin-admins/manual.html) · [Invite](../../../mocks/dialogs/admin-invite/default.html) · [Remove](../../../mocks/dialogs/admin-remove/default.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-118`](../../../specs/L2.md#l2-118-admin-directory) | `L1-025` | `/admins` shall list names, emails, role or invitation status, last sign-in or invitation time, and the current user at every width from 320 px. Editors shall have read-only access. Owners shall be able to invite, resend, cancel and remove. The last active owner shall not be removed. |
| [`L2-085`](../../../specs/L2.md#l2-085-reflow) | `L1-019` | The directory shall reflow at 320 px without horizontal scrolling. |

## Diagrams

### System context

Owners change access and editors read it. Google verifies each account. The SMTP relay is optional.

![System context — Manage admin access](diagrams/c4-context.png)

### Containers

The API holds the authorization rules. The web app hides controls that the API would reject.

![Containers — Manage admin access](diagrams/c4-container.png)

### Components

`AdminAccountsController` checks the role, then calls `Invitations` and `AdminDirectory`.

![Components — Manage admin access](diagrams/c4-component.png)

### Class structure

`DirectoryEntry` is the stored form. `AdminMember` is the form the browser receives and omits the Google subject.

![Class structure — Manage admin access](diagrams/class-structure.png)

### Behaviour — Invite an admin

The invitation is sent before the entry is saved.

![Behaviour — Invite an admin](diagrams/sequence-invite-an-admin.png)

### Behaviour — Remove an admin

Removal needs a confirmation and ends access on the next request.

![Behaviour — Remove an admin](diagrams/sequence-remove-an-admin.png)
