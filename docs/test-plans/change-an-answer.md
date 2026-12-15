# Change an answer

Open **Household** after setup. The [walkthrough](../videos/07-change-an-answer/script.md) uses [Maya’s family in Ottawa](../mocks/pages/household/default.html) and [one person in Toronto](../mocks/pages/household/edge.html). Use a test household for changes that remove people.

## Check the journey

| Criterion | Action | Expected result |
|---|---|---|
| [L2-064](../specs/L2.md#l2-064-household-screen-rows) 1 | Open the Ottawa household. Compare it with the Toronto example. | **Your household** and “Change an answer and tomorrow's picks follow.” appear above the saved answers. Ottawa shows Maya, Luca’s age and three interests, Leo and Ada with their ages, Catholic, Ottawa and one car with a 25-minute limit. Toronto omits Partner and Children and shows Not shared, Toronto and No car with a 20-minute limit. |
| L2-064 2 | Tab from the heading through the summary. Repeat at 320 pixels. | Each full-width link has one focus stop and announces its label and value together. Long names wrap. The separate **Your data** action opens a confirmation. Cancel restores focus. |
| [L2-065](../specs/L2.md#l2-065-edit-from-household) 1 | Change **Faith** from Catholic to Jewish and continue. Reopen it, choose another value and go back. Reload, reopen and skip. | Each trip ends in Household. Jewish survives Back and reload. Skipping changes the row to **Not shared** and clears the selection on the next visit. |
| L2-065 2 | From **You → Who's at home?**, change **Just me** to **Me and my kids**. Enter a name and open `/today` before giving an age. | The age question resumes. Complete age, interests and **Add another child?**. Yes repeats the questions. No returns to Household with the saved children and the earlier location and travel answers. |
| L2-065 3 | With the clock and listings fixed, shorten the limit from 25 to 20 minutes. Restore 25 and add a five-year-old to a household considering an activity for ages 8–12. | On the next Today request the 25-minute trip drops out at 20 minutes. The age restriction also removes it. Changing the child’s age to eight makes it eligible again. |

## Check related answers

- Open [Leo’s name on a landscape tablet](../assets/household-edit.png). Change the name without continuing, follow **Where you live** and return through **Children**. Leo’s saved name should be intact. The location shortcut shows Ottawa or **Saved location** and keeps coordinates and postal codes out of the list.
- **Partner** and **Children** open the first name question. Use **Other answers** to reach each age, interest list and additional child. Removing someone warns before saving. Back keeps the previous answers. Saving clears only the people who left and retains their weekly plans under Everyone, unless another member still uses that name.
- **Where you live** shows **Saved location**. Continue keeps the existing point. An unsupported city leaves the edit open. Entering `M5V 3L9` replaces the point with Toronto. Reopen the question and check that the postal code is gone.
- **Getting about** changes the car count. **Travel limit** changes minutes independently. A household with the old 90+ minute driving band sees its effective 120-minute limit and an explanation before replacing it with a slider value.

## Run the checks

Run `./ci` at the repository root for the full suite. After installing dependencies and Chromium, use the following commands for a focused run.

~~~sh
dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~ChangeAnswerTests
cd frontend
npm test
npm run build
npm run e2e -- change-answer.spec.ts
~~~

The [HTTP tests](../../backend/tests/Oggio.Tests/ChangeAnswerTests.cs) use a fixed clock and controlled listings to verify storage, setup restrictions and the next Today and Ahead responses. The [Angular tests](../../frontend/projects/onboarding/src/lib/wizard/wizard.spec.ts) exercise delayed location replies, failed saves and retries. The [browser tests](../../frontend/e2e/specs/change-answer.spec.ts) use [saved household fixtures](../../frontend/e2e/fixtures/household.ts), compare the two example screens with their HTML mocks and check keyboard navigation, focus and accessibility.

## Small screens and zoom

[household-reflow.spec.ts](../../frontend/e2e/specs/household-reflow.spec.ts) opens each state at 320 px wide (640 px tall) and at 640 × 400, which stands in for 200% zoom of a 1280 px window, in Light, Auto-dark and explicit Dark. That is 18 cells (2 sizes × 3 appearances × 3 tests), and all pass.

| State | Must show in full |
|---|---|
| Household with saved answers, for a family and for one person with a long name | Every answer row, Delete everything |
| An edit with its error | Back, the answer field, the error |
| Delete confirmation | Delete everything, Cancel |
| Failed deletion | The error, Delete everything, Cancel |
| Pending deletion | The Deleting… button, with no sideways scroll |

The page does not scroll sideways, no text is cut off, actions take focus and show in full, and axe finds no violations. No layout change was needed.

**Not done:** real browser zoom has not been checked by hand for these states. Open each in a 1280 px window at 200% zoom and press Tab through it before treating this as confirmed.
