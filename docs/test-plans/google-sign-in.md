# Google sign-in, callbacks and retries

Use the [local family API fixture](../../backend/tests/Oggio.Tests/AccountSite.cs) with its test database, clock and fictional Google identities. The real controller handles each request. The fixture answers token and signing-key requests locally. The [browser page object](../../frontend/e2e/pages/sign-in.ts) controls page responses and navigation. No live account or Google secret is required.

From the repository root, run the API checks with `dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~AccountSignInTests|FullyQualifiedName~AccountCallbackResponseTests|FullyQualifiedName~AccountSessionTests|FullyQualifiedName~AccountCityTests|FullyQualifiedName~AccountReturnTests|FullyQualifiedName~AccountHouseholdTests|FullyQualifiedName~AdminHostTests"`. From `frontend`, run `npm test` for the account client and return-address validator. Run `npm run e2e -- sign-in.spec.ts sign-in-layout.spec.ts sign-in-performance.spec.ts welcome-sign-in.spec.ts sign-in-return.spec.ts legal-documents.spec.ts account.spec.ts account-reflow.spec.ts focus-ring.spec.ts contrast.spec.ts` against the family build.

For the two-browser checks, build the API in Release mode and the family web app. From `frontend` run `npx playwright test -c e2e/live.config.ts family-sign-in`. The [live configuration](../../frontend/e2e/live.config.ts) starts the regular API on port 4784 and a separate [FamilyBrowser](../../frontend/e2e/live/FamilyBrowser.cs) test host on port 4786. The latter runs `AccountSite` on Kestrel with isolated SQLite data. [Playwright](../../frontend/e2e/fixtures/family-sign-in.ts) intercepts the Google navigation. The real callback still checks the state, nonce and signed identity. Only the test host accepts fictional provider codes.

## Verify optional sign-up

Compare the fictional sign-up examples at [320 px in light mode](google-sign-in/sign-up-320.png) and [1280 px in dark mode](google-sign-in/sign-up-1280.png).

Use the [sign-up page](../../frontend/e2e/specs/sign-in.spec.ts), [Welcome](../../frontend/e2e/specs/welcome-sign-in.spec.ts) and [public document](../../frontend/e2e/specs/legal-documents.spec.ts) checks with fictional families. The [Google API cases](../../backend/tests/Oggio.Tests/AccountSignInTests.cs), [sessions](../../backend/tests/Oggio.Tests/AccountSessionTests.cs) and [household cases](../../backend/tests/Oggio.Tests/AccountHouseholdTests.cs) verify server state after each operation.

| Criteria | Case | Expected result |
|---|---|---|
| L2-152.1–5, .8 | Open both modes with and without an anonymous household. Switch modes after an error, then use Back or the wordmark. | Each mode has one heading, one Google button and the exact lead and switch text. No household details appear. Switching clears the alert and keeps the return path. Both exits return to the original page or Welcome without writing data. |
| L2-152.6–7 | Compare the featured pick on Welcome and sign-up just below and at 992 px. Open both routes with a session. | The decorative aside appears from 992 px and matches the published photo, place, title, time, venue and price. A signed-in browser resumes the household or opens Today. |
| L2-153.1–2, L2-165.4 | Tab to the two links after **Sign in** and press Enter. Close each new tab. Open both documents directly without cookies at 320 px in Light and Dark. | Sign-up shows the four-colour G, lock note naming all four Google fields and the exact agreement. Each link announces “opens in a new tab”. The tabs show `/terms` and `/privacy` with no opener or referrer. The original page and return address stay intact. The documents make no account or Google requests and pass axe. The terms show the date they last changed, the operator of `oggio.ca`, seven sections and one plain list of what not to do. Sign-in omits both lines. |
| L2-153.3–5, L2-165.1 | Sign up twice with one verified Google subject. Try a different subject with the same email, then an unverified email. | A returning subject reopens its one account. An email collision or unverified address grants no access, creates no account and shows the same generic failure. Stored profile fields are limited to the subject, verified email, name, validated optional photo address and two timestamps. |
| L2-153.6, L2-160.1, .4 | Start with no household, a partially answered household and one with grouped answers and a weekly plan. | A new household starts at About you. An existing household keeps its answers, plans, setup position and cookie. A completed household opens Today. |
| L2-153.3, .6, L2-160.1–2 | Sign out, then register a different subject on a browser with the original or a second household cookie. Race two sign-ups for the same anonymous household. Refuse household creation or fail the session write. | Only one account can claim the household. The other starts at About you. A failed registration leaves no new account, household or session. |
| L2-160.2–3, .5 | Sign in on a browser with a different household and another with none. Sign out on each. | Both see the account’s household while signed in. The original anonymous household returns on sign-out. A browser given its own cookie can still open the attached household. |
| L2-160.6–7 | Race two saves against the same household revision. Delete the attached household locally and from another browser, then restart while signed in. | One save wins and the stale one gets 409. Deletion leaves the account signed in with no household. Starting again creates a fresh household. A competing anonymous household stays intact and hidden until sign-out. |
| L2-165.2–3 | Inspect the authorization request, the signed-in [account view](../../frontend/e2e/specs/account.spec.ts), picture request, [local model prompt](../../frontend/e2e/specs/rephrase.spec.ts) and captured logs. | No household data goes to Google. The G is inline, no Google script loads, and the photo sends no referrer. Only the signed-in visitor sees the account. Identity details stay out of logs, telemetry and model inputs. |
| L2-165.5 | Choose **Find events** from Welcome in a fresh browser. | Setup starts anonymously without contacting Google, creating an account or setting account, attempt or session cookies. |

