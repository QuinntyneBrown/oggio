# 19 · Month ahead

## The journey

When a family wants to look further than the coming week, a calendar makes it easier to pick out a particular Friday or see which weekends have possibilities. Oggio gives them thirty consecutive days starting today. Tap any date to see the best suggestion so far, how much evidence supports it or whether Oggio is still looking for something that fits.

Maya opens Ahead on Saturday the thirteenth of June in Ottawa. She’s thinking about a family movie night the following Friday. She can already see that idea in the weekly list. Now she wants to compare it with later Fridays without keeping a running count of the dates. Switching to thirty days puts the Fridays in a single column, even when June turns into July.

## The experience

The control at the top of Coming up starts on Next seven days. Selecting Next thirty days requests the longer forecast. Above the calendar, the introduction sets expectations. “An early look. Most of these will change as organisers publish and confirm.” A week runs from Monday to Sunday. With today on Saturday, the first five spaces are empty and the thirteenth sits under the first of the two weekend headings.

Select Friday the nineteenth. The panel below the key reads “Friday nineteen June” and shows Family movie night at the Main branch with an Early look meter. Now try Monday the fifteenth. The same panel should name Monday and say “Nothing yet — we’ll keep looking.” Maya can move back and forth without losing the other dates. A quiet day keeps its place in the calendar just like a busy one.

## Design system

Use the design system’s segmented control to keep the selected range obvious. Each calendar date is a button. The date number and a small dot fit inside the target, with enough room around it to select a neighbour accurately. The key names Verified in leaf green, Likely in ink and Early look in the faint colour. Keep the key visible alongside the grid in both themes.

A person moving through the calendar by keyboard needs more than the number on a button. Include the full date and confidence label in its accessible name. For the quiet Monday, that means the date and “No picks.” Show which date is selected and expose that state to assistive technology. The day panel repeats the full date and pairs the suggestion with a written confidence label and the matching bars.

## Implementation

The forecast design starts by taking one clock reading. The server converts it to the household’s local date and builds thirty entries by advancing one calendar day at a time. Each day gets its own ranking from the stored listings and the household’s constraints. Days without suggestions still occupy an entry. The client receives the full range in order, including the best pick and confidence for each date that has one.

In the calendar design, the grid calculates the first weekday using the returned date components. It inserts the leading spaces and renders one button per entry. Each selection identifies an entry the forecast already holds. Updating the detail panel is a local operation, so tapping five different dates needs no extra trips to the server. Switch back to the weekly range and discard the old calendar selection.

## Exceptions

Time zones can shift a whole calendar by one column. Picture a Vancouver household checking at eleven thirty at night, when the next day has already begun in universal time. Its first cell should still be today in Vancouver. Keep those calendar dates intact in the browser. Converting midnight between time zones while drawing the grid can change both the weekday heading and the date a person thinks they selected.

A failed forecast request also needs its own treatment. If loading the longer range fails, explain that the forecast couldn’t load and offer Try again and Back to Today. A day with no pick is a successful result, so it keeps its button and its explanation. Mixing those states could lead Maya to believe there’s nothing to do for a month when the app simply couldn’t retrieve the calendar.

## Acceptance

For a visual acceptance test, use the Ottawa example and count the selectable dates. There should be exactly thirty, starting with Saturday the thirteenth of June and ending with Sunday the twelfth of July. The five leading spaces should never receive focus. Select June thirtieth and then July first. Check the month name in the panel each time, and listen to the dates and evidence labels as you move.

Finally, test a range that crosses a clock change and another that starts on Monday. Check for missing or repeated dates, and make sure the Monday start has no leading gaps. Switch ranges, return to the calendar and choose Friday again. Maya should be able to find her movie, read how tentative it is and compare it with another date without waiting for a fresh forecast on every tap.
