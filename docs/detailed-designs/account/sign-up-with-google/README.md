# Sign up with Google

## Overview

Oggio works without an account: a household lives in one browser and is found again through a secret cookie. Many families use more than one device, and a cookie cannot follow them. Signing up with Google adds an optional account that attaches the household to a Google identity, so the same household opens wherever the family signs in. This feature covers the sign-up page, the creation of the account and the attachment of the browser's household to it.

**account** — optional record of one family member's Google identity, holding a Google subject identifier, a verified email, a name and an optional photo address
**household attachment** — link from a household to an account that keeps every answer, plan and setup position
**Google subject** — stable identifier (`sub`) that Google gives a person, used in place of the email as the key of an account
**sign-up attempt** — one pass through the OAuth 2.0 authorization code flow, identified by its `state`, valid for 10 minutes and usable once

Sign-in, the session, the return address and the failure states are in [Sign in with Google](../sign-in-with-google/README.md). Both features share one page layout and one flow. Accounts are optional, so the Welcome action "Find events" still starts an anonymous household.

## Description

The API side exists and is switched off until a Google client is configured: `AuthController`, `GoogleSignIn` and `AccountStore` ([checks](../../../../backend/tests/Oggio.Tests/AccountSignInTests.cs)). The page exists as `AuthPage` at `/sign-up` and `/sign-in` ([checks](../../../../frontend/e2e/specs/sign-in.spec.ts)). Where a name below differs from the code, the code is right.

`AuthPage` (family web app) renders `/sign-up` and `/sign-in` from one layout, switching copy by mode. In sign-up mode it shows the heading "Get a pick for your family, every day", the "Sign up with Google" button, the line "We only take your name and email from Google. We never post or read your contacts.", the link to sign in and the terms line (L2-152, L2-153). Below LG it renders one column. From LG it adds the aside with the pick that Welcome features (L2-166).

`AuthApi` calls `POST /api/auth/google/start` with the mode and the return address. The API answers with the Google authorization address and the page navigates to it by redirect, never by popup (L2-161).

`AuthController` (API) owns three operations for sign-up: `start`, `callback` and `pending/accept`. `GoogleSignIn` builds the authorization request with `scope=openid email profile`, a 256-bit `state`, a `nonce` and a PKCE `S256` challenge, and later checks the ID token signature, issuer, audience, expiry, `nonce` and `email_verified`. `AccountStore` consumes the attempt once before the exchange. The browser carries a 10-minute `__Host-oggio-auth` cookie that binds it to the attempt.

`AccountStore.Find` looks up the Google subject. A new subject creates an account with the verified email, name and optional photo address. An existing subject refreshes those three fields and the last sign-in time without disclosing that the account existed (L2-153).

`HouseholdAttachment.Attach` reads the household from the `__Host-oggio` cookie, if any, and sets `Household.AccountId`. The household keeps every answer and its setup position, and the cookie keeps working (L2-160). A browser with no household receives one at the first setup question.

The API issues the `__Host-oggio-session` cookie and discards every Google token. [L2-161 criterion 4](../../../specs/L2.md#l2-161-google-authorization-code-flow) permits the photo address only if it satisfies L2-181. Oggio records the first sign-up and last sign-in times itself. The existing privacy line above still omits the photo address. [#302](https://github.com/QuinntyneBrown/oggio/issues/302) covers the wording and the missing terms links.

| Outcome of the callback | Result |
|---|---|
| New subject, browser has a household | Account created, household attached, setup resumes at the saved question or Today |
| New subject, no household | Account created, first setup question |
| Known subject | Signed in as in sign-in, no second account |
| Email not verified, bad `state`, failed exchange | No account, the error message of L2-158 |

The sign-in page offers "Sign up with {email}" after a sign-in with an unknown email (L2-157). `POST /api/auth/pending/accept` then creates the account from the identity that the server held for up to 10 minutes. No second Google window opens. The page logic for that state belongs to the sign-in feature.

**Acceptance tests** — [Shared Google flow](../../../test-plans/google-sign-in.md) and [household attachment](../../../../backend/tests/Oggio.Tests/AccountSessionTests.cs).

**Mocks** — [Sign up](../../../mocks/pages/sign-up/default.html) · [Waiting for Google](../../../mocks/pages/sign-up/signing-in.html) · [Finishing](../../../mocks/pages/sign-up/loading.html) · [Window closed](../../../mocks/pages/sign-up/cancelled.html) · [Google failed](../../../mocks/pages/sign-up/error.html) · [Switched off](../../../mocks/pages/sign-up/unconfigured.html) · [Sign in with no account](../../../mocks/pages/sign-in/no-account.html)

**Design system** — [Auth page](../../../design-system/components/auth-page.html) · [Google button](../../../design-system/components/google-button.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-152`](../../../specs/L2.md#l2-152-sign-up-and-sign-in-page) | `L1-028` | Sign-up and sign-in shall share one page that offers only Google, a link to the other mode and a way back, and shall show today's pick beside the content from LG. |
| [`L2-153`](../../../specs/L2.md#l2-153-sign-up-with-google) | `L1-028` | The page shall create an account from a verified Google identity and sign the person in. An email that already has an account shall sign in. |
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

`AuthController` coordinates the flow. `AccountService` and `HouseholdAttachment` change data, and `SessionService` sets the cookie.

![Components — Sign up with Google](diagrams/c4-component.png)

### Class structure

An `Account` owns at most one `Household`. A `Household` without an `AccountId` is an anonymous browser household.

![Class structure — Sign up with Google](diagrams/class-structure.png)

### Behaviour — Sign up on a browser with a household

The household is attached after the account exists and before the session is issued.

![Behaviour — Sign up on a browser with a household](diagrams/sequence-sign-up-on-a-browser-with-a-household.png)

### Behaviour — Sign up with the email Google already gave

The held identity lets a sign-in that found no account become a sign-up without a second Google window.

![Behaviour — Sign up with the email Google already gave](diagrams/sequence-sign-up-with-the-email-google-already-gave.png)
