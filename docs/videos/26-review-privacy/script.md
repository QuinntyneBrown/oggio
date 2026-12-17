# 26 · Review privacy

## The journey

When someone asks who can see their family's answers, Oggio should be able to give a clear answer on the same screen that shows those details. Open Household and you'll find a section called Your data. It explains how this browser connects to a household, what the answers are used for and what another person can see. The family can read that explanation without changing anything.

Imagine Maya lending a tablet to Luca so he can check whether there's time for an outing after Saturday ballet. He opens the same browser and can see Leo and Ada's ages, the family's travel limit and the place they live. That convenience has a consequence. Anyone else using that browser can see the answers too. Maya needs to understand that before handing the tablet to someone outside her household.

## The experience

In the Household mock, scroll past the rows for people, faith, location and travel. Under Your data, read the whole statement. “There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.” Each sentence answers a different question. Together they explain why Maya can return without signing in and why she should consider who shares this browser. An account is optional. Signing in with Google would let her open the same household on another browser.

Look at Where you live. Maya sees Ottawa, the nearest place in the catalogue. The saved location consists of coordinates rounded to two decimal places and a time zone. The original city or postal text she typed is discarded. Open the location question again and the field indicates a saved location. That distinction helps the team explain what the family can review and what the service actually keeps.

## Design system

The design system's row link makes each saved answer one target. The label and value belong together, so someone listening to the screen can hear “Getting about” and the family's car and travel details in a single stop. The chevron simply suggests that the answer opens for editing. Give the privacy explanation its own heading and plain text, so it can be read independently of the editable list.

Below that explanation, place the quiet danger button labelled Delete everything. Its wording makes the scope clear even without colour. Activating it opens a confirmation dialog where Maya can read what would be erased. She can cancel and return to the button with every answer intact. Keep the stronger destructive treatment for the final decision inside the dialog, where the family has seen the consequences.

## Implementation

Follow the private request in the detailed design. The family client requests saved answers from Oggio's own service. The browser supplies a protected cookie and the server uses a digest of its value to identify the household record. The response supplies the journey for this browser. This explains an important detail about the promise on screen. An answer can be tied to a browser and still be stored by Oggio.

Now follow the scheduled check for new events. The discovery job starts from an approved public source and its earlier snapshot. The fetcher contacts that publisher with cookies switched off. It has no need to look up Maya's household. Oggio can check what the library has announced, then use the public listings to choose a suitable outing when the family asks. The library receives no list of children's names or interests.

## Exceptions

What happens when Luca wants to check the library's own page? Showing an outing card should leave that external destination unopened. The listing link waits for him to activate it. Only then does the browser open the publisher's page, with the referring page suppressed. Check the illustration too. Loading a remote picture automatically would contact another site before the family had chosen to follow the link.

Consider the smaller household shown in the second mock. A long first name and no shared faith change the list, but the same privacy explanation remains below it. Even when the answers fail to load, the error screen offers a retry and a way to begin deletion. Opening that dialog still requires a separate decision to confirm. An error by itself should leave the household unchanged.

## Acceptance

To verify the promise, use a test household with distinctive fictional answers. Record browser traffic while loading Household, editing a value and opening Today. Check that every request goes to Oggio, apart from the Google photo of someone who has signed in. Search for an event and confirm that the typed words stay on the device. Inspect the scripts for analytics and third party telemetry. Then activate a listing deliberately and confirm when the new destination appears. The browser should send no household details with that link.

Finally, inspect a scheduled discovery request independently. Check the address, headers and body for the test household's values. Return to the tablet and read Your data using keyboard navigation and a screen reader, then open and cancel deletion. Maya should leave knowing what she entered, why it shapes her picks and who can read it. The network checks give the team evidence behind that explanation.
