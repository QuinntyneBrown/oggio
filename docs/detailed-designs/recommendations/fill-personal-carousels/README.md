# Fill personal carousels

## Overview

A personal carousel is a template. The Oggio team writes the template once, with a title such as "Because {name} loves {interest}". The server fills it for each household from that household's own answers at the moment the household asks for Today.

A signal is the fixed way a template reads a household. Six signals exist: a person's interest, children together, faith, good fits, something you saved and a night out. The last two read what the household did and are designed in [Fill the saved-event and sitter carousels](../fill-saved-and-sitter-carousels/README.md). A placeholder is one of seven tokens that a signal may replace in a title or note: `{name}`, `{interest}`, `{children}`, `{ages}`, `{faith}`, `{saved}` and `{when}`.

Nothing that a template produces is stored. The filled title, the matched person, the matched answer, the saved event and the sitter date exist only in the response to that household. Oggio Admin shows the template and a made-up sample family. It never shows a household, a count of households or which signal matched whom.

## Description

`PersonalCarousels` is a static class in `Oggio.Domain`. `Expand(definition, family, eligible)` returns zero to three filled carousels for one personal definition.

| Signal | Carousels made | Events | Left out when |
|---|---|---|---|
| `PersonInterest` | One per person and interest pair with 3 or more events, at most 3 | Events that carry the interest tag (L2-060) | No pair reaches 3 events |
| `ChildrenTogether` | One | Events whose age range includes every child | Fewer than 2 children |
| `Faith` | One | Events tagged for the shared faith (L2-046) | No faith, "No faith" or "Something else" |
| `GoodFits` | One | Highest-ranked events after the picks | Fewer than 3 events |
| `SomethingYouSaved` | One | Today's events that share an interest tag with the most recent usable saved event (L2-244) | No usable saved event, or fewer than 3 similar events |
| `ANightOut` | One | Evening events for adults, children's age rules off (L2-245) | No partner or child, no booking in the last 14 days, or fewer than 3 events |

`PersonInterest` ranks the pairs by event count, highest first. It takes the best pair of each person before it takes a second pair of any person. Ties resolve by the order of people in the household, then by interest name.

Every personal carousel orders its events by `RankedOuting.Score`, highest first (L2-045).

`CarouselTemplate.Fill(template, values)` replaces only the seven placeholders. Each value is the household's stored text and reaches the browser as JSON text, which the Angular template renders through interpolation, never as markup (L2-093). The visitor's own interests use the second-person form: a template "Because {name} loves {interest}" reads "Because you love swimming" for the visitor. `{children}` joins first names with "and". `{ages}` joins ages in the same order.

The slug of a filled carousel is the template slug plus a position, for example `because-loves-1`. The position is stable for one household and one day because the pair order is deterministic. The slug carries no name and no interest, so a URL in browser history or a proxy log reveals neither.

`GetCarouselHandler` resolves a personal slug by running `Expand` for the requesting household and taking the position. A browser without that household's cookie receives no events (L2-138 criterion 7).

Three controls keep household data out of operational records (L2-018, L2-094). The handlers log the operation name and counts only. The request span records the route template `api/today/carousels/{slug}`, not the filled title. `LoggingTests` gains a case that requests carousels for a synthetic household and asserts that no name, interest or faith appears in captured records.

Both endpoints return `Cache-Control: private, no-store`. Deleting a household (L2-071) needs no carousel step: no table holds a filled carousel. The saved events and sitter dates that the two newer signals read are erased with the household (L2-247).

`CarouselPreviewFamily.Sample` is a fixed, made-up household in code: Maya, Leo aged 6 who enjoys swimming, and Ava aged 9. The admin preview (L2-144) passes it to the same `Expand`. It is not stored data and matches no real household.

`CarouselPreviewFamily.Sample` also holds a made-up saved event and a made-up sitter date so the two newer signals preview. `PersonalCarouselsTests` covers each signal, the three-carousel cap, the fairness order, the visitor form and the placeholder allow-list.

