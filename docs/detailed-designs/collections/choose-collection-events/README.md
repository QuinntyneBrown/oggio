# Choose collection events

**Status:** In progress in [#555](https://github.com/QuinntyneBrown/oggio/issues/555). Hand-picked lists are built, behind `Collections:Enabled`. Rules, the choice between the two ways and the record of when an event joined are not.

## Overview

A collection's events are chosen in one of two ways. A rule picks every event that matches an expression over public event facts, so new events join by themselves. A hand-picked list holds exactly the events the team chose, in its order. The page, carousels on Today, emails and the editor all read the result. This feature covers the Events tab of the collection editor, the server's evaluation of both ways, and the record of when each event joined a collection.

**rule** — expression in the event picker's language that decides which events belong
**hand-picked list** — ordered list of at most 100 event IDs chosen by the team
**public fact** — property of an event that is the same for every family: activity, category, date, startTime, price, age, minAge, maxAge, score, verified, city, venue, organiser, title and text
**qualifying event** — event that is published, has not ended and has a described picture
**described picture** — cover image with alt text

The rule language is the one of the [event picker](../../admin/choose-events/README.md) (L2-250). The editor around the tab is designed in [Manage collections](../manage-collections/README.md).

## Description

### The Events tab

`CollectionEventsTab` shows the radio group "How events are chosen" with "By a rule" and "Hand-picked" (L2-328 criterion 1). `EventChoice` records the choice: `Mode` (`rule` or `picked`), `Rule`, `LastRule` and `EventIds`. Switching to hand-picked fills `EventIds` with the rule's events, at most 100, in the rule's order. Switching back restores `LastRule`, or an empty rule.

### Rules in the browser

The Rule field calls `compile(text, { scope: 'collection' })` from `event-query.ts` as it is typed. The collection scope refuses `eligible`, `distance`, `driveMinutes` and `FROM` with "{field} needs a household, so a collection can’t use it.", and `occasion` with "occasion is worked out on each device, so a collection can’t use it." Every other `QueryError` reads as it does in the picker (L2-328 criterion 3). An error shows under the field as an alert, the list reads "Fix the rule to see its events." and publishing is refused (L2-328 criterion 4).

### Rules on the server

`CollectionRule` in `Oggio.Domain` is the server's copy of the picker grammar, limited to public facts. `Parse(text)` returns a rule or a `RuleProblem` with the same message and position as the browser. It recognises comparisons, IN lists, NOT, AND, OR and a separate ORDER BY, and refuses the household fields, `occasion` and `FROM`. It compiles each condition to a predicate over a `CollectionCandidate`, which holds an event's public facts. Both test suites should read one table of example rules and expected answers, so the two parsers cannot drift apart. The server's answer is the one that counts.

### Working out the events

`CollectionEvents.Resolve(choice, now)` returns a `CollectionMatch`: the ordered events, their number and `NoPicture`, the number left out for want of a described picture. It reads the events of every area from `AdminCatalogue`.

- A rule keeps the qualifying events that match. It orders them by its ORDER BY, or by date, start time and ID, and keeps the first 200 (L2-328 criterion 5).
- A hand-picked list keeps its events in order and drops any that no longer qualify (L2-328 criterion 9). It holds at most 100.

`CollectionEvents` keeps each live collection's result in memory for 60 seconds, keyed by the collection and the `Version` of the collections document. The page, Today's carousels and the update emails share one evaluation. A collection or catalogue change shows within that time on every replica (L2-342 criterion 3).

### The list in the editor

The tab posts the unsaved `EventChoice` to `POST api/admin/collections/events/match` with a 400 ms debounce. The answer carries the number of events, the first 20 with photo, title and "{day} {date} · {venue} · {activity}", the number left over and `NoPicture` (L2-328 criterion 7). A rule with a problem answers 400 with the `RuleProblem`.

`NoPicture` shows as "{n} more match but have no picture, so they’re left out." with a link to Events filtered to "Needs images" (L2-328 criterion 8). Those events appear nowhere a collection is shown.

### Hand-picked lists

`CollectionEventsTab` holds the list. "Add an event" posts the words and the IDs already in the list to `POST api/admin/collections/events/search`, because a hundred IDs are too long for an address. `CollectionPages.Search` returns up to 6 published, upcoming events with a picture whose title contains the words, whatever their case and accents, soonest first (L2-328 criterion 6). A chosen event joins at the end and the search keeps focus. Each listed event has "Move up", "Move down" and "Remove {title}", with the focus rules of L2-343 criterion 4. A 101st event is refused in the browser with "A collection can hold 100 hand-picked events.", and the server refuses it again on save. Past 20 events the list offers "Show all {n}". A list with nothing left reads "No events yet. Add some above."

`CollectionDetail` carries the draft's events that families could see now, with what each row shows. An event that ended or lost its picture is not among them, yet stays in the stored draft, so a picture put back brings its event back. `AdminCollections.Picked` compares the saved list with the stored one by the events that still qualify. When they agree, nothing changed and the stored list stays. When they differ, the saved list replaces it, and the events that had dropped out are gone from it. An event that is new to the list must qualify.

A refused save opens the tab that holds the problem, then moves focus to it.

### When an event joined

The update emails need to know which events are new since a subscriber's last email (L2-337 criterion 2). `CollectionMembers` holds one row per collection and event, with `JoinedAt`. `CollectionMatcher` is a hosted service that runs every 5 minutes. For each live collection it resolves the events and adds a row, at the current time, for each event that has none. A row stays until its event ends, so an event that leaves and comes back is not new again.

| Endpoint | Purpose |
|---|---|
| `POST api/admin/collections/events/match` | Works out an unsaved choice: count, first 20, the rest and `NoPicture` |
| `POST api/admin/collections/events/search` | Up to 6 published, upcoming events with a picture, by title |

| Outcome | Result |
|---|---|
| A rule that can be read | 200 with the match |
| A rule with a problem | 400 with the message and its position |
| A 101st hand-picked event, or an event that does not qualify | 400 ProblemDetails on save |

**Proposed design elements** — `EventChoice`, `CollectionEventsTab`, `CollectionRule`, `RuleProblem`, `CollectionCandidate`, `CollectionEvents`, `CollectionMatch`, `CollectionMembers`, `CollectionMatcher`, and the `collection` scope of `compile`.

| Mock | States |
|---|---|
| Collection editor | [events](../../../mocks/pages/admin-collection/events.html) · [rule-error](../../../mocks/pages/admin-collection/rule-error.html) · [hand-picked](../../../mocks/pages/admin-collection/hand-picked.html) · [empty](../../../mocks/pages/admin-collection/empty.html) |

**Design system** — [Collection editor](../../../design-system/components/collection-editor.html) · [Radio group](../../../design-system/components/radio-group.html) · [Textarea](../../../design-system/components/textarea.html)

**Implementation references** — [event-query.ts](../../../../frontend/projects/admin/src/app/event-query.ts) · [event-search.ts](../../../../frontend/projects/admin/src/app/event-search.ts) · [AdminCatalogue.cs](../../../../backend/src/Oggio.Api/Admin/AdminCatalogue.cs) · [CarouselRules.cs](../../../../backend/src/Oggio.Domain/CarouselRules.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-328`](../../../specs/L2.md#l2-328-which-events-belong) | `L1-037` | A collection's events shall be chosen by a rule over public event facts or by hand, worked out on the server and limited to published, upcoming events with a described picture. |

<details>
<summary>L2-328: Which events belong · Partial</summary>

Mocks: [by a rule](../../../mocks/pages/admin-collection/events.html), [rule error](../../../mocks/pages/admin-collection/rule-error.html), [hand-picked](../../../mocks/pages/admin-collection/hand-picked.html), [no events yet](../../../mocks/pages/admin-collection/empty.html).

**Acceptance Criteria:**
1. Given the Events tab, when it renders, then a radio group "How events are chosen" offers "By a rule" ("New events that match join by themselves") and "Hand-picked" ("Exactly these, in this order"). Switching to hand-picked starts with the rule's events, at most 100, in the rule's order. Switching to a rule starts with the rule last used, or an empty one.
2. Given "By a rule", when it renders, then "Rule" takes an expression in the event picker's language (L2-250 criterion 2), and the hint reads "Same language as the event picker. A collection can use activity, category, date, startTime, price, age, minAge, maxAge, score, verified, city, venue, organiser, title and text."
3. Given a rule, when it uses `eligible`, `distance`, `driveMinutes` or `FROM`, then it is refused with "{field} needs a household, so a collection can’t use it." Given `occasion`, then "occasion is worked out on each device, so a collection can’t use it." Every other error reads as it does in the picker (L2-250 criterion 4).
4. Given a rule with an error, when it is typed, then the error shows under it as an alert, the list reads "Fix the rule to see its events." and Publish is refused (L2-330 criterion 4).
5. Given a rule, when it is evaluated, then the server applies it to stored events that are published, have not ended and have a described picture, in every area Oggio covers. A rule can name a `city`. Without ORDER BY, events are ordered by date, then start time, then ID. A collection holds at most the first 200 matches.
6. Given "Hand-picked", when it renders, then "Add an event" searches published, upcoming events with a picture by title and offers up to 6 that are not in the list. Each listed event has "Move up", "Move down" and "Remove {title}". A collection holds at most 100. A 101st is refused with "A collection can hold 100 hand-picked events."
7. Given either way, when the list renders, then it reads "{n} events match today · the list changes as listings do" or "{n} events in this order". It shows the first 20 with their photo, title and "{day} {date} · {venue} · {activity}", then "and {n} more". A hand-picked list adds "Show all {n}", so any event in it can be moved or removed.
8. Given events that match but have no described picture, when the list renders, then "{n} more match but have no picture, so they’re left out." links to Events filtered to "Needs images" (L2-115). They appear nowhere a collection is shown.
9. Given an event that ends, is unpublished or loses its picture, when the collection is next read, then it drops out by itself, from a hand-picked list too. A hand-picked list with nothing left reads "No events yet. Add some above."

</details>

## Diagrams

### System context

The team writes a rule or picks events. Approved sources keep the catalogue that a rule reads up to date.

![System context](diagrams/c4-context.png)

### Containers

The discovery job refreshes the listings. The API works out each collection's events and keeps when each one joined.

![Containers](diagrams/c4-container.png)

### Components

The browser checks a rule as it is typed. The server parses it again and is the only one whose answer counts.

![Components](diagrams/c4-component.png)

### Class structure

One choice per collection. A rule compiles to a predicate over public facts only.

![Class structure](diagrams/class-structure.png)

### Behaviour — Match a rule

A rule with a problem never reaches the catalogue. A valid one returns its events in order.

![Behaviour — Match a rule](diagrams/sequence-match-a-rule.png)

### Behaviour — Record when events join

Every 5 minutes the matcher notes the events that are new to each live collection.

![Behaviour — Record when events join](diagrams/sequence-record-when-events-join.png)
