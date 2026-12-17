# Finding events with Oggio

Run `./start` at the repository root, then open the address printed by the
launcher. Choose **Browse public events** on Welcome or add `/explore` to that
address. No account, AI model, search provider key or payment is needed.
Oggio shows events gathered from [approved sources](sources.md). It cannot
promise every event on the internet, ticket availability or coverage of
every neighbourhood.

## Where to look

| What you want | Where to start | What the results mean |
| --- | --- | --- |
| A quick decision | Today or Ahead | Up to two recommended outings per day, checked against household constraints |
| More options that fit | Ahead → Browse outings, or a count for a particular date | Every matching session in the selected 7 or 30 days, including lower-scoring ones |
| Everything in an area | Browse public events, or Find events when nothing fits in Ahead | Every stored event there until it ends. Check the trip, age rules and your other plans yourself |

On Explore, choose an area and press **Find events**. One search covers
every event Oggio has stored for that area, from every approved source and
however far ahead. The list holds only areas that have upcoming events.
An event within 25 km of one of an area's places belongs to the area, so a
venue between two areas shows in both.

Each card says when Oggio last checked the event. Today and Ahead leave out
an event that hasn't been checked for 48 hours. Explore keeps it until it
ends, so open the listing before you go.

## On-device search

Try any of the following once the events have loaded.

| Search | What it checks |
| --- | --- |
| `free this weekend except swimming` | Confirmed zero admission, weekend dates, swimming excluded |
| `music or theatre after 5 pm` | Alternatives within an evening time constraint |
| `crafts for ages 4 and 8` | Published age range must cover both ages |
| `next 7 days` | Today through the following six days, limited by the selected window |
| `next month` | The whole of the following month and nothing later |
| `concert March 14` | The next March 14. Add a year for a later one |
| `one thing each day` | One matching session per available date with as many different activities as possible |

The filter panel also offers dates, periods, topics, ordering and free
admission. Household results include travel filters. A date with no
published time cannot satisfy a time filter. A missing price cannot satisfy
**Free only**. Recurring sessions at different times count separately.
A count of 200 outings can represent far fewer than 200 distinct activities.

A [worker](../frontend/projects/forecast/src/lib/search/search-engine.ts)
builds a local index once per set of events. Matching handles word variants,
dates in the events' time zone, exclusions and numeric constraints.
**One per day** uses matching between dates and activities to avoid
using up the only distinct option on a later day. The same search works
without a worker on browsers that lack support.

**Sort by** also orders the same matches by price or by occasion, in either
direction. A listing with no published price follows every priced one.
The occasion orders use a [fixed score](../frontend/projects/forecast/src/lib/search/occasion.ts)
from the listing's own facts: a one-off, ticketed festival or concert ranks
above a daily drop-in swim. The score is a rule of thumb, not a review.
The [requirements](specs/L2.md#l2-111-order-outings-from-memorable-to-casual)
list each rule. A one-per-day request and on-device AI priorities shape
**Variety** only.

### Optional Prompt API tools

Type a request and activate **Ask on-device AI**. The [adapter](../frontend/projects/forecast/src/lib/search/prompt-search.ts)
checks the [Prompt API](https://developer.chrome.com/docs/ai/prompt-api)
in a secure context. It uses only an already available English model. The
[draft tool calling interface](https://webmachinelearning.github.io/prompt-api/)
is optional. Browser, device, model and language support vary.

| Tool | Model can ask for |
| --- | --- |
| `list_topics` | Available activity types and counts |
| `search_events` | A validated filter refinement and up to eight matching IDs |
| `list_days` | Counts by date, time of day and confirmed free admission |
| `compare_events` | Times, price, travel minutes and topic labels for returned IDs |
| `prioritize_events` | Reordering within the current matches |
| `plan_days` | A varied outing per available day from the latest matches |

The [tool implementation](../frontend/projects/forecast/src/lib/search/search-tools.ts)
rejects unrecognised keys, arbitrary URLs and IDs outside the current
selection. The model receives the typed query and a limited view of the
index. It never receives raw publisher prose, names, household
answers or a list of links. It has no network or booking tool. The UI
resolves every card from source facts and reapplies explicit constraints.
No generated title, event, price or link is displayed.

Each request allows up to four tool rounds, six calls and 12 seconds.
If native calls aren't available, a supported browser can supply constrained
JSON filters. Invalid output, an absent model or cancellation leaves the
ordinary search usable. Changing a query or leaving the view releases the
session. There is no hosted model, automatic model download or paid search
fallback.

## Area results

Explore asks for `GET /api/events/areas` when it opens, then for
`GET /api/events?area=greater-toronto` when someone presses **Find events**.
Both answers hold public facts only, need no cookie and can be cached for a
minute. An imported or removed event shows within two minutes. Typing,
filtering, sorting and scrolling make no further requests.

## Household results

The discovery job reads approved sources independently of households. In
development `./start` checks due sources immediately and then every two hours.
`./stop` stops this checkout's job, servers and dedicated browser. A standalone
invocation checks once. No runtime mode injects sample events.

```sh
dotnet run --project backend/src/Oggio.Discovery -- --list
dotnet run --project backend/src/Oggio.Discovery
```

The API shares an index of public events and reads changed sources.
Only public snapshots are shared between households. The API checks
the local day, departure, estimated travel, age ranges, plan conflicts and
the return trip before ranking. A listing for today must have been observed
again on the household's local date. Future days can include first sightings.
A score of 35 or more is required to be recommended. Ahead favours activities
that haven't led the previous six days and keeps the strongest distinct
alternative. If only one type fits, it may repeat.

The forecast reports a count for each date. Opening search fetches
`GET /api/discovery?days=7` or `?days=30` with the household cookie. It
contains public facts and trip estimates for the matching window. Typing,
filtering, planning, comparing and paging make no server search requests.
Household responses carry `Cache-Control: no-store`. Hidden or idle screens
defer updates. The browser handles departures locally during search and
refreshes an active window at midnight or after two hours. For a new local
installation, the app briefly checks for the first data while feeds arrive.

See [deployment and costs](deployment.md), [source review](sources.md)
and [the test plan](test-plans/discovery.md).
