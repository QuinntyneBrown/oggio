# Locate a household

## Overview

An approximate home is a rounded point and a time zone. Oggio uses this point for local dates and travel estimates.

## Description

`Place.Resolve` normalizes a typed Canadian city or chooses the longest supported postal prefix. The server saves the coordinate triple. A revisit shows a saved-location indicator. The proposed response derives the nearest catalog label for display without storing the original text.

The `location` group keeps its own screen. `LocationField` draws the town field, “or” and “Use my location” for setup and for [one edited group](../edit-one-group-from-household/README.md). `Wizard.locate` requests a position only on activation. It rounds both coordinates before transmission and ignores obsolete callbacks. The field stays open meanwhile, and typing in it ends the request. The success box takes the button’s place and names the area. Unsupported devices, refusal and a 10 s timeout preserve manual entry.

| Mock | States |
|---|---|
| Setup · Location | [default](../../../mocks/pages/setup-location/default.html) · [empty](../../../mocks/pages/setup-location/empty.html) · [loading](../../../mocks/pages/setup-location/loading.html) · [error](../../../mocks/pages/setup-location/error.html) · [invalid](../../../mocks/pages/setup-location/invalid.html) · [submitting](../../../mocks/pages/setup-location/submitting.html) · [locating](../../../mocks/pages/setup-location/locating.html) · [located](../../../mocks/pages/setup-location/located.html) · [denied](../../../mocks/pages/setup-location/denied.html) · [unsupported](../../../mocks/pages/setup-location/unsupported.html) · [saved](../../../mocks/pages/setup-location/saved.html) |

**Implementation references** — [wizard.ts](../../../../frontend/projects/onboarding/src/lib/wizard/wizard.ts) · [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [EditGroupHandler.cs](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs) · [Onboarding.cs](../../../../backend/src/Oggio.Domain/Onboarding.cs) · [Place.cs](../../../../backend/src/Oggio.Domain/Place.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-019`](../../../specs/L2.md#l2-019-city-or-postal-prefix) | `L1-005` | Given the `location` question, when it renders, then it shows "Where do you live?", the lead "We only need a rough area to find what's near. A city or the start of your postal code is plenty.", and a field labelled "City or postal code" with `autocomplete="postal-code"`. |
| [`L2-020`](../../../specs/L2.md#l2-020-device-location) | `L1-005` | Given "Use my location" is activated, when the browser returns 43.65432, -79.38321, then the request body is `["43.65","-79.38","<IANA zone>"]` with 2-decimal rounding done before sending. |
| [`L2-021`](../../../specs/L2.md#l2-021-location-minimisation) | `L1-005` | Given any accepted location, when the household row is read, then it contains only `[lat, lon, zone]` with coordinates rounded to 2 decimals, and no raw city or postal text. |

<details>
<summary>L2-019: City or postal prefix · Implemented in the spec baseline</summary>

1. Given the `location` question, when it renders, then it shows "Where do you live?", the lead "We only need a rough area to find what's near. A city or the start of your postal code is plenty.", and a field labelled "City or postal code" with `autocomplete="postal-code"`.
2. Given "toronto", " Toronto " or "Montréal", when submitted, then it resolves to the catalog point and time zone.
3. Given "M5V 3L9" or "M5V", when submitted, then it resolves by the longest matching prefix.
4. Given "Springfield", when submitted, then the API returns 400 "Try a supported city, postal code or device location."
5. Given the field is empty, when it renders, then "Continue" is disabled.

</details>

<details>
<summary>L2-020: Device location · Partial in the spec baseline</summary>

1. Given "Use my location" is activated, when the browser returns 43.65432, -79.38321, then the request body is `["43.65","-79.38","<IANA zone>"]` with 2-decimal rounding done before sending.
2. Given a location request is pending, when it renders, then the button is disabled, shows a spinner and "Finding you…", and "Continue" is disabled. The field stays as it is: typing in it ends the request, and a late reply changes nothing.
3. Given the location resolves, when it renders, then a success box in place of the button says "Found you near {nearest catalog place}" and has focus. Typing in the field brings the button back.
4. Given permission is denied or no reply arrives within 10 000 ms, when it renders, then the hint "Your browser didn't share a location. Type your city instead — it works just as well." is announced and shown under the field and the button, and the field has focus.
5. Given geolocation is unsupported, when the step renders, then only the field shows, without "or" and "Use my location".
6. Given latitude outside ±90, longitude outside ±180, or an invalid zone, when submitted, then the API returns 400.
7. Given MD or wider, when the question renders, then the field and "Use my location" are two equal columns with "or" between them, and the button lines up with the box of the field, also while an error shows under it. On smaller screens they are stacked, with "or" between two lines.

</details>

<details>
<summary>L2-021: Location minimisation · Implemented in the spec baseline</summary>

1. Given any accepted location, when the household row is read, then it contains only `[lat, lon, zone]` with coordinates rounded to 2 decimals, and no raw city or postal text.
2. Given a revisit of `location` after setup, when it renders, then the field shows "Saved location" rather than the original text.

</details>

## Diagrams

### System context

Oggio turns a place name or a device reading into a coarse home location.

![System context — Locate a household](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API, browser services and relational storage. The household row holds the private state.

![Containers — Locate a household](diagrams/c4-container.png)

### Components

The typed and device paths converge at `Place.Resolve` for server validation.

![Components — Locate a household](diagrams/c4-component.png)

### Class structure

The same location step accepts either one lookup string or a rounded coordinate triple.

![Class structure — Locate a household](diagrams/class-structure.png)

### Behaviour — Resolve typed input

A catalog match replaces raw text before persistence.

![Behaviour — Resolve typed input — Locate a household](diagrams/sequence-resolve-typed-input.png)

### Behaviour — Use device coordinates

The browser rounds the point before the request leaves the device.

![Behaviour — Use device coordinates — Locate a household](diagrams/sequence-use-device-coordinates.png)
