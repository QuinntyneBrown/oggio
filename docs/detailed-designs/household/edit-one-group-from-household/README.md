# Edit one group from Household

## Overview

Each row opens a prefilled form within Household. The other saved sections stay one press away.

## Description

`Edit` and `HouseholdFields` read the saved values under “Your household › {Section}”. The footer shows “Cancel” and then “Save changes”. Opening another group from “Your other answers” discards an unsaved edit. Save changes is disabled while a field is invalid (L2-224) and shows “Saving…” during a request.

`PUT /api/steps/{key}?returnToHousehold=true` saves the group, the household stores the return destination while another group is still missing, and Household shows “Saved. Tomorrow’s picks will follow your new answer.” Today and Ahead keep today’s picks and use the new answer from tomorrow (L2-065). The [edit answer](../../../design-system/components/edit-answer.html) page of the design system describes the layout: a back link and the section alone as the heading on phones, both in the heading from MD, and the other answers beside the form from LG (L2-229).

Under You, choosing a smaller household shows whose answers the save removes. `HouseholdFields` compares the choice with the saved one (L2-007). A failed or refused save keeps every answer. `Edit` shows the reason above the first field and moves focus to it. A refusal goes once its last field is corrected.

A bookmark such as `/setup/faith?from=household` on a completed household opens `/household/edit/faith`. The same rule applies to all six editable groups. Retired individual keys return to the current setup group or Today. A successful PUT returns only `next`. The subsequent household read restores the saved answers before navigation.

Each saved child’s expanded card links to `/household/edit/children/{n}/name`. The number starts at one. Age and Interests reopen the right card and focus that control. A family with one child can open a new card directly from Add another child.

When a save combines a child removal with a rename or addition, each submitted child carries a `previousIndex`. It identifies the original one-based position, or zero for a new child. This keeps existing interests and weekly plans with their owners. A new child cannot inherit a removed sibling’s plans by taking their place in the list.

Existing links to `/setup/{key}?from=household` remain available. The new links use `/household/edit/{key}`.

| Mock | States |
|---|---|
| Household | [default](../../../mocks/pages/household/default.html) · [saved](../../../mocks/pages/household/saved.html) · [loading](../../../mocks/pages/household/loading.html) · [error](../../../mocks/pages/household/error.html) · [edge](../../../mocks/pages/household/edge.html) |
| Edit answer | [default](../../../mocks/pages/household-edit/default.html) · [about](../../../mocks/pages/household-edit/about.html) · [partner](../../../mocks/pages/household-edit/partner.html) · [child-name](../../../mocks/pages/household-edit/child-name.html) · [faith](../../../mocks/pages/household-edit/faith.html) · [location](../../../mocks/pages/household-edit/location.html) · [driving](../../../mocks/pages/household-edit/driving.html) · [removes](../../../mocks/pages/household-edit/removes.html) · [invalid](../../../mocks/pages/household-edit/invalid.html) · [refused](../../../mocks/pages/household-edit/refused.html) · [loading](../../../mocks/pages/household-edit/loading.html) · [error](../../../mocks/pages/household-edit/error.html) · [saving](../../../mocks/pages/household-edit/saving.html) |

