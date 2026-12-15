# Weekly plans

These checks cover **Regular plans**, **Finish**, **Add a plan**, **Change a plan** and **Remove a plan**. For the effect of address and timing changes on picks, use [Picks adjust](picks-adjust.md).

## Automated checks

From the repository root, run

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~PlanTests|FullyQualifiedName~FamilyDayTests"
cd frontend
npm run build
npm run e2e -- plans.spec plans-flow.spec setup.spec
```

[PlanTests](../../backend/tests/Oggio.Tests/PlanTests.cs) checks authentication, validation, the returned location, updates, deletion, unknown IDs and the limit. [FamilyDayTests](../../backend/tests/Oggio.Tests/FamilyDayTests.cs) checks the resulting Today and Ahead responses. The [browser flows](../../frontend/e2e/specs/plans-flow.spec.ts) use controlled responses and include keyboard checks and axe checks in both themes.

## Try it in the app

Start the [local app](../../README.md#local-use). Set up a household for Maya with a child named Leo.

| Requirement | Action | Expected result |
|---|---|---|
| [L2-030](../specs/L2.md#l2-030-plans-during-setup), L2-038 | On **Anything you do every week?**, add a plan, open it again and choose **Remove this plan**. Finish without any plans. | The plan disappears immediately. **No regular plans — finish** opens Today. Dismiss the welcome and reload. It stays dismissed. In a second household, keep the plan and check **Finish** reaches the same welcome. |
| L2-025, L2-027 | Open **Plans**, select **Add**, then enter Swimming. Select Leo, Tuesday, 16:00 to 17:00 and Pool. | The editor initially selects Maya and Saturday, 10:00 to 11:00. The button stays disabled until the title has text. The saved row shows the day, time, title, person and place. |
| L2-025, L2-026 | Open **Change Swimming**, set the end to 15:00, save, then correct it to 17:00 and change the place. | The error is announced and all fields stay editable. After correction, the changed row survives a reload. Additional rows sort Monday to Sunday, then by start time. |
| L2-029 | Follow **See week** after adding or changing a plan. Open Today. | Ahead opens. Today shows **Picks updated around your plans.** Notices close after 4.5 seconds without interaction. |
| L2-028 | Choose **Remove this plan** from the editor. Choose **Keep it**, reopen the confirmation, then choose **Remove plan** and **Undo**. | Keep it returns focus to the editor. Removal frees the slot. Undo restores the saved fields. Repeat the removal without Undo to confirm the empty state returns. |
| L2-031 | Reach 30 plans, then edit or remove one. | Add is disabled at 30 and the explanation is visible. Editing is still possible. Removal restores Add. |

## Small screens and zoom

[plans-reflow.spec.ts](../../frontend/e2e/specs/plans-reflow.spec.ts) opens each state at 320 px wide (640 px tall) and at 640 × 400, which stands in for 200% zoom of a 1280 px window, in Light, Auto-dark and explicit Dark. That is 12 cells (2 sizes × 3 appearances × 2 tests), and all pass.

| State | Must show in full |
|---|---|
| Empty list | Add |
| Creating a plan with a 60-character name and an 80-character place | Every field, each person and weekday, Add plan |
| Plan added message | See week, Dismiss |
| Populated list with a long plan | Add, each plan's button |
| Invalid edit | The error, Until, Save changes, Remove this plan |
| Removal confirmation | Remove plan, Keep it |
| Undo | Undo, Dismiss |

The page does not scroll sideways, no text is cut off, actions take focus and show in full, and axe finds no violations. No layout change was needed.

**Note:** with a long plan name, the "Plan added" message is tall and covers the list at 320 px until it is dismissed or times out. Its own buttons stay reachable. The test dismisses it before checking the list.

**Not done:** real browser zoom has not been checked by hand for these states. Open each in a 1280 px window at 200% zoom and press Tab through it before treating this as confirmed.
