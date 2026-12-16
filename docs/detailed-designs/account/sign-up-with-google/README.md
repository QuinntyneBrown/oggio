# Sign up with Google

## Overview

Oggio works without an account: a household lives in one browser and is found again through a secret cookie. Many families use more than one device, and a cookie cannot follow them. Signing up with Google adds an optional account that attaches the household to a Google identity, so the same household opens wherever the family signs in. This feature covers the sign-up page, the creation of the account and the attachment of the browser's household to it.

**account** — optional record of one family member's Google identity, holding a Google subject identifier, a verified email, a name and an optional photo address
**household attachment** — link from a household to an account that keeps every answer, plan and setup position
**Google subject** — stable identifier (`sub`) that Google gives a person, used in place of the email as the key of an account
**sign-up attempt** — one pass through the OAuth 2.0 authorization code flow, identified by its `state`, valid for 10 minutes and usable once

Sign-in, the session, the return address and the failure states are in [Sign in with Google](../sign-in-with-google/README.md). Both features share one page layout and one flow. Accounts are optional, so the Welcome action "Find events" still starts an anonymous household.

## Description

A family can start setup without signing in. Until a Google client is configured, the Google button is disabled and Back still works. Merely opening sign-up starts no Google request and creates no account.

`AuthPage` (family web app) renders `/sign-up` and `/sign-in` from one layout, switching copy by mode. In sign-up mode it shows the heading "Get a pick for your family, every day", the "Sign up with Google" button, the line "We get your name, email, Google ID and photo link from Google. We never post or read your contacts.", the link to sign in and the terms line (L2-152, L2-153). Below LG it renders one column. From LG it adds the aside with the pick that Welcome features (L2-166). Both modes share the [cold entry document and responsive photo](../sign-in-with-google/README.md#cold-visits-and-the-featured-pick).

The last line reads “By signing up you agree to Oggio’s terms and privacy policy.” The [terms](../../../../TERMS.md) at `/terms` and the [privacy policy](../../../../PRIVACY.md) at `/privacy` open in separate tabs. Each link’s accessible name adds “(opens in a new tab)”. The original sign-up page stays in place. Sign-in omits both this line and the lock note.

`LegalDocument` renders both pages from the repository’s Markdown, so the page and the file never differ. It shows headings, paragraphs, numbered steps, plain lists, tables and links, and treats anything else as text. The terms begin with the date they last changed and name the operator of `oggio.ca`. They cover who Oggio is for, what a family must not do, what Oggio does not promise, how the terms change, the law that applies and where to ask (L2-165).

`AccountsClient` calls `POST /api/auth/google/start` with the mode and the return address. The API answers with the Google authorization address and the page navigates to it by redirect, never by popup (L2-161).

`AuthController` (API) owns three operations for sign-up: `start`, `callback` and `pending/accept`. `GoogleSignIn` builds the authorization request with `scope=openid email profile`, a 256-bit `state`, a `nonce` and a PKCE `S256` challenge, and later checks the ID token signature, issuer, audience, expiry, `nonce` and `email_verified`. `AccountStore` consumes the attempt once before the exchange. The browser carries a 10-minute `__Host-oggio-auth` cookie that binds it to the attempt.

`AccountStore.Match` looks for an exact match on the verified Google subject (`sub`). In one serializable transaction it checks a new or changed email against other accounts without regard to case, then creates or updates the account. Only a new subject with an unused email can create an account. A returning subject refreshes its verified email, name, optional photo address and last sign-in time.

If the email belongs to another subject, or the database returns a subject that differs in case, `AccountMatch.Conflict` is true. `AuthController` logs only the check name `identity` and redirects to `/sign-up?state=error` (L2-158). No account is created, changed or linked, and no session is issued.

`AccountStore.Match` calls `AuthController.Open` inside the same transaction. For a new account, `AccountStore.HasOwner` checks that no account owns the browser’s household before `AccountStore.Attach` links it through `AccountRow.HouseholdId`. Every saved group, weekly plan and setup position stays in that household. The original `__Host-oggio` cookie still works. A browser with no household gets a household cookie and can continue using it after sign-out (L2-160). If the browser’s household already belongs to another account, the new account starts with a fresh household.

When the browser already has a different household, the two stay separate. Deleting the account’s household leaves the account signed in and empty. Starting over then creates a fresh household for that account. Neither action changes the older anonymous household, which reopens on sign-out. Closing the account itself is [planned separately](../../../journeys.md#data-export-and-account-deletion).

The profile, household attachment and session commit together. If household creation or the session write fails, the transaction rolls back. Only after commit does `AuthController.SetCookies` expire the attempt cookie and send the `__Host-oggio-session` cookie and any new household cookie. The API discards every Google token. The [session record](../sign-in-with-google/README.md#sessions-and-household-access) includes a device name and the approximate city at sign-in when known. [L2-161 criterion 4](../../../specs/L2.md#l2-161-google-authorization-code-flow) permits the photo address only if it satisfies L2-181. Oggio records the first sign-up and last sign-in times itself. The profile picture is fetched directly by the browser without a referrer. Oggio stores no image file. The privacy page explains what families can delete today and which controls are planned.

| Outcome of the callback | Result |
|---|---|
| New subject, browser has an anonymous household | Account created, household attached, setup resumes at the saved question or Today |
| New subject, no household or one belonging to another account | Account created, first setup question |
| Known subject | Open the existing account without disclosing that it already existed |
| Different subject, email already in use | Generic failure, no new account and no access to the existing account |
| Email not verified, bad `state`, failed exchange | No account, the error message of L2-158 |

The sign-in page offers "Sign up with {email}" after a sign-in with an unknown email (L2-157). `POST /api/auth/pending/accept` first checks the [version of the choice displayed in the tab](../sign-in-with-google/README.md#an-identity-without-an-account) against the current HttpOnly cookie. A stale request returns HTTP 410 without consuming another tab’s identity. A match runs `AccountStore.Match` again with sign-up enabled, using the verified identity held for up to 10 minutes. The transaction consumes the pending identity once before checking the subject and email again. It creates a new account or reopens one created for the same subject in the meantime. If another request consumed the identity, it expired during acceptance or another subject claimed the email, the server logs `identity` and returns HTTP 410 with the same generic message as a missing identity. No second Google window opens.

**Acceptance tests** — [Sign-up and privacy checks](../../../test-plans/google-sign-in.md#verify-optional-sign-up), [household attachment](../../../../backend/tests/Oggio.Tests/AccountHouseholdTests.cs) and [sign-out and shared browsers](../../../../backend/tests/Oggio.Tests/AccountSessionTests.cs).

**Mocks** — [Sign up](../../../mocks/pages/sign-up/default.html) · [Waiting for Google](../../../mocks/pages/sign-up/signing-in.html) · [Finishing](../../../mocks/pages/sign-up/loading.html) · [Window closed](../../../mocks/pages/sign-up/cancelled.html) · [Google failed](../../../mocks/pages/sign-up/error.html) · [Switched off](../../../mocks/pages/sign-up/unconfigured.html) · [Sign in with no account](../../../mocks/pages/sign-in/no-account.html)

**Design system** — [Auth page](../../../design-system/components/auth-page.html) · [Google button](../../../design-system/components/google-button.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-152`](../../../specs/L2.md#l2-152-sign-up-and-sign-in-page) | `L1-028` | Sign-up and sign-in shall share one page that offers only Google, a link to the other mode and a way back, and shall show today's pick beside the content from LG. |
| [`L2-153`](../../../specs/L2.md#l2-153-sign-up-with-google) | `L1-028` | The page shall disclose the Google fields, link the terms and privacy policy, and create an account only for a new, verified Google subject with an unused email. A returning subject shall reopen its account. |
| [`L2-160`](../../../specs/L2.md#l2-160-a-household-meets-an-account) | `L1-015` | A browser's anonymous household shall be attached to the new account without losing an answer. An account's household shall win when sign-in meets a different anonymous household, and the two shall not merge. |
| [`L2-165`](../../../specs/L2.md#l2-165-sign-up-privacy) | `L1-028` | Oggio shall keep only the Google subject, verified email, name, optional validated photo address and two times, shall send no household data to Google and shall load no Google script. |
| [`L2-166`](../../../specs/L2.md#l2-166-sign-in-layout-from-xs-to-xl) | `L1-028` | The page shall use one column below LG, a 420 px content column, and no horizontal scrolling at 320 px or 200% zoom. |

## Diagrams

### System context

Google verifies the person. Oggio creates the account and keeps working for families who never sign up.

![System context — Sign up with Google](diagrams/c4-context.png)

### Containers

The API completes the Google exchange. The web app handles no Google token.

![Containers — Sign up with Google](diagrams/c4-container.png)

### Components

`AuthController` coordinates the flow. `GoogleSignIn` checks Google’s response. `AccountStore` persists the account, household link and session.

![Components — Sign up with Google](diagrams/c4-component.png)

### Class structure

`AccountMatch.Opened` carries the next page and cookie values after a successful transaction. `AccountMatch.Conflict` signals an identity conflict or a pending identity that could no longer be consumed. An `AccountRow` links to at most one household. Its `HouseholdId` becomes empty after household deletion.

![Class structure — Sign up with Google](diagrams/class-structure.png)

### Behaviour — Sign up on a browser with a household

The household is attached after the account exists and before the session is issued.

![Behaviour — Sign up on a browser with a household](diagrams/sequence-sign-up-on-a-browser-with-a-household.png)

### Behaviour — Sign up with the email Google already gave

The held identity lets a sign-in that found no account become a sign-up without a second Google window.

![Behaviour — Sign up with the email Google already gave](diagrams/sequence-sign-up-with-the-email-google-already-gave.png)
