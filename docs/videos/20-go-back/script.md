# 20 · Go back

## The journey

Back in Oggio’s setup means the previous question that belongs to this household. Someone can revisit an answer, see what they saved and change it without starting the whole process again. When a change affects who lives at home, the questions that follow need to change too. Every step in the journey should make sense for the people the household has just described.

Maya is choosing Luca’s interests when she realises she entered his age incorrectly. She taps Back and sees the age she saved. She corrects it to thirty eight and continues. The next question asks what Luca loves, with the earlier choices available if she already saved them. It’s a small correction, and all the questions around it still belong to the same people.

## The experience

Now try a shorter path. Someone who chose Just me goes directly from “Who’s at home?” to the faith question. Pressing Back from faith should return to that saved choice. A couple who selected Me and a partner would land on the partner’s interests instead. The question on the screen is identical in both cases. The answer to who lives at home determines which question comes before it.

At the beginning of setup, Back has one more job. From the first name question it returns to Welcome. Once the visitor is inside the sequence, the button always refers to the previous visible question. Give it the accessible name “Back to the previous question.” When the next page opens, move focus to its heading so someone using a screen reader hears the question they just reached.

## Design system

Below the large screen breakpoint, Oggio’s setup frame shows a compact progress bar. Count the active question from one, then divide by the number of visible questions plus one. Keep a minimum of six percent and stay below full completion while a question is open. Expose that value to assistive technology. Recalculate it after a household change, since the new path may contain a very different number of questions.

From nine hundred and ninety two pixels wide, a panel on the left takes thirty eight percent of the width, up to five hundred and twenty pixels. It carries the wordmark, “Setting up your household,” and a numbered list of sections. Give completed, current and upcoming sections distinct states. The header shows the section count. The note about answers saving as you go explains why it’s safe to return later.

## Implementation

The navigation design gives the server responsibility for the question order. It builds the path from the saved household choice and expands the applicable partner and child questions. The client uses that order to find the previous question. A summary supplies the section labels and total for the progress display. Following the returned path also works when someone arrived at a question by reopening the app in a new tab.

Saving a correction takes a different route from simply moving back. The server stores the answer, removes details for branches that no longer apply and sets the resume point to the immediate next question. Consider someone who has finished setup and reopens the first name step. After changing the name there, Continue leads to “Who’s at home?” with the earlier choice already filled in.

## Exceptions

Suppose Maya changes her answer to “Me and my kids.” Luca’s name, age and interests now sit outside the path. Remove all three answers on the server and clear any drafts for him in the browser. The same rule applies to the child loop. In a household with two children, changing the first child’s answer to “Add another child?” to No removes every answer for the second child.

Another edge case starts on the location question. A visitor asks the device for their location and immediately presses Back. The device can still return coordinates after the faith question appears. Ignore that reply when the visitor has left the location step. It must never save an answer behind their back or pull them forward again. A delayed response is an easy way to expose that timing issue in a test.

## Acceptance

For a navigation check, run each household choice through to faith and work backwards using the keyboard. Confirm the saved values and listen to the heading after every move. Try the first question and verify the return to Welcome. Repeat just below and at the large screen breakpoint. The progress display should change layout while the previous question and the stored answers stay consistent.

For a data check, remove a partner from a saved path, then shorten a two child path to one. Inspect the remaining answers and local drafts, reload and verify the removed people stay gone. Finish with the delayed location reply and confirm that no save reached the server. Back works when someone can correct one detail confidently and trust that the rest of setup follows the household they actually described.
