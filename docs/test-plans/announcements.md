# Announcements

Covers [L2-088](../specs/L2.md#l2-088-forms-and-announcements): loading, errors and results are each announced once.

## Automated

| Area | Check |
| --- | --- |
| Plans, Today, Ahead, search, setup, deletion | [announcements.spec.ts](../../frontend/e2e/specs/announcements.spec.ts) |
| Admin loading, search, upload, invitations | [admin-announcements.spec.ts](../../frontend/e2e/specs/admin-announcements.spec.ts) |

These follow the ARIA rules for live regions. They do not run a screen reader.

## Grouped setup

On 16 December 2026 a keyboard walkthrough used Chrome 158.0.8127.109, NVDA 2026.3.2 and fictional answers on an isolated Windows desktop. NVDA object review checked the names, roles and states of the controls that received focus. Windows UI Automation recorded changes to live regions in the browser. The event counts below measure delivery to the accessibility interface. The test used silent speech output.

| Action | Observed result |
| --- | --- |
| Use Back, then Tab through About you, Faith and Driving. Use arrows and Space. | NVDA identified the selected radio, the Skip and Continue buttons and the travel slider. |
| Change Luca’s age from 38 to 39, choose Animals, then clear it. | One polite event for 39, one for “1 interest picked for Luca” and one for “Pick any”. An invalid age produced one assertive message. |
| Close Leo’s card, tab, reopen it and increase his age from 8 to 9. Add a second child. | Review reported collapsed and expanded. The closed card led straight to Add another child. One polite event included Leo and 9. The note updated with each edit to the new name. |
| Submit a name and a household choice rejected by the test API. | One “Saving…” event, one summary and one alert for each of the two messages. The name field exposed its invalid state and the linked explanation. |
| Enter Swimming and Dance in the wide setup pane. | One polite event for “1 plan saved”, then one for “2 plans saved”. Activity regained focus after each save. |

Repeat with [the keyboard scenarios](../../frontend/e2e/specs/setup-accessibility.spec.ts). The tests also check both directions of the age control, an untouched plan count, removing a child, reduced motion and editing one saved group.

## Walkthrough

Use only the keyboard, with NVDA and Chrome on Windows or VoiceOver and Safari on a Mac or iPhone. To slow a request, choose a 3G profile in the browser's Network panel. To fail one, choose Offline.

| Step | Expect to hear, once |
| --- | --- |
| 1. Open Plans on a slow connection | "Loading your plans…". If they do not load: "We couldn’t load your plans. They’re safe, and picks still work around them. Try again in a moment." |
| 2. Change a plan and save | "Please wait…", then "Plan changed. Picks now work around …" |
| 3. Go offline and save a plan | "Couldn't update your plans. Please try again." |
| 4. Go online, remove the plan, then press Undo | "… removed. Picks can use that time again.", then "Plan added. …" |
| 5. Open Ahead offline, then press Try again while still offline | "We couldn't load the forecast.", both times |
| 6. Open Find outings and type a word | Only the final count, after you stop typing |
| 7. In setup, choose a household and continue past a blank first name | “Add your first name so we know what to call you.” Focus returns to the field with that description. |
| 7a. Delay a partner save, press Continue twice and disconnect | One “Saving…” followed by one alert, “Couldn’t save. Please try again. Your answer is still here.” |
| 7b. Have the server reject two fields on a closed child card | “Some answers need another look.” receives focus. The affected child opens and each invalid field has its own description. Correct one field and verify that the other stays marked. |
| 8. In Admin, open Events and search | "Loading events", then "… events found" |
| 9. In Admin, upload a photo | "Please wait…", then "1 image added." |

## Results

| Date | Screen reader and browser | Result |
| --- | --- | --- |
| | | Not run yet |
