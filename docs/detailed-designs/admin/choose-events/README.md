# Choose events

## Overview

Editors use the same search to build a hand-picked row for Today and to preview one event on Welcome. Live describes what the editor published. A household sees a row only if at least three events qualify. To explain that difference without identifying a visitor, Admin checks a fictional household. The [carousel editor](../create-and-edit-a-carousel/README.md), [list](../list-and-order-carousels/README.md) and [home page](../publish-the-home-pick/README.md) retain their own save and publish actions.

## Description

`EventPicker` keeps pending IDs in click order across searches. It renders 30 rows at a time. Cancel drops the pending list. The carousel rejects duplicates, appends confirmed events and focuses the first addition. For Home, the picker joins upcoming results to the existing event list by ID. `eventRow` supplies the cover, live flag and reason. A preview changes neither the live ID nor the confirmation step. The server checks again at publication.

`SampleCheck` derives local times, travel and eligibility from the catalogue at the API clock. It runs the same schedule and ranking as a new fictional Toronto family with no prior selection. It removes the sample picks and reports the first exclusion for each listing. The list summarises those facts. The editor checks the full unsaved selection through the preview endpoint. Refresh runs it again. Display dates affect the row separately. Neither the browser nor the Admin endpoint reads a visitor’s household.

Filters build conditions, Query edits the whole expression and Ask drafts text. `EventSearch` is the one place that knows how each filter is written. It finds a filter’s own criteria among the terms, swaps them in place and names them for the chips, so a control and a query typed by hand never disagree. `EventFilters` draws the rail and counts what each category and city would leave by running the search without that list. The parser recognises comparisons and IN lists, nests NOT, AND and OR and keeps ORDER BY separate. It compiles only recognised fields to predicates. The applied search remains intact on failure. The picker evaluates it against the current destination, orders the matches and renders a page. Costs are CAD, distances are from Toronto unless the search names a postal code with FROM, which the server resolves to an area before it measures, ages are inclusive and local dates follow Toronto time. Missing facts remain unknown.

