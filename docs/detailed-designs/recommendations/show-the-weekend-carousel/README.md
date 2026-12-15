# Show the weekend carousel

## Overview

"Coming up this weekend" is the one carousel about days other than today. It is an automatic carousel (L2-141) with the rule `ThisWeekend`, not a new kind, because a rule over the catalogue fills it. The [Today design](https://www.magicpatterns.com/os/anzSCvfTRBBvq1AtPXcDBE?file=uABYbmPabm1ZtdqukQPDxL) draws it last, wide, with "All 140" and cards that start "Sat 9:00 AM" or "Sun 4:00 PM".

It browses; Ahead forecasts. Ahead (L2-041) gives one best outing a day for 7 days with a confidence meter and includes Early looks. The weekend row shows many events for two days, with no meter and no Early looks. An event may appear in both, as in several carousels (L2-140 criterion 6), and "See the week ahead" at the end of the section is the one way from one to the other.

## Description

`WeekendWindow.Dates(localToday)` returns the dates of the window in the household's time zone. Monday to Friday gives the next Saturday and Sunday, Saturday gives Sunday only, and Sunday gives none, so the row is left out. Today's events are never in it because the other carousels hold them.

For each date `Schedule.Options` yields the eligible outings of that date under L2-044, with the target date set to the event's own day: the weekly plans of that weekday, the travel limit and every child's age apply, and "verified today" is replaced by the confidence of L2-050 for that day. An outing whose label is "Early look" is dropped. `CarouselRules.Apply(ThisWeekend, …)` orders the rest by `RankedOuting.Score`, then earlier start, then lower listing ID (L2-141 criterion 4).

`CarouselLineup` keeps the carousel from 3 events, cuts it to 10 cards and keeps the real number in `Count` (L2-140). `EventCardDto` gains `Day`, the short weekday for an event that does not start today; the web app leads the card's line with it ("Sun 12:30 PM · 15 min · $13") and names the full weekday for a screen reader (L2-137 criterion 9). The See all page `/today/carousels/this-weekend` reads "{n} events this weekend". The count line under "Everything else on today" does not count these events (L2-135 criterion 2). The carousel needs nothing but the travel limit, the children's ages and the weekly plans, and no saved event or sitter date (L2-246 criterion 11).

The admin editor lists "This weekend" among the automatic rules with its meaning, and previews the events that match over the next 7 days.

**Proposed design elements** — `CarouselRule.ThisWeekend`, `WeekendWindow`, `EventCardDto.Day`.

**Implementation references** — [Schedule.cs](../../../../backend/src/Oggio.Application/Outings/Schedule.cs) · [Confidence.cs](../../../../backend/src/Oggio.Domain/Confidence.cs) · [OutingsController.cs](../../../../backend/src/Oggio.Api/Controllers/OutingsController.cs)

**Acceptance tests** — `<TO SUPPLY>`. Each test shall name the L2s it covers.

**Mocks** — [Today](../../../mocks/pages/today/default.html) · [left out](../../../mocks/pages/today/no-weekend.html) · [See all, Saturday](../../../mocks/pages/today-carousel/weekend.html) · [See all, Monday to Friday](../../../mocks/pages/today-carousel/weekend-both.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-246`](../../../specs/L2.md#l2-246-weekend-carousel) | ``L1-027`, `L1-009`` | "Coming up this weekend" shall be a wide automatic carousel of events on the coming Saturday and Sunday, judged for their own day, with the weekday on each card. |

<details>
<summary>L2-246: Weekend carousel · Gap in the spec baseline</summary>

1. Given the rule "This weekend" with the title "Coming up this weekend", when Today is built, then one wide carousel is made (L2-136 criterion 3) with no note, whose events start on the coming Saturday or Sunday in the household's time zone, and are ordered by the ranking score (L2-045), highest first, then the earlier start, then the lower listing ID.
2. Given the day, when "the coming Saturday or Sunday" is decided, then Monday to Friday look to the next Saturday and Sunday, Saturday looks to Sunday only, and Sunday leaves the carousel out, because nothing remains and the next weekend is a week away. Events that start today are never in it, since today's carousels hold them.
3. Given the events, when they are filtered, then each is judged for its own day: the rules of L2-044 apply with the target date set to that Saturday or Sunday, including the weekly plans of that weekday, the travel limit and every child's age, and the rule "verified today" is replaced by the confidence of L2-050 for that day: an event whose label is "Early look" is left out, "Likely" and "Verified" stay.
4. Given a card, when it renders, then it is the card of L2-137 with the weekday in its first line (L2-137 criterion 9), at 248 px (280 px from SM) with a 16:10 image, as the design draws. It carries no confidence label or meter: a Likely event is shown the same as a Verified one, and its listing is the place to check it.
5. Given more than 10 events qualify, when the carousel renders, then it shows the first 10 with "All {n}" and "See all {n}" (L2-136 criterion 2), and `count` is the real total. Given fewer than 3 qualify, then the carousel is left out with no message.
6. Given "All {n}", when activated, then `/today/carousels/this-weekend` opens as L2-138 says, with the heading "Coming up this weekend", the line "{n} events this weekend", and a grid of every qualifying event (at most 200) in the carousel's order, each card showing its day. Its empty state says "Nothing left here this weekend." with a "Back to Today" link.
7. Given Ahead, when the two are compared, then Ahead shows one best outing for each of the next 7 days with a confidence meter, and includes "Early look" outings; this carousel shows many events for two days, with no meter and no early looks. The same event may appear in both, as in several carousels (L2-140 criterion 6). The section's closing link "See the week ahead" (L2-135 criterion 3) is the way from one to the other, and no second link is added.
8. Given the Today line under "Everything else on today" (L2-135 criterion 2), when it counts events, then the weekend carousel's events are not counted, because they are not on today.
9. Given a household that travels on foot, when the cards render, then their travel is the walking time as in L2-137 criterion 4. Given a development sample (L2-052), then the carousel is absent.
10. Given the admin application, when an editor adds the carousel, then they choose the rule "This weekend" in an automatic carousel and its meaning shows ("Events on the coming Saturday and Sunday that suit the family. Left out on Sundays."). The preview shows the events that match over the next 7 days.
11. Given the carousel, when its data is read, then it needs no household data beyond the travel limit, children's ages and weekly plans that every carousel uses, and it holds no saved event or sitter date.

</details>

## Diagrams

### System context

The household sees the row on Today.

![System context — Show the weekend carousel](diagrams/c4-context.png)

### Containers

One API reads the listings and the household's plans.

![Containers — Show the weekend carousel](diagrams/c4-container.png)

### Components

The window and the confidence are the two differences from the time-of-day rules.

![Components — Show the weekend carousel](diagrams/c4-component.png)

### Class structure

One new rule, one window and one field on the card.

![Class structure — Show the weekend carousel](diagrams/class-structure.png)

### Behaviour — Build the weekend row

On a Saturday the window holds Sunday only.

![Behaviour — Build the weekend row — Show the weekend carousel](diagrams/sequence-build-the-weekend-row.png)
