# Enable push notifications

## Overview

A family can ask for a nudge on one device when today's pick is ready or changes. The switch "Notifications on this device" in My Account is about one browser, not the account: another device has its own. Oggio asks the browser for permission only when the switch is activated, subscribes the browser to Web Push, and stores the subscription against the account. The hint explains each state in words: asking, on, blocked and unsupported.

**Web Push** — the browser standard in which a server sends an encrypted message to a push service, which wakes the browser
**subscription** — the endpoint and keys a browser gives for one site on one device
**VAPID** — the key pair, RFC 8292, with which the server identifies itself to the push service
**service worker** — the browser script that receives the push and shows the notification

The section and its saving rules are in [Schedule the morning email](../schedule-the-morning-email/README.md). The notification mock is derived from Today copy; the design draws only the switch.

## Description

The signed-in delivery endpoint and the send job use the same configuration check. [VapidKeys](../../../../backend/src/Oggio.Api/Push/WebPush.cs) verifies a P-256 signing pair and a mailto contact before exposing the public key. The private key stays on the server. A monitored operator contact must be verified separately before deployment. [Chrome checks](../../../test-plans/push-notifications/README.md) exercise the switch separately from the ordinary offline suite.

`MorningPickSection` shows the switch and its hint. `pushSupported()` is false when the browser has no Push or Notification support or the page is not on HTTPS: the switch is off and disabled and the hint reads "This browser can’t show notifications." When permission is already "denied" the switch is disabled and the hint says to allow notifications in the browser's site settings. Otherwise activating the switch makes it busy ("Waiting for your browser…"), calls `Notification.requestPermission()` and, once allowed, `pushManager.subscribe()` with the server's VAPID public key, then `AccountsClient.put()` (L2-185). A dismissed prompt returns the switch to off with no message; a denial shows the blocked hint and one message, and Oggio never asks again.

`PushController` takes the account from the session, validates the endpoint (an `https` address of at most 512 characters) and the key lengths, stores or refreshes the subscription idempotently and keeps at most 10 per account. `DELETE` removes one and answers 204 either way (L2-188). Turning the switch off, or signing out, removes the browser's subscription and the server's copy; other devices keep theirs (L2-171, L2-185).

`PushJob` finds accounts whose lead pick for today is first verified ("ready") or changes to a different event, and allows at most two pushes a day per device. `WebPush` encrypts the payload (RFC 8291), signs with VAPID, and sends with a time-to-live of 4 hours for "ready" and 1 hour for "changed". The payload is `title`, `body` and `url` only: "Today’s pick is ready" and "{title} · {start}". A 404 or 410 deletes the subscription; other failures are retried twice and skipped for the day (L2-191).

The service worker is registered only when the switch is first turned on. The push listener always shows a notification, with the tag `oggio-today` so a changed pick replaces the first. The notification click listener opens or focuses Today. The worker caches nothing.

| State | Switch | Hint |
|---|---|---|
| Off, can ask | off | Your browser will ask first |
| Asking | busy | Waiting for your browser… |
| On | on | A nudge when today’s pick is ready, or changes |
| Blocked | off, disabled | Blocked in this browser. Allow notifications for Oggio in your browser’s site settings. |
| Unsupported | off, disabled | This browser can’t show notifications. |

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [Off](../../../mocks/pages/account/default.html) · [Asking](../../../mocks/pages/account/push-asking.html) · [On](../../../mocks/pages/account/push-on.html) · [Blocked](../../../mocks/pages/account/push-blocked.html) · [Unsupported](../../../mocks/pages/account/push-unsupported.html) · [Blocked message](../../../mocks/notifications/account-toast/warning.html) · [Notification, derived](../../../mocks/notifications/push-notification/default.html) · [Pick changed, derived](../../../mocks/notifications/push-notification/changed.html)

**Design system** — [Preference row](../../../design-system/components/pref-row.html) · [Push notification preview](../../../design-system/components/push-notification.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-185`](../../../specs/L2.md#l2-185-notifications-on-this-device) | `L1-028` | The notifications switch shall ask the browser only when activated and show asking, on, blocked and unsupported states in words. |
| [`L2-191`](../../../specs/L2.md#l2-191-push-notifications) | `L1-028` | A push shall carry only a title, the pick's name and start, use VAPID and Web Push encryption, and be sent at most twice a day per device. |

## Diagrams

### System context

The browser and the push service sit between Oggio and the device.

![System context](diagrams/c4-context.png)

### Containers

The service worker is a separate container because it runs in the browser, outside the page.

![Containers](diagrams/c4-container.png)

### Components

Subscribing is a page concern; sending and showing are separate from it.

![Components](diagrams/c4-component.png)

### Class structure

A subscription is a record of endpoint and keys, and nothing about the family.

![Class structure](diagrams/class-structure.png)

### Behaviour — Turn on notifications on this device

Unsupported, blocked, dismissed, denied and allowed each end in a different, worded state.

![Behaviour — Turn on notifications on this device](diagrams/sequence-turn-on-notifications.png)

### Behaviour — Send a push

A gone subscription is deleted; a delivered push always shows a notification.

![Behaviour — Send a push](diagrams/sequence-send-a-push.png)