The [terms](../../TERMS.md) and [privacy policy](../../PRIVACY.md) describe the current service. The household-only deletion checks above do not demonstrate account deletion, export or remote sign-out. Those are [separate journeys](../journeys.md#data-export-and-account-deletion).

## Verify sign-in and return

Use [AccountSignInTests](../../backend/tests/Oggio.Tests/AccountSignInTests.cs), [AccountReturnTests](../../backend/tests/Oggio.Tests/AccountReturnTests.cs), [AccountSessionTests](../../backend/tests/Oggio.Tests/AccountSessionTests.cs), the [client validator](../../frontend/projects/api/src/lib/return-address.spec.ts) and the [browser return cases](../../frontend/e2e/specs/sign-in-return.spec.ts). The API tests exercise redirects and stored attempts. The browser return tests exercise page navigation with controlled responses. The [family sign-in fixture](../../frontend/e2e/live/family-sign-in.spec.ts) uses two browser contexts, the family API and local SQLite. It checks that one browser can finish another’s setup and that accepting a new identity keeps the requested route. Google is simulated.

| Criteria | Case | Expected result |
|---|---|---|
| L2-154.1 | Open the [sign-in page](../../frontend/e2e/specs/sign-in.spec.ts) with and without an existing household. | “Sign in with Google” is the primary action. The sign-up disclosure and legal line are absent. |
| L2-154.2–4, .6 | Run `SigningInOpensTheAccountAndTakesTheNameGoogleReportsNow` and `ABrowserWithNoHouseholdReceivesACookieThatStillOpensItAfterSigningOut`. Change the name and email for the same subject. | One account retains its household, refreshes its profile and opens the requested page or Today. On an unfinished household it resumes the saved question. A new browser gets its own household cookie. |
| L2-163.1 | In `RetryAndTheNoAccountChoiceCarryOnlyTheDestinationFromTheAttempt`, cancel in both modes, replay, fail an exchange and accept a pending identity. Supply a different destination at callback and acceptance. | Only the destination saved on the valid attempt survives. The redirect encodes the query and fragment. Replay returns a generic failure without a destination. A retry or another Google choice keeps the original request. |
| L2-163.2–3 | Run `OnlyKnownPathsWithWellFormedQueriesAndFragmentsCanBeSavedOrFollowed` and the browser’s mode-link checks. Try 256 and 257 characters, unknown routes, invalid group or child keys, external URLs, auth loops, path traversal, backslashes, controls and malformed escapes. | A recognised path at 256 characters works. An invalid address disappears from the mode link and stored attempt. A complete household opens Today. |
| L2-154.3, L2-163.4 | In `AnotherBrowserResumesTheActualQuestionOrHouseholdEditWithTheDestinationIntact` resume on a second browser. In “setup keeps a return through reload, previous answers and the last group”, use Back, reload and finish setup. Try an old setup link and a pending partner edit. | A saved group or pending edit opens first. The last save opens the requested page, including `/plans?view=week#sunday`. `PublicPagesCanOpenBeforeSetup` also checks that My Account, Explore, the policies and the unavailable page can open immediately. |

## Verify waiting and cancellation

The [320 px light screenshot](google-sign-in/sign-in-waiting-320.png) shows the waiting label, spinner and focus ring with the mode link still available.

Use the [sign-in browser cases](../../frontend/e2e/specs/sign-in.spec.ts), [account client](../../frontend/projects/api/src/lib/accounts-client.spec.ts) and [Google API tests](../../backend/tests/Oggio.Tests/AccountSignInTests.cs). Compare [waiting](../mocks/pages/sign-in/signing-in.html), [finishing](../mocks/pages/sign-in/loading.html) and [cancelled](../mocks/pages/sign-in/cancelled.html).

| Criteria | Case | Expected result |
|---|---|---|
| L2-155.1–2, .4 | In “the button waits for Google once, then a closed window returns to a ready page”, delay the start and repeat Enter, Space and a click. Then switch modes during a second wait. | A spinner replaces the G. The disabled, focused button has `aria-busy="true"`, a progress cursor and “Waiting for Google…”. One polite status says “Waiting for Google”. Only one start is sent. The mode link works and the previous response cannot navigate away. |
| L2-155.3 | Run “finishing a sign-up never waits past fifteen seconds” and the client’s start and finish timeout case. | The focused busy button says “Signing you in…”. A single status says “Signing you in”. At 15 seconds the normal button and a generic error replace the wait. |
| L2-155.5, L2-156.1–2 | Use browser Back with a reloaded or cached page. In `ClosingTheGoogleWindowReturnsToAReadyPageAndStoresNothing`, return `access_denied` from a different browser first, then from the correct browser. | The button is ready and focused. One danger alert with an icon reads “The Google window closed before you finished. Try again when you’re ready.” Only the original browser can cancel. The API deletes the attempt row, expires the cookie and leaves no pending identity, account or session. |
| L2-156.3–4 | Retry after cancellation, then switch modes on a cancelled page. | The alert clears. Retry enters the waiting state. The other mode opens with the validated destination and no message. |

## Verify the no-account choice

The [1280 px dark screenshot](google-sign-in/sign-in-no-account-1280.png) shows the two choices for a fictional email beside the featured pick.

Use [AccountSignInTests](../../backend/tests/Oggio.Tests/AccountSignInTests.cs), the [account client](../../frontend/projects/api/src/lib/accounts-client.spec.ts), the [browser](../../frontend/e2e/specs/sign-in.spec.ts) and the [no-account mock](../mocks/pages/sign-in/no-account.html). Advance the API clock for server expiry and the Playwright clock for page expiry.

| Criteria | Case | Expected result |
|---|---|---|
| L2-154.5, L2-157.1–2, .6 | Sign in with a new subject and unused verified email. Check a second browser, the sign-up page and a page with no pending email. | Sign-in creates no account. Only the first browser sees the user-x icon, “No Oggio account for that email yet”, the bold email and the two choices. They replace the usual heading, Google action, mode link and legal copy. |
| L2-157.3 | Run `SigningInWithNoAccountMakesNoneAndOffersTheChoice`. Accept “Sign up with {email}” twice. | The server consumes one identity and opens the new account without another Google request. The second acceptance returns HTTP 410. |
| L2-157.4 | Choose “Use another Google account” and inspect the next start and authorization URL. | The request carries `another: true` and the current `pendingVersion`. The matching identity disappears and the page waits for Google’s account chooser. |
| L2-157.3, .5 | Run `ReloadingTheChoiceReadsTheTimeLeftWithoutExtendingIt`. Read the state again after 599,750 ms. In the browser start with 30,000 ms remaining and leave the page open. | The API reports 250 ms left. At expiry `pendingEmail`, `pendingExpiresInMs` and `pendingVersion` are all null and acceptance returns 410. The page clears the email and actions, focuses “Sign in with Google” and retains the validated destination. |
| L2-157.3–5 | Run `OnlyTheChoiceShownInThisTabCanBeAcceptedOrDiscarded` and `AnUnboundActionCannotChangeTheChoiceInAnotherTab`. In the [browser cases](../../frontend/e2e/specs/sign-in.spec.ts), use a missing version and try an older version after another tab replaces the choice. | Only a valid version with the matching cookie can accept, request the chooser or discard. A stale acceptance or chooser request returns 410, clears the old email and shows the generic failure. A stale discard returns 204 without changing the current choice. The version stays out of the URL, DOM, readable cookies, history and both web storage areas. |
| L2-157.3, .5 | In the [live tab tests](../../frontend/e2e/live/family-sign-in.spec.ts), use two tabs in one browser context with different fictional identities. Try acceptance, the Google chooser and discard from the older tab in turn. Reload the newer tab after each case. | The older action creates no session. `/api/account` still returns 401. The newer tab retains its own email, accepts once and opens that same account without another provider trip. |
| L2-157.5 | Use Back before the state response arrives, the wordmark and `pagehide`. Restore a cached page and run `TheServerDiscardsAnAbandonedChoiceEvenWithoutAnotherRequest`. | A discard beacon carries JSON `{ "pendingVersion": "…" }` from the original state response. No version means no beacon. A lost response cannot keep the profile alive. The server clears the expired choice without another visit. Restoring the page does not revive the old email. |

## Verify the session

Use [AccountSessionTests](../../backend/tests/Oggio.Tests/AccountSessionTests.cs) and [AccountCityTests](../../backend/tests/Oggio.Tests/AccountCityTests.cs). The city tests use local fixtures with fictional addresses. No public address lookup is required.

| Criteria | Case | Expected result |
|---|---|---|
| L2-162.1 | Run `TheSessionCookieIsHostOnlyHttpOnlySecureAndOnlyItsHashIsStored` and advance the clock across the renewal and expiry boundaries. | The `__Host-oggio-session` cookie carries a random 256-bit value and has HttpOnly, Secure, SameSite=Lax, Path=/, no Domain and a 30-day Max-Age. The database holds only the value’s SHA-256. The session ends after 30 idle days or 90 days overall. |
| L2-162.1 | Run `OnlyTheCityAtSignInIsStoredEvenAfterTheDeviceMoves`, `LocalOrUnknownAddressesHaveNoCity` and `ALocalCheckoutWithoutTheDataStillAllowsSignIn`. | The session records a browser and system name. Renewal keeps the original city. A new sign-in can record another city. A private or unknown address or absent database yields no city. Raw address, postal code and raw browser details stay out of the session. |
| L2-162.2, .4 | In `SigningInAgainReplacesTheSessionSoItsValueIsNeverReused`, sign in again with the same and a different subject. Try replaced, signed-out, expired and unknown sessions. | Each sign-in gives a fresh value. The old or invalid session gets 401 from `/api/account`. A household cookie still works. |
| L2-162.3 | In the [two-browser sign-in case](../../frontend/e2e/live/family-sign-in.spec.ts), inspect the final URL, DOM, readable cookies, both web storage areas and browser console. Check server logs with `SignOutsAndStoppedSignInsAreLoggedWithoutNamingAnyone`. | No Google code, token, subject or session secret remains. The account marker is a non-secret hint. The callback exchanges the code on the server before redirecting. |
| L2-162.5–6 | Run `SignOutAndSignInStartArePostsFromTheAppsOwnPages` and `EveryAccountAnswerIsNeverStored`. Check a foreign Origin and cross-site Fetch Metadata. | Sign-in starts only by POST. Cross-site POST, PUT and DELETE requests get 403. The callback and auth endpoints return `Cache-Control: no-store`. |

The [privacy page](../../PRIVACY.md#optional-family-accounts) describes the local city lookup. [Device management](../detailed-designs/account/list-signed-in-devices/README.md) has [separate checks for the list and deployed maps](signed-in-devices/README.md).

## Verify the callback

Use the [Google flow tests](../../backend/tests/Oggio.Tests/AccountSignInTests.cs) and the [sign-in browser cases](../../frontend/e2e/specs/sign-in.spec.ts).

| Criteria | Case | Expected result |
|---|---|---|
| L2-161.1–2 | Start twice, then advance the clock to the 10-minute expiry. | Each request asks for a code and only `openid email profile`. Each attempt gets fresh state, nonce and S256 challenge. Its host-only cookie is Secure, HttpOnly and SameSite=Lax with path `/`. An expired attempt never reaches Google. |
| L2-161.3–4 | Exchange the code and compare the verifier with the challenge. Vary the issuer, audience, signature, expiry, nonce, email verification and photo host. | A failed identity check creates no account or session. The only profile fields retained are subject, verified email, name and an optional validated Google photo address. The database holds no code or Google token. |
| L2-161.5–6 | Check the production and local redirect addresses. Send POST, PUT and DELETE before following the GET. Leave for Google in the same tab and return with Back. | The production callback is exactly `https://oggio.ca/auth/google/callback`. Each other method returns 405 and leaves the GET usable. Back restores a ready button without opening a popup. |
| L2-161.7, L2-164.4 | Omit the cookie, use a different browser, replay the return and reuse a spent code with a new attempt. | A mismatched cookie or spent state prevents an exchange. A failed exchange consumes the state. A spent code cannot sign anyone in. |

## Verify failures and recovery

The phone screenshots show [a temporary failure in Light](google-sign-in/sign-in-failing.png) and [the retry limit in Dark](google-sign-in/sign-in-no-account.png). Both use fictional data and show where keyboard focus returns.

Use the same tests plus the [callback response tests](../../backend/tests/Oggio.Tests/AccountCallbackResponseTests.cs), [same-origin and log checks](../../backend/tests/Oggio.Tests/AccountSessionTests.cs) and [reflow cases](../../frontend/e2e/specs/account-reflow.spec.ts).

| Criteria | Case | Expected result |
|---|---|---|
| L2-158.1, .5 | Refuse the exchange, send a malformed reply or stall the exchange or signing keys. Retry. | The alert says “Google sign-in didn’t finish. Please try again.” A fresh attempt uses a different state and PKCE challenge. The original household still opens. |
| L2-158.2–3 | Simulate a temporary 500 or 503 with the client still configured and a server fault during the callback. Inspect the page, API response and captured logs. | The browser shows “Couldn’t sign you in right now. Please try again in a moment.” The alert appears once, focus returns to the button and the next attempt works. Diagnostics, identity details, codes and tokens stay out of the message and logs. |
| L2-158.4 | Disable family sign-in, then use Back and start an anonymous household. | The button is disabled. The alert says “Google sign-in isn’t available yet. You can keep using Oggio without an account.” An anonymous household remains available. |
| L2-158.6, L2-164.1–3, .5 | From one IP, start 10 times and call back 30 times in 60 seconds. Try each once more, then advance the clock by a minute. | The two limits are independent. Each refusal is 429 with `Retry-After` and ProblemDetails without a stack trace. For browser navigation the callback also sets `Refresh` to `/sign-in?state=limited`. The alert says “Too many tries. Wait a minute, then try again.” Both operations are available again after the window. |

## Entry, accessibility and speed

Compare Welcome at [575 px in Light](google-sign-in/welcome-575.jpg) and [576 px in Dark](google-sign-in/welcome-576.jpg), then [sign-in at 992 px](google-sign-in/sign-in-992.jpg). The examples use the bundled pick.

Run the browser checks above against the family production build. For real 200% browser zoom, also run `npm run e2e:zoom -- account-reflow.spec.ts` with a 1280 px or wider display. The screen reader checks use the browser accessibility tree, focus and live regions. For a spoken walkthrough, tab through the controls, use Space and Enter, and listen for exactly one announcement per change.

| Criteria | Assertions and measurements |
|---|---|
| L2-159.1–3 | [Welcome](../../frontend/e2e/specs/welcome-sign-in.spec.ts) checks the quiet header action at 576 px, the full-width sticky footer action at 575 px, their exact labels and order, Start over during resume, no Sign up, the encoded return to Welcome and anonymous Find events. |
| L2-159.4–5 | [Sign out](../../frontend/e2e/specs/account.spec.ts) checks the exact confirmation, dismissal, reload, six seconds and a later visit. Welcome and the [return tests](../../frontend/e2e/specs/sign-in-return.spec.ts) cover Today, the saved group, old field links and pending edits. [Two browsers](../../frontend/e2e/live/family-sign-in.spec.ts) also check real SQLite persistence. |
| L2-166.1–3, .6 | [Page geometry](../../frontend/e2e/specs/sign-in.spec.ts) and [breakpoints](../../frontend/e2e/specs/sign-in-layout.spec.ts) measure the column, button, header, heading and rounded aside from 360 to 1700 px. At 420 px high the last action scrolls into view while Back stays put. |
| L2-166.4–5, L2-167.1–4 | [Reflow](../../frontend/e2e/specs/account-reflow.spec.ts) checks long email, busy and finishing states, plus all five error messages in both modes. Check axe, clipping, focus, one alert with an icon outside other live regions, exact accessible text and keyboard recovery in Light, Dark and automatic dark. Page and Welcome tests check heading focus on navigation and one waiting status with a disabled, focused busy button. |
| L2-167.5–6 | Page and breakpoint tests measure 44 px targets including the pending action. [Focus rings](../../frontend/e2e/specs/focus-ring.spec.ts) and [contrast](../../frontend/e2e/specs/contrast.spec.ts) measure every side at 3:1 and body text at 4.5:1 in each theme. |
| L2-167.7–9 | Page and breakpoint tests check the decorative G, button names, Tab order through the legal links, one attempt for Enter or Space, and static dots without scaling under reduced motion. |
| L2-168.1–2 | [Lighthouse](web-vitals.md) measures both cold routes. [Browser requests](../../frontend/e2e/specs/sign-in-performance.spec.ts) check the preload, gzip size, same-origin scripts, no photo at 991 px, one 448 px candidate at 992 px and an unchanged box after decode. The live browser checks the 688 px bundled variant. [API tests](../../backend/tests/Oggio.Tests/AdminApiTests.cs) check uploaded dimensions and withdrawal. |
| L2-168.3–4 | [Server timings](../../backend/tests/Oggio.Tests/SignInLatencyTests.cs) verify 200 successful starts and returns after 30 warm-ups. The [release measurement](#release-measurement) repeats both in production with Google. [Stalled responses](../../backend/tests/Oggio.Tests/AccountSignInTests.cs) verify the error redirect, no session and successful retry. The page has a separate 15-second wait. |
| L2-168.5 | The breakpoint tests record click to first frame with `aria-busy` in the Playwright report. Sign-in took 16.6 ms and sign-up 16.9 ms against 100 ms on 16 December 2026. |

### Provider timing

Run the following from the repository root to enforce the warm budgets and use the full 10-second deadline. Ordinary tests shorten the stall to 200 ms.

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release \
  --filter 'FullyQualifiedName~SignInLatency|FullyQualifiedName~AGoogleThatTakesTooLong' \
  --logger 'console;verbosity=detailed'
```

On 16 December 2026, local SQLite with a fictional identity measured 0.45 ms p95 for start and 2.10 ms for return, including signing the fixture token in memory. The stalled exchange took 10,029 ms and the stalled keys took 10,005 ms. Neither case contacted Google.

Run the [callback query](google-sign-in/callback.kql) and the [start query](google-sign-in/start.kql) in the application’s Log Analytics workspace for the measured interval. The callback query pairs each family request with its own token and key spans, subtracts their combined duration per request before computing the Oggio p95, and outputs only counts and milliseconds. Each query numbers a server’s requests in the order they arrived and leaves the first 30 out as warm-up, as the local test does. A redirect alone cannot establish a successful sign-in.

#### Release measurement

On 16 December 2026, between 17:23 and 18:30 UTC, production completed 321 fresh sign-ins with Google. They used the production client and an identity the owner approved. Each visit signed out, sent the page’s own start request and followed Google’s address in the browser, so Google returned a new code to the callback. Visits were seven seconds apart or more, inside the limits of 10 starts and 30 returns a minute. Every return landed signed in on the requested page and no request was limited. The queries counted 321 starts and 321 callbacks, each callback with one successful token exchange, so the visits and the telemetry agree. No request in the interval was sampled.

| Measure | Warm requests | p95 | Limit |
|---|---|---|---|
| Start | 204 | 25.79 ms | 100 ms |
| Return, counting Google | 224 | 216.51 ms | 1,500 ms |
| Return, Oggio’s own work | 224 | 80.77 ms | 150 ms |

Three revisions of `main` took the traffic in turn: `e31728d3`, `1b533a88` and `5c1258bf`. Four servers answered, one of them only while it warmed up. The sign-in code is the same in all three, apart from one more return address that needs no setup, and this change does not touch it. The slowest warm return took 1,251.8 ms. Oggio’s own work exceeded 150 ms in 3 of the 224.

Each server fetched Google’s keys once, on its first return, in 52 to 101 ms. That return belongs to the warm-up, and the slowest of the four took 1,371.3 ms. No server ran for the hour after which the keys are fetched again, so no later refresh fell among the warm returns.

To repeat the measurement, use an identity the owner approves and record the revisions and the interval. Complete at least 200 warm starts and returns within the normal rate limits. Check the signed-in destination of every return and reconcile the visits with the query counts. Require p95 at most 100 ms for start, 1,500 ms counting Google and 150 ms for Oggio. Keep codes, cookies, profile fields, URLs and identifiers out of the report.

Before this series, production had recorded five callbacks in 30 days, three of them with a Google exchange. Those observations did not establish whether each server was warm, and the slowest took 1,504.61 ms, so they could not show a warm pass.

[Admin host tests](../../backend/tests/Oggio.Tests/AdminHostTests.cs) and the [deployment checks](../deployment.md#family-accounts) cover the separate Admin route and production configuration.
