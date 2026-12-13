# 14 · Check confidence

## The journey

How much can you count on an outing you see for next Friday? Oggio gives each suggestion a short explanation of the evidence behind it. A family can decide whether to make plans now or check back closer to the day. The words beside each meter should mean the same thing on the weekly list, in the calendar details and in the little dialog that explains them.

It’s Saturday morning in Ottawa. Maya sees Animal tales storytime at the Rockcliffe Park branch marked Verified. Sunday songs and stories at the Vanier branch looks Likely. Family movie night at the Main branch next Friday says Early look. All three sound promising. Before Maya mentions the movie to the kids, she wants to know why its meter has just one bar.

## The experience

At the top of Ahead, next to the choice of seven or thirty days, Maya opens “How sure?” The first sentence gives her a useful way to read the week. Picks firm up as the day gets closer. Today’s are always checked that morning. Each explanation then pairs the same meter she saw on the list with the reason an outing earns that label.

Verified means the organiser’s listing was checked again today and the outing fits everyone’s plans. Likely means a recent listing looks like a good fit and still needs a check for that day. Early look draws from listings further out, so expect changes. Maya can keep Friday in mind and look again before making a promise. Got it closes the explanation and takes her back to the forecast.

## Design system

In the design system, the confidence meter has three bars. Fill all three for Verified, two for Likely and one for Early look. Always put the word beside the bars. That gives a reader who can’t distinguish the colours the same answer as someone scanning the shapes. Keep the label and meter together when a long activity title wraps, especially on the narrowest phone screen.

The explainer uses Oggio’s shared dialog pattern. On a phone it rises from the bottom. From tablet width it sits in the centre. Move focus inside when it opens, keep keyboard navigation there and return focus to How sure when the reader closes it with Escape. Each explanation should be easy to hear in sequence, without a screen reader having to describe three decorative bars over and over.

## Implementation

Follow one listing through the confidence calculation. The server takes the number of days from today, the age of the last verification and the number of distinct source hosts that agree. For day zero, a verification up to twenty five hours old earns Verified in that calculation. Today also has a separate eligibility check. An outing must have been verified on the household’s current local date before it can appear there.

Within forty eight hours of verification, dates through day three qualify for Likely once the Verified rule has been considered. For days four through seven, Likely also needs at least two agreeing source hosts. Otherwise the result is Early look. Think of Friday’s film six days away. With a check thirty hours ago, one source leaves it at Early look. Evidence from a second distinct host moves it to Likely.

## Exceptions

There’s a subtle case when the best fit and the strongest evidence belong to different outings. The day inherits the first ranked pick’s confidence. Suppose an early suggestion leads and a better documented alternative comes second. The calendar still describes the lead suggestion. The forecast component passes the label straight to the meter. Recalculating the day from the brightest available bar would give Maya information about a different event.

Monday in the weekly example has no outing at all. The forecast returns “No picks” for that date. In the list Maya reads “A day at home” and “Nothing fits yet.” Keep that separate from Early look, which describes an actual suggestion. For a listing without a recorded verification, ranking treats the age as a full week. It can appear as an early idea on a future date.

## Acceptance

Test the boundaries with a fixed clock. Give the calculation day zero and exactly twenty five hours, then test the same local date rule separately. Move to day two with a thirty hour check and expect Likely. Move to day six and change only the number of distinct hosts from one to two. At forty nine hours even the extra source leaves the pick at Early look.

Finally, open the same date in the week and month views. Compare the first pick, the label returned by the server and the filled bars. Try an empty date too. Switch themes, open the explanation by keyboard and close it again. The journey succeeds when Maya can tell you which outing has been checked today, which one looks promising and which idea she’ll want to revisit.
