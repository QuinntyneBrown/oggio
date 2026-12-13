# 12 · Travel limit

## The journey

When someone says they have twenty minutes to get somewhere, that limit should follow them all the way from setup to the outing card. Oggio asks how the household gets around and how long they’re willing to travel each way. Those answers determine which places are within reach and whether the reason beside a pick should describe a walk or a drive.

Maya’s family has one car in Ottawa. Twenty five minutes feels about right for a trip to the library. On the travel screen, she sees that this works out to about ten kilometres each way. The message also reminds her that Oggio leaves time to get back for regular plans. She can decide whether the distance sounds reasonable before she commits to the number.

## The experience

The first question asks, “How do you get about?” A short introduction explains why Oggio asks about cars. The group offers None, One, and Two or more. Exactly one answer can be active. Choosing either car option leads to a slider labelled “Furthest you’ll drive.” Choosing None leads to the same range with a different label, “Furthest you’ll travel.” Every household gets to set its own limit.

Now look at the walking example. The slider shows twenty minutes, and the supporting sentence promises places within a twenty minute walk. Move the thumb one step to the right. Both the displayed value and the sentence should say twenty five. On the driving screen, changing the same control updates the approximate distance in kilometres. In each case the nearby text explains what the new number means in everyday terms.

## Design system

Build the car choices with the design system’s single choice group. Give the whole group a label, “Cars in the household,” and let someone select an option by tapping its full target. The travel screen uses a native range control. Its endpoints read “Round the corner” and “An hour.” The selected minutes stay visible alongside the label, even when the person’s finger covers the thumb.

The slider runs from five through sixty minutes in steps of five. A fresh answer starts at twenty five. When the control has focus, each arrow press moves one step within those bounds. Keep the accessible value in sync with the visible output, including the unit. Listen for the new number with a screen reader. Hearing “thirty minutes” should give someone the same information they get from watching the thumb move.

## Implementation

In the detailed travel design, the setup wizard restores a draft first, then a saved answer, then the default. Continue sends a single string containing the minutes in the answer array for the travel step. The server validates the range and increment. Later, the household supplies that saved limit to filtering and scoring. A destination whose estimated travel time exceeds the limit drops out before the family sees it.

The estimate starts with the straight line distance over the earth’s surface between home and venue. Multiply that distance by one and a quarter. For walking, use four and a half kilometres an hour and add one minute. For driving, use thirty five kilometres an hour and add four minutes. Round the result up to whole minutes. The driving hint works backwards through that calculation and rounds the distance to the nearest kilometre.

## Exceptions

Here’s why the rounded hint stays descriptive. At twenty five minutes, the driving calculation gives a straight line radius of about nine point eight kilometres. The screen rounds that to ten. A venue exactly ten kilometres away takes just over twenty five minutes by the model, which rounds up to twenty six. Keep the eligibility check in minutes. Comparing the venue with the rounded hint would accidentally include that trip.

Some returning households have older saved choices. A walker with the earlier twenty minute allowance keeps it until a replacement is saved. The previous longest driving band counts as one hundred and twenty minutes for ranking, and opens at sixty on the new slider. Test opening that answer and leaving without saving. A visit to the editor alone should leave the household’s existing allowance intact.

## Acceptance

For a quick boundary test, set the slider to thirty minutes. Offer two otherwise suitable outings with estimated trips of thirty and thirty one minutes. Only the first can pass the travel check. Repeat with no car and verify that the reason describes a walk. Then switch back to one car and look for a drive. The choice on the first screen should carry through to the explanation on the last.

Finally, send zero, three, sixty five and an in between value like twenty seven directly to the travel step. Each should get a bad request with “Choose an option.” Try an unknown car choice as well. Save valid values at both ends, reload and check the restored controls. Together, these checks tell us that the distance Maya agreed to is the distance Oggio uses when it decides where her family can go.
