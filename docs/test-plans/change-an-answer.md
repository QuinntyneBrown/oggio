# Change an answer

Open **Household** after setup. Use the [Ottawa family](../mocks/pages/household/default.html) and [Toronto solo household](../mocks/pages/household/edge.html) as examples. Use fictional names and a local database for saves and removals.

See the built screens with sample data in [Household](your-household.jpg), [Children](edit-children.jpg), [a smaller household](edit-smaller-household.jpg) and [Faith on a phone in Dark](edit-faith-phone.jpg).

## Review the answers

| [L2-064](../specs/L2.md#l2-064-household-screen-rows) | Action | Expected result |
|---|---|---|
| 1, 5 | Compare the two examples. | **Your household** and “Change an answer and tomorrow's picks follow.” appear above People, Place & travel and Faith, in that order. Maya sees Luca’s age and interests and both children’s ages. The solo household omits Partner and Children and shows Not shared. |
| 2 | Tab through the answers at 320 px, then widen to 576 px. | One full-width link and chevron per row. Each accessible name contains the label and value. Long names wrap. From 576 px the label takes 9 rem beside the value. |
| 3 | Compare 991 and 992 px. | Appearance and Your data follow the answers on the smaller screen and sit beside them from 992 px. Cancel the deletion dialog to return focus to its button. |
| 4 | Save a change, activate OK, then reload. | A success status politely announces “Saved. Tomorrow’s picks will follow your new answer.” The row updates and the message stays dismissed. |

## Edit one group

| [L2-065](../specs/L2.md#l2-065-edit-from-household) | Action | Expected result |
|---|---|---|
| 1, 8 | Open each of You, Partner, Children, Faith, Where you live and Getting about. | Each opens its prefilled group under `/household/edit/`. Household remains selected. The section title replaces setup progress. |
| 2 | Change a name and choose **Save changes**. Try an invalid name, a rejected group and a failed write. | A single PUT saves the group. Validation keeps the typed values and opens an affected child’s card. The [message above the first field](../mocks/pages/household-edit/refused.html) takes focus and goes once the field is corrected. A failed save can be retried. Successful edits return to the refreshed summary. |
| 3 | Change an answer and use Cancel, the back arrow, Your household, browser Back or a different section under Your other answers. | No request or confirmation. Reopening shows the last saved answer. |
| 4 | As Maya, open You and choose **Just me**, then Me, a partner and kids again. Then as the solo household change Just me to Me, a partner and kids. Reload while entering the partner, save the partner, then open Today before saving the child. | “Just me” [says whose answers go](../mocks/pages/household-edit/removes.html), and the notice leaves with the choice. Nothing is deleted before the save. For the solo household the partner form resumes first. Today redirects to Children until the missing group is saved. Previous travel and location answers remain. Changing back clears departed people and keeps their plans under Everyone unless the name still belongs to someone. |
| 5 | With fixed listings and clock, shorten the travel limit or add a child too young for an outing. Compare Today and Ahead before and after local midnight. | Today’s selected outings stay for the day while valid. Tomorrow uses the changed household. A removed, closed or expired listing is never kept alive by the edit. |
| 6 | Choose a different faith. Reopen the edit and press the selected tile again. | **Save changes** works with no selection and clears the stored answer. Household shows Not shared. The edit has no Skip action. |
| 7 | Open Where you live, save without typing, then try Springfield and finally M5V 3L9. Choose **Use my location** and type Montréal before the device answers. | The field shows Saved location. Keeping the location preserves the point. The rejected city leaves the form open. Toronto replaces the old area. Typing ends the wait, so Montréal is saved and a late position changes nothing. The original text and coordinates stay out of the summary and shortcuts. |

## Layout and shortcuts

[Edit layout](../specs/L2.md#l2-229-editing-one-group-from-household-layout) covers all six groups and the single-name edit.

- At 320 px, Your household sits above the heading, and Cancel and Save changes share one row. Check that focused links clear that row and the bottom tabs. At 768 px the heading includes the breadcrumb and the circular back control, and the two buttons end where the fields end. At 992 px Your other answers sits beside the fields.
- A long summary under Your other answers ends in “…”. Check that a screen reader hears all of it.
- On the Children form, expand a saved card and use **Edit Leo’s name**. Save a new first name without changing age, interests or siblings. Try the Age and Interests shortcuts on the second child. With one child, **Add another child** opens an empty card and focuses its name field.
- Check age boundaries, adding up to ten children, removing a card, and abandoning an edit. Confirm the remaining cards keep their answers.
- Change car availability and the travel limit together. Check the reach estimate and the legacy 120-minute limit. The travel mode follows the choice of cars.

## Automated checks

[Every state of the edit page](../../frontend/e2e/specs/edit-answer.spec.ts) is compared with its mock at six widths, in Light and Dark. The [grouped Playwright cases](../../frontend/e2e/specs/change-an-answer.spec.ts) cover edits and navigation. [Visual and keyboard comparisons](../../frontend/e2e/specs/change-answer.spec.ts) also protect existing saved links. [Reflow checks](../../frontend/e2e/specs/household-reflow.spec.ts) run in Light, Dark and Auto with a dark device at 320 × 640 and 640 × 400. The real zoom run uses the browser’s own 200% setting.

The [live browser journey](../../frontend/e2e/live/change-an-answer.spec.ts) uses the ASP.NET API and a temporary SQLite database. [HTTP tests](../../backend/tests/Oggio.Tests/HouseholdGroupTests.cs) hold the clock and listings fixed across edits and local midnight. [Form tests](../../frontend/projects/oggio/src/app/household/fields/household-fields.spec.ts) cover late device replies, child validation and preserving saved answers.

Run `./ci full` at the repository root. To repeat focused browser checks with dependencies and Chromium installed, use the commands below. Real zoom needs a desktop display.

~~~sh
dotnet build backend/src/Oggio.Api -c Release
cd frontend
npm run build
npm run e2e -- edit-answer.spec.ts change-an-answer.spec.ts change-answer.spec.ts household-reflow.spec.ts space-tabs.spec.ts
npm run e2e -- -c e2e/live.config.ts
npm run e2e:zoom -- household-reflow
npm run test:catalog
~~~
