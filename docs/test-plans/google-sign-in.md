# Google sign-in, callbacks and retries

Use the [local family API fixture](../../backend/tests/Oggio.Tests/AccountSite.cs) with its test database, clock and fictional Google identities. The real controller handles each request. The fixture answers token and signing-key requests locally. The [browser page object](../../frontend/e2e/pages/sign-in.ts) controls page responses and navigation. No live account or Google secret is required.

From the repository root, run the API checks with `dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~AccountSignInTests|FullyQualifiedName~AccountCallbackResponseTests|FullyQualifiedName~AccountSessionTests|FullyQualifiedName~AccountHouseholdTests|FullyQualifiedName~AdminHostTests"`. From `frontend`, run `npm run e2e -- sign-in.spec.ts legal-documents.spec.ts account.spec.ts account-reflow.spec.ts focus-ring.spec.ts contrast.spec.ts` against the family build.

## Verify optional sign-up

Compare the fictional sign-up examples at [320 px in light mode](google-sign-in/sign-up-320.png) and [1280 px in dark mode](google-sign-in/sign-up-1280.png).

Use the [sign-up page](../../frontend/e2e/specs/sign-in.spec.ts), [Welcome](../../frontend/e2e/specs/welcome-sign-in.spec.ts) and [public document](../../frontend/e2e/specs/legal-documents.spec.ts) checks with fictional families. The [Google API cases](../../backend/tests/Oggio.Tests/AccountSignInTests.cs), [sessions](../../backend/tests/Oggio.Tests/AccountSessionTests.cs) and [household cases](../../backend/tests/Oggio.Tests/AccountHouseholdTests.cs) verify server state after each operation.

| Criteria | Case | Expected result |
|---|---|---|
| L2-152.1–5, .8 | Open both modes with and without an anonymous household. Switch modes after an error, then use Back or the wordmark. | Each mode has one heading, one Google button and the exact lead and switch text. No household details appear. Switching clears the alert and keeps the return path. Both exits return to the original page or Welcome without writing data. |
| L2-152.6–7 | Compare the featured pick on Welcome and sign-up just below and at 992 px. Open both routes with a session. | The decorative aside appears from 992 px and matches the published photo, place, title, time, venue and price. A signed-in browser resumes the household or opens Today. |
| L2-153.1–2, L2-165.4 | Tab to the two links after **Sign in** and press Enter. Close each new tab. Open both documents directly without cookies at 320 px in Light and Dark. | Sign-up shows the four-colour G, lock note naming all four Google fields and the exact agreement. Each link announces “opens in a new tab”. The tabs show `/terms` and `/privacy` with no opener or referrer. The original page and return address stay intact. The documents make no account or Google requests and pass axe. Sign-in omits both lines. |
| L2-153.3–5, L2-165.1 | Sign up twice with one verified Google subject. Try a different subject with the same email, then an unverified email. | A returning subject reopens its one account. An email collision or unverified address grants no access, creates no account and shows the same generic failure. Stored profile fields are limited to the subject, verified email, name, validated optional photo address and two timestamps. |
| L2-153.6, L2-160.1, .4 | Start with no household, a partially answered household and one with grouped answers and a weekly plan. | A new household starts at About you. An existing household keeps its answers, plans, setup position and cookie. A completed household opens Today. |
| L2-153.3, .6, L2-160.1–2 | Sign out, then register a different subject on a browser with the original or a second household cookie. Race two sign-ups for the same anonymous household. Refuse household creation or fail the session write. | Only one account can claim the household. The other starts at About you. A failed registration leaves no new account, household or session. |
| L2-160.2–3, .5 | Sign in on a browser with a different household and another with none. Sign out on each. | Both see the account’s household while signed in. The original anonymous household returns on sign-out. A browser given its own cookie can still open the attached household. |
| L2-160.6–7 | Race two saves against the same household revision. Delete the attached household locally and from another browser, then restart while signed in. | One save wins and the stale one gets 409. Deletion leaves the account signed in with no household. Starting again creates a fresh household. A competing anonymous household stays intact and hidden until sign-out. |
| L2-165.2–3 | Inspect the authorization request, the signed-in [account view](../../frontend/e2e/specs/account.spec.ts), picture request, [local model prompt](../../frontend/e2e/specs/rephrase.spec.ts) and captured logs. | No household data goes to Google. The G is inline, no Google script loads, and the photo sends no referrer. Only the signed-in visitor sees the account. Identity details stay out of logs, telemetry and model inputs. |
| L2-165.5 | Choose **Find events** from Welcome in a fresh browser. | Setup starts anonymously without contacting Google, creating an account or setting account, attempt or session cookies. |

The [terms](../../TERMS.md) and [privacy policy](../../PRIVACY.md) describe the current service. The household-only deletion checks above do not demonstrate account deletion, export or remote sign-out. Those are [separate journeys](../journeys.md#data-export-and-account-deletion).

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

The callback tests check the shared 10-second deadline for Google and shorten the timer in the stalled-response cases. The page’s 15-second wait is separate. These functional tests leave the phone and warm-server measurements in [L2-168](../specs/L2.md#l2-168-sign-in-performance) open.

The family flow uses the existing error layout, alert and Google button in both themes. Check keyboard retry, focus, one alert, axe and 320 px reflow. [Admin host tests](../../backend/tests/Oggio.Tests/AdminHostTests.cs) and the [deployment checks](../deployment.md#family-accounts) cover the separate Admin route and production configuration.
