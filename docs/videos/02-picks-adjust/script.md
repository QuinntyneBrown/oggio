# 02 · Picks adjust

## The journey

A family needs enough time to get home from one activity and leave for the next. Take an outing that starts just as a lesson ends. On paper those events sit neatly side by side. In real life, the family still has to get across town. Oggio makes room for those trips before it recommends anything. Let's follow a Saturday morning all the way from the Plans tab to the first pick.

Ada has ballet from nine until ten at Studio Mouvement. Maya spots Animal tales storytime at eleven at the Rockcliffe Park branch. The drive from home takes six minutes. That means leaving at ten fifty-four. To find out whether this works, we need one more piece of information. How much time should the family set aside to get back from ballet? That's where the place on a plan makes a difference.

## The experience

Open Plans and find the Saturday row. It gives you the start time, the activity, who goes, the full time range and the place. Use the edit button to open Change plan. The time fields describe the lesson itself. Maya can enter the actual start and finish without calculating extra minutes. When she changes the location, Oggio has what it needs to reconsider the travel allowance on both sides of that lesson.

Now follow a Tuesday example. Leo goes swimming at four, and the lesson finishes at five. Ahead shows Lego builders with the tag After Swimming. That small detail connects a suggestion to a commitment Maya recognises. Leo is the only swimmer named on the plan. The time still belongs to the whole household. An outing that would pull Ada away during the lesson is ruled out for everyone.

## Design system

The design system's plan row makes the weekday and start time easy to scan in the left block. The title and attendee sit beside it, with the time range and place underneath. Only the Change button takes focus here. A keyboard user should hear which plan they're about to change. In the editor, the Who goes choices and the optional Where field capture two details with different jobs.

Compare that row with the day list in Ahead. A plan tag belongs with the outing it helps explain. Confidence has its own meter and label. Keeping those elements separate matters here. A verified listing can still clash with swimming, and an outing that fits after swimming can still be tentative. If every candidate conflicts, Today uses its quiet day treatment. The family gets an honest account of the result.

## Implementation

On the server, the schedule builder reads the clock in the household's time zone. It estimates the one way trip for each listing, then subtracts that travel from the start and adds it to the end. For storytime, eleven to eleven forty-five becomes ten fifty-four to eleven fifty-one. That's the interval the family needs to keep free. Compare the full interval with each weekly commitment on the days it touches.

To build the other side of that comparison, look up the plan's place in the local catalogue. With a match, use the estimated journey from home to that place on each side of the plan. With a blank or unfamiliar place, reserve fifteen minutes on each side. In that case, ballet occupies eight forty-five through ten fifteen. Storytime clears the boundary with thirty-nine minutes to spare. Only eligible outings move on to scoring.

## Exceptions

An exact boundary is worth a closer look. If an outing gets everyone home at the moment the reserved time begins, the two intervals can touch. One minute later and they overlap. Carry the same calculation across midnight. A trip home early on Sunday can run into a Sunday plan even when the event started on Saturday. Check the neighbouring dates whenever either trip extends beyond its original day.

There are other ways an outing can fail. Its local start date must match the day in question, and the finish must come after the start. For Today, the listing needs confirmation on this local date, by the time of the request. Yesterday's check alone leaves it out. A future listing may still qualify for Ahead. Keep these checks independent so a strong interest match can never override a scheduling conflict.

## Acceptance

Try a controlled Saturday test. Save a plan from one until two, then offer an event from two until three, ten minutes away. It requires a one fifty departure, so the suggestion disappears. Move the plan away and vary just the clock. At ten fifty, an eleven o'clock outing fifteen minutes away has already missed its departure. If the drive takes exactly ten minutes, leaving now is still possible.

Finish with a thirty minute travel limit and a trip that takes thirty-one. It should drop out. Give a four year old an event for ages six through twelve and check the same result. Finally alternate between a recognised place, an unknown one and a blank field on Leo's plan. Verify the resulting times for the entire household. That's how you prove Maya can trust the gap between two activities.
