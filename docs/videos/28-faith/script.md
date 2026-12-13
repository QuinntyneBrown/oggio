# 28 · Faith

## The journey

Oggio gives each household a choice about whether faith should influence its outings. A family can share a preference, skip the question entirely or remove an earlier answer. The experience only works if those choices have predictable consequences. We'll follow one answer from the setup screen to a pair of event scores, then remove it and check that the same listings return to their ordinary ranking.

Maya chooses Catholic for her household. She's interested in local festivals and would prefer to leave Sunday morning open. Some weeks she has an actual commitment, like the Sunday Mass in the weekly plans mock. Other weeks the family is free to decide. Those situations need different treatment. A preference can change the order of outings. An explicit plan can rule out an outing that clashes with it.

## The experience

Start with the question “Does your family follow a faith?” The explanation gives Maya a reason to answer. “It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional.” Read the note below the choices too. “We never share this, and you can change or remove it any time from Household.” That last promise needs to work long after setup finishes.

The choices are Christian, Catholic, Jewish, Muslim, Hindu, Sikh, Buddhist, Something else and No faith. Maya can select one, switch to another, or tap the selected choice again to clear it. Compare the resulting empty screen with the selected one. Continue is disabled when nothing is selected. Skip this question stays available, so leaving the answer private takes just one action and still moves setup forward.

## Design system

The design system groups these short answers into chips that wrap with the available space. Treat the group as a single choice with radio semantics. Use a visible selection indicator and a separate focus ring. Check that clearing the active chip updates both its visual state and the state announced to a screen reader. The family should be able to confirm an empty selection without having to judge colour.

Look at the two actions in the onboarding shell. Continue has the strongest emphasis when a choice is ready. The quieter Skip this question action is still readable and easy to reach on a phone. Later, the Faith row in Household opens this same question. Its value can show Catholic or, after a skip, “Not shared.” That gives Maya a place to verify what happened after an edit.

## Implementation

Follow the save sequence in the detailed design. The service accepts an empty array or one value from the catalogue. Skipping stores the empty answer and marks this question complete. When Maya skips from Household, that same operation clears the previous preference. Keep the answer inside Oggio's household data. Public calendar requests, event links, server logs and telemetry should all stay free of the value she selected.

Now consider a listing whose title matches a Catholic festival or community keyword. The ranking service adds ten points. For a separate example, imagine a Sunday outing starting just after noon, with a journey that begins before noon. Include the travel time at both ends. Overlapping the Sunday window from nine until noon subtracts fifteen points. The outing can still appear if its score clears the threshold and ranks highly enough.

## Exceptions

The catalogue uses Sunday from nine until noon for Christian and Catholic households, Saturday at those hours for Jewish households, and Friday from noon until two for Muslim households. Other choices have no typical worship window. A skipped answer, No faith and Something else all leave the score unchanged. Keep the festival keywords in the catalogue. The detailed design leaves the actual word lists open, so use controlled examples in tests.

Add Maya's saved Sunday Mass to the test week. If the outing conflicts with that plan, exclude it before scoring. There's no extra deduction on top of the conflict. Now send a value outside the nine choices and check for a four hundred response with “Choose an option.” If a save fails, keep the selection available for retry and wait for success before showing an updated Household row.

## Acceptance

For an acceptance test, hold the clock, listings and household constant. Give one test title a known keyword in the test catalogue. Compare the score with and without the preference. For a separate outing, keep travel minutes fixed and shift its start time across the edge of the worship window. Check the ten point increase, the fifteen point decrease and the effect of the actual plan independently.

Finally, open Household, choose Faith and skip the question. Read back the empty answer, confirm the row says “Not shared” and run the same ranking examples again. Inspect outbound addresses, headers and bodies alongside the diagnostic records from the save. Maya should be able to see that she's withdrawn her answer, and the team should be able to show that it no longer influences her picks.
