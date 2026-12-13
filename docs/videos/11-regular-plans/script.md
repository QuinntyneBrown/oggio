# 11 · Regular plans

## The journey

The last question in setup gives a family a way to protect the time they already spend together. They can put a lesson, a club or a service on the weekly schedule and see suggestions that leave room for it. A family with an open calendar can finish right away. In either case, the first visit to Today should reflect exactly what they chose to share.

Think about Saturday in Ottawa. Ada has ballet from nine until ten at Studio Mouvement. Maya wants to find something they can enjoy afterwards without rushing out of class. She adds Ballet, picks Ada and sets the Saturday times. Later, when she opens Today, the library storytime starts at eleven. The reason on the card tells her it starts after Ada’s ballet. That small detail shows her the plan counted.

## The experience

Look at the empty version of the weekly plans question. The heading asks, “Anything you do every week?” The line underneath gives examples and explains that Oggio leaves time to get there and back. Maya has two clear actions. Add a plan opens the editor. The main button reads “No regular plans — finish.” She can answer the question completely without typing a thing or inventing a placeholder.

Once Maya saves a plan, the main button simply says Finish. She can keep adding plans before she uses it. The populated screen puts Leo’s Tuesday swimming first, then Ada’s Saturday ballet, then Sunday Mass for everyone. Each entry identifies the person, time and place. Maya can use each row’s Change button to check a detail. Removing the last entry brings the longer finish label back immediately after the removal succeeds.

## Design system

The design system puts this list inside the same setup frame as the travel question. On a wide screen, the left panel shows Weekly plans as the active section. Maya’s household has reached seven of seven. At phone widths, a compact progress bar leaves space for the question and rows. The main action stays in the setup footer, so adding another lesson and completing the whole process feel like separate decisions.

Use the shared plan row to draw attention to the weekday and start time. Keep the title, participant and full interval together, with the place underneath when Maya supplies one. The edit control needs a name like “Change Swimming” so someone moving through buttons can distinguish the rows. In the editor, focus stays inside the sheet until it closes. Then the person can continue from the control that opened it.

## Implementation

Here’s the detail that makes this screen work. The plans list and the answer to the final question live in separate fields. Each save in the editor writes one commitment to the household. The list reflects that confirmed write. Finishing setup marks the question complete. You can see the separation in the design for finishing setup with plans, where the two pieces of information travel through different operations.

Follow the completion sequence from the Plans component. The family client sends an empty array as the answer to the commitments step. That same payload works with zero plans or three. The server keeps the saved commitments intact and returns a journey with no next question. After success, the client clears the local plan draft, queues the welcome message and opens Today. This ordering protects the draft while the request is outstanding.

## Exceptions

Suppose Maya is midway through changing the time on Swimming. Keep Finish disabled while that edit is pending. Once she resolves it, let her complete the question. During submission, the footer says “Finishing” and another tap must leave the original request in flight on its own. A slow connection gives us a useful opportunity to check both the visible busy state and what reaches the server.

If a write fails, the error screen reassures Maya that plans already added are saved. Keep the draft available and announce the failure so she can try again. There’s also a difference worth testing when she removes a lesson. During setup, Remove this plan acts directly from the editor. The extra confirmation dialog belongs to the Plans tab after setup. Sharing the editor still lets each entry point handle removal appropriately.

## Acceptance

To check the empty path, start with a household that has answered every question through travel. Open the weekly plans step and verify the exact empty action. Finish, inspect the single step request and confirm that Today opens. Look for “You’re all set, Maya. Here’s today.” It comes with an OK action. Reload Today and check that the welcome has gone. An empty week is a complete answer.

For the populated path, add the three plans out of order and check their weekly order on screen. Interrupt the final save, return to the question and verify that all three entries survive. Retry once, then open Plans from Today and compare every field. Finally, use a Saturday example with a conflicting outing and one that fits after ballet. The strongest evidence of success is the time the family actually has available.
