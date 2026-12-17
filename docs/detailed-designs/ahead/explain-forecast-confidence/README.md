# Explain forecast confidence

## Overview

Confidence expresses how recently an organizer’s listing received confirmation. The label beside the meter makes the evidence understandable without colour.

## Description

`ConfidenceMeter` maps Verified, Likely and Early look to three, two and one filled bars. An empty day carries its separate No picks text. The meter consumes the API label and performs no ranking.

The same introduction and three explanations appear in two places. One template draws both, so they cannot drift apart.

- **The dialog** opens from “How sure?”. It rises from the bottom on phones and centres from MD. Escape returns focus to the opener.
- **The panel** shows from MD in both ranges. It follows the days at MD. From LG it sits beside them, and the button goes away. When the panel is too narrow for two columns, each explanation moves under its meter.

**Design elements** — `ConfidenceMeter`, `Dialog`, `Panel`.

| Mock | States |
|---|---|
| Ahead | [default](../../../mocks/pages/ahead/default.html) · [month](../../../mocks/pages/ahead/month.html) |
| Confidence explainer | [default](../../../mocks/dialogs/how-sure/default.html) |

**Implementation references** — [forecast.ts](../../../../frontend/projects/forecast/src/lib/forecast/forecast.ts)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-043`](../../../specs/L2.md#l2-043-confidence-meter-and-how-sure) | `L1-009` | Given any confidence display, when it renders, then three bars are filled 3/2/1 for Verified/Likely/Early look, always next to the label word. |

<details>
<summary>L2-043: Confidence meter and &quot;How sure?&quot;</summary>

1. Given any confidence display, when it renders, then three bars are filled 3/2/1 for Verified/Likely/Early look, always next to the label word.
2. Given "How sure?" is activated, when the dialog opens, then it shows "Picks firm up as the day gets closer. Today's are always checked that morning." and three explanations:
   - Verified: "The organiser's listing was checked again today and it fits everyone's plans."
   - Likely: "Listed recently and a good fit, but not yet checked again for that day."
   - Early look: "An early look from listings further out. Expect it to change."
3. Given XS, when the dialog opens, then it slides up from the bottom. From MD it is centred.
4. Given the 7 or the 30 days, when they render from MD, then the same introduction and explanations also show in a panel headed "How sure?": under the days at MD and beside them from LG. Phones use the dialog alone.

</details>

## Diagrams

### System context

A visitor can interpret the strength of evidence behind each recommendation.

![System context — Explain forecast confidence](diagrams/c4-context.png)

### Containers

The Oggio web app boundary contains `Forecast`, `ConfidenceMeter`, `Panel` and `Dialog`.

![Containers — Explain forecast confidence](diagrams/c4-container.png)

### Components

`Forecast` supplies the label to `ConfidenceMeter`. It shows one explanation in `Panel` and opens the same one in `Dialog`.

![Components — Explain forecast confidence](diagrams/c4-component.png)

### Class structure

A common label feeds both the meter and the explanation.

![Class structure — Explain forecast confidence](diagrams/class-structure.png)

### Behaviour — Inspect the evidence labels

The same label drives the day and its explanation. The panel shows from MD, and the button that opens the dialog shows below LG.

![Behaviour — Inspect the evidence labels — Explain forecast confidence](diagrams/sequence-inspect-the-evidence-labels.png)
