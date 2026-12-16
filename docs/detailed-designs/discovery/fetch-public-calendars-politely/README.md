# Fetch public calendars politely

## Overview

A conditional fetch lets a publisher confirm a previous calendar without sending the full body. Publisher restrictions govern every request.

## Description

`PoliteFetcher.Read` checks approval and HTTPS, then retrieves robots rules with the Oggio agent. A missing robots file permits the request. Other unsuccessful policies and explicit disallow rules stop it. Active Mississauga's host is the one named exception: its robots.txt redirects to the vendor's marketing site, so the fetcher treats the policy as missing and never follows the redirect. Its catalogue search is also the only request sent as a POST. A singleton host map enforces the larger of 10 s and the specified delay.

`DataServices` disables cookies and redirects, caps buffered responses at 4 MiB and sets a 30 s timeout. A prior tag or modification date enables a conditional request. The target treats a JSON-LD noindex directive as refusal before replacing an existing snapshot. The current parser yields an empty result for that directive.

**Implementation references** — [RefreshHandler.cs](../../../../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs) · [PoliteFetcher.cs](../../../../backend/src/Oggio.Infrastructure/Discovery/PoliteFetcher.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-055`](../../../specs/L2.md#l2-055-polite-fetching) | `L1-012` | Given any feed, when fetched, then robots.txt is requested first with user agent `Oggio/1.0 (family activities; public calendars)`. A disallow for Oggio, or a non-success response other than 404, declines the source. The one exception is a host named in the fetcher whose robots.txt answers with a redirect to another site: that host has no policy of its own, the redirect is never followed, and requests proceed. |

<details>
<summary>L2-055: Polite fetching · Implemented in the spec baseline</summary>

1. Given any feed, when fetched, then robots.txt is requested first with user agent `Oggio/1.0 (family activities; public calendars)`. A disallow for Oggio, or a non-success response other than 404, declines the source. The one exception is a host named in the fetcher whose robots.txt answers with a redirect to another site: that host has no policy of its own, the redirect is never followed, and requests proceed.
2. Given `Crawl-delay: 30`, when the feed is fetched, then at least 30 s separate requests to that host. With no or a smaller value, at least 10 s do.
3. Given a 3xx response, when fetched, then the redirect is not followed and the source is declined.
4. Given a response over 4 MiB, or no response within 30 s, when fetched, then the source fails without storing partial data.
5. Given a previous ETag or Last-Modified, when refetched, then `If-None-Match` / `If-Modified-Since` are sent.
6. Given `X-Robots-Tag: noindex`, or `<meta name="robots" content="noindex">` for jsonld, when fetched, then the source is declined.
7. Requests are GET. The one exception is the reviewed catalogue search of a `local-activenet` source, which the publisher only answers as a POST. It carries the search filter and page number, and no cookie, token or account.

</details>

## Diagrams

### System context

The publisher sets access rules that constrain Oggio’s background requests.

![System context — Fetch public calendars politely](diagrams/c4-context.png)

### Containers

The Discovery job boundary contains `RefreshHandler` and `PoliteFetcher`.

![Containers — Fetch public calendars politely](diagrams/c4-container.png)

### Components

`PoliteFetcher` evaluates publisher policy and waits before sending validators.

![Components — Fetch public calendars politely](diagrams/c4-component.png)

### Class structure

The fetcher keeps host delays across calls while each snapshot supplies its own HTTP validators.

![Class structure — Fetch public calendars politely](diagrams/class-structure.png)

### Behaviour — Respect publisher policy

The job checks access before requesting any calendar data.

![Behaviour — Respect publisher policy — Fetch public calendars politely](diagrams/sequence-respect-publisher-policy.png)
