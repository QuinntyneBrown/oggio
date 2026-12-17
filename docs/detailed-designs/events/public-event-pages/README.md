# Public event pages

## Overview

A visitor can open an event from a message before joining Oggio. The [visitor page](../../../mocks/pages/event/visitor.html) and [member page](../../../mocks/pages/event/member.html) use the same public facts. Only a separate private request can add the household’s travel time or interests.

## Description

A card supplies the occurrence ID. The server accepts that ID or the last segment of a readable slug. The first 16 hexadecimal characters of the catalogue ID identify a session. Full IDs also work. The feed writer preserves the first title, venue and start for a correction when a single active occurrence has the same listing URL and venue in both snapshots. It checks exact session matches first. A shared schedule URL cannot identify one of several rescheduled sessions unambiguously. Treat those as new sessions rather than sending a family to a guessed match. Finished records that disappear on refresh remain in a page-only list until expiry.

The HTML canonical link, sitemap and Share sheet use the full readable address. A film uses its release number. Event times use the venue’s time zone. Calendar times use UTC so travel across zones does not change the start instant.

The API builds the link preview in the original HTML response. It escapes title and summary, limits images to local paths and excludes query values. A visitor can copy the clean URL even when the browser blocks clipboard access. Email delivery binds a protected first name to the event address for 31 days. Opening a link never places the name in the public HTML or redirects to an external site.

![Page and private requests](diagrams/open.png)

The page index includes recently finished sessions. Each request checks the end plus one calendar month against the current instant. The same check excludes expired entries from the sitemap. Unknown pages return HTTP 404 with noindex. A cancelled or sold-out event still has a page. A finished event takes precedence over both.

![Visibility decisions](diagrams/visibility.png)

## Editorial changes and transfers

The EventDetails primary key combines the occurrence ID and field name. A value is a JSON string. The public projection reads only validated keys and never returns history. A version shared by the rows protects staff edits. An explicit clear keeps a blank value so a later import cannot undo the decision. Save conflicts preserve form contents for review.

![Editorial write and transfer](diagrams/edit.png)

CLI export reads details in the feed snapshot transaction. Import stages Details with its listing. Only winning listings in accepted sources contribute fields. The write transaction fills missing keys and leaves local history behind. In Admin, an owner can explicitly apply details from a checked live file to matching published events. A draft or check alone has no effect.

## Requirements

| Behaviour | Requirements | Verification |
|---|---|---|
| Address, facts, status, preview and privacy | L2-293, L2-294, L2-298, L2-299, L2-301 | [API tests](../../../../backend/tests/Oggio.Tests/EventPageTests.cs) |
| Actions, member and visitor, sharing and layout | L2-295–297, L2-302 | [Browser tests](../../../../frontend/e2e/specs/event-page.spec.ts) |
| Card destinations | L2-300 | [Carousel tests](../../../../frontend/e2e/specs/today-carousels.spec.ts) |
| Optional fields and imports | L2-303, L2-304 | [Admin](../../../../backend/tests/Oggio.Tests/AdminImportUploadTests.cs) and [CLI](../../../../backend/tests/Oggio.Tests/OgImportTests.cs) |

## Rollout

Apply the EventPageDetails migration, then infra/permissions.sql and infra/transfer-roles.sql before deploying the readers. Check anonymous HTML and JSON, member isolation, a live file dry run and an expired event. Roll back readers before removing database objects. Retain editorial rows when reverting the app.
