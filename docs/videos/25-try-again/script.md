# 25 · Try again

## The journey

When a connection drops, the family should be able to try again without starting setup over. The right recovery depends on what Oggio was doing when the request failed. Saving a name, checking today's outings and opening a household each leave the browser with different information. Follow those three moments and you'll see why the same familiar invitation to try again can lead to three different actions.

Maya is setting up Oggio while waiting for the bus. She enters her first name and presses Continue just as her phone loses its connection. Later, at home, she opens Today and the listings take too long to arrive. The following morning the service is unavailable before she even reaches the app. In each case her first concern is whether she'll have to enter her family's details again.

## The experience

Start with the first name error mock. Maya can still see her answer, the question and the Continue button. Above the question an alert reads “Couldn’t save. Please try again.” Underneath, the reassurance says “Your answer is still here.” Once the connection returns, she can use Continue again. If she spots a mistake while she's waiting, she can correct it before sending the next request.

On Today, the page has already opened. While the check runs, placeholders reserve the room that the cards will need, and Maya sees “Checking this morning's listings…” If the check fails, the message becomes “We couldn’t check today’s plans.” She can choose Try again or use the link to see the week ahead. The rest of the app stays available, including the navigation she used to get here.

## Design system

Use the design system's alert for a failed save. Keep it near the form where the visitor can act on the problem. For a field error, associate the explanation with its control so a screen reader can find it again. The loading region on Today has its own name, “Finding today's picks.” Announce changes in the region and keep the placeholder shapes from sounding like real outing details.

The Unavailable mock strips the page back to a wordmark, a heading, a connection hint and one action. “We couldn’t load your family’s plans.” Then, “Check your connection and try again.” The design system's error page pattern puts the recovery action first. Here Try again is a link to the start of Oggio. On Today those same words belong to a button that refreshes the listings in place.

## Implementation

Trace a save through the setup wizard. Before sending the answer, the wizard checks whether a save is already running. It marks the question busy and passes the values to the family client. Until a successful reply comes back, the tab keeps its draft. If the server supplies an explanation for a rejected answer, show and announce that detail. A network failure uses the shorter connection message from the mock.

Trace the other two requests separately. Today can ask its daily resource to reload without refreshing the document. At startup the route guard may fail while opening the household, before it knows which screen to show. Send that failure to the independent Unavailable route. This page can render without reading a household. Otherwise a recovery screen could trigger exactly the same request that prevented Oggio from opening.

## Exceptions

One rejection deserves a specific check. Imagine a saved answer has changed which questions apply. A request reaches the service for a question outside that path. The service returns a four hundred response with “Return to your current question.” Keep the submitted value visible and announce the detail. Pressing Continue repeatedly with the same invalid request won't resolve the problem. The visitor needs the direction that the server provided.

A successful check can also return zero outings. That result deserves the quiet day explanation and the real number of listings checked. A failed request gives Oggio no basis for saying nothing fits. Test those responses side by side. At startup, make a similar distinction between a missing household and a broken connection. A browser visiting for the first time should reach Welcome, with a chance to get started.

## Acceptance

For the first acceptance test, delay a save and activate Continue twice. Count one request. Reject it with a validation detail, check the announcement and verify that the answer remains editable. Then disconnect the network, submit again and look for the connection message. Restore access and submit successfully. The wizard should advance once, with the corrected answer saved and the draft for that question cleared.

For the second test, fail today's request, press Try again and observe the loading state return without a document reload. Finally, fail the household opening request during startup. Check that Unavailable appears once and waits for Maya to follow the link. Restore the service, activate that link and verify that the saved household determines her destination. She can continue from the progress she already made.
