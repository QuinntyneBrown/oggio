# Identify a browser household

## Overview

A browser secret is a random cookie value that identifies a household without an account. Possession allows access from that browser.

## Description

`HouseholdController` generates 32 random bytes and encodes them as 64 hexadecimal characters. `BrowserSession.Hash` computes the uppercase SHA-256 digest of the encoded token. `OpenHouseholdHandler` uses that digest as the new row identifier.

Only a newly created session receives the cookie. Its host prefix, root path, Secure, HttpOnly and SameSite=Lax attributes restrict browser handling. The token expires after 365 days. Responses contain the journey alone.

| Mock | States |
|---|---|
| Welcome | [default](../../../mocks/pages/welcome/default.html) · [resume](../../../mocks/pages/welcome/resume.html) |

**Implementation references** — [family-client.ts](../../../../frontend/projects/api/src/lib/family-client.ts) · [HouseholdController.cs](../../../../backend/src/Oggio.Api/Controllers/HouseholdController.cs) · [BrowserSession.cs](../../../../backend/src/Oggio.Api/BrowserSession.cs) · [OpenHouseholdHandler.cs](../../../../backend/src/Oggio.Application/Households/OpenHousehold/OpenHouseholdHandler.cs) · [Households.cs](../../../../backend/src/Oggio.Infrastructure/Households.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-067`](../../../specs/L2.md#l2-067-browser-household-secret) | `L1-015` | Given a new household, when created, then the response sets `__Host-oggio` with HttpOnly, Secure, SameSite=Lax, Path=/ and Max-Age 31 536 000, and the value is 64 hexadecimal characters from a cryptographic RNG. |

<details>
<summary>L2-067: Browser household secret · Implemented in the spec baseline</summary>

1. Given a new household, when created, then the response sets `__Host-oggio` with HttpOnly, Secure, SameSite=Lax, Path=/ and Max-Age 31 536 000, and the value is 64 hexadecimal characters from a cryptographic RNG.
2. Given the database row, when inspected, then its id is the uppercase hex SHA-256 of the token, and the token itself is not stored.
3. Given a cookie that is not 64 characters, when received, then it is ignored.

</details>

## Diagrams

### System context

A visitor returns to a household using a browser-held credential.

![System context — Identify a browser household](diagrams/c4-context.png)

### Containers

The feature spans the Angular application, the HTTP API and relational storage. The household row holds the private state.

![Containers — Identify a browser household](diagrams/c4-container.png)

### Components

`BrowserSession` hashes the candidate token and `OpenHouseholdHandler` decides whether to create a row.

![Components — Identify a browser household](diagrams/c4-component.png)

### Class structure

The raw token travels in the cookie while its digest identifies the row.

![Class structure — Identify a browser household](diagrams/class-structure.png)

### Behaviour — Issue a secret

The server commits a row keyed by the digest before sending the cookie.

![Behaviour — Issue a secret — Identify a browser household](diagrams/sequence-issue-a-secret.png)
