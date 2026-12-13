# 03 · Go to the event

## The journey

A few minutes before leaving, a parent may want to check whether an activity needs registration or which entrance to use. The organiser is the best person to answer those questions. Every real pick in Oggio gives the family a direct way to reach the original listing. Here's how to build that short trip from the recommendation to the publisher, and how to check what travels with the visitor.

Imagine Maya looking at Saturday's suggestions in Ottawa. Ada wants to hear Animal tales storytime at the Rockcliffe Park branch. Leo has his eye on Dinosaur dig and Lego build at the Main branch. Both cards carry the same invitation, See the listing. Maya chooses storytime. The library page opens in a new tab, leaving both recommendations available when she comes back to compare them.

## The experience

Start with the lead card in the Today mock. The time, drive and price give Maya a quick sense of the trip. The title and venue tell her which session to look for when she reaches the library site. Just below the reason and the verification line, the main link has an arrow pointing up and to the right. That arrow gives a visual cue that the next page belongs elsewhere.

Scroll down to Also good today. The second outing takes up less room, yet Maya can still check the session directly. The item has its own title, place, verification and link. Picture using a screen reader to jump straight to the links on this page. Hearing See the listing twice would leave you guessing. Each link includes its own activity title in its accessible name and announces that a new tab will open.

## Design system

In the design system, the pick card and pick summary share the same approach to navigation. The first link borrows the large ink pill treatment from the primary button. The second uses a smaller outlined treatment. Both are ordinary web links. This lets people use Enter, copy the destination or choose a browser command to open it. Give the keyboard focus outline enough space to surround the complete control in either layout.

Look a little lower on the card. The small print tells Maya where the underlying information came from. An Ottawa library event links to the Open Government Licence for the City of Ottawa. The branch location also credits OpenStreetMap contributors, with a separate link to their copyright information. Keep those links underlined and readable. Someone looking for the licence should be able to find it without opening the event itself.

## Implementation

Follow the listing through the detailed design. When Oggio turns a public calendar entry into activity facts, it checks that the destination uses an ordinary web address, either HTTP or HTTPS. That check happens before ranking. The chosen activity carries its own address through to the event card. Bind that value directly to the link. The mock shows the visual treatment, while the specific destination comes from the selected listing.

Two settings on the link protect the handoff. The first keeps the publisher's new tab from controlling the page Maya came from. The second tells the browser to omit the referring address. Keep the household name, location, interests and recommendation reason out of the destination. Showing the card should make no advance request to the publisher. Maya decides whether to contact that site when she follows the link.

## Exceptions

Try the sample screen next. Family splash at the community pool looks inviting, with a short drive and a clear reason based on Leo's interest in swimming. Its source is a development example. The card says Sample only and explains that samples have no listing page. There should be no outgoing link to focus or activate here. This keeps a demonstration from directing families to an unrelated pool or calendar.

A second exception looks quite different. The long Saturday drop-in title wraps across the card, the room description stretches over several lines, and the finish time is unlisted. It's still a real event. Preserve its complete accessible name and working link. Check that the attribution follows the content as the card grows. For a Toronto city facility listing, switch the credit to the Open Government Licence for Toronto.

## Acceptance

For a reliable test, give the two Ottawa picks distinct test addresses and intercept both destinations in the browser. Load Today and verify that neither publisher received a request. Tab to the storytime link, listen for its title and press Enter. Inspect the new tab's destination and the request headers. The storytime address should match exactly, the referring address should be absent, and the original Today page should remain open.

Repeat the exercise for the compact pick, this time using touch. Check the Toronto and Ottawa licence links separately, including the branch location credit for Ottawa. Then use the sample and the long title to test opposite ends of the layout. When each case works, Maya can check the organiser's details, come back to the right set of suggestions and choose which outing to take with her family.
