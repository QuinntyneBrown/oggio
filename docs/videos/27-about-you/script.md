# 27 · About you

## The journey

The first two questions give Oggio enough information to address someone by name and ask about the people who live with them. A visitor should be able to answer in a few taps, then move directly to a question that makes sense for their home. The design depends on two small decisions. What counts as a first name, and how does a single household choice shape every question that follows?

Maya is setting up Oggio for herself, Luca and their children, Leo and Ada. She types her first name and chooses “Me, a partner and kids.” The next question asks for her partner's first name. If she were setting up a household for herself and the children alone, the next question would ask for a child's name. That change should happen as soon as her answer saves.

## The experience

Look closely at the opening mock. “First, who's this for?” is the heading. The short explanation says “We'll use your name and who's at home to shape every pick.” The visible label reads “Your first name,” and Maya appears as an example in the empty field. Let the browser offer a saved given name. The visitor can accept the suggestion, change it or type the answer themselves.

Continue to “Who's at home?” The four choices are “Just me,” “Me and a partner,” “Me and my kids,” and “Me, a partner and kids.” These describe four complete answers to the same question. Tap one, then tap another. Only the second should remain selected. Leave Continue as the moment that saves the choice, so Maya can change her mind before the next question appears.

## Design system

Use the text field component inside a labelled form field. Its label stays visible as the placeholder disappears. On a phone the sticky action area keeps Continue within reach, while the question and its reason stay together above the answer. When the form is saving, show the read only field and the busy button from the submitting mock. Maya can still see the spelling she's about to use.

For the second question, the design system's option cards form one radio group. The entire card should be clickable. A visible tick marks the selected answer, and a separate focus indicator shows where the keyboard is. Stack the four cards in a single column on the smallest phones. From five hundred and seventy six pixels wide, arrange them in two columns while preserving the same reading order.

## Implementation

Follow the name submission in the household member design. The wizard sends the answer to the name step. On the server, trim leading and trailing whitespace, check for at least one letter and enforce a maximum of forty characters. Whitespace inside the name fails validation. That means a few accidental spaces around Maya disappear on save. Two names separated by a space need a correction before the visitor can continue.

The next submission carries one of the four home choices. The service uses it to build the applicable questions. Just me leads to faith. A partner brings up name, age and interests. Children bring up their own questions, one child at a time. When both apply, the partner comes first. Follow the next question returned by the service so the screen and the saved household follow the same path.

## Exceptions

Try pressing Continue with only spaces in the first field. The browser should stop before sending a request and announce “Add your first name so we know what to call you.” Associate the message with the field and move focus to the error as shown in the invalid mock. Notice the difference on later name questions. For a partner or child, a blank field leaves Continue disabled.

Now submit Maya Rose, four digits alone, or a name with forty one characters. Each should receive a four hundred response and “Enter just a first name.” Keep the text available for editing. For the home question, a missing selection or an unfamiliar value receives “Choose an option.” Testing the service directly matters here because the four visible cards can only offer choices the team already recognizes.

## Acceptance

For the acceptance pass, type Maya with spaces on both sides, save and read the stored value back. Check the greeting later in the journey for exactly that cleaned name. Walk through every home choice with the keyboard, watching both the selected state and the next question. Repeat at phone and tablet widths. The card arrangement can change without changing the meaning or order of the choices.

Finally, open an older household with both partner and child answers already recorded. Those two answers should identify the equivalent card. If only part of that information exists, return to the home question so the visitor can settle it. Change a household with a partner to “Me and my kids” and verify that the old partner answers disappear. Maya's family should see only questions and answers that still apply.
