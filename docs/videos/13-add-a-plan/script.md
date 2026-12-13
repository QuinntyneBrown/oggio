# 13 · Add a plan

## The journey

A new lesson can change the whole family’s week. Oggio gives people who’ve finished setup a way to add that lesson once, see it in the right place on the weekly schedule and check which outings still fit. The useful part of this journey is how quickly someone can get from hearing about a new commitment to seeing a realistic week ahead.

Imagine Maya has just signed Ada up for ballet. She already has Leo’s swimming on Tuesday and Mass on Sunday in Plans. The class meets every Saturday from nine until ten at Studio Mouvement in New Edinburgh. Maya needs one more row in that list. After saving, she wants to see what the family can do on Saturday with enough time to get back from the studio.

## The experience

Open Plans and look under “Every week.” The line “Picks always leave room for these” explains why the schedule matters. The Add button opens a regular plan editor. If this is the household’s first entry, the empty view says “No regular plans” and invites them to add lessons, clubs or services. A loaded empty list is the signal for that invitation. While the list loads, keep space for the rows.

The new form starts with Maya, the first household name, and Saturday from ten until eleven. She types Ballet under “What is it?” and selects Ada under “Who goes.” Saturday is already right. She changes From and Until to the class times, then adds the studio under Where. She could leave that last field blank. The form can still reserve time around a lesson whose location is unknown.

## Design system

The design system keeps this editor in a bottom sheet on a phone and centres the dialog on larger screens from tablet width. Give the activity field a visible label and examples such as swimming lesson, church or soccer in the placeholder. The save action stays disabled while the activity is blank. As Maya moves between fields, the focus ring should always show her where the next keystroke will go.

The participant chips look like buttons and behave as a single choice group. Offer each household first name and Everyone. The seven weekday buttons also take one choice, starting with Monday and ending with Sunday. Use the twenty four hour clock for both times. Label the place as optional and use its hint to explain why it helps with travel. Keep each validation message connected to the field it describes.

## Implementation

Trace the creation sequence in the weekly plans design. The editor passes a draft to Plans. With no identifier yet, the plans client sends a creation request to the commitments collection. The server checks the household, validates the fields and assigns an identifier. A successful response has status two oh one and a location pointing to the new commitment. Only then should Maya see the new row and hear confirmation.

The agenda sorts by weekday from Monday through Sunday, then by start time within each day. Ballet now sits between Swimming and Mass. A polite message says, “Plan added. Picks now work around Ballet.” See week opens Ahead. The message closes after four and a half seconds without interaction. The next time Maya opens Today, she also sees “Picks updated around your plans” with a way to see the week.

## Exceptions

Try an end time equal to the start. The editor should keep Maya’s entries and explain that the end must follow the start. On the server, reject malformed times, unknown weekdays and titles longer than sixty characters after trimming. A place can have up to eighty characters. Check the participant against the household at save time, since the family could have changed while the editor was open.

The limit screen shows a busy week with thirty plans. Disable Add and explain, “You can keep up to thirty weekly plans.” People still need to change existing entries, so those controls remain available. The server also rejects a thirty first creation with a bad request. If the connection fails during an ordinary save, preserve the draft in the dialog and offer another attempt without announcing a successful addition.

## Acceptance

For an acceptance run, start with an empty week and follow the first invitation through to a saved Ballet row. Read its Saturday time block, participant, full interval and place. Find “Change Ballet” by its accessible name. Add an earlier Saturday activity and a Monday activity, then reload. This checks both levels of sorting and confirms that the list comes back in the order a family reads its week.

Now use a household with twenty nine plans. Save the thirtieth, verify the limit in the interface and test it directly on the server. Check that requests without a valid household return unauthorized. Finally, follow See week after adding Ada’s class. Use one outing during ballet and one comfortably afterwards. The family should see the later option, with time for the trip, and the new lesson should still appear exactly once in Plans.
