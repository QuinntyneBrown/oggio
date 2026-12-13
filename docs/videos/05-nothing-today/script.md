# 05 · Nothing today

## The journey

An empty list can leave a family with more questions than they started with. Did Oggio finish checking? Was anything close enough? Would tomorrow be a better day to go out? A good quiet day screen answers those questions in the order a parent is likely to ask them. It starts with a clear result for today, explains how much Oggio checked and offers a look at tomorrow when there's something to see.

Take Maya's Saturday in Ottawa. The family has one car and a limit of twenty-five minutes each way. Ada has ballet in the morning. In this version of Saturday, Oggio checks fourteen listings within that drive and finds none that suit the children around their plans. That's useful information. Maya can settle in for a morning at home knowing how much of the nearby calendar went into the decision.

## The experience

Look at the empty Today mock. The heading says, “Nothing worth going out for today.” The first sentence gives the count and the travel limit together. The next puts the result in the context of Leo, Ada and ballet. Then comes the line that closes the message, “A slow day at home is a fine plan, Maya.” It leaves the family free to take that answer and get on with their day.

A small card beneath the message gives Maya another option. It says Tomorrow looks good, followed by Sunday songs and stories. There's a reason too. Luca loves live music, the drive takes nine minutes and the activity begins after Mass. With one tap, Maya can open Ahead to see where Sunday sits in the rest of her week. The preview has done its job once she knows what's worth checking next.

## Design system

The empty states pattern uses the quieter version of Oggio's ring and sun mark above the heading. The muted mark gives this page its own visual identity without suggesting danger. Keep the heading, supporting text and generous space around them. The usual Today navigation stays available, with bottom tabs on the phone and a side rail on larger screens. A family can still go straight to their plans or household answers.

For the preview, use the design system's Next card. The thumbnail and chevron sit on either side of the words. A green line tells you when, the title names the outing and the reason sits beneath it. Make the entire surface one link. On narrow screens the text can shorten visually. Its accessible name still includes the complete heading, title and reason, while the decorative elements stay out of the reading order.

## Implementation

Where does fourteen come from? The schedule builder starts with listings on the household's local date and applies the one way travel limit. It counts distinct listings inside that boundary before applying the rest of the suitability checks. A session outside a child's age range can contribute to the count even though it cannot become a pick. An activity beyond the family's travel limit falls outside the count altogether.

The daily response carries that count alongside the list of picks. The web application reads both values from the same result. When the list is empty, it can build Maya's message directly, including a count of zero. For the preview, use the seven day forecast and look at the next local date. The first suggestion for that date supplies the title and reason. There's no need to run a second ranking calculation in the browser.

## Exceptions

Suppose Sunday has no suitable outing but Tuesday does. Leave the tomorrow card out. Moving Tuesday into Sunday's place would give a very convincing answer for the wrong day. The same principle helps when the forecast request fails. Maya still has a valid result for Saturday, so keep that message and count on screen. A problem retrieving a preview should never erase what the family already knows about today.

A failure to check today needs a different response. While the request is pending, the loading mock shows placeholders where the cards will go. If the check fails, explain that and offer Try again. The action repeats the request in place. Only a successful response can establish that the count is zero. Treating a missing response as an empty one could persuade a family to stay home on a perfectly good day.

## Acceptance

To test the count, prepare three distinct nearby listings for Saturday. Give them age restrictions that rule out the household. Add one distant Saturday activity and one nearby Sunday activity. Today should report three checked, with no picks. Change just the travel limit and verify that the count follows the new boundary. Then clear the listings completely. The screen should report zero and contain no invented activities, family details or sample figures.

Finish by restoring the Ottawa example. Read the closing line with Maya's name, tab once to the preview and listen for Sunday songs and stories and its full reason. Press Enter and check that Ahead opens. Try again with an unavailable forecast, then with an unavailable daily check. Those two tests prove the difference between losing a preview and losing the answer the family came here to get.
