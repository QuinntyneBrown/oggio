# 07 · Change an answer

## The journey

A child has a birthday, the family moves, or the car is in the shop for a few weeks. Any of those changes could make yesterday's answers less useful today. Household gives you one place to check what Oggio remembers and correct the part that's changed. For a simple edit, the trip takes you to one familiar question and straight back to the summary, where you can see the result.

Here's Maya's household in Ottawa. Under You, she sees her first name. Luca's row shows his age, thirty-eight, and his interests in live music, cooking and cycling. The Children row lists Leo at eight and Ada at five. Below that are their faith, their area and how they get around. Maya wants to remove a preference she shared during setup. She can start by choosing the row marked Faith.

## The experience

The screen opens with Your household and a short line, “Change an answer and tomorrow’s picks follow.” On Maya's Faith row, the saved value is Catholic. Opening it brings back the question she saw during setup. She can select a different answer and continue, or use Skip this question to remove the saved value. After removal, she's back in Household and the row reads Not shared. She can verify the change right there.

Now open Where you live. The summary gives the nearest place in the catalogue, Ottawa. Inside the question, the field says Saved location. Maya can keep the existing point or enter a new one. Getting about brings two details together in its summary, one car and up to twenty-five minutes. Seeing those values together helps her spot which answer needs a change before she opens the question.

## Design system

In the design system, a row link puts the label and the saved value inside one full width control. The chevron on the right hints that there's another screen. Let the text carry the meaning for a screen reader. When someone moves down Maya's list using Tab, they should hear Faith and Catholic in one stop. The outline surrounds the row, so tapping the value and activating the label go to the same place.

Compare the shorter Toronto example. Anastasia-Marguerite lives alone, has no car and travels up to twenty minutes. There are no Partner or Children rows to navigate. Her long first name needs room in the text column. Check the narrow layout carefully, keeping the full value in the accessible name. The Your data section sits below the list, where its separate deletion action stays clear of the everyday editing controls.

## Implementation

Behind the summary, the household page reads the saved answers from the family client. It builds just the rows that apply, derives a place name from the approximate location and formats the travel limit with the car count. The car label can say No car, One car or Two or more cars. Keeping those summaries tied to the saved answers lets the page redraw from the response to a successful edit.

The question screen needs to remember how Maya reached it. When she saves from Household, the client sends the updated step with instructions to return to the summary. The server checks the new answer, removes details that no longer apply and looks for any required questions left unanswered. If the household is complete, the client refreshes the rows. During ordinary setup, a successful answer would advance to the next question in sequence.

## Exceptions

Consider a bigger change. Someone who originally chose Just me changes their answer to Me and my kids. Oggio now needs a child's first name, age and interests. The server returns the first missing question, and the family goes through the child questions in order, including the choice to add another child. Access to picks waits until the required answers are complete. Then the updated Children row appears in Household.

Reversing a change matters too. Removing a partner from the household makes the old partner answers inapplicable. The save clears those details so they can't influence later recommendations. And if Maya opens a question, tries a different selection and uses Back before saving, the summary keeps the previous answer. Treat that trip as an abandoned edit. Only a successful save gives the ranking service a new household to work with.

## Acceptance

For the first acceptance test, open the complete Ottawa household with a keyboard. Count one focus stop per answer, read each label with its value, and compare the partner and child details against the stored answers. Save a different faith, open the row again and use Back. Confirm that both paths lead to Household and that the most recent saved choice survives a reload. Repeat with a skipped preference and check for Not shared.

Finally, hold the listings and clock steady and shorten the household's travel limit until a known outing falls outside it. Request Today again. That trip should disappear on the very next request. Run the same check after adding a child whose age rules out a listing. The updated row tells the family their edit was saved. The changed recommendation proves that Oggio actually used it.
