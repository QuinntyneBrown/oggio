# 17 · Add a partner

## The journey

Someone setting up Oggio for two adults should be able to tell it about both of them in a handful of short answers. The partner journey collects a first name, an age and a set of interests. Each answer has its own screen. When the questions are done, setup moves on to the next person in the household or to the shared family questions.

Maya is setting up Oggio for herself, Luca and their two children. She chooses “Me, a partner and kids” when Oggio asks who’s at home. Luca is thirty eight. He enjoys live music, cooking and cycling. Two of those interests sit beyond the first group of choices, which makes this family a useful example for checking how the selection behaves when Maya leaves and comes back.

## The experience

The first screen asks, “What’s your partner’s first name?” The field is labelled First name. While it’s blank, Continue stays disabled. Maya enters Luca and continues. Now the next screen asks, “How old is Luca?” The saved name gives the question its context. The age field invites a number in years and shows the accepted range from eighteen to one hundred and twenty.

Once Maya saves the age, she sees “What does Luca love?” The first nine interests run from Animals through Football, including Live music. She presses that chip, opens More and adds Cooking and Cycling. Three chips should now look selected. Because Maya included children in her household, the next question asks for the first child’s name. A couple without children would continue directly to the faith question.

## Design system

Look at the setup frame around the questions. On a wide screen, the step list shows Your partner as one section, even though it takes three screens. In this family’s example, that’s section two of seven. On a phone, the compact progress indicator gives the form more room. The heading uses Luca’s name, and the visible field label stays close to the control as the screen narrows.

Oggio’s chip group supports several interests at once. Give each chip a pressed state that works with a keyboard and a screen reader. Keep the choices in catalogue order as they wrap onto new lines. More reveals six extra options, from Cooking through Markets. When Maya returns, any saved choices in that second group must already be visible. She should be able to review all three of Luca’s interests immediately.

## Implementation

The household design starts by building a path from the answer to “Who’s at home?” On the server, either choice that includes a partner inserts three keys in order for name, age and interests. The setup wizard sends one answer at a time to the matching step. The returned next question tells the wizard where to go. That keeps the partner sequence consistent even when someone resumes partway through it.

For the interests answer, keep the full selection together in the wizard. Each visible chip represents one entry in that collection. The server checks every submitted value against the same catalogue of fifteen interests used to tag activities. That link is important. When Luca chooses Live music, the words in the household answer and the label on a suitable listing have the same meaning when Oggio considers a match.

## Exceptions

Names sometimes arrive with spaces from a pasted value. Trim the edges before saving. The name needs a letter, can contain up to forty characters and must have no spaces inside it. Try a pair of given names, digits alone and a forty one character entry. Each should get “Enter just a first name.” On the age question, enable numeric input and reject blanks, text and values outside the adult range.

What happens if Maya changes her mind and deselects every interest? Continuing should bring back “Choose an option.” The server also rejects any label outside the catalogue. Keep the selection available if a save fails, and announce the message alongside the question. A returning person with a retired interest needs to choose a valid one when editing. An earlier choice should never silently turn into an unrelated interest.

## Acceptance

To test the whole branch, start with a couple and enter Luca’s name with spaces on each side. Verify the next heading uses the trimmed name. Check both ends of the age range, then try seventeen and one hundred and twenty one. Select Live music, Cooking and Cycling. Reload before saving to exercise the draft, then save and revisit the question to check the confirmed selection.

Run the same journey with children included and verify that the first child follows Luca’s interests. Try the two household choices without a partner and check that all three partner questions disappear. Finally, change an existing household to “Me and my kids” and check that Luca’s saved answers are removed. Oggio should ask about the people Maya named and keep each person’s details with the right person.
