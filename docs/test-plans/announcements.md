# Announcements

Covers [L2-088](../specs/L2.md#l2-088-forms-and-announcements): loading, errors and results are each announced once.

## Automated

| Area | Check |
| --- | --- |
| Plans, Today, Ahead, search, setup, deletion | [announcements.spec.ts](../../frontend/e2e/specs/announcements.spec.ts) |
| Admin loading, search, upload, invitations | [admin-announcements.spec.ts](../../frontend/e2e/specs/admin-announcements.spec.ts) |

These follow the ARIA rules for live regions. They do not run a screen reader.

## Walkthrough

Use only the keyboard, with NVDA and Chrome on Windows or VoiceOver and Safari on a Mac or iPhone. To slow a request, choose a 3G profile in the browser's Network panel. To fail one, choose Offline.

| Step | Expect to hear, once |
| --- | --- |
| 1. Open Plans on a slow connection | "Loading your plans…" |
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
