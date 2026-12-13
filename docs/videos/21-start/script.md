# 21 · Start

## The journey

Before a family tells Oggio anything, they should be able to decide whether it's worth their time. Welcome gives them the promise, a sense of what an outing looks like, and one clear way to begin. They can read the whole page and leave without creating a household. If they choose Get started, the very next thing they see is a question about their first name.

Imagine Maya opening Oggio on her phone with a few minutes to spare before school pickup. She's looking for something to do with Leo and Ada this weekend. She wants to know if she'll need to make an account, and whether she'll have to enter everyone's details every Saturday. Look at the words around that first button. They answer both questions before Maya has to tap anything.

## The experience

Read the headline in the first visit mock. “One good thing to do today, picked for your family.” Underneath it, the explanation tells Maya what happens each morning. Oggio checks nearby listings and keeps the ones that fit her people and plans. The phrase “Answer a few questions once” explains her part in that routine. Under Get started, the small line reads “No sign-up. About three minutes.”

Open the same page on a tablet. A second column fills the available height with an illustrated landscape and a sample pick. Animal tales storytime starts at eleven, costs nothing, and takes six minutes to reach by car. Ada loves animals. Those details explain why one family might choose that outing. They belong to the example. The visitor hasn't supplied a name, location or interest yet.

## Design system

Build the narrow layout around the Welcome screen component. The extra large wordmark sits at the top, with the ring and sun dot forming the last letter. Give the whole mark one accessible name, Oggio. Keep the hills, clouds and smiling sun decorative. On the smallest screens, leave the actions in the bottom third of the viewport so a thumb can reach Get started while the headline stays in view.

Use Fredoka for the headline and DM Sans for the supporting copy. The ink coloured primary button stretches across the action column, with a rounded outline and a visible keyboard focus ring. At seven hundred and sixty eight pixels, introduce the illustrated side panel. Keep its example out of the tab order. The one decision a visitor can make here is still the same, whatever size screen they're using.

## Implementation

Follow the first arrow in the detailed design for Welcome. The browser asks the household service to read the existing journey. That request uses the get method. With no household cookie, or no matching record, the server returns four oh one. Welcome can now show the first visit screen. The browser handles the protected cookie itself, so the page can make this decision from the response alone.

Now follow Maya's tap. The family client posts to the household endpoint, and the server opens or creates a household. On creation the response sets the browser cookie and returns the journey. Keep the button busy while that call is outstanding. Use the returned first step to open the name screen. Move focus to “First, who's this for?” so a keyboard or screen reader user knows the page has changed.

## Exceptions

Slow the opening request down. The loading mock reserves the space that the final content will occupy and shows “Opening your household” after a short delay. This matters on a return visit. An unfinished household gets a greeting and its saved question, with the option to carry on. A household that finished setup goes straight to Today. Neither family should briefly see an invitation to create a new household.

A connection failure leaves the browser uncertain about the saved journey. Route an unavailable startup check to the recovery screen, where the family can try again. If the read already succeeded and creation fails after Get started, keep the problem on Welcome and let the visitor retry there. In both cases the first question waits until the server can supply a household for the answers.

## Acceptance

To check the first visit, start a clean browser session and record requests from the moment the page opens. Verify the heading, the complete explanation, the action and the short time estimate. Leave the page sitting there and confirm that no creation request appears. Activate Get started twice while holding the response. Expect one post, one new household and a single transition to the first name question.

Finally, compare the phone and tablet versions with the Welcome mock. Check that the button remains reachable at a narrow width and the sample card fits the second column at a wider one. Walk the page with the keyboard and listen to the heading that follows activation. Maya should know what Oggio will do each morning, how long setup takes, and exactly when she has chosen to begin.