Saved searches live under the signed-in admin’s key in browser storage. `SavedQueries` is the same menu and dialog that Sources uses. So is `QueryField`. It takes the words of a language (`QueryWords`): the picker’s from `EventSearch.words`, Sources’ from `jobWords`. `query-words.ts` colours and suggests from those words alone, and the compiler still decides whether a query is right. Only names and validated query text persist. A saved query confers no access. Chrome receives a grammar and a prompt on device only after an explicit request. Availability and creation use the same English text options and most predictable sampling mode. The picker shows Chrome’s download progress on first use. A JSON schema limits the response to a single query string. The picker checks its structure and runs the same parser as manual entry before showing the proposal for review. The editor checks its meaning and chooses whether to apply it. Closing the picker or switching modes invalidates pending work. Unsupported browsers, denied downloads and malformed proposals leave manual search available.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-248`](../../../specs/L2.md#l2-248-one-event-picker-for-two-destinations) | `L1-025` | 1. Given an editor or owner, when they open the picker from "Add events" on a carousel or "Open picker" on Home page, then the same picker offers Filters, Query, Ask, saved searches, counts, sort and a persistent tray. Search upcoming published events soonest first. Show local date and time, venue, travel, ages, CAD price, category and score where known.<br>2. Given a carousel, when selections change, then number new choices in order, show thumbnails and total including existing choices out of 30, and let Clear remove only new choices. Follow L2-145 across searches, retry, cancellation and confirmation.<br>3. Given the home page, when searching, then mark the live pick, count ready events and explain each unavailable choice with a link to edit it. Only a published event with a described cover can replace the single preview. A second choice replaces the first. Apply L2-117 without any family threshold.<br>4. Given keyboard use at 320, 576, 768, 992 and 1200 px or wider in either theme, when opening, filtering and cancelling, then focus stays visible, counts and errors are announced, Escape returns focus to the opener and no page scrolls sideways. Stack filters below 992 px and keep actions reachable. |
| [`L2-249`](../../../specs/L2.md#l2-249-check-today-with-a-fictional-household) | `L1-027` | 1. Given a hand-picked carousel, when listed or edited, then show publication status separately from the sample count and minimum of three, and flag dates outside the display window. Identify the fictional Toronto household with children aged 5 and 8, a 30-minute drive limit, a daily noon to 1 pm plan and the Toronto check time. Never load household records.<br>2. Given a selection or picker result, when checked against L2-044 and L2-140, then explain the blocking reason beside it including a different day, missed departure, travel limit, age, plan, verification or a sample Today pick. Keep excluded selections visible. Neither a cover nor a minimum Oggio score is required.<br>3. Given one qualifying event of four, when previewed, then say “1 of 4 events qualifies for this sample household. Add 2 more qualifying events to appear on Today.” Offer Add events and refresh. Recheck on edits and refresh including after a departure deadline. With two suitable replacements show three and include the live row on Today for the equivalent household.<br>4. Given a confirmation or successful publish, when shown, then explain the household minimum using L2-146. A warning never blocks publication or changes family results. |
| [`L2-250`](../../../specs/L2.md#l2-250-filter-and-query-the-same-catalogue) | `L1-025` | 1. Given Filters, when combining text across title, venue and organiser with date and start time ranges, city, distance in km, drive minutes, age, activity, category, price, score, verification and eligibility, then show removable criteria and counts. Free means zero. Unknown prices and New scores match only explicit unknown tests among numeric comparisons. Home eligibility means ready. Carousel eligibility means the sample check.<br>2. Given Query, when applying an expression, then accept parentheses, NOT before AND before OR, comparisons (=, !=, <, <=, >, >=), text contains (~), IN lists and optional trailing ORDER BY field ASC or DESC. Use quoted strings, ISO dates or today, HH:mm, numbers, booleans and null. Ignore case for names and text. Break ties deterministically and keep unknown sort values last.<br>3. Given a switch between views, when applying equivalent criteria and sort, then preserve the expression including grouped logic and return the same ordered matches. Clearing filters leaves selections intact. On a local reference browser, evaluating a compiled example on 5,000 rows must take under 200 ms.<br>4. Given an unknown field, invalid value, unsupported operator, expression over 2,000 characters or nesting over 12, when validated, then identify the error and suggest a correction without changing results. Offer field and value suggestions. Never execute input as code.<br>5. Given Sort, when read, then it lists "Soonest first", "Latest first", "Highest score", "Lowest price", "Highest price", "Most memorable", "Shortest drive" and "Title A–Z". "Most memorable" orders by the [occasion score](../../../specs/L2.md#l2-111-order-outings-from-memorable-to-casual) of the loaded events, highest first, on the device. The query field is `occasion`.<br>6. Given a first and a last day under Dates, when either changes, then show the events on or between them as removable criteria. An empty day leaves that side open.<br>7. Given a Canadian postal code under "Within an hour’s drive of", when applied, then measure every distance and drive from that code in place of central Toronto and keep the events 60 minutes away or nearer. In a query this is `FROM "M5V 2T6"` before ORDER BY, and a saved search keeps it. The sample household’s check does not move. A malformed code, or one in an area Oggio does not cover, is explained and can be removed. |
| [`L2-251`](../../../specs/L2.md#l2-251-personal-saved-event-searches) | `L1-025` | 1. Given an applied search, when saved under a unique trimmed name of 1 to 60 characters, then store only its name and query with sort for this signed-in administrator in this browser. Support rename, reuse across both destinations and deletion.<br>2. Given a stored search, when loaded, then validate it again against the current catalogue and destination. A coverless event can be added to a carousel but cannot replace Welcome. Invalid or inaccessible storage must leave manual search usable. |
| [`L2-252`](../../../specs/L2.md#l2-252-ask-for-a-query-on-device) | `L1-025` | 1. Given Ask in a supported browser, when the editor requests help, then use Chrome’s on-device Prompt API with the supported grammar and their words only. Never send prompts to a server, log them, store them or send household or catalogue data to a model.<br>2. Given a valid response, when proposed, then show an editable query for review. Only explicit Apply runs the validated query. No response can select, save or publish.<br>3. Given an unavailable model, refused permission, cancelled request or invalid output, when it occurs, then preserve results and choices, explain failures and keep Filters and Query usable. Ignore late responses. |

## Diagrams

### System context

An editor publishes for families. Only the editor can request a local proposal.

![System context](diagrams/c4-context.png)

### Containers

Admin keeps personal searches in the browser. The API controls publication.

![Containers](diagrams/c4-container.png)

### Components

The two destinations share a picker. Sample evaluation runs on the server.

![Components](diagrams/c4-component.png)

### Search and selection

Each selected event keeps its catalogue ID. A search evaluates each result independently.

![Search and selection](diagrams/class-structure.png)

### Stage a selection

Confirmation hands the ordered choices back to the calling screen.

![Stage a selection](diagrams/sequence-select.png)

### Check visibility

A new check uses the current API clock.

![Check visibility](diagrams/sequence-sample.png)

### Apply filters or a saved query

A saved expression is checked again for the current destination.

![Apply filters or a saved query](diagrams/sequence-search.png)

### Review a proposed query

Approval is required even after validation.

![Review a proposed query](diagrams/sequence-ask.png)
