# Sign out other devices

## Overview

"Sign out of other devices" in My Account ends every other session of the account in one step and leaves this browser signed in. It is the family's answer to a lost phone, a shared computer left signed in, or a device it does not recognise in [Signed in on](../list-signed-in-devices/README.md). The design draws one action, a confirmation dialog and a message. It draws no way to sign out one device, so none exists. The action asks first because the other devices lose access at once.

**revoke** — to end a session on the server, so that its cookie stops working
**confirmation dialog** — the alert dialog "Sign out of your other devices?"
**audit entry** — a log line with the time, a hash of the acting session and a count, and nothing personal

Signing out this browser is a different action, described with My Account sign-out (L2-171). A device that is signed out from elsewhere receives no message; its next request is refused.

## Description

`DevicesSection` shows the action only when other devices exist. `SignOutOthersDialog` opens as an alert dialog with the title "Sign out of your other devices?" and the line "{names} will need to sign in with Google again. You stay signed in here." Focus moves to Cancel; Tab is trapped; Esc, Cancel, the close button and the backdrop close it without sending anything and return focus to the action (L2-202). `DeviceNames.join` composes the names in list order.

| Other devices | Line begins |
|---|---|
| One | Safari on iPhone |
| Two | Safari on iPhone and Chrome on Android |
| Three names | Safari on iPhone, Chrome on Android and Edge on Windows |
| Four or more names | Safari on iPad, Safari on iPhone and 3 more |
| Equal names | Chrome on Android (2) |

Confirming calls `SessionsApi.revokeOthers`. The dialog goes busy: both buttons and the close button are disabled, the confirm button reads "Signing out…", Esc does nothing and a status line says "Signing out". On a 200 the dialog closes, the list shows what the server sent, focus moves to the "Signed in on" heading and the message "Signed out of your other devices." appears. On a failure, a timeout after 10 seconds, a 5xx or a 429 the dialog stays open with "Couldn’t sign them out. Please try again." and "They may still be signed in.", and focus goes to "Sign them out". A 401 sends the page to sign-in (L2-203).

The two lines of the failure alert share one text node. A line break keeps the second sentence separate on screen. On success, `Devices` waits for the dialog to close, focuses the section heading and only then asks `AccountMessages` to show the result. The [screen reader check](../../../test-plans/signed-in-devices/README.md#keyboard-and-screen-reader) exercises both responses.

`SessionsController.RevokeOthers` answers `POST /api/account/sessions/revoke-others` with no body. `SessionRevoker` runs one transaction that ends every other live session of the account with the reason "signed out by another device", deletes the push subscriptions stored with those sessions and writes the audit entry; all or nothing. It never ends the caller's session. A repeat answers 200 with `signedOut: 0`. A session created after the transaction began is not ended (L2-204).

`SessionAuthentication` checks every request against the store; no cache of a session's validity lasts longer than 5 seconds. A revoked cookie receives 401 and a cleared `__Host-oggio-session`. On My Account that sends the browser to `/sign-in?return=%2Faccount` once; on the other tabs the shell loses its account entry and the household keeps working. Neither shows a message, so a shared computer does not reveal account activity (L2-205).

The endpoint refuses a cross-site request with 403, accepts no account or session id, needs no new sign-in and is limited to 10 a minute per account and 30 a minute per address. The audit entry holds no email, name, device name, city, address or user-agent string (L2-207).

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [Two devices](../../../mocks/dialogs/account-sign-out-others/default.html) · [One](../../../mocks/dialogs/account-sign-out-others/one.html) · [Many](../../../mocks/dialogs/account-sign-out-others/many.html) · [Busy](../../../mocks/dialogs/account-sign-out-others/busy.html) · [Failed](../../../mocks/dialogs/account-sign-out-others/failed.html) · [Only this device](../../../mocks/pages/account/devices-only-this.html) · [Message](../../../mocks/notifications/account-toast/info.html) · [Sign in](../../../mocks/pages/sign-in/default.html)

**Design system** — [Dialog](../../../design-system/components/dialog.html) · [Device row](../../../design-system/components/device-row.html) · [Toast](../../../design-system/components/toast.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-202`](../../../specs/L2.md#l2-202-sign-out-of-other-devices-and-its-confirmation) | `L1-028` | The action shall open an alert dialog that names the other devices, focuses Cancel, traps focus and closes on Esc without sending anything. |
| [`L2-203`](../../../specs/L2.md#l2-203-signing-the-other-devices-out-busy-done-and-failed) | `L1-028` | Confirming shall show a busy state, then only this device and one message, or a failure with a retry that leaves the list unchanged. |
| [`L2-204`](../../../specs/L2.md#l2-204-revoke-the-other-sessions-endpoint) | `L1-028` | POST revoke-others shall end every other session and delete their push subscriptions in one transaction, never the caller's, and be safe to repeat. |
| [`L2-205`](../../../specs/L2.md#l2-205-what-a-signed-out-device-sees) | `L1-028`, `L1-017` | A signed-out device shall receive 401 within 5 seconds and be sent to sign-in or lose its account entry, with no message. |
| [`L2-207`](../../../specs/L2.md#l2-207-device-security-and-privacy) | `L1-028`, `L1-021` | The action shall be limited to the caller's account, protected against cross-site requests, rate limited and audited without personal data. |
| [`L2-208`](../../../specs/L2.md#l2-208-signed-in-on-layout-and-accessibility) | `L1-028`, `L1-019`, `L1-020` | The dialog shall be a named alert dialog with 44 px targets, stacked buttons below MD and no motion under reduced motion. |
| [`L2-209`](../../../specs/L2.md#l2-209-signed-in-on-performance) | `L1-028`, `L1-022` | The dialog shall go busy within 100 ms and the server shall finish at p95 within 100 ms. |

Amended in place for this feature: L2-162 (session lifetime), L2-169, L2-171 (criterion 7) and L2-188 (a push subscription is stored with its session).

## Diagrams

### System context

The person at the other device is a second actor: the effect reaches them on their next request.

![System context](diagrams/c4-context.png)

### Containers

Sessions, push subscriptions and the audit log change in one transaction.

![Containers](diagrams/c4-container.png)

### Components

The dialog owns the wording and states; the revoker owns the transaction.

![Components](diagrams/c4-component.png)

### Class structure

A push subscription carries the hash of its session so that ending the session removes it.

![Class structure](diagrams/class-structure.png)

### Behaviour — Sign out the other devices

Cancel sends nothing; failure ends nothing.

![Behaviour — Sign out the other devices](diagrams/sequence-sign-out-the-other-devices.png)

### Behaviour — A signed-out device asks again

The signed-out device is refused and cleared without a message.

![Behaviour — A signed-out device asks again](diagrams/sequence-a-signed-out-device-asks-again.png)
