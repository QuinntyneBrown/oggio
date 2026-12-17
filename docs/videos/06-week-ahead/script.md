# 06 · Week ahead

## The journey

When you're choosing a day to take the family out, the gaps in the week matter as much as the activities. A parent might have an hour free on Tuesday, or want to know whether Friday is worth keeping open. The weekly view in Ahead answers both questions with seven consecutive dates. Each one has space for the strongest suggestion, its confidence and a connection to an existing plan when there's one to show.

Maya opens Ahead on Saturday the thirteenth of June in Ottawa. Animal tales storytime appears first, after Ada's ballet. On Sunday there's music after Mass. Monday is a day at home. On Tuesday the family could try Lego builders after swimming. A glance down to Friday turns up Family movie night, marked Early look. Maya can talk about it with the children while leaving room for the programme to change.

## The experience

Start at the top of the mock. Coming up is the heading. A two part switch offers Next seven days and Next thirty days, with seven selected when Maya arrives. How sure is beside those choices. The first row says Today and gives Saturday's date. That detail establishes the starting point immediately. The week moves forward from the day the family opened the page, even when that happens on a weekend.

Follow the rows down the screen. Each suggestion includes the title and venue, with its confidence and any plan tag beneath. Monday reads A day at home, followed by Nothing fits yet. That short line leaves room for new listings to arrive. Notice how Tuesday stays in the same position whether Monday has an activity or a quiet day. Maya can count forward through the week without having to fill in a missing date.

## Design system

The design system's day list is an ordered list. A fixed column keeps days and dates aligned while the longer titles and tags wrap in the available space. Thin lines separate the rows. The rows are for reading, so moving through the page with a keyboard takes you to the controls that actually do something. Keep the switch and How sure button within easy reach even while fresh results are loading.

Zoom in on the confidence meter. Three filled bars mean Verified, two mean Likely and one means Early look. Put the matching words right beside the bars so the meaning survives a change of theme or a screen reader. Opening How sure brings up a sheet from the bottom on a phone. From tablet width it sits in the centre. Escape closes it and returns focus to the button that opened it.

## Implementation

For the data behind the view, the forecast client requests seven days from the forecast endpoint. The server validates the range, loads the household and reads the stored listings. Take a single reading of the clock and convert it to the household's time zone. That gives you the first calendar date. Advance one local date at a time, ranking the available activities for each day and keeping all seven positions in order.

The weekly view takes the first pick for each populated day. The service provides its confidence label and a separate plan title when the outing follows a commitment. That's how Tuesday gets After Swimming. Reading a dedicated field keeps the tag stable even when the wording of the reason changes. The meter simply draws the label it receives. The browser has no need to estimate the age or reliability of a listing.

## Exceptions

Open the explanation on Sunday. Verified means the organiser's listing was checked again today and fits the family's plans. Likely means a recent listing looks suitable and still needs confirmation for that day. Early look means the listing is further out and could change. An empty day has no pick to rate. Give it the quiet day wording and leave off the meter, so it can never be mistaken for a tentative event.

Try a whole week with no suggestions. The empty mock says that nothing nearby fits yet and that Oggio looks for new events every morning. Find events opens Explore, where Maya can search everything in her area. The detailed design keeps every dated home day underneath that introduction. A parent checking Wednesday should still be able to find Wednesday. A failed request is a separate case. Keep the chosen range visible, offer a retry and fetch that same range again so the family can continue where they left off.

## Acceptance

For a date test, put the household in Vancouver at eleven thirty at night, when the universal clock has already moved into tomorrow. The first row must still show Vancouver's date. Check that the service accepts seven and thirty days and returns exactly the requested number. Try fourteen, zero and a missing range. All three should give a bad request with the same instruction to choose seven or thirty days.

Back in Ottawa, verify the full sequence from Saturday through Friday. Offer two activities on one day and check that the stronger one occupies its row. Read the After Ballet and After Swimming tags, inspect all three meter states and open the explanation at phone and tablet widths. Then revisit Monday's empty row. Maya should be able to tell which dates look promising, how firm they are and where she still has time to spare.
