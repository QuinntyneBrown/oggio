# 01 · See today's picks

## The journey

It’s Saturday morning in Ottawa. Maya has a few minutes before taking Ada to ballet. Is there something the family can do together after class? When she opens Oggio, the first screen should already answer that question. In this walkthrough, follow one suggestion from the calendar where it was published to the card Maya sees. Along the way, look for the decisions that keep a promising event off the screen when it would be impossible to attend.

Here’s the day we’re designing for. Ada is five and loves animals. Leo is eight and likes dinosaurs and Lego. The household has one car and is happy to drive up to twenty five minutes. Ballet ends at ten. Animal tales storytime at the Rockcliffe Park branch starts at eleven. Maya can see it’s free and just six minutes away. She can check the original listing before telling the children they’re going.

## The experience

Start with the phone. Read the date as a day on the household’s calendar, even if the browser happens to be in another time zone. The heading says, “Two good things today, Maya.” The most useful option gets the space immediately below it. The illustration catches your eye, then the row of icons answers three practical questions. When does it run? How long will it take to get there? How much does it cost?

Scroll down to “Also good today.” The afternoon dinosaur dig and Lego build gives Maya another option if the morning gets busy. It has a smaller thumbnail, and the time, travel and price share a line. It still needs its reason, verification and source. Now imagine only one event qualifies. Change the heading to “One good thing today, Maya.” Remove the entire second section. Don’t leave an empty space suggesting there’s more to load.

## Design system

Open the design system’s pick card and follow its reading order. The image uses a sixteen by ten frame on the phone, widening to sixteen by eight from the medium breakpoint. Use the brand illustration as a decorative fallback with an empty text alternative. A listing photo can take its place when authorized. How to obtain and clear those images is still an open design question. The illustrated example gives us a complete layout we can check today.

Below the details, keep the title and venue together. A screen reader should introduce the explanation with “Why it fits.” The verification text carries the meaning even without the green colour. A visitor using a keyboard can focus “See the listing” directly. Try the compact alternative and check its own listing link and source credit. On a wider screen the rail and upcoming days can share the canvas while the leading recommendation keeps its place in the reading order.

## Implementation

Trace the request from the Today view through the outings client to the Today handler. A separate job has already collected the calendar entries. On first sighting, a listing can appear in a forecast. For Today, look for a later check that agrees on title, venue, start and end. An unchanged response from the publisher can confirm the stored facts too. If the end changes, clear verification until the new details are confirmed. Use the household’s local date to decide whether that check counts today.

Before scoring, check the local start date, a valid end, enough time to depart, the travel limit, every child’s age and the whole trip against buffered plans. For surviving events start at fifty. Add twenty four per matching interest, up to three. Subtract thirty times the share of the travel limit used. Free adds twelve. Unknown price adds zero. Paid events lose a third of the price, capped at twenty points. Freshness starts at twelve and drops by a point every four hours until it reaches zero.

## Exceptions

Here’s a boundary that’s easy to miss. If it’s ten fifty and the eleven o’clock event is fifteen minutes away, the family would have needed to leave five minutes ago. Exclude it. An event starting just as a plan ends also fails when the drive overlaps that plan. A thirty one minute trip exceeds a thirty minute limit, and an age range starting at six excludes a household with a four year old. A strong interest match can’t rescue any of those cases.

Watch what happens while the request is pending. Placeholder blocks hold the layout. The region announces “Finding today’s picks” while the visible message explains that Oggio is checking the listings. If that request fails, Maya can try again in place without reloading. A successful search with no matches deserves its own quiet day screen. Keep development examples clearly marked “Sample only.” An example must never be mistaken for a verified suggestion the family can visit.

## Acceptance

Now test the ranking with a fixed clock. A free event verified this instant, with one matched interest and zero travel, scores ninety eight. Discard anything below thirty five. With equal scores, take the earlier start, then compare titles in ordinal order. Supply five qualifying events and expect exactly the best two. Run the request twice without changing the input. Both responses should be identical. Repeat with a single result and verify the heading changes with it.

Finish by separating confidence from eligibility. A day zero check up to twenty five hours old can earn the verified label, yet yesterday’s check alone can’t qualify a listing for Today. At thirty hours, day two is likely. For day six that same check needs two distinct source hosts to stay likely. One host means an early look, as does a check forty nine hours old. Come back to Maya’s screen and verify each visible pick has a current check, a reason and a working way to confirm the details.
