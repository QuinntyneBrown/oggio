# Hide similar events

**Status:** Built in [#771](https://github.com/QuinntyneBrown/oggio/issues/771).

## Overview

Recurring drop-in sessions at recreation centres fill the Admin Events list and bury the events worth reviewing. "Hide similar" on a row proposes that event's title and the titles of others of its kind, lets the editor untick any to keep, and writes the rest into the query as one ordinary condition, `NOT title IN ("Leisure Swim", "Leisure Skate", …)`. The condition filters the list only: no event changes and nothing is sent to the server.

**title** — an event's title, compared without regard to letter case, as the picker language compares text
**kind** — what makes two titles alike: a shared category or topic, both recurring, neither a one-off occasion
**hidden titles** — the titles of the one `NOT title IN (…)` condition that "Hide similar" owns

The query language and its validator are described in [Choose events](../choose-events/README.md). The list itself is described in [Find an event](../find-an-event/README.md).

## Description

### Working out what is similar

The issue leaves open whether a model in the browser, a backend function or plain rules decide what is similar. **Plain rules in the browser** were chosen:

- The list already holds every loaded event with its title, category and activities, so no request is needed and the action works offline (L2-404 criterion 8).
- The same row always proposes the same titles, so the acceptance tests can name them and an editor learns what to expect.
- Oggio already has the vocabulary: `classify` in `@oggio/api` maps text to topics such as Sports, and `occasionScore` knows drop-in words such as "leisure", "open gym" and "class" and occasion words such as "festival" and "concert". Both are reused, so "similar" means the same thing here as it does for "Most memorable".
- On-device AI is not available in every browser Admin supports, and a fallback would still be needed. A model can be added later behind the same function without changing the dialog or the query.

`similarTitles(event, events)` in `similar-titles.ts` groups the events by title and keeps a group when all of these hold:

| Rule | How |
|---|---|
| Of the same kind | It shares the event's category, or one of its topics from `classify` over title, category and activities. Family and Community are left out, because they cover almost everything. |
| Recurring | 2 or more events carry the title, or its text reads as a drop-in, class or session (`isRoutine`). |
| Not an occasion | Its text has none of the occasion words (`isOccasion`). |

The event's own title always comes first. The others are ordered by how many events carry them, then by title, and at most 20 are proposed so the dialog stays readable on a list of thousands. When no other title qualifies, the dialog lists the one title and says so (L2-404 criterion 9).

Only the events still shown are searched, so a title hidden earlier is not proposed again.

### The dialog

`HideSimilar` is an `og-dialog` (a bottom sheet below 768 px) holding one `og-checkbox` per title with its count, the condition it will add in monospace under "Adds to the query", "Cancel" and "Hide {n} titles". Unticking updates the count and the preview; with none ticked the button reads "Hide titles" and is disabled, and the preview reads "Nothing, tick a title to hide it".

### Writing the condition

`EventSearch.hideTitles(titles)` joins the titles to those already hidden and swaps the one owned term for `NOT title IN (…)`, through the same `swap` every filter uses, so the term keeps its place among the others. Text values are quoted by `condition`, so a title with a quote in it stays valid. The term goes through `applyFilter`, the validator every filter and query uses (L2-250 criterion 4).

`EventSearch.hiddenTitles` reads the owned term back from the applied query, so a typed or saved query with the same shape is recognised. Its chip reads "Not {first title}, {second title}" and "+{n}" for the rest, and every title is in its accessible name. Removing it drops the term.

The page writes the applied query to the address as it already does (`query=`), so scrolling, opening an event and coming back, or reloading keep it (L2-404 criterion 7).

### Announcing

After applying, the page's `og-feedback` reads "Hid {n} titles. Remove the chip to bring them back." with "Undo", which calls `EventSearch.setHiddenTitles` with the titles hidden before. The list's own announcement gives the new count.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-404`](../../../specs/L2.md#l2-404-hide-an-event-and-similar-ones-from-admin-events) | `L1-025` | An editor shall hide an event and others of its kind from Admin Events in one action, as a query condition they can review, edit and remove. |

## Diagrams

### Class structure

The rules are a pure function beside the page. The search owns the condition.

![Class structure](diagrams/class-structure.png)

### Behaviour — Hide Leisure Swim and similar

![Hide similar](diagrams/sequence-hide-similar.png)
