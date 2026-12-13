# 23 · Keep a draft

## The journey

A page refresh during setup should put the family right back in the middle of their answer. If someone has typed half a name or changed their mind about an interest, the screen should show exactly where they left it. The key question for the team is how long that promise lasts. Oggio keeps unfinished work in the open tab and saves a completed answer when the visitor chooses Continue.

Maya has typed the first two letters of her name, M and A, when she accidentally reloads the page. She's still in the same tab. When the question returns, those letters should be sitting in the field, ready for her to add the last two. If she closes the tab instead and opens a new one, those two unfinished letters should be gone. Both outcomes are deliberate.

## The experience

Look at the first name mock. The example inside the field shows what a first name might look like. As Maya types, her actual letters replace that hint. After a reload, restore them as the field's value. A useful way to check this is to finish the name immediately. The next two letters should complete Maya's answer without requiring her to type the first two again.

Now move ahead to Leo's interests. Select Swimming, Dinosaurs and Lego, then tap Swimming a second time to clear it. Reload the question. Dinosaurs and Lego should both be pressed, and Swimming should be available to choose again. This example tests more than remembering a click. It checks that the screen reconstructs the entire set of choices, including the effect of removing an earlier choice.

## Design system

The design system gives these answers two different shapes. A text field has a visible label that stays in place whether the field is empty or full. The chip group wraps across lines as space changes. A selected interest carries a check mark as well as its colour. Preserve the same visible and accessible states after a refresh, even if the phone has rotated and the chips wrap differently.

Try the interests question with a keyboard. Move through the chips and listen to each name and its pressed state. A restored selection needs to be present in the control that receives focus. Drawing a check mark on top of an unpressed button would give two people different answers. Keep the question heading as the arrival point, so there's context for the group when the screen returns.

## Implementation

Follow the first sequence in the detailed design for saving and restoring answers. The setup wizard uses the question's key to identify a draft in session storage. For the first question, the key is draft dot name. Each text change writes an array containing the latest text. Each interests toggle writes the complete selection. Those local updates happen as the visitor works, before any request to save the answer.

When the question opens, look for its own draft first. If there isn't one, use the values from the saved journey. That order matters when Maya comes back to edit a previous answer. Suppose Leo had Swimming saved yesterday, and today she clears the last chip before refreshing. An empty selection is still a draft. Restoring Swimming automatically would reverse the very last thing she did.

## Exceptions

Watch the boundary at Continue. The family client submits the answer for this question, and the service checks whether the question belongs to the household's path and whether the answer is valid. While that request is pending, keep the draft. After a successful response, remove only this question's draft and follow the returned next step. A draft on another reachable question still has a job to do.

If the connection drops, Maya should see “Couldn’t save. Please try again.” Her text stays in the field. If the server rejects the value, announce the explanation it sends and let her correct the answer. In either case reload the page before retrying. The rejected or unsent value should still be available. That small test catches cleanup code that runs whenever a request ends, including on failure.

## Acceptance

To verify the full sequence, begin with an empty first name and type the two letters. Check the tab's session storage and confirm that no step submission has occurred. Reload, complete the name and press Continue. Hold the response long enough to inspect the draft again, then allow a success. The entry should disappear exactly when the saved household becomes the source for that answer.

Repeat the test with Leo's interests and a separate question for Ada. Confirm that editing one child's selection leaves the other's answer alone. Finally, save one answer, begin the next, close the tab and reopen Oggio in a fresh tab in the same browser. The saved progress should bring Maya back to the right question. The unfinished answer should be gone, just as the family would expect from a temporary draft.
