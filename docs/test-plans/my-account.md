# My Account and Google profile details

The [account page](../detailed-designs/account/view-my-account/README.md) and [route guard](../detailed-designs/account/navigate-to-my-account/README.md) trace to [optional family accounts](../specs/L1.md#l1-028-optional-family-accounts) and [app navigation](../specs/L1.md#l1-017-app-shell-and-navigation). Use fictional names, pictures and signed identities from [AccountSite](../../backend/tests/Oggio.Tests/AccountSite.cs). The [mock](../mocks/pages/account/default.html) also shows future notification, device and data sections. The running page has the header, Sign-in and Sign out.

## Running the checks

Run the API cases from the repository root with `dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~AccountDetailsTests|FullyQualifiedName~AccountSignInTests|FullyQualifiedName~AccountSessionTests|FullyQualifiedName~StaticTests"`. Run `node --test tools/csp.test.mjs` to check the image policy.

From `frontend`, run `npm test` for the [account client](../../frontend/projects/api/src/lib/accounts-client.spec.ts) and [household client](../../frontend/projects/api/src/lib/family-client.spec.ts). Cover late 200 and 401 responses after a session change, including a household read that finishes after a new household has loaded. Against the family build run `npm run e2e -- account.spec.ts account-entry.spec.ts account-session.spec.ts account-reflow.spec.ts welcome-sign-in.spec.ts navigation.spec.ts rephrase.spec.ts`. The browser checks intercept Google image and account links locally.

With the Release API and family app built, run `npx playwright test -c e2e/live.config.ts family-profile` from `frontend`. The [live cases](../../frontend/e2e/live/family-profile.spec.ts) use the [family test host](../../frontend/e2e/live/FamilyBrowser.cs) on port 4786 and the [fictional Google provider](../../frontend/e2e/fixtures/family-sign-in.ts). Exercise three session changes.

1. Follow a protected link in a separate browser. Revoke its session with another client, leaving the cookies in place. Dispatch persisted page events to exercise the browser’s restoration path. Check the redirect, callback, returned profile, 401 and surviving household.
2. Open My Account in two windows that share a session. Sign out in the second. It goes to Welcome. The first clears the name and photo and returns to sign-in without user navigation or a second trip to Google. The account request returns 401 while the household remains accessible.
3. Leave a sign-up page open in a second window. Complete Google sign-up in the first, then sign up as a different person in the second without signing out first. Both windows must show the second email. The original page must drop the previous member’s name and email.

## Google sign-in details

The fictional profile shows the [initial at 320 px in light mode](my-account/initial-320.png) and the [photo at 1280 px in dark mode](my-account/photo-1280.png).

Compare the [Google row](../design-system/components/settings-section.html) with the [page tests](../../frontend/e2e/specs/account.spec.ts), [profile API tests](../../backend/tests/Oggio.Tests/AccountDetailsTests.cs) and [restored tabs](../../frontend/e2e/specs/account-session.spec.ts).

| Criteria | Case | Expected result |
|---|---|---|
| L2-170.1 | Open a current-year and a previous-year account. | The round four-colour G sits beside “Google”. The line below reads “{email} · since June 2” or includes the previous year. |
| L2-170.2 | Compare 575 and 576 px. Press Enter on “Manage on Google”. | The link stacks below the text at 575 px and sits inline at 576 px. It has an arrow and the accessible suffix “(opens in a new tab)”. The new tab opens `https://myaccount.google.com` with no opener or referrer. |
| L2-170.3 | Read the note under the Google row. | “Oggio has no password of its own. Your name and photo come from Google — change them there.” |
| L2-170.4 | Run `AChangedNameAndPhotoReplaceThePreviousProfile` and restore a tab with changed details. | The next verified sign-in replaces the name and photo. Both avatars reflect the refreshed profile. |
| L2-170.5 | Inspect the main controls and tab order. | No control edits the name, email, photo or password or offers another provider. Sign out still works on a failed profile read. |
| L2-170.6 | Inspect the Google tile and the accessible row text. | The G is decorative. The visible text names Google. |

The page also uses the email text before “@” when the Google name is blank. [Reflow checks](../../frontend/e2e/specs/account-reflow.spec.ts) exercise long names and email addresses in both themes. Check successful sign-out, retry after a failure, and Back after sign-out in the page cases. In the session cases the guard, page and shell share a failed read. Retrying explicitly or navigating from Plans to another app page makes one fresh request.

## Opening and restoring My Account

Use the [page](../../frontend/e2e/specs/account.spec.ts), [shell](../../frontend/e2e/specs/account-entry.spec.ts), [signed-in redirects](../../frontend/e2e/specs/welcome-sign-in.spec.ts), [session changes](../../frontend/e2e/specs/account-session.spec.ts) and [live return](../../frontend/e2e/live/family-profile.spec.ts) checks.

| Criteria | Case | Expected result |
|---|---|---|
| L2-175.1 | Open an account link without a hint. Repeat with an ended session. | Without a hint there is no profile request. A stale hint allows one 401. Both go to `/sign-in?return=%2Faccount` without a profile or an explanation. |
| L2-175.2 | Open My Account and both sign-in routes before and after setup. | My Account opens in either case. The sign-in routes go to the unfinished question or Today. |
| L2-175.3 | Follow a protected link through Google. | The browser lands on `/account` with focus on the name heading, including before setup is complete. |
| L2-175.4 | Restore a hidden or cached page. In a second window, sign out or replace the session through Google or a pending sign-up choice. | Old details disappear. A replacement shows only the new profile. A missing hint skips the read. Late responses cannot replace or clear the current profile or household. A 401 redirects once with no loop, leaving the household available and the other session intact. |
| L2-175.5 | Open `/account/` and `/account/anything`. | Both resolve to `/account`. |
| L2-175.6 | Open `/unknown` in the [navigation cases](../../frontend/e2e/specs/navigation.spec.ts). | The existing route fallback opens Today for a finished household. |

The [session checks](../../frontend/e2e/specs/account-session.spec.ts) also cover overlapping requests.

- Complete a Google return or accept the pending choice in another window. Verify the open account refreshes once, drops the old email and leaves the pending choice undisturbed until acceptance.
- Delay a household read, restore a different household, then allow the earlier reply through. Confirm the new household name remains in the shell and on Household. Repeat with sign-out elsewhere during the first Plans read. The [household client checks](../../frontend/projects/api/src/lib/family-client.spec.ts) also cover late replies to open and save.
- Switch tabs while a sign-out is pending and return a 503. Only the current profile should reappear with a retry message. If a concurrent profile read returned 401, check that the browser goes to sign-in once.

## Signing out of this browser

Compare the [focused busy button at 1280 px](my-account/busy-1280.png), [inline failure at 320 px](my-account/failed-320.png) and [Welcome message at 320 px](my-account/signed-out-320.png).

The [sign-out design](../detailed-designs/account/sign-out/README.md) and [profile recovery design](../detailed-designs/account/view-my-account/README.md#behaviour--a-failed-load-and-its-recovery) trace to [optional family accounts](../specs/L1.md#l1-028-optional-family-accounts). The checks use two independent sessions for one fictional family and another family as a control.

- From the repository root, run `dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~AccountSignOutTests|FullyQualifiedName~AccountSessionTests|FullyQualifiedName~AccountDetailsTests|FullyQualifiedName~PushSubscriptionsAreAnAdditiveSqlServerMigration|FullyQualifiedName~OnlyTheApiCanMaintainBrowserPushSubscriptions"` for the [sign-out API](../../backend/tests/Oggio.Tests/AccountSignOutTests.cs), [sessions and audit](../../backend/tests/Oggio.Tests/AccountSessionTests.cs) and [private profile responses](../../backend/tests/Oggio.Tests/AccountDetailsTests.cs).
- From `frontend`, run `npm test` for the [client](../../frontend/projects/api/src/lib/accounts-client.spec.ts). Against the family build run `npm run e2e -- sign-out.spec.ts account.spec.ts account-session.spec.ts account-entry.spec.ts` for the [button and storage](../../frontend/e2e/specs/sign-out.spec.ts), [account page](../../frontend/e2e/specs/account.spec.ts), [session changes](../../frontend/e2e/specs/account-session.spec.ts) and [shell](../../frontend/e2e/specs/account-entry.spec.ts).
- With the Release API and family app built, run `npx playwright test -c e2e/live.config.ts family-sign-out` from `frontend`. The [live case](../../frontend/e2e/live/family-sign-out.spec.ts) uses the family test host on port 4786. Fail only the profile request. Sign out by keyboard from the error view and check the real server’s response, browser storage, copied cookie, second session, household and Back navigation.

| Criteria | Case | Expected result |
|---|---|---|
| L2-171.1 | Compare the [ready section](../mocks/pages/account/default.html) at 575 and 576 px. | “Sign out” is an `h2` above “Your household stays saved. Sign back in with Google any time.” The secondary button has a log-out icon. It fills the section below 576 px and uses its natural width from 576 px. |
| L2-171.2 | Hold the request, activate with Enter or Space, repeat, then tab to Manage on Google and back. | One POST. The focused button shows the spinner and “Signing out…”, exposes busy and disabled states and ignores repeated activation. Other page actions remain reachable. A shell link waits for the result. Check that reduced motion replaces the spinner with static dots. |
| L2-171.3 | Answer 204 or simulate an already-ended 401. Dismiss, wait six seconds or reload in separate runs. | Welcome shows “You’re signed out. Your household is saved for next time.” once. The avatar disappears. No later visit repeats the message. |
| L2-171.4 | Fail the call or hold it past ten seconds. | At 9,999 ms the action is still busy. The browser check observes the timeout at 10,024 ms, and the client test checks the ten-second limit. On timeout or failure one alert reads “Couldn’t sign you out. Please try again.” The profile stays and the button is ready. If the session changed while waiting, only the current profile can return. |
| L2-171.5 | Press Back after signing out. | The guard opens `/sign-in?return=%2Faccount` without exposing a cached name, email or photo. |
| L2-171.6 | Compare the live household and `__Host-oggio` before and after sign-out. Also try a browser with its own separate household. | The cookie and answers survive. Welcome can resume the saved setup question. A separate anonymous household reopens on its own browser. |
| L2-171.7 | Sign out with a second browser still signed in to the same account. | The signed-out session’s copied cookie gets 401. The second browser still reads its profile and household. |
| L2-171.8 | Run the [shared-device cases](#shared-device-subscriptions). | Only this session’s subscriptions are removed before revocation. Cleanup failure cannot keep a session active. |

## Session revocation and browser storage

| Criteria | Case | Expected result |
|---|---|---|
| L2-172.1 | `OnlyAnEmptySameOriginPostCanSignOut` and `SignOutAndSignInStartArePostsFromTheAppsOwnPages` | The button sends an empty POST. GET cannot sign out. A foreign Origin or cross-site Sec-Fetch-Site returns 403. An unexpected body returns 413. The session and its subscriptions survive rejected requests. |
| L2-172.2 | `SigningOutEndsTheSessionAtOnceAndClearsTheCookie` and `SigningOutWhenRenewalIsDueOnlyClearsTheAccountCookies` | The session hash is marked ended. The copied cookie fails immediately. The response expires the session and hint with their original attributes and Max-Age zero, even if renewal was due. |
| L2-172.3 | Repeat the POST with a missing, unknown, expired or already revoked cookie. | The result remains 204 with an expired session cookie. No other session changes. |
| L2-172.4 | Seed [account data](../../frontend/projects/api/src/lib/account-storage.ts), an account draft, household data, a plan draft and unrelated keys in mixed caches and session storage. | Both success paths clear the in-memory profile, its cached photo, account drafts and cached account and auth responses. The household, plan draft, `/api/accounting` and another origin’s `/api/account` remain. Block access to storage and verify that a completed sign-out still opens Welcome. |
| L2-172.5 | `EveryAccountAnswerIsNeverStored`, plus the live sign-out response | Responses on `/api/account` and `/api/auth/*` include `Cache-Control: no-store`. |
| L2-172.6 | `SignOutsAndStoppedSignInsAreLoggedWithoutNamingAnyone` | Check the timestamp, result and session hash salted at process start. With no session the value is “none”. No raw cookie, stored session hash, Google identifier, name or email appears. |
| L2-172.7 | `TheThirtyFirstSignOutInAMinuteIsRefused` | Thirty requests from one client IP in a minute succeed. The next gets 429 and Retry-After. |

### Shared-device subscriptions

Use the [API fixture](../../backend/tests/Oggio.Tests/AccountSignOutTests.cs) with isolated SQLite data and fictional endpoints.

- `SignOutDeletesThisBrowsersSubscriptionsBeforeRevokingOnlyItsSession` seeds two subscriptions on a shared browser, one on the same family’s phone and one on a different account. A database trigger checks removal before the session is marked ended. Only the phone and unrelated family retain their subscriptions.
- `FailedPushCleanupStillRevokesAndAnOldCookieCanOnlyRetryCleanup` blocks deletion. The session must still end. A stale row cannot be used for delivery. Remove the fault and repeat with the copied cookie to verify cleanup without restoring access.
- `FailedRevocationKeepsTheSessionAndRollsBackCleanup` blocks the session update. A 500 must leave the session usable, the cookie intact and its subscription present. `ReplacedExpiredAndDeletedSessionsLoseTheirSubscriptions` checks the other paths that end a session.
- `RefreshMovesTheEndpointWithoutLettingTheOldSessionRemoveIt` moves a shared endpoint and its refreshed key to the new session. Signing out with the old cookie must leave the new owner’s subscription intact.
- `OnlyCurrentSessionsCanStoreOrUsePushSubscriptions` rejects unknown and expired sessions and limits subscription reads to active sessions. `HouseholdDeletionForgetsOnlyThatHouseholdsSubscriptions` checks that removing one household leaves another’s subscriptions intact.
- `AnAccountsEleventhEndpointRetiresItsOldest` checks the ten-endpoint cap. `MalformedSubscriptionsNeverReachStorage` rejects invalid endpoint and key inputs.

Check the [additive migration](../../backend/tests/Oggio.Tests/MigrationTests.cs) with `PushSubscriptionsAreAnAdditiveSqlServerMigration`. The [permissions check](../../backend/tests/Oggio.Tests/OperationsChecksTests.cs) `OnlyTheApiCanMaintainBrowserPushSubscriptions` verifies API access and no grants for the discovery job.

Browser permission, registration and delivery remain planned. When B12 connects real push, repeat the shared-browser case with [notifications enabled](../specs/L2.md#l2-185-notifications-on-this-device) on two devices. Verify the shared browser stops receiving picks after sign-out and the independent phone remains eligible. Check a second family using the shared browser cannot receive the original family’s picks.

## Loading and retrying a profile

At 320 px compare [loading on retry](my-account/loading-320.png) with the [two choices after a failed read](my-account/read-failed-320.png).

A [direct visit](../../frontend/e2e/specs/sign-out.spec.ts) waits for the guard before rendering account controls (L2-175). Hold the first response for more than 200 ms. Only the generic “Loading…” indicator appears. A 200 opens the profile. A 401 goes to sign-in without a household read. The following checks exercise the mounted page with the [account cases](../../frontend/e2e/specs/account.spec.ts) and [sign-out cases](../../frontend/e2e/specs/sign-out.spec.ts).

| Criteria | Case | Expected result |
|---|---|---|
| L2-177.1 | Hold a retry on the [loading page](../mocks/pages/account/loading.html). Compare section positions before and after release. | The header reserves the circle and two lines. The Google row reserves two more lines. The headings and Sign out remain available. The hidden status reads “Loading your account…”. Sections do not jump. |
| L2-177.2 | Observe a fast retry on every animation frame. For the slow case, check at 190 ms and again at 225 ms. | No skeleton flashes on the fast read. During the delayed read the circle and lines are hidden at 190 ms and visible at 225 ms. |
| L2-177.3 | Return a non-401 failure. | The `h1` stays “My account”. One alert says “Couldn’t load your account.” and “Nothing has changed. Try again, or sign out if that’s what you came to do.” It offers Try again and Sign out. |
| L2-177.4 | Activate Try again by keyboard and release the delayed response. | One fresh read follows the failed one. The placeholders give way to the current profile. |
| L2-177.5 | Run `AFailedProfileReadDoesNotPreventSignOut` and the live sign-out case from the [error view](../mocks/pages/account/error.html). | Sign out still sends one empty POST, clears account data and returns to Welcome. |
| L2-177.6 | Abort the profile request as offline, then reconnect. | The same alert appears without a cached profile. Try again can recover. |

## Private account response

Run the [profile cases](../../backend/tests/Oggio.Tests/AccountDetailsTests.cs) with the [session cases](../../backend/tests/Oggio.Tests/AccountSessionTests.cs). The live check also asserts the exact response and browser title.

| Criteria | Case | Expected result |
|---|---|---|
| L2-176.1 | `OnlyTheSessionChoosesWhichProfileIsReturned` | Only `name`, `email`, nullable `pictureUrl` and ISO-8601 `createdAt` are returned. No account or Google identifier, token, session value or placeholder appears. |
| L2-176.2 | `EverySignedOutResponseIsPrivateAndSetsNoCookie` | A missing or invalid session gets 401 ProblemDetails with no Set-Cookie. |
| L2-176.3 | `OnlyTheSessionChoosesWhichProfileIsReturned` | Submit the other owner’s ID in a query and body. Each session still gets its own profile. An ID in the path returns 404. |
| L2-176.4 | Repeat the successful and rejected reads. Run `EvenAThrottledAccountResponseVariesByCookie` and `VaryByCookiePreservesOtherResponseSelectors`. | The 200, 401 and 429 responses all carry `Cache-Control: no-store` and `Vary: Cookie`. The existing `Origin` selector survives on a 401. |
| L2-176.5 | `AccountTracesContainOnlyTheRequestDetails` and the restored-tab and live cases | Request traces contain route, status and duration without the profile. The page URL and title contain no profile details. |
| L2-176.6 | `TwoHundredWarmAccountReadsMeetTheServerBudget` | The 190th sorted server duration among 200 successful reads is at most 50 ms. |

When [export](../specs/L2.md#l2-213-requesting-the-export-and-its-job) ships in [#332](https://github.com/QuinntyneBrown/oggio/issues/332), update the two exact response checks together. The only permitted extension is `export` containing `status` and `requestedAt` in this same read.

After the Release API tests, set `OGGIO_PERF=1` in the test process environment and run `dotnet test backend/tests/Oggio.Tests/Oggio.Tests.csproj -c Release --no-build --no-restore --nologo --filter 'FullyQualifiedName~TwoHundredWarmAccountReadsMeetTheServerBudget' --logger 'console;verbosity=detailed'`. After 30 warm-up requests, the test collects 200 ASP.NET Core server activity durations for authenticated reads. The fixture advances its clock between batches to respect the rate limit. Elapsed time comes from each server activity. The test reports the nearest-rank p95 and maximum. Without the environment setting it reports timings without enforcing the limit.

The local Release run against migrated SQLite measured **12.04 ms p95** and **41.75 ms maximum** for the 200 authenticated reads with the limit enabled. These durations cover local server processing only.

## Photo privacy and fallback

Compare the [initial](../mocks/pages/account/default.html) and [photo](../mocks/pages/account/with-photo.html) with the [account avatar](../design-system/components/account-avatar.html). Use the [Google checks](../../backend/tests/Oggio.Tests/AccountSignInTests.cs), [profile API checks](../../backend/tests/Oggio.Tests/AccountDetailsTests.cs), [page](../../frontend/e2e/specs/account.spec.ts) and [shell](../../frontend/e2e/specs/account-entry.spec.ts).

| Criteria | Case | Expected result |
|---|---|---|
| L2-181.1 | `OnlyAGoogleHostedPictureAddressIsKept` and `AChangedNameAndPhotoReplaceThePreviousProfile` | A valid HTTPS Google image address of 512 characters is accepted. Reject a 513-character address, malformed URLs, embedded credentials, nonstandard ports and lookalike hosts. An invalid replacement clears the old address. Invalid older rows also yield a null address. |
| L2-181.2 | Inspect both avatars, intercept the request and measure the image. | The circular crop uses 34 or 36 px in the shell and 72 px in the header. The image has explicit dimensions, empty alt text, asynchronous decoding and no referrer. |
| L2-181.3 | Omit the photo, break it and release a response after 3,001 ms. | Both avatars keep their uppercase initial. The space remains reserved. Compare the accent fill and letter with the component example. |
| L2-181.4 | Run the [policy checks](../../tools/csp.test.mjs) and [served-page checks](../../backend/tests/Oggio.Tests/StaticTests.cs). | The image sources are self, data and `https://*.googleusercontent.com`. No Google script source is added. |
| L2-181.5 | Use the session, live, trace and [rephrasing checks](../../frontend/e2e/specs/rephrase.spec.ts). Inspect the profile’s consumers. | Only the signed-in shell and account header use the image. Navigation, logs, telemetry, prompts and emails must exclude it. |
| L2-181.6 | Sign in with a changed picture, then an oversized one. Inspect the page controls. | The old address is replaced, then cleared. No upload or cropping control appears. |
| L2-181.7 | `RegisteringOneChoiceRetiresOnlyOtherChoicesForThatSubject` and `ErasingOneOwnerLeavesNoCopyOfTheirPhoto` | Registration clears pending copies for the same subject. Delete the owner and their session rows in SQLite. No matching address remains, the old session gets 401 and the other owner’s account and photo still work. |

For the privacy check, follow `pictureUrl` from the [profile response](../../backend/src/Oggio.Api/Controllers/AccountController.cs) to the [shell](../../frontend/projects/oggio/src/app/app.ts) and [page](../../frontend/projects/oggio/src/app/account/account.html). The model check asserts that the prompt excludes name, email and picture address. The trace check inspects log records, exceptions and activity tags. Account email delivery is still planned.

The storage check commits a real deletion in the SQLite fixture. Only the other owner’s row and session remain, with their photo intact. The [account deletion endpoint](../specs/L2.md#l2-218-the-account-deletion-endpoint-and-what-it-removes), confirmation screen and wider erasure checks belong to [#336](https://github.com/QuinntyneBrown/oggio/issues/336).
