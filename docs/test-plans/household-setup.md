# Setting up a household

Begin at `/` in a fresh browser profile. Use sample names and a local database. For [Change an answer](change-an-answer.md), complete setup first.

## Start, leave and resume

Compare the [first visit on a phone](welcome-phone.jpg) and [Maya's return in dark mode](welcome-resume.jpg). Both show the same Charlie Brown Christmas concert and photo as the [Welcome mock](../mocks/pages/welcome/default.html).

| Requirement | Action | Expected result |
|---|---|---|
| L2-001 | Open Welcome on a phone and then at 800 px wide. Check the network log and activate **Find events**. | The wordmark sits above the photo. **Find events** stays at the bottom on the phone and sits beside the details on the wider screen. Only activating it sends `POST /api/household`. At `/setup/about`, focus lands on **First, who's this for?** above the name and four household choices. |
| L2-001, L2-117 | Make the published pick unavailable. Repeat with a valid pick whose cover returns 404. | Welcome shows the local Charlie Brown Christmas photo and concert details together. **Find events** and **Browse public events** remain available. |
| L2-001, L2-072, L2-117 | Open Welcome with no admin override before and after the concert date. Inspect the network log and reload. | **Today's pick** stays on Charlie Brown Christmas at Hugh’s Room Live, Toronto, on Saturday, December 19, 2026, from 2:00 PM to 3:30 PM. Admission reads **From $16.37**. The concert photo loads locally. The pick request omits household cookies. No request to a source runs. |
| L2-117 | In a test environment, publish a different event through [Oggio Admin](../admin.md), then open Welcome again. | The published photo, alt text, title, date, time, venue and cost match the preview. Discarding a different preview leaves the public page unchanged. |
| L2-002, L2-006, L2-008 | Enter Maya, choose **Just me** and reload before saving. Continue, then open `/` again. | Both answers survive reload in that tab. Continue sends one `PUT /api/steps/about` and clears the draft. Welcome quotes the faith question and **Carry on** restores it. An unreachable setup link goes to the saved question. After completion, `/` opens Today. |
| L2-003 | Return to Welcome before finishing, select **Start over**, then repeat with a failing delete request. | A successful restart clears the drafts, creates a new household and leaves the name empty. A failed restart retains the original answers and offers another attempt. |
| L2-007, L2-009 | Use Back from faith after choosing **Just me**, then from About you. On a wide screen, choose a family with a partner and children. Revisit About you and remove the partner. | About you shows both saved answers. Back from About you reaches Welcome. The side panel tracks applicable sections. On smaller screens the progress bar counts applicable questions and stays below 100%. Removing a person clears their answers and updates the remaining questions. |
| L2-010, L2-077 | Break the connection during a save and retry. Repeat when starting a household. | A failed save keeps the answer in place. A failed start opens the recovery screen. **Try again** returns to Welcome. |
| L2-037 | After setup, [retry a failed Today request](see-todays-picks.md). | **Try again** reloads the picks in place and preserves the saved household. |

### Navigate setup

Use [four live household paths](../../frontend/e2e/live/setup-navigation.spec.ts) and the [layout measurements](../../frontend/e2e/specs/setup-layout.spec.ts). The saved examples show [a phone](setup-navigation/children-phone.png), [a tablet](setup-navigation/faith-tablet.png) and [a wide screen in dark mode](setup-navigation/children-dark.png).

| Requirement | Action | Expected result |
| --- | --- | --- |
| L2-009.1–5, L2-225.6, L2-231.6 | Continue through all four household compositions and go back to Welcome. Change who lives at home. | Each heading takes focus at the top. The phone bar reports Question n of m with a value of 100 × n ÷ (m + 1), minimum 6. The following fraction and large panel count agree. The panel marks current and completed steps. Back restores answers and sends no PUT. |
| L2-225.1–3,5,7, L2-226.1–4,6,7 | Scroll every group at 320, 575, 576, 767, 768, 991, 992, 1199, 1200 and 1600 px. Clear a previously saved faith with Skip, then reload. [Hold every write](../../frontend/e2e/specs/setup-saving.spec.ts). | The header and footer stay in place. Back, the progress bar, the count and Privacy share one row, and the wordmark shows from 992 px only. Phone actions stack above the safe area. With a 34 px inset on a 640 px screen, the last button ends at 606 px. From 768 px the buttons sit together, at least 220 px each, and a short question sits in the middle of a tall screen. Children and plans use two panes from 1200 px. Skip saves a null choice. While saving, repeated actions have no effect. |
| L2-225.4, L2-231.1–5,8–9 | [Tab through the groups](../../frontend/e2e/specs/setup-accessibility.spec.ts) with reduced motion. Change choices, close and reopen cards, adjust ages, change chips, correct errors and edit a saved group. | Back comes first and Privacy second. Radios use one tab stop per group. Closed forms leave the tab order. Skip precedes Continue. Cards and the slider do not animate. [Each change is announced once](announcements.md#grouped-setup). |
| L2-226.5, L2-231.7,10 | Run [reflow](../../frontend/e2e/specs/setup-navigation-reflow.spec.ts) and [axe](../../frontend/e2e/specs/setup-axe.spec.ts) with the fictional household. | At 320 px and double zoom, no label is cut off and focused controls stay clear. Controls have 44 × 44 px targets and age buttons measure 44 × 48 px. Text reaches 4.5 to 1 and icons 3 to 1 in both themes. |

On 16 December 2026 the axe suite checked 58 states in each of six combinations of light and dark at 360, 768 and 1280 px. All 348 scans passed. A second run used a 1280 px Chromium window at 200% browser zoom. All 42 reflow cases for text, choices and saved groups passed in light, automatic dark and selected dark appearance. They include first visits, populated answers, validation and connection failures, writes in progress, device location, the child and plan limits, plan forms and retries.

### Correct and retry a group

Use [the seven groups](../../frontend/e2e/specs/setup-recovery.spec.ts), [slow saves](../../frontend/e2e/specs/setup-saving.spec.ts), [zoom and keyboard checks](../../frontend/e2e/specs/setup-text-reflow.spec.ts) and [the SQLite household](../../backend/tests/Oggio.Tests/SetupGroupTests.cs). The examples use fictional people.

| Criteria | Action | Expected result |
|---|---|---|
| L2-224.1–2, .6 | Open each group. Leave About you blank. Type 17 for the partner or 18 for a child. Move focus, collapse that child, then continue. Try Skip on Faith and wait for device location. | [About you](setup-recovery/about-320.png) shows both required messages on Continue and focuses the name. A typed age waits for blur. Continue reopens the first invalid child. Each error is an alert linked to the invalid control. Invalid attempts send no request. |
| L2-010.1, L2-224.5–6 | Send an individual key, an excluded group and a later group to the API. Send invalid objects for all six groups with answers. Compare the stored household before and after each request. | HTTP 400. An off-path request returns “Return to your current question.” Field refusals give the exact messages keyed to the fields. All saved answers stay identical. A valid retry changes only the intended group. |
| L2-010.2, L2-224.3–4 | Reject two answers on a closed child card and one on a sibling. Edit one field at a time. Repeat for About you, Faith, Location and Driving. | Focus goes to “Some answers need another look.” The [affected card opens](setup-recovery/child-1280.png). Other errors remain until their own fields change. The last correction clears the summary. Go Back and inspect the previous group. |
| L2-010.2–3 | Disconnect while saving. Return a plain server detail on retry. Restore the connection and save again. Fail Finish after saving a weekly plan. | [One alert](setup-recovery/offline-320.png) says “Couldn’t save. Please try again.” and “Your answer is still here.” A plain detail is announced as supplied. Retried bodies are identical, the draft clears only on success and the saved plan remains. |
| L2-010.2–4, L2-224.4 | Reject a typed city, correct it and deny a device lookup. Then allow a lookup after a failed save. Separately drop the household refresh after a successful PUT. | Only the current device result appears. The group stays locked until the read completes, keeps the draft on failure and clears it after a successful retry. |
| L2-010.4 | Hold each group response, press Enter twice and submit the form again. Check every input, button and the request log. | The [busy button](setup-recovery/saving-children.png) reads “Saving…” on Continue, or “Finishing…” on Finish. Back, Skip and every field are disabled. One PUT leaves the browser. Rejection unlocks the group. |

### Resume and edit a saved household

Use one browser profile and a fresh tab opened from the address bar for the second visit. The [live checks](../../frontend/e2e/live/resume.spec.ts) use a real local household. [Welcome](../../frontend/e2e/specs/resume.spec.ts), [the action layout](../../frontend/e2e/specs/space-welcome.spec.ts) and [draft recovery](../../frontend/e2e/specs/setup-drafts.spec.ts) use fictional households.

| Criteria | Action | Expected result |
|---|---|---|
| L2-002.1–6 | Open Welcome before saving a name and again as Maya at each of the seven groups. Check 320, 576, 768 and 1280 px. | The line above the pick quotes the next [group heading](../specs/L2.md#l2-002-resume-state). The greeting includes a saved name only. At 576 px the ghost and accent actions appear at the top. At 768 px the primary action beside the pick replaces the full-width sticky actions. Carry on opens the right group. A finished household opens Today. |
| L2-006.1–5, L2-008.1–2,5 | Type Ma, reload, finish About you and choose Catholic. Type Ottawa and reload. Close the tab, reopen Oggio and try a Weekly plans link. | Ma survives the first reload. Each Continue sends one object and clears its draft after success. Ottawa survives only the same-tab reload. The fresh tab and early link lead to Where do you live? Faith still shows Catholic. |
| L2-008.2–4 | Edit a [partner](setup-drafts/partner-320.png), two [children](setup-drafts/children-1280.png) and [travel settings](setup-drafts/driving-320.png). Reload after each change, including halfway through typing an age. | The same text, selected interests, open card, car count and 55 minutes return. No PUT occurs until Continue. Saving the partner in Household clears the superseded partner draft and preserves the other two. |
| L2-007.1–4 | Revisit About you after completion, change the name and continue. Remove a partner, remove either child in a separate case, then switch to a composition without children. | The following group retains its answers. [The saved row](../../backend/tests/Oggio.Tests/SetupGroupTests.cs) retains each remaining person in order, with age and interests. Only the removed people and their drafts disappear. |
| L2-007.5 | Leave Location for Faith during a device lookup, then during a place preview. Deliver each [late response](../../frontend/projects/onboarding/src/lib/wizard/wizard.spec.ts). | Faith stays open. Neither callback changes an answer, changes the typed draft or submits a group. |

### Small screens and zoom

Covers L2-080, L2-085 and L2-086. Each cell passed on 15 December 2026.

| State | 320 × 640 px | 640 × 400 px, the size of a 1280 × 800 window at 200% |
|---|---|---|
| First visit | Light, Auto-dark, Dark | Light, Auto-dark, Dark |
| Return of Maya, and of a 39-character name | Light, Auto-dark, Dark | Light, Auto-dark, Dark |
| Return after **Start over** failed | Light, Auto-dark, Dark | Light, Auto-dark, Dark |
| Household deleted, message open | Light, Auto-dark | Light, Auto-dark |
| Unavailable | Light, Auto-dark, Dark | Light, Auto-dark, Dark |

Auto-dark follows a dark device. Dark is chosen on a light device. Deleting a household also removes the chosen theme, so the device decides after that.

[welcome-reflow.spec.ts](../../frontend/e2e/specs/welcome-reflow.spec.ts) checks each cell. The page does not scroll sideways and no text is cut off. Each action takes focus and then shows in full with nothing over it. Axe finds no violations.

**Real zoom:** on 15 December 2026, all four states were opened in a visible Chromium 160 window 1280 px wide with the browser's zoom set to 200%. The page measured 633 px wide. **Find events**, **Carry on**, **Start over**, **Try again** and **Browse public events** were each fully in view when focused, in light and dark. A script set the zoom and moved the focus. The light screens were then checked by eye from pictures of the window. To repeat it, open each state in a 1280 px window, press Ctrl and + until the browser shows 200%, then press Tab through the page.

The two tables below cover grouped setup and Household edits. The manual zoom notes record the earlier screens. See [About you, partner and children](#about-you-partner-and-children) for the current forms.

#### Name, age and location questions

Run at 320 × 640 and 640 × 400 px in Light, Auto-dark and Dark.

| Question | States |
|---|---|
| Name | Empty, blank answer refused, 39-character name after a failed save from the field and from Continue |
| Partner's and child's age | Empty, out of range on blur, corrected |
| City or postal code | Empty, unsupported place |
| Device location | Waiting, denied, no answer, not found, then found on another try |
| Name, age and location changed from Household | Saved answer |

[setup-text-reflow.spec.ts](../../frontend/e2e/specs/setup-text-reflow.spec.ts) makes the checks above for the field, Back, Continue and **Use my location**. Continue is skipped while it is disabled. Each error must also be in view together with its field. A save that fails from Continue must scroll its message into view. After a location request, focus goes to the field if it failed and to the “Found you near” box if it worked. Someone who has moved on, to the field or to Back, stays there. The test shortens the ten-second wait to one second.

**Real zoom:** on 15 December 2026, the name error, age error, location question and denied location were opened in the same way at the browser's 200% zoom, 633 px wide. The field, its error, Back, **Use my location** and Continue, where enabled, were each fully in view when focused, in light and dark. A script drove the browser. The dark screens were then checked by eye from pictures.

#### Choice and travel questions

Run at 320 × 640 and 640 × 400 px in Light, Auto-dark and Dark.

| Question | States |
|---|---|
| Home and cars | On arrival, chosen, refused by the server |
| Faith | Empty with Continue disabled, chosen, refused, skipped |
| Partner's and child's interests | All sixteen visible on arrival, selected and refused |
| Travel | Driving, longest limit refused, walking at the shortest limit |
| Interests, cars, travel, faith and home changed from Household | Saved answer, and the warning before people are removed |

[setup-choice-reflow.spec.ts](../../frontend/e2e/specs/setup-choice-reflow.spec.ts) checks every choice, the slider, Back, Skip and Continue. Continue is skipped while it is disabled. After a refusal the reason and the focused summary or action must be in view. The travel limit must be in view with the slider.

**Real zoom:** on 15 December 2026, home, all fifteen interests, faith, cars and travel were opened in the same way at the browser's 200% zoom, 633 px wide. Every control was fully in view when focused, in light and dark. A script drove the browser. Home, interests, faith and travel were then checked by eye from pictures in the light theme.

## How the answers look

[setup-answers.spec.ts](../../frontend/e2e/specs/setup-answers.spec.ts) opens 17 states of the first six questions beside their mocks, at 390, 576, 768, 992, 1200 and 1440 px in both themes. It compares everything a family sees in the answers: place, size, colour, type, border and drawing. A difference names the element, so a wrong margin reads as “top 12, not 8”. Run it alone with `npm run e2e -- setup-answers` in `frontend`. After changing a mock on purpose, copy it to the [references](../../frontend/e2e/references/README.md) in the same pull request.

## Group order and older households

Start at **Find events** with each home choice. Compare [a five-group phone journey](setup-groups/solo-320.png) and [a seven-group desktop journey](setup-groups/family-1280.png). To capture them, set `GROUP_REVIEW=1` and run `npm run e2e -- setup-links` in `frontend`.

| Criteria | Check | Expected result |
|---|---|---|
| L2-005.1–4 | [Live setup](../../frontend/e2e/live/household.spec.ts) and [progress and links](../../frontend/e2e/specs/setup-links.spec.ts) | About you goes straight to Faith for one person. A partner or children add their own screens in that order. Faith is 2/5, 3/6 or 4/7. The desktop list has the same groups. |
| L2-005.5, L2-230.1–2 | Inspect every PUT and reopen the household in [SetupGroupTests](../../backend/tests/Oggio.Tests/SetupGroupTests.cs). Check the [client](../../frontend/projects/api/src/lib/family-client.spec.ts) and [Household editor](../../frontend/e2e/live/change-an-answer.spec.ts). | One object per group. The response contains only `next`. The client reads the saved household after the write. Sending `{}` to commitments returns `{"next":null}` and opens Today. |
| L2-005.6, L2-230.4–6 | Load earlier name, partner, sibling, walking and driving answers. Open each old address, an excluded group and an unreached group. Repeat on Welcome and on sign-in. Try writing each retired key. | Earlier answers survive the read. A partial group opens with its known fields. Obsolete addresses lead to the current group or Today. A refused key returns 400 with “Return to your current question.” A [saved Household bookmark](../../frontend/e2e/specs/change-answer.spec.ts) for an applicable group opens its editor and keeps Household selected. |
| L2-230.3,7 | Change a valid name alongside an invalid field. Send an eleventh child, then oversized [declared and streamed bodies](../../backend/tests/Oggio.Tests/BodyLimitTests.cs) and [invalid objects](../../backend/tests/Oggio.Tests/StepShapeTests.cs). | Invalid fields return 400, “Some answers need another look.” and the field keys. Oversized groups return 400. Compare the complete stored answers before and after each refusal. |

## About you, partner and children

Try [About you on desktop](about-you.jpg) and [on a phone](about-you-phone.jpg). Pick each of the four household types in turn. A partner or child now has one form with all sixteen interests visible. A family can leave them empty. Review these fictional examples alongside the [grouped setup mocks](../mocks/README.md#grouped-onboarding).

| Form | 320 px | Wider view |
|---|---|---|
| Partner | [Stacked fields](setup-people/partner-320.png) | [First row at 576 px](setup-people/partner-576.png) |
| Children | [Inline card](setup-people/children-320.png) | [Split view at 1440 px](setup-people/children-1440.png) |

The [screen checks](../../frontend/e2e/specs/setup-people.spec.ts) use both themes, keyboard input and axe. Run them with `PEOPLE_REVIEW=1` to capture the pictures. The [API checks](../../backend/tests/Oggio.Tests/SetupPeopleTests.cs) reopen SQLite through the same browser. The [live journeys](../../frontend/e2e/live/household.spec.ts) cover all four household types. The [shared field tests](../../frontend/projects/oggio/src/app/household/fields/household-fields.spec.ts) also protect changes made from Household.

| Criteria | Exercise and assertion |
|---|---|
| L2-012.1–2, L2-013.1–3,5 | The About you screen checks compare the heading, lead, label, placeholder, autocomplete, legend, order, row sizes and selected state. Try spaces and an empty choice. The errors are announced without a request. Use pointer, Space and arrows, and check the tick. |
| L2-012.3–5, L2-013.2–5 | The API checks trim Maya, reject two names, digits, 41 characters and invalid or missing household choices, and verify the saved choice and next group. Partner and Children keep Continue disabled for a blank name. A refused write preserves the prior answers. |
| L2-014.1–5 | Inspect the stepper names, numeric attributes, 48 px height and initial dash. Set 18 from unset, type 38, and test 18–120 for a partner and 0–17 for a child. Check both limits, refusal copy and no write for an invalid age. Submit blank, nonnumeric and out-of-range values directly. A baby at age zero can continue. |
| L2-015.1–5 | Check the exact sixteen toggle labels, pressed state, live count and no More control. Save none, all sixteen and a previously saved retired label. Remove it and retry with an unknown label. The API rejects it. |
| L2-016.1–3,5–7 | Inspect the summary, open and close a card, add a child and check focus. Remove one without a write, check the first card and the footer names, and compare the inline chevron with the 15 rem XL list, empty prompt and separate editor. |
| L2-016.4,8 | Save ten children in the live journey, reload and check the order and last open card. Verify the disabled add button and cap message. A direct eleventh child returns 400 and leaves all ten unchanged. Reopen a partially answered legacy card and check its siblings. |
| L2-227.1–6 | Compare exact headings, leads, dynamic labels, placeholders and Enter hint. Measure the name width, row break and 24 px gap at phone and larger widths. Each child has only its card heading. Household uses the same fields. |

## Faith, location and travel

| Requirement | Action | Expected result |
|---|---|---|
| L2-017, L2-018, L2-046 | Select Catholic twice, then select it again and continue. After finishing, open **Household → Faith** and skip. | The second activation clears the tile. Skipping removes the stored preference. [Ranking tests](../../backend/tests/Oggio.Tests/FaithTests.cs) cover keyword matches, local worship times, actual plan conflicts and privacy. |
| L2-019–L2-021 | Try Springfield, Montréal and M5V 3L9. Preview device coordinates near Toronto, reload, then continue. Repeat with access denied, an unanswered prompt and a stalled city preview. Go back during a lookup, then type a city during another. | Unsupported text leaves an editable answer. The preview sends only rounded coordinates and a zone. The nearby city appears before saving. Manual entry works during the wait, after denial or after ten seconds without a result. A late reply cannot replace typed text or affect the next question. Revisiting shows **Saved location**. |
| L2-022–L2-024, L2-228 | [Set a travel limit](#cars-time-and-reach), switch modes and save both values. | The limit stays put. The helper and figure update together. |
| L2-030, L2-038 | [Finish with or without weekly plans](weekly-plans.md). | Today welcomes the household once. Reloading clears the notice. |

### Cars, time and reach

Try [a 320 px phone](setup-driving/drive-320.png), [the first width with a figure](setup-driving/drive-768.png) and [walking in dark mode](setup-driving/walk-992.png). [The desktop example](setup-driving/drive-1280.png) shows the default. Run `TRAVEL_REVIEW=1 npm run e2e -- setup-driving` in `frontend` to capture them.

| Criteria | Check | Evidence |
|---|---|---|
| L2-022.1–2 | Compare the heading, lead, legend, three names, icons, hints and ink selection. Below 576 px there are three 56 px rows without hints. From 576 px the cards form one row. Start with one car and 25 minutes. | [Browser checks](../../frontend/e2e/specs/setup-driving.spec.ts) cover seven widths in both themes with axe. [Live setup](../../frontend/e2e/live/household.spec.ts) saves 30 minutes, reloads Weekly plans and goes back to the saved pair. |
| L2-022.3, L2-023.5 | Submit an invalid count or time including 0, 3, 17 and 65 minutes, missing fields, strings and fractions. | [SQLite checks](../../backend/tests/Oggio.Tests/SetupDrivingTests.cs) compare both answers and the rest of the stored family before and after each 400 response. Only the bad field reports “Choose an option.” |
| L2-023.1–4,6–7 | Press Home, then move by five with the arrows from 5 through 60. Check both bounds, the current value and announcement, five tick positions, weight, clear space and the helper. Change to None at 55, then Two or more. | [Keyboard checks](../../frontend/e2e/specs/setup-driving.spec.ts) verify the exact labels, helper and unchanged time. [Household edits](../../frontend/e2e/specs/change-an-answer.spec.ts) use the same fields. An old walker keeps 20 minutes and a 90+ band keeps 120 until the slider moves. |
| L2-228.1–5, L2-024 | At 767 px the figure is absent. From 768 px compare the dashed one-hour ring, central dot, caption and filled radius at every increment. Verify 200 ms motion, immediate changes with reduced motion, the accessible name and hidden drawing. | The [24 reference distances](../../backend/tests/Oggio.Tests/Fixtures/travel-reach.json) cover both modes. The [server test](../../backend/tests/Oggio.Tests/SetupDrivingTests.cs) finds the furthest reachable latitude with `StraightLine.Minutes`. The browser checks each caption against that table and each driving helper against the same number. Both round to whole kilometres with a minimum of 1. |

## Review privacy and delete everything

| Requirement | Action | Expected result |
|---|---|---|
| L2-075.5, L2-192.7 | Delay the first answer from `/api/household` and [open Welcome, Today and a question](../../frontend/e2e/specs/opening.spec.ts). Open an [unsubscribe link](email-preferences/README.md). | Only the wordmark shows until the household arrives. The unsubscribe page shows one wordmark and no **Privacy**. |
| L2-066, L2-072 | Read **Household → Your data** and inspect network requests. | The text explains browser access and the purpose of stored answers. Reading picks sends no family data to publishers. |
| L2-226.8 | During setup, type a name and open **Privacy** at the end of the header row, on a phone and on a wide screen. Cancel. | [The dialog](../mocks/dialogs/privacy/default.html) says who can see the answers, what the cookie does and that only a rough location is kept, above **Delete everything**. Focus returns to **Privacy**. The typed name is still there and nothing was sent. |
| L2-004, L2-070, L2-071 | Cancel a deletion. Retry with a failed request, then complete it on a test household. | The confirmation lists the people affected. A pending deletion disables all actions including Escape. Failure preserves the household. Success removes the row, location, weekly and one-off plans, saved events, sitter dates, cookie and drafts. Welcome displays the confirmation only until reload. |
| L2-247.1–4, .7 | Choose **Save event** on a real Today pick and **Record date** on Plans. Simulate one failed request each. | Each choice is independent. Focus stays on the save action. The date survives a failed write and clears on success. Only the selected ID or date leaves the page. There is no browser list. |
| L2-071.1 | In [HouseholdRecordsTests](../../backend/tests/Oggio.Tests/HouseholdRecordsTests.cs), inspect a migrated row before deletion and reopen the database after it. Force the account detach step to fail once. | Failure rolls back all writes and preserves the cookie. Retry returns 204 and expires the cookie. Only the untouched second household remains. A stale write loses the version check. |
| L2-071.2 | Seed three different `draft.*` keys before confirming deletion in the [live journey](../../frontend/e2e/live/household.spec.ts). | No draft remains. The Welcome receipt disappears on reload. |
| L2-071.3 | Replay the expired cookie against reads, start, step edits, location, both plan types, both record writes and deletion with accounts enabled and disabled. | All return 401. A later request without a cookie can start again. |

The [keyboard and retry checks](../../frontend/e2e/specs/household-records.spec.ts) use fictional entries at 320 px in light mode and 1280 px in dark mode. Set `RECORD_REVIEW=1` to capture the receipts. Compare [Today on a phone](household-records/record-today-320.png), [Today on desktop](household-records/record-today-1280.png), [Plans on a phone](household-records/record-plans-320.png) and [Plans on desktop](household-records/record-plans-1280.png).

For retention, write 51 distinct occurrences and 21 distinct dates, including duplicates at capacity. Only the 50 and 20 newest distinct writes remain. Advance to one tick before and then exactly to home midnight on day 60. The helper omits expired dates and the scheduled sweep removes them. Verify both personal rows are absent without evidence. [L2-247](../specs/L2.md#l2-247-saved-events-and-sitter-dates) still needs complete export, account deletion and restored-backup verification.

## Automated checks

Run `./ci full` at the repository root. The [browser fixtures](../../frontend/e2e/fixtures/app.ts) isolate failure and retry paths. The [HTTP tests](../../backend/tests/Oggio.Tests/HouseholdTests.cs) exercise validation, cookie replay and deletion. [Location tests](../../backend/tests/Oggio.Tests/LocationTests.cs) check rounding, resolution and storage.

After the Release build and Angular build, run the following from `frontend` to test the [complete journeys](../../frontend/e2e/live/household.spec.ts) against the local API and a fresh SQLite database.

```sh
npx playwright test -c e2e/live.config.ts
```
