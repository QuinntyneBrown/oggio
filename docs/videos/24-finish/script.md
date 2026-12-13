# 24 · Finish

## The journey

The end of setup should feel like a natural move from describing the family's week to choosing what to do today. A family can finish with a full calendar or with nothing scheduled at all. Either way, the plans they've saved should survive the last tap. When Today opens for the first time, a short personal message confirms that Oggio has everything it needs to start looking.

Take Maya's week in the setup mock. Leo swims on Tuesday afternoon. Ada has ballet on Saturday morning. On Sunday, everyone goes to Mass. Maya has already entered each of those plans. When she presses Finish, she expects Saturday's suggestions to leave room for ballet. Another family might have no fixed commitments this month. They should reach exactly the same point without having to invent a weekly activity.

## The experience

The last question asks “Anything you do every week?” The line beneath it explains what counts and why the times matter. “Lessons, clubs, church. We'll plan around them, with time to get there and back.” Below that, Maya can scan the list for missing plans. The Add a plan control opens the same editor that the family can use to change their routine later.

Compare the two versions of the main button. With swimming, ballet and Mass in the list, it simply says “Finish.” Remove the last plan and it changes to “No regular plans — finish.” Those words give the empty week a clear meaning. The family is answering the last question by saying there's nothing to schedule around. Keep Add a plan available so they can change that answer before moving on.

## Design system

Use the onboarding shell to keep Weekly plans in context. On a large screen the numbered list shows the earlier sections as done, and Weekly plans is current. In the narrower version the progress bar still leaves a little space at the end. The shared plan rows show who goes, the day, the time and the place. Give those details enough room to check for a missing or misplaced activity.

Switch to the success message mock on Today. The design system places a short toast above the phone's bottom navigation. It reads “You're all set, Maya. Here's today.” There's an OK action, and a polite announcement lets a screen reader user hear the news without interrupting their navigation. The message can disappear while the outing cards remain in place. Reading a pick requires no extra confirmation.

## Implementation

Here's the detail that makes both versions of Finish work. Each weekly plan saves independently as the family adds it. The final question is called commitments, and its answer is an empty array, even when there are three plans. Follow the two fields in the detailed design. The household stores the actual plans separately. Saving the empty answer marks the last question complete and leaves those plans intact.

Once that write succeeds, the returned journey has no next question. The client clears the plan draft, queues the welcome message in memory and navigates to Today. The recommendation service can now use the completed household and its saved location to build the local day. Keep the message separate from the daily results. Its meaning is that setup succeeded, regardless of how many outings fit the family today.

## Exceptions

Imagine Maya changes the time for ballet and taps Finish before that edit has reached the server. A pending edit should disable Finish until it settles. The submitting mock then shows “Finishing” while the completion request is running. Keep an additional tap from sending a duplicate. If that final write fails, leave Maya on the last question with her draft available and the independently saved plans still in place.

There's another message that belongs to a different visit. If a plan changes after Maya last viewed Today, the next visit shows “Picks updated around your plans.” The action says “See week.” Keep that event distinct from completing setup. Reloading the page after the first welcome should give Maya her daily results without congratulating her again. A later plan change can then carry its own useful feedback.

## Acceptance

Run the acceptance check twice, once with no plans and once with Maya's three. Verify the question, explanation and button label before tapping. Inspect the final request in both runs. It should target the commitments step and carry an empty array. Read the household back and compare each saved plan with its original day, time and participant. Then verify that Today receives the name from this household.

For the last pass, delay a plan edit, fail the final save and retry it after restoring the connection. Watch for an early redirect or an early success message. Neither should appear while setup is incomplete. Once Maya succeeds, listen for the welcome, dismiss it and reload. Open Plans to find the same swimming lesson and ballet class. The family can now spend its attention on the outing.
