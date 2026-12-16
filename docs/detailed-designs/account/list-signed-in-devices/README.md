# List signed-in devices

## Overview

A family that signs in with Google can sign in on more than one browser: a laptop, a phone, a shared computer. "Signed in on" in My Account shows where, so the family can notice a device it does not recognise and can decide whether to sign the others out (see [Sign out other devices](../sign-out-other-devices/README.md)). The section is information only. Each device has one row and no control of its own. An anonymous household has no account and so no list.

**device** — one browser that is signed in, that is, one session
**session** — the server's record that a cookie value is signed in, kept as a hash of that value
**This device** — the session whose cookie sent the request, decided on the server
**last active** — the time of the last authenticated request, written at most every five minutes

The design draws three devices with Hove and Brighton as places; the mocks use Ottawa and Gatineau. The design has no loading, error or many-devices state; the mocks add them.

## Description

`AccountStore` creates a session at sign-in. `DeviceName.From` keeps only the browser family and system, for example "Chrome on Mac" or "Safari on iPhone". `DeviceCity.From` reads the IPv4 or IPv6 DB-IP City Lite file in the API image. It returns only the city. No request goes to a location service. A missing file leaves the city empty and does not prevent sign-in. A name that cannot be worked out reads "Unknown device"; an unknown city is left out of the line, with no placeholder (L2-198). The name, kind and city are set once and do not change for the session.

`SessionStore.Touch` writes the last-active time at most once every five minutes per session and renews the cookie's 30 days, up to 90 days after sign-in. A session idle for 30 days expires and is not listed. An eleventh session ends the one least recently used with the reason "replaced", so the list never has more than ten rows. Ended rows are deleted after seven days (L2-200).

`SessionsController.List` answers `GET /api/account/sessions` with `name`, `kind`, `place`, `lastActiveAt` and `current` for the sessions of the cookie's account. The current entry is the session that sent the request. There is no id, address or cookie hash in the response (L2-201).

`DevicesSection` reads the list in parallel with the account and the preferences. `DeviceRow` shows a laptop or a smartphone icon, the name, "{city} · {when}" and, on the current row, the tag "This device" with a check. `RelativeTime.phrase` gives the time.

| Age of last use | Phrase |
|---|---|
| This browser, or under 5 minutes, or a time in the future | Active now |
| 5 to 59 minutes | 5 minutes ago ... 59 minutes ago |
| 60 minutes to 23 hours 59 minutes | 1 hour ago, 2 hours ago ... |
| 24 hours or more | 1 day ago ... 29 days ago |

| State | Section shows |
|---|---|
| Loading | Heading, one skeleton row, no action; announced as "Loading your devices…" after 200 ms |
| Ready, others | This device first, the others by last use, and "Sign out of other devices" |
| Only this device | One row with the tag and no action |
| Error | An alert "Couldn’t load your devices." and Try again; the rest of the page stays usable |

See the [criterion map and deployed image check](../../../test-plans/signed-in-devices/README.md).

**Mocks** — [Default](../../../mocks/pages/account/default.html) · [Only this device](../../../mocks/pages/account/devices-only-this.html) · [Many devices](../../../mocks/pages/account/devices-many.html) · [Loading](../../../mocks/pages/account/devices-loading.html) · [Error](../../../mocks/pages/account/devices-error.html)

**Design system** — [Device row](../../../design-system/components/device-row.html) · [Settings section](../../../design-system/components/settings-section.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-197`](../../../specs/L2.md#l2-197-signed-in-on-section) | `L1-028` | The Signed in on section shall list one row per device, this browser first, with a quiet action to sign out the others only when others exist. |
| [`L2-198`](../../../specs/L2.md#l2-198-device-name-icon-and-place) | `L1-028` | A device shall be named by browser family and system and placed by city, read once at sign-in; no address or user-agent string shall be kept. |
| [`L2-199`](../../../specs/L2.md#l2-199-last-active-time) | `L1-028` | A device's last use shall read Active now, minutes, hours or days ago, from fixed boundaries. |
| [`L2-200`](../../../specs/L2.md#l2-200-sessions-expiry-and-what-the-list-holds) | `L1-028` | A session shall expire after 30 days idle or 90 days, an account shall hold at most 10, and the list shall order this device first then by last use. |
| [`L2-201`](../../../specs/L2.md#l2-201-sessions-list-endpoint) | `L1-028` | GET /api/account/sessions shall return only the caller's sessions, without ids, addresses or user-agent strings, and mark the current one itself. |
| [`L2-206`](../../../specs/L2.md#l2-206-signed-in-on-while-loading-when-it-fails-and-when-it-is-only-this-device) | `L1-028` | The section shall show a skeleton while loading, an alert with Try again when it fails, and no empty state. |
| [`L2-208`](../../../specs/L2.md#l2-208-signed-in-on-layout-and-accessibility) | `L1-028`, `L1-019`, `L1-020` | The section shall lay out from XS to XL, be a named list, use words and an icon for the tag and meet 44 px targets. |
| [`L2-209`](../../../specs/L2.md#l2-209-signed-in-on-performance) | `L1-028`, `L1-022` | The list shall be one indexed read of at most 10 rows, loaded in parallel with the account, and last-active writes shall be throttled. |

## Diagrams

### System context

The family reads the list; no other system is involved, because the address is looked up inside the process.

![System context](diagrams/c4-context.png)

### Containers

The session records live in the Oggio database and are written at sign-in and on use.

![Containers](diagrams/c4-container.png)

### Components

Naming happens once, at sign-in. Reading only selects and orders.

![Components](diagrams/c4-component.png)

### Class structure

The session keeps a device name, optional city and times. The API derives the icon kind from the system. Each row has a full accessible name in the order name, city when known, time and “This device” when current. Equal names stay separate even when the display cuts them short.

![Class structure](diagrams/class-structure.png)

### Behaviour — Show Signed in on

The list is one read in parallel with the account, and the current row comes from the cookie.

![Behaviour — Show Signed in on](diagrams/sequence-show-signed-in-on.png)

### Behaviour — A failed read and its retry

Only the section fails; the rest of My Account stays usable.

![Behaviour — A failed read and its retry](diagrams/sequence-a-failed-read-and-its-retry.png)
