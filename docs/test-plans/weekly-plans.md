# Weekly plans

These checks cover **Regular plans**, **Finish**, **Add a plan**, **Change a plan** and **Remove a plan**. For the effect of address and timing changes on picks, use [Picks adjust](picks-adjust.md).

## Automated checks

From the repository root, run

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~PlanTests|FullyQualifiedName~FamilyDayTests"
cd frontend
npm run build
npm run e2e -- plans-week.spec today-plans.spec plans.spec plans-flow.spec setup.spec plan-editor.spec plan-sheet.spec setup-plans.spec plans-reflow.spec motion.spec
npm run e2e -- --config=e2e/live.config.ts household.spec.ts
npm run test:catalog
```

[PlanTests](../../backend/tests/Oggio.Tests/PlanTests.cs) checks authentication, validation, the returned location, updates, deletion, unknown IDs and the limit. [FamilyDayTests](../../backend/tests/Oggio.Tests/FamilyDayTests.cs) checks the resulting Today and Ahead responses. The [browser flows](../../frontend/e2e/specs/plans-flow.spec.ts) use controlled responses and include keyboard checks and axe checks in both themes.

## How the checks cover the editor

| Criteria | What to check |
|---|---|
| L2-025.1–2, L2-235.1–4 and 6 | [Field checks](../../frontend/e2e/specs/plan-editor.spec.ts) verify the labels, placeholders, household order, single radio choice, full Monday–Sunday menu, chevron, defaults, blank Activity lock and native time fields. The three columns keep the 1.2 to 1 to 1 ratio with controls at least 48 px high. The longest option fits at 320 px. |
| L2-025.3–5 | [API tests](../../backend/tests/Oggio.Tests/PlanTests.cs) submit invalid and boundary values on create and update. The 400 response names the problem and the previous plan survives a rejected update. |
| L2-030.1–4 | [Setup checks](../../frontend/e2e/specs/setup-plans.spec.ts) verify the heading, lead, empty calendar panel, count, action labels, busy state, empty object and Today message. The [live family tests](../../frontend/e2e/live/household.spec.ts) exercise both widths through SQLite, including a rejected time, Back, reload and changes from Plans. |
| L2-233.1–3 and 6–10, L2-235.5 | [Pane checks](../../frontend/e2e/specs/plan-editor.spec.ts) verify the only primary action, current row, labelled section, reset, refusal, Tab order, sticky footer clearance and both directions at 1199 and 1200 px. A keystroke before the next paint must update the selected ID. |
| L2-233.4–5, L2-234.4 | [Setup removal](../../frontend/e2e/specs/setup-plans.spec.ts) checks that Cancel sends nothing and removal sends one DELETE without a confirmation or Undo. The [Plans flow](../../frontend/e2e/specs/plans-flow.spec.ts) checks the confirmation and restores all fields with Undo. |
| L2-234.1–6 | [Sheet checks](../../frontend/e2e/specs/plan-sheet.spec.ts) verify the scrim, Escape, titles, primary width and ordering across 575/576 and 767/768 px. A pending write locks the form. Failure focuses the alert and retains all fields. Closing returns focus to the opener. |
| L2-234.7 | [Motion checks](../../frontend/e2e/specs/motion.spec.ts) compare normal and reduced motion on phone and desktop. The editor has no slide with reduced motion. |

To capture the fictional household again, set `PLAN_EDITOR_REVIEW=1` for the editor, sheet and setup checks. The [320 px sheet](weekly-plans/weekly-edit-320.png) and [saved count](weekly-plans/weekly-saved-390.png) show the narrow layouts. Compare the pane in [light](weekly-plans/weekly-pane-light.png) and [dark](weekly-plans/weekly-pane-dark.png) at 1200 px.

## The week and today's plans

[Layout checks](../../frontend/e2e/specs/plans-week.spec.ts) cover the heading row, the seven day strips, travel shading, clipping and the 30-plan limit (L2-027, L2-232). [Today plan checks](../../frontend/e2e/specs/today-plans.spec.ts) add the **Today** group, removal without a confirmation, **Undo** and a started outing (L2-242). To try it, choose **Add to today’s plans** on a pick, open **Plans**, remove it and choose **Undo**.

## Try it in the app

Start the [local app](../../README.md#local-use). Set up a household for Maya with a child named Leo.

| Requirement | Action | Expected result |
|---|---|---|
| [L2-030](../specs/L2.md#l2-030-plans-during-setup), L2-038 | On **Anything you do every week?**, add Swimming, open it again and choose **Remove this plan** in the sheet or **Remove Swimming** in the pane. Finish without any plans. | The plan disappears immediately. **No regular plans — finish** opens Today. Dismiss the welcome and reload. It stays dismissed. In a second household, keep the plan and check **Finish** reaches the same welcome. |
| L2-025, L2-027 | Open **Plans**, select **Add**, then enter Swimming. Select Leo, Tuesday, 16:00 to 17:00 and Pool. | The editor initially selects Maya and Saturday, 10:00 to 11:00. The button stays disabled until Activity has text. The saved row shows the day, time, title, person and place. |
| L2-025, L2-026 | Open **Change Swimming**, set the end to 15:00, save, then correct it to 17:00 and change the place. | The error is announced and all fields stay editable. After correction, the changed row survives a reload. Additional rows sort Monday to Sunday, then by start time. |
| L2-029 | Follow **See week** after adding or changing a plan. Open Today. | Ahead opens. Today shows **Picks updated around your plans.** Notices close after 4.5 seconds without interaction. |
| L2-028 | Choose **Remove this plan** from the editor. Choose **Keep it**, reopen the confirmation, then choose **Remove plan** and **Undo**. | Keep it returns focus to the editor. Removal frees the slot. Undo restores the saved fields. Repeat the removal without Undo to confirm the empty state returns. |
| L2-031 | Reach 30 plans, then edit or remove one. | Add is disabled at 30 and the explanation is visible. Editing is still possible. Removal restores Add. |

## Small screens and zoom

[plans-reflow.spec.ts](../../frontend/e2e/specs/plans-reflow.spec.ts) opens each state at 320 px wide (640 px tall) and at 640 × 400, which stands in for 200% zoom of a 1280 px window, in Light, Auto-dark and explicit Dark. The four tests at each size and appearance cover 24 combinations.

| State | Must show in full |
|---|---|
| Empty list | Add |
| Creating a plan with a long activity and place | Every field, each person, the weekday menu and Add plan |
| Plan added message | See week, Dismiss |
| Populated list with a long plan | Add, each plan's button |
| Invalid edit | The error, Until, Save changes, Remove this plan |
| Removal confirmation | Remove plan, Keep it |
| Undo | Undo, Dismiss |

The page does not scroll sideways, no text is cut off, actions take focus and show in full, and axe finds no violations.

With a long plan name, the "Plan added" message is tall and covers the list at 320 px until it is dismissed or times out. Its own buttons stay reachable. The test dismisses it before checking the list.

The [browser zoom script](small-screens.md#real-browser-zoom) runs the same checks at 200% using the browser’s zoom setting.
