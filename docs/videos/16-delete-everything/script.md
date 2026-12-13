# 16 · Delete everything

## The journey

Deleting a household is a permanent decision. Oggio needs to tell people exactly whose information will disappear, give them a safe way to cancel and confirm the result only when the work is done. For the person holding the phone, the whole journey takes a few taps. Behind those taps, the saved household, the browser session and unfinished answers all need attention.

Imagine Maya is about to stop using a shared browser. She opens Household and sees her own name, Luca’s details and the children, Leo and Ada. Further down are Ottawa and the family’s travel preferences. In the Your data section, she reads that anyone using this browser can see those answers. She wants to remove the family’s information before she hands the device over.

## The experience

The first tap on Delete everything opens a confirmation. Read the question at the top, “Delete your household?” The explanation names Maya, Luca, Leo and Ada, then includes weekly plans, location and every pick Oggio has made. This gives Maya a chance to recognise the household and understand the scope. The final sentence explains that she can’t undo this and would start again from the first question.

There are two choices. Cancel takes Maya back to the household without sending a deletion request. Delete everything starts the operation. While it runs, the button says “Deleting” and both actions are disabled. The dialog stays open even if Maya presses Escape or taps outside. Once she’s asked the server to erase the household, closing a window could leave her unsure whether the request had been cancelled.

## Design system

On the Household screen, the design system gives the destructive action a clear text label in the section that explains what Oggio stores. Inside the confirmation, separate Cancel from the destructive button so both are easy to find. Use the shared dialog layout, with a bottom sheet on phones and a centred surface from tablet width. Let long lists of names wrap without pushing either choice out of reach.

Before confirmation, focus moves into the dialog and the Tab key cycles between its controls. Escape closes it and returns focus to the opener. During deletion, announce the busy state so someone using a screen reader knows why the actions are unavailable. If deletion fails, announce the error inside the same dialog. The words explaining the failure need to work equally well in the light and dark themes.

## Implementation

The detailed deletion design separates the server operation from the browser cleanup. The household endpoint receives a delete request with the browser’s household cookie. The handler uses the digest of that session value to locate the private record. Removing the household removes its saved answers and plans. Oggio derives its outing results from those inputs, so there’s no separate household history of recommendations to look up and erase.

After successful deletion, the endpoint expires the cookie and returns a no content response with status two oh four. The family client can now clear its cached household and remove every draft key from this tab’s session storage. Include unfinished answers and the plan draft. Then send Maya to Welcome with a temporary confirmation. Doing this in order means an unsuccessful request can still leave her information available for another attempt.

## Exceptions

Look at the failed version of the dialog. It says, “Couldn’t delete. Please try again.” The household stays in place, and the buttons become available again. Maya can retry or cancel. For a test, arrange a server failure before the record is removed. Check that the client keeps the drafts and the household view. A browser that clears everything as soon as someone taps confirm could give a false impression of success.

On success, Welcome shows “Everything’s deleted. Your household is gone from Oggio.” The message sits above the first visit introduction. There’s a Get started action for someone who wants to begin again. Reload the page and the confirmation disappears. The sample outing on Welcome illustrates what Oggio does. Check that opening the page gives no way to pick up the deleted family’s setup where they left off.

## Acceptance

Run the cancellation and busy checks with a household that has several people, saved plans and an unfinished draft. First open and close the confirmation by keyboard. Count zero deletion requests. Then reopen it, confirm once and hold the response. Double tapping the button, pressing Escape and touching the backdrop should leave a single request running and the confirmation visible. Release the response and follow the transition to Welcome.

For the final check, inspect the test household’s storage after success. The private record is gone, the cookie has expired and the tab has no remaining draft entries. A request using the former session value should receive an unauthorized response. Check another household separately to confirm its plans still exist. Then begin again from Welcome. The first question should open cleanly, with no saved answer carried over from Maya’s family.
