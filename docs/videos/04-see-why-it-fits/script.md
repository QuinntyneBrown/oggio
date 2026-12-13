# 04 · See why it fits

## The journey

How much can one line tell you about a morning out? Enough to answer two practical questions. Who in the family might enjoy it, and can we get there after the plans we already have? Oggio puts that explanation beside each recommendation. We'll build it from a few facts the family can recognise and follow the wording through to the story a parent reads on the screen.

On Saturday, Maya sees Animal tales storytime on Today. She reads, “Ada loves animals, a six minute drive away. It starts after Ada’s Ballet.” That gives her three useful facts at a glance. Ada has a reason to be interested, the library is close by, and the timing works after her lesson. Maya can check the eleven o'clock start against that explanation before deciding what to do.

## The experience

Now look at the second suggestion. Dinosaur dig and Lego build starts at two in the afternoon, four hours after ballet finishes. The reason says Leo loves dinosaurs and the drive takes fourteen minutes. It ends there. Both suggestions come from the same family and the same Saturday schedule. The difference in wording comes from how close each outing starts to the end of the lesson.

There's another version in the Today mock with the long festival title. The outing fits the household's timetable, yet there's no matching interest to name. Here the line reads, “A twenty-four minute drive that fits your schedule.” The family still gets a concrete reason to consider the suggestion. For a household travelling on foot, the same sentence gives the number of minutes and describes the trip as a walk.

## Design system

Find the small ring with the sun in the middle. The design system uses that mark beside the explanation to show where Oggio is speaking. The title and venue come from the listing. The line beside the mark connects those details to the family. Treat the mark as decoration for assistive technology. A short introduction, Why it fits, gives the spoken text the context that the mark provides visually.

Keep the reason in the same reading order across the main pick card and the compact summary. Give the words space to wrap below the outing details and above the verification line. On a small phone, a long title might already have taken three lines. Check that the reason stays together and the listing link remains reachable. In Ahead, a short tag carries the plan connection into a much smaller space.

## Implementation

On the server, the ranking routine already knows which people and interests matched the outing. Pass the first matching person and interest to the reason formatter, along with the travel mode and the estimated minutes. Suppose the match is Leo and Swimming, with a nine minute drive. The expected line reads, “Leo loves swimming, a nine minute drive away.” Lowercase the interest naturally in the sentence and keep Leo's name intact.

For the optional second sentence, start at the outing's local start time and look back up to two hours on that same day. Choose the most recent qualifying plan to finish. When the attendee is Ada, use her name with the title, as in Ada’s Ballet. When the plan is for Everyone, use just the title. The Sunday story in the quiet day preview shows the result, “It starts after Mass.”

## Exceptions

Work through the boundary with a lesson that finishes at ten. An outing starting at noon can still mention that lesson. One starting at a minute past noon falls outside the window. Midnight matters too. Even if only an hour separates two activities, a plan from the previous calendar date cannot supply that sentence. Compare local dates before deciding which plan to name, especially for a family near a time zone boundary.

The complete explanation has a budget of one hundred and thirty-five characters, including punctuation and spaces. A long plan title can push it over the limit. Shorten that title at a clean text boundary while preserving the rest of the sentence. Keep the plan title available separately for the tag in Ahead. That way the weekly list can use the original information without trying to recover a title from shortened prose.

## Acceptance

Test the text itself before looking at screenshots. With fixed household answers, compare the complete swimming sentence, including the number, hyphen and full stop. Remove the interest match and check the schedule wording for a walk and a drive. Add two recent plans and confirm that only the latest qualifying one appears. Switch its attendee to Everyone and listen for a natural sentence without a person's name attached to it.

Finally, try a long plan name containing punctuation and characters that could look like markup. The result should be plain text, one or two sentences, within the limit, with no embedded formatting. Check the same reason on the full card, the summary and with a screen reader. When Maya says the line out loud to her family, every detail should point back to an interest, a trip or a real commitment.