**Proposed design elements** — `PersonalCarousels`, `CarouselSignal`, `CarouselTemplate`, `CarouselPreviewFamily`.

**Implementation references** — [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs) · [InterestMatcher.cs](../../../../backend/src/Oggio.Domain/InterestMatcher.cs) · [FaithPreference.cs](../../../../backend/src/Oggio.Domain/FaithPreference.cs) · [RankedOuting.cs](../../../../backend/src/Oggio.Domain/RankedOuting.cs) · [LoggingTests.cs](../../../../backend/tests/Oggio.Tests/LoggingTests.cs) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-142`](../../../specs/L2.md#l2-142-personal-carousels-and-household-privacy) | `L1-027` | A personal carousel shall be a template that the server fills per household at request time; no filled value, saved event or sitter date shall be stored in it, logged, cached publicly or shown in Oggio Admin. |

<details>
<summary>L2-142: Personal carousels and household privacy · Gap in the spec baseline</summary>

1. Given the signal "A person’s interest" with the title "Because {name} loves {interest}", when Today is built for Maya's household, then one carousel is made for each person and interest with at least 3 qualifying events that carry that interest tag (L2-060), for example "Because Leo loves swimming". At most 3 are made, taking the pairs with the most events, and no person gets two before each person with a match has one.
2. Given the signal "Children together" with the title "For {children} together", when the household has two or more children, then the carousel holds events whose age range includes every child, and its note names them with their ages. With fewer than two children it is left out.
3. Given the signal "Faith" with the title "Because you’re {faith}", when the household shared a faith other than "No faith" or "Something else", then the carousel holds events tagged for that faith (L2-046). With no faith shared it is left out.
4. Given the signal "Good fits", when Today is built, then the carousel holds the highest-ranked qualifying events after the picks.
5. Given a title or note template, when it is filled, then only `{name}`, `{interest}`, `{children}`, `{ages}`, `{faith}`, `{saved}` and `{when}` are replaced, with the household's own stored values rendered as text, and the visitor's own interests read "Because you love {interest}".
6. Given the admin application, when any page or endpoint is used, then it shows the template and never a household, a count of households, a filled title, a saved event, a sitter date, or which signal matched whom. A preview uses a fixed sample household that is not stored data (L2-144).
7. Given logs, traces and telemetry, when a personal carousel is served, then no filled title, name, interest, faith, saved event or sitter date is recorded (L2-018, L2-094).
8. Given a personal carousel's response, when cached, then it is private to the household: `Cache-Control: private, no-store`.
9. Given a household is deleted (L2-071), when it is erased, then nothing about its carousels remains, because none was stored. Its saved events and sitter dates, which the two new signals read, are erased with it (L2-247 criterion 6).
10. Given the signals "Something you saved" and "A night out", when Today is built, then they are filled from the household's saved events and sitter dates as L2-244 and L2-245 say. They are the only signals that read something the household did rather than answered; both read only the household's own records (L2-247).

</details>

## Diagrams

### System context

The household sees its own names. The team sees only the template.

![System context — Fill personal carousels](diagrams/c4-context.png)

### Containers

The filled values travel only between the API and the household's browser.

![Containers — Fill personal carousels](diagrams/c4-container.png)

### Components

`PersonalCarousels` is the only component that reads household answers for a carousel.

![Components — Fill personal carousels](diagrams/c4-component.png)

### Class structure

The signal list and the placeholder list are closed enumerations in code.

![Class structure — Fill personal carousels](diagrams/class-structure.png)

### Behaviour — Fill a template for a household

The pairs are ranked and capped before any title is filled. The log line carries counts only.

![Behaviour — Fill a template for a household — Fill personal carousels](diagrams/sequence-fill-a-template.png)

### Behaviour — Preview a template in Oggio Admin

The admin preview runs the same code against a made-up household.

![Behaviour — Preview a template in Oggio Admin — Fill personal carousels](diagrams/sequence-preview-with-the-sample.png)
