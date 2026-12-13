# 22 · Start over

## The journey

Sometimes the best way to finish setup is to begin again. Start over gives a family with unfinished answers a clean first question in the same browser. That sounds simple until you consider the two places those answers can live. Some have reached the server. Others are still drafts in this tab. A successful restart has to leave both behind before anyone types a new name.

Maya started entering her household on a shared tablet. She saved her name and the people at home, then paused at the faith question. When she opens Oggio again, she realizes she wants to set up the tablet for someone else. Imagine that person tapping into the name field and finding Maya's half finished edit. That's the mistake we're going to prevent as we follow the restart.

## The experience

Start with the resume mock. The heading says “Welcome back, Maya.” The next line confirms that her answers are saved and quotes the question she reached. Here it's “Does your family follow a faith?” That detail helps her recognize the setup she's about to discard. Below it she can choose Carry on to keep her place, or Start over to discard this unfinished household and begin again.

Choose Start over and follow the successful path all the way to the first question. The heading asks “First, who's this for?” The field labelled Your first name should be empty. Look carefully at the example in the field. The placeholder happens to use Maya's name too. It should disappear as soon as someone types, and reading the field's value before typing should return an empty string.

## Design system

The Welcome component gives the two choices different emphasis. Carry on is the primary action. Start over sits beneath it with a quieter treatment. Both have clear text and enough space to reach independently on a phone. Keep the saved question beside these controls as the layout widens. The illustration on the other side can show a sample outing, but the person's decision depends on the saved question.

Compare that screen with the failed restart mock. The design system's danger alert sits above the greeting, with the words “Couldn’t delete. Please try again.” Announce that change as it happens. Keep the message visible while the visitor decides what to do. A passing confirmation could disappear before they understand that their previous answers are still there. Both choices need to remain available when the request has settled.

## Implementation

Trace the restart sequence in the detailed design. Welcome asks the family client to erase the current household. The client sends a delete request to the household endpoint using the browser's existing cookie. The service removes the household record, including its answers and weekly plans, and expires that cookie. The successful response is two oh four. That's the point where the client can safely discard its own copy.

After that response, clear the stored household from the client and remove every session storage key that begins with the draft prefix. Include any unfinished plan and any answers from earlier questions. Leave unrelated storage entries alone. Only then ask the family client to open a fresh household. The new response establishes the replacement session and takes the visitor to the empty name question we saw earlier.

## Exceptions

Break the delete request first. The visitor must stay on Welcome with the saved question, the original journey and the drafts available. There should be no attempt to create another household. Once the connection recovers, Maya can choose to carry on and find her previous work, or press Start over again. Keeping the two alternatives usable gives her a way to recover even if she changes her mind.

Now let deletion succeed and interrupt creation instead. By this point the old household is gone. A retry needs to start with creation, since another attempt to delete would be acting on an expired session. Keep the cleaned drafts out of the replacement. This is also why the one time confirmation shown after deleting from Household belongs to a different journey. A restart leads directly into fresh setup.

## Acceptance

For an acceptance test, prepare an unfinished household with a saved name and a known next question. Seed a first name draft, an interests draft, a plan draft and an unrelated session entry. Record the request order and pause the delete response. Until it succeeds, all those entries should still be present. Release it and inspect storage again before allowing the replacement request to complete.

Finish the test by checking the new household and reloading the name screen. The old name should stay gone, every draft key should be absent and the unrelated entry should survive. Run the two failure cases separately and count which operation each retry sends. That final check tells you whether Start over can deliver a genuinely fresh beginning even when the connection drops halfway through the work.
