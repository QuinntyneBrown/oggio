# 10 · Leave and resume

## The journey

A parent can be halfway through setup when the school run starts. Coming back should feel as simple as picking up a conversation where it paused. Oggio remembers the questions the family has answered and shows exactly which one comes next. There's also a useful difference between refreshing a page while you're typing and opening a fresh tab tomorrow. Let's see what the family can count on in each case.

Maya has finished entering details for Luca, Leo and Ada. She reaches the question about faith, closes the tab and heads out. That evening she opens Oggio in the same browser. The greeting says, “Welcome back, Maya.” Below it she reads, “Your answers are saved. You stopped at” followed by the question, “Does your family follow a faith?” She recognises her place immediately and chooses Carry on.

## The experience

Follow that action into setup. The faith question opens with the earlier answers intact. If Maya goes back, she should find the details she already saved for the children. She can continue through to location, close the tab again and come back to that point the next day. The return screen uses the next question from her latest successful save, so she can stop as often as she needs.

Try a shorter interruption. On the first question, type the first two letters of Maya's name and refresh the page before pressing Continue. Those two letters should still be in the field. They belong to a draft in this tab. A fresh tab after closing the first one won't recover that draft. A person who leaves before saving a name gets a simple “Welcome back.” There’s no guess at a name from unfinished typing.

## Design system

The welcome screen in the design system puts the greeting, the quoted question and the main action together. Carry on gets the strongest treatment. Start over is a separate choice with a very different consequence, so keep the two easy to distinguish. At tablet width, the illustration and example pick join the layout in a second column. The family can still read where they stopped without looking through the example.

When Maya chooses Carry on, the onboarding shell takes over. Focus moves to the heading so someone using a screen reader hears the question that was promised on Welcome. On a phone, the progress bar gives a sense of how far the family has come. On a larger screen, the section list shows what's complete and what's still ahead. The note about saving as you go makes sense because each completed step has already reached the server.

## Implementation

What decides which screen opens? The welcome page asks the household service to read the existing journey using the cookie in this browser. While it waits, keep space for the result. A recognised household with an unfinished setup has a next question key. Use that key for both the quoted question and the destination of Carry on. If setup is complete, send the family straight to Today.

Now follow the save itself. The question screen collects the answer and the family client sends a list of strings in a put request for that step. The server loads the household, checks that the question is reachable and validates the answer. A successful reply includes the next step. Only then should the browser clear the draft for the question it just saved and move on. A second press while saving sends no extra request.

## Exceptions

Drafts introduce an important ordering rule. When a question opens, check this tab's session storage for an unfinished answer before filling in any saved value. Each question has its own draft key. Update it for changes to text and for every interest chip Maya toggles. If a save fails, leave the draft in place and announce the problem. She can correct an answer or try again without rebuilding her selection.

What if the household lookup itself fails? A missing household gives the visitor a first visit welcome. An unavailable service needs a recovery message and a way to retry the read. Keeping those results separate prevents an outage from looking like a lost household. There's a related check for direct links. If Maya follows a link to a question she can't reach yet, take her to the saved next question.

## Acceptance

Run the return test with an unfinished household, first with Maya's name and then without one. In each case, compare the question quoted on Welcome with the heading after Carry on. Save through to location, close the tab and reopen in the same browser. Confirm that earlier answers survive. Finish setup and open the home page once more. Today should appear directly. Opening the name question for editing should still show the saved name.

For the final check, repeat the refresh with two letters in the name field and with several interest chips pressed. Verify the restored values, save successfully and inspect the draft for that question. It should be gone. Close a tab with an unsaved change and open a fresh one to check the opposite case. When both tests pass, Maya can tell exactly what she saved and where to carry on.
