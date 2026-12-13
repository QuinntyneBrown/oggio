# 29 · Rephrase on this device

## The journey

A family reading an outing suggestion can ask Oggio for a different way to explain why it fits. The wording changes on the device, using an English language model the browser already has available. The family's details stay off external services, and the original explanation remains ready to use. Even if the model takes too long or returns an unusable sentence, the family can still act on the same recommendation.

Maya opens Today and sees Animal tales storytime at the library. The reason says Ada loves animals, the drive takes six minutes and the event starts after ballet. Maya wants a shorter way to explain the plan to Ada. She taps Rephrase on this device. Watch the sentence below the venue while she waits. The time, travel details, verification and link to the listing all stay exactly where they were.

## The experience

Compare the three Today mocks. The first gives Maya the standard explanation. In the second, the button is busy and the original words remain visible. In the third, the new sentence brings the storytime and ballet together and still mentions the six minute drive. A small line says “Reworded on this device.” Leo's dinosaur outing lower on the page keeps its own explanation throughout the change.

Try opening the same day in a browser without a ready English model. The family should get the standard reason right away. They can read why the listing fits and open the original listing as usual. Leave the rephrasing action out of this version. There's no installation prompt and no need to wait for a large model before someone can check the opening time or choose an outing.

## Design system

The design system's pick card keeps the explanation close to the facts that support it. The small ring and sun mark introduces the reason, and the verification label describes the listing. Keep the rewording note beside the changed sentence so it's clear which part came from the device. Preserve the listing link as the strongest action. Rephrasing is a quieter button that changes text within the card.

When a request fails, the warning toast uses the words “Local wording is unavailable.” Announce the message through the live region and leave the original reason in place. There's no correction for Maya to enter. She can continue reading the card. Compare the warning with the successful state, where the short note about rewording stays alongside the new sentence for as long as it's displayed.

## Implementation

Follow the readiness check in the detailed design. Today asks the browser whether it's in a secure context and whether the language model interface exists. Then it checks English availability asynchronously. Show the action with a pick only when that result is available. Keep the actual rephrasing code separate until activation. An unsupported browser should never have to download the implementation for a feature it can't use.

On activation, check availability a second time. The model might have become unavailable since the card appeared. A model that could be downloaded or is still downloading leaves the original text alone. When ready, create an English session and ask for one short sentence that preserves the names, interests, minutes and travel mode. Limit that work to six seconds and release the session on every path once it's been created.

## Exceptions

Before replacing anything, inspect the raw reply for carriage returns or line breaks, even at the ends. Reject either angle bracket. After trimming, reject an empty result or one longer than a hundred and thirty five characters. Compare the groups of digits with the original in order. If six minutes becomes sixteen, or a second number appears, the family should keep the original explanation.

Check the travel mode as a complete word. For a drive, the word driveway would fail even though the letters at the beginning look promising. A walk must stay a walk. If validation fails, the session throws an error or the six seconds expire, restore the original and announce the warning. A successful reply changes only the displayed reason for that pick. The saved household and ranked results stay untouched.

## Acceptance

Use a controlled browser model to test the feature. Start with the interface missing, an insecure page and English unavailable. Confirm the button stays hidden. Then report an available model, wait for the action to appear and switch the model to downloading before the click. Check that no download starts. Record network traffic during a successful rewrite too. There should be no external request carrying the explanation.

Finish by returning a valid short sentence, then try blank text, a trailing line break, extra digits and a missing travel word. Test the exact length limit and one character beyond it. Let one request run past six seconds. Check the announcement, the original reason and session cleanup. Maya should finish with a sentence she can use, the same library outing and the same six minute drive.
