# 18 · Remove a plan

## The journey

When a weekly commitment ends, a family should be able to free that time for outings again. Oggio gives them a chance to check exactly which plan they’re removing, then a short opportunity to bring it back. Those two moments do different jobs. Confirmation lets someone change their mind before the schedule changes. Undo can recover a plan even after the server has removed it.

Leo has been swimming every Tuesday from four until five at Plant Recreation Centre. Now imagine the session is ending. Maya wants Oggio to consider Tuesday afternoon activities that would have clashed with the lesson. She opens Plans and finds Swimming above Ada’s ballet and the family’s Sunday Mass. Those other two entries should stay exactly where they are throughout the change.

## The experience

Maya chooses Change Swimming. The editor shows the saved participant, weekday, time and place. Below Save changes there’s a separate action called “Remove this plan.” Activating it opens a question, “Remove Swimming?” The explanation says Leo’s Tuesday slot at four will be free for picks again. That combination of name and time helps Maya identify the right lesson, especially if two children have similar activities.

At this point, Keep it exits the confirmation without sending a request. If Maya chooses Remove plan, the dialog stays busy while Oggio contacts the server. Once the deletion succeeds, Swimming disappears from the list. A short message reads, “Swimming removed. Picks can use that time again.” Its Undo action is available for four and a half seconds. That’s the moment to bring the lesson back if she needs it.

## Design system

The design system gives the removal question a familiar dialog frame. On a phone, the controls sit in a sheet at the bottom. On wider screens, the question appears in the centre. Keep the title and the affected slot visible together. If a plan has a long name, let it wrap. Both actions need clear labels and enough room for a finger to tap one without touching the other.

Once the dialog closes, the toast pattern takes over. Announce the outcome politely and make Undo a real button someone can reach by keyboard. Keep the action next to the message that names the plan. If other notices are present, the newest appears below the older ones. Each has its own lifetime. An action for Swimming must always refer to that lesson, even when another plan has just changed.

## Implementation

Follow the confirmation sequence in the removal design. Plans keeps the saved row while the request is pending. The server receives a delete request for the specific commitment identifier within this household. Success returns status two oh four with no content. Only then does the interface remove the row and retain its original fields in a temporary notice. Those fields are what make a genuine recovery possible.

Undo consumes that notice once. The client sends a new creation request containing Swimming, Leo, Tuesday, both times and Plant Recreation Centre. Leave the old identifier out. The server assigns a fresh one, and the recreated plan appears in its proper place in the weekly list. From Maya’s perspective the lesson is back. From the schedule’s perspective there’s once again a commitment that reserves time for the whole household.

## Exceptions

If removal fails, look at the failed dialog. It tells Maya the plans couldn’t be updated and that Swimming is still saved. Keep the row visible and let her try again. There’s a separate recovery case if recreating the plan fails during Undo. Refresh the list before offering another attempt. Maya needs to see what the server actually has, especially when a connection drops partway through a change.

The entry point matters here. On the final setup question, a person may still be assembling their first weekly schedule. Choosing Remove this plan in that editor removes the entry directly. The separate confirmation belongs to the Plans tab. Walk through both routes with the same example and watch where the first request occurs. This catches a shared editor that accidentally applies the same confirmation rule to both situations.

## Acceptance

For an acceptance check, open Swimming from Plans and choose Keep it. Verify the schedule is unchanged and no delete request went out. Open it again and confirm with a delayed response. The row should survive until success. Then use a controlled clock to press Undo just inside the available window. Try pressing twice. The list should contain one restored Swimming entry with the same details and a new identifier.

Repeat the removal and let the notice expire. Reload Plans and confirm that only Ballet and Mass remain. On the next visit to Today, look for the update about picks following the family’s plans. In Ahead, try a suitable Tuesday outing that previously conflicted with Swimming. With the lesson gone, that time can now be used. Restoring it in a separate run should protect the hour and its travel time again.