**Implementation** · [Household](../../../../frontend/projects/oggio/src/app/household/household.ts) · [Edit](../../../../frontend/projects/oggio/src/app/household/edit.ts) · [HouseholdFields](../../../../frontend/projects/oggio/src/app/household/fields/household-fields.ts) · [EditGroupHandler](../../../../backend/src/Oggio.Application/Households/EditGroup/EditGroupHandler.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-064`](../../../specs/L2.md#l2-064-household-screen-rows) | `L1-014` | Given the Household tab, when it renders, then it shows the heading "Your household", the subline "Change an answer and tomorrow's picks follow.", and three groups, each under a level-2 heading and a hairline list: |
| [`L2-065`](../../../specs/L2.md#l2-065-edit-from-household) | `L1-014` | Given a row of Household is activated, when its group opens at `/household/edit/{about|partner|children|faith|location|driving}`, then it shows the fields of that group as in setup (L2-012 to L2-023) filled with the saved answers, laid out as in L2-229. |
| [`L2-229`](../../../specs/L2.md#l2-229-editing-one-group-from-household-layout) | `L1-014` | Given a group is opened from Household, when it renders, then it stays in the app shell with Household selected. The heading is "Your household › {Section}", where "Your household" is a link to Household; on phones "Your household" is a back link above the heading and the heading is the section only. Section names are "You", "Partner", "Children", "Faith", "Where you live" and "Getting about". The heading is 32 px, 36 px from MD and 44 px from XL. A screen reader hears "Your household – {Section}" where both parts show. |

<details>
<summary>L2-064: Household screen rows · Partial in the spec baseline</summary>

1. Given the Household tab, when it renders, then it shows the heading "Your household", the subline "Change an answer and tomorrow's picks follow.", and three groups, each under a level-2 heading and a hairline list:
   - People: You (the name); Partner ("Luca, 38 · Live music, Cooking, Cycling", only when there is a partner); Children ("Leo, 8 · Ada, 5", only when there are kids)
   - Place & travel: Where you live (the nearest catalog place); Getting about ("No car", "One car" or "Two or more cars", followed by "· up to {n} min")
   - Faith: Faith (the faith, or "Not shared")
2. Given each row, when rendered, then it is a single control whose accessible name includes the row label and value, with a chevron; from SM the label and the value sit side by side (the label 9 rem wide).
3. From LG, Appearance and Your data sit beside the saved answers. On narrower screens they follow the list.
4. Given the visitor returns from a saved edit (L2-065), when Household renders, then a toast with the tone of success reads "Saved. Tomorrow’s picks will follow your new answer." with an "OK" action, announced politely.
5. Given the old order (You, Partner, Children, Faith, Where you live, Getting about), when Household renders, then it is not used; Faith is the last group.

</details>

<details>
<summary>L2-065: Edit from Household · Partial in the spec baseline</summary>

1. Given a row of Household is activated, when its group opens at `/household/edit/{about|partner|children|faith|location|driving}`, then it shows the fields of that group as in setup (L2-012 to L2-023) filled with the saved answers, laid out as in L2-229.
2. Given the answers are valid and changed, when "Save changes" is activated, then `PUT /api/steps/{key}` is sent (L2-230), the app returns to Household and shows the toast of L2-064 criterion 4.
3. Given "Cancel", the back arrow, the link "Your household" or the browser's Back is used, when the edit is open, then Household shows with nothing saved and no confirmation is asked.
4. Given `home` changes in `about` from "Just me" to include a partner or kids, when "Save changes" is activated, then `about` is saved and the group that is now missing (`partner`, then `children`) opens in the same edit form with "Save changes" until none is missing, and then Household shows. Given `home` changes to exclude a partner or kids, then their answers are deleted (L2-007).
5. Given any answer is changed, when Today is next requested, then the ranking uses the new answer, from tomorrow's picks (today's stay).
6. Given the Faith edit, when the selected tile is pressed again so none is selected and "Save changes" is activated, then the saved faith is removed (L2-018 criterion 3). "Save changes" is enabled with none selected, and the edit has no "Skip this question".
7. Given the Where you live edit, when it renders, then the field shows the placeholder "Saved location" rather than the original text and "Save changes" is enabled (L2-021 criterion 2).
8. Given a finished household, when the edit opens, then the section name replaces setup progress (no progress bar, no aside).

</details>

<details>
<summary>L2-229: Editing one group from Household, layout · Gap in the spec baseline</summary>

1. Given a group is opened from Household, when it renders, then it stays in the app shell with Household selected. The heading is "Your household › {Section}", where "Your household" is a link to Household; on phones "Your household" is a back link above the heading and the heading is the section only. Section names are "You", "Partner", "Children", "Faith", "Where you live" and "Getting about". The heading is 32 px, 36 px from MD and 44 px from XL. A screen reader hears "Your household – {Section}" where both parts show.
2. Given MD or wider, when it renders, then a circular back button sits before the heading and the lead sits under it, aligned with the heading's text. The lead is 15 px on phones and 18 px from MD, and at most 36 rem wide.
3. Given the edit form, when it renders, then it shows the same fields as setup (L2-012 to L2-023), with the same checks, and the footer shows "Cancel" (secondary) and after it "Save changes" (disabled while the answers are invalid, L2-224), sticky at the bottom of the main area and above the bottom tabs on phones. On phones the two share a row and "Save changes" takes the width that "Cancel" leaves. From MD both are at least 13.75 rem wide and end where the content of the page ends.
4. Given LG or wider, when the page renders, then the form takes 8 of the 12 columns and "Your other answers" the other 4, level with its top; below LG it follows the form. It lists every other applicable section, in the order of criterion 1, with its summary (L2-064's values; "Add your name", "Not shared" and "Not set" when empty) and a chevron, and a note: "Changes apply from tomorrow’s picks. Today’s stay as they are." A summary stays on one line at every width and ends in an ellipsis when it does not fit; the accessible name of its row has all of it.
5. Given a row of "Your other answers", when it is activated, then the unsaved edit is discarded and that section opens.
6. Given the household has no partner or no children, when the page renders, then those sections are absent from "Your other answers" and from Household.
7. Given a child's name is edited alone, when the page renders, then the heading is "{name}’s name", the lead "What we call {name} in picks and reminders. Nothing else about {name} changes.", the form is one field "First name" ("Add a name so we know what to call them." when blank), the button reads "Save", and the side list is titled "{name}’s other answers" with "Age", "Interests", "Other children" (or "Add another child" when there is one) and "Who’s at home". The expanded card of a saved child links to `/household/edit/children/{n}/name` as "Edit {name}’s name", on the row of "Remove {name}".
8. Given a partner or children have saved answers, when "Who’s at home?" is changed so that they leave, then a notice under the choices reads "Saving removes the saved answers for {who}. We’ll keep their weekly plans under Everyone.", where {who} is "your partner", "your children" or "your partner and children", and it is announced politely. It goes when the choice brings them back. Nothing is removed before the answer is saved.
9. Given a save fails or is refused, when the reply arrives, then the form keeps every answer and the message of L2-010 criterion 3 or L2-224 criterion 3 sits above its first field, 20 px from it, and takes focus.

</details>

## Diagrams

### System context

The visitor answers related questions together.

![System context — Edit one group from Household](diagrams/c4-context.png)

### Containers

One request saves one group; the database row changes only when the whole group is valid.

![Containers — Edit one group from Household](diagrams/c4-container.png)

### Components

`Edit` owns the heading, shortcuts and footer. `HouseholdFields` manages the current form, including validation and device location.

![Components — Edit one group from Household](diagrams/c4-component.png)

### Class structure

Household shows saved answers and the confirmation. `Edit` owns one edit.

![Class structure — Edit one group from Household](diagrams/class-structure.png)

### Behaviour — Save one group

Saving returns to Household with the confirmation; Cancel returns without saving.

![Behaviour — Save one group — Edit one group from Household](diagrams/sequence-save-one-group.png)
