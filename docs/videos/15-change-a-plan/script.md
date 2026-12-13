# 15 · Change a plan

## The journey

A change to a weekly lesson should take one edit. Find the plan, adjust the details that moved and save. The family should still have one lesson on the schedule. Outings can use the old time again, and the new time needs to stay clear. This is a useful journey for following a single change from a form all the way through to a recommendation.

In Maya’s household, Leo swims at Plant Recreation Centre every Tuesday from four until five. Imagine the instructor offers them a later class from five until six. The pool stays the same, Leo still goes and Tuesday still works. Maya needs to change two clock values. When she looks at the week afterwards, she should be able to tell which part of Tuesday is free.

## The experience

Start in the weekly agenda. Swimming has a Tuesday block with the start time, then Leo’s name, the full interval and the place. The control named “Change Swimming” opens the editor for that exact row. Read down the form before touching anything. Swimming is already in the activity field, Leo and Tuesday are selected, and the place is filled in. Those are the details Maya expects to keep.

Maya moves the end time to six first and then moves the start to five. The form shows both values in the twenty four hour clock. Save changes confirms the draft. Under the new Tuesday time, the row should still identify Leo and Plant Recreation Centre. If other activities share Tuesday, the row can move within the list to keep the day in order by start time.

## Design system

The design system’s plan form uses radio controls for the participant and weekday. Each can have one selection. Give the short weekday labels their full spoken names. Keep the two time fields clearly labelled From and Until so Maya can move between them by keyboard. The main action says Save changes. A separate “Remove this plan” action gives deletion a distinct place and purpose in the same editor.

Look for the confirmation once the save succeeds. The message reads, “Plan changed. Picks now work around Swimming.” A polite announcement lets someone hear that result without moving focus away from the agenda. See week opens Ahead. Leave the message alone and it closes after four and a half seconds. The next visit to Today also carries a reminder that picks have been updated around the family’s plans.

## Implementation

The detailed design for replacing an existing plan follows its identifier. The editor works on a draft and the list keeps showing the saved version while the request runs. The plans client sees the identifier and sends a replacement to that commitment’s address using the put method. The server validates the replacement against the household and saves it. The response lets the list replace the matching row while keeping its identity.

That identifier also matters when the agenda has two lessons with the same title. An edit to one must leave the other intact. When Oggio builds a new forecast, it compares each outing’s departure and return with the updated weekly slot. If the place matches a known location, allow travel from home on each side of the lesson. With an unknown place, allow fifteen minutes on each side.

## Exceptions

Try moving the start to five while the end is still five. If submitted together, those times fail validation. Keep the draft in place so Maya can finish correcting the end. Also reject an invalid weekday, a malformed time, a trimmed title longer than sixty characters or a place longer than eighty. The participant must still be a first name in this household or the shared Everyone choice.

What if another tab removes Swimming before Maya saves? An unknown plan identifier returns a missing resource response. A request without a valid household returns unauthorized. Another possibility is two overlapping writes against the same household version. The first save stands and the second gets a conflict. Preserve the draft, refresh the household and let the person decide whether to submit again. Hold the success message until a write really succeeds.

## Acceptance

For a practical check, give the household thirty plans and edit one in the middle. Creating another entry is blocked at that limit, while editing remains available. Capture the original identifier, change the times and reload the agenda. Confirm the count is still thirty, the same identifier has the new times and every untouched field survived. Repeat with an older entry that opens with Everyone and an empty place.

Finish with a forecast test where the travel times are known. Choose one outing that fits only before the new class and another that now overlaps it. Follow See week and check the options against the updated window, including the return trip. Then open Today and listen for the reminder. Maya has changed one row, and every subsequent recommendation needs to respect the new hour Leo spends in the pool.
