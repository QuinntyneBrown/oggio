# Recommend theatrical openings

## Overview

A theatrical opening has a date across Canada. A screening has a venue and a start time. Oggio keeps these separate so that a family without a reachable local screening can still learn about a film. A family selects Films for a child or partner during setup or in Household. The youngest child sets the age limit for the whole group.

[Today](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=ngDqcv14QctH82zpaY9pDm) and [Film](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=dsmF7igkgJCgScCJdf8rPS) supply the family flow. [Sources](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=eLm1etPHofcz4bqjUogp3Z), [Add Source](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=u5iD14bue2rhu5NjSrQBEu) and [Film Feed](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=qMgVfiyMxS9HJWzNrTDct5) supply the staff flow. The Canadian adaptation uses domestic certificates and omits streaming, cinema claims and prefilled home data.

## Description

**Acquisition.** The owner opens [Film feed](../../../mocks/pages/admin-film-feed/default.html) at `/jobs/films`. An authenticated GET to `/api/admin/films` returns settings, a masked suffix, run times and a 30-day preview. POST checks and replaces the credential, PUT updates settings and POST to `/run` refreshes. Owner writes carry the same cross-site protections and admin header as source changes. The first successful connection enables publication. A protected token lives separately from the catalogue.

**Release identity.** `TmdbReader` unions positive movie IDs from both Canadian lists. Each list has a 25-page safety limit. The reader bounds concurrency at four and each response at 1 MiB. It takes the earliest date from Canadian limited or general theatrical entries and the strictest recorded cinema certificate. The reader also takes the 40 most popular films of each quarter of the next 365 days, for Canada and the United States, from TMDB’s discover list. Unsupported certificates and adult flags disqualify a card. Once a film has opened, so do a missing rating, runtime or poster. Poster paths accept a single JPEG filename on a fixed image host. The bearer is confined to the API host. Requests carry no household data.

**Storage and recovery.** `FilmRefresh` checks every 15 minutes. A timestamp and version on the access record coordinate scheduled attempts across replicas. A refresh has three minutes. `FilmFeed` saves the catalogue, local poster records and connection in one EF Core commit using versioned `AdminDocument` rows. It removes obsolete posters. A failed replacement leaves the existing token intact. Failed upstream calls retain the last successful snapshot until the next good read (L2-390). A disabled source stays out of Today. The [operator guide](../../../admin-sources.md#canadian-films) describes recovery and the [licence record](../../../licenses/tmdb.md) covers launch conditions.

**Before connection.** Only an absent catalogue selects [reviewed openings](../../../sources.md#oggio-selections-before-connection). They use negative Alberta classification IDs, locally served Oggio artwork, an advisory link and the same matching rules with the three-week window. The link replaces TMDB credit for this source. A saved snapshot, even if empty, disabled or expired, always takes precedence. No refresh or fake check time is recorded for reviewed openings.

**Recommendation.** `GetTodayHandler` builds the timed schedule as before. Only a Films household needs the extra snapshot read. `FilmCatalogue.For` checks the home date, enabled flag, freshness, ceiling and ages. G and PG have no numeric floor. The conservative 14A and 18A floors are 14 and 18. The default ceiling is 14A. By default only opening day qualifies. The weekend option adds the first Saturday and Sunday on or after opening through that week’s Sunday. The three-week option ends after day 21. A release never enters venue verification, route estimation, clash checks, timed plan creation or local pick counts.

**Looking ahead.** `GET /api/films` runs `GetComingFilmsHandler`, which returns the snapshot’s films that open after the home date. `FilmCatalogue.Ahead` keeps the age limits and the feed’s ceiling, but needs no Films interest because the family opened the page. An unrated film has an empty certificate, so it never reaches Today. If only the United States lists a date, `Expected` marks it and the United States rating is dropped. Unrated horror is hidden when the youngest child is under 14. `FilmCatalogue.Days` records how far a snapshot looked, so `FilmRefresh` replaces an older one without waiting a day. [Coming to theatres](../../../mocks/pages/films/default.html) at `/films` groups the list by month.

**Presentation.** `OutingDay.Films` carries independent date-only recommendations. [Today](../../../mocks/pages/today/films.html) places them ahead of carousels and suppresses the quiet-day message when films stand alone. `FilmSummary` formats the date without browser time-zone conversion. [Film](../../../mocks/pages/film/default.html) at `/today/films/:id` rechecks Today so a withdrawn or newly ineligible release disappears. The optional Google search encodes the title and a place entered for that search alone. No search runs until the link opens. Oggio serves the image and credits TMDB on both surfaces. `FilmSummary` draws the row and, with `detail`, the head of the film’s page. The page follows the design’s 8 and 4 columns from 992 pixels. The [parity log](../../../design-parity.md) lists what still differs.

**Verification.** `FilmReaderTests` exercises pagination, regional release evidence and poster isolation. `FilmFeedTests` connects the owner and family HTTP paths through SQLite. `FilmDayTests` checks dates and sibling ages. The Playwright cases in `films.spec.ts`, `films-ahead.spec.ts` and `admin-films.spec.ts` exercise both apps.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| `L2-277` | `L1-031` | Oggio shall refresh a shared Canadian theatrical catalogue from TMDB without sending household information. |
| `L2-278` | `L1-031` | Today shall recommend films by home date, Films interest and the youngest child’s age independently of local outing travel checks. |
| `L2-279` | `L1-031` | The family shall be able to open a film from Today and decide where to watch. |
| `L2-280` | `L1-031` | Authorised staff shall connect, preview, configure and refresh Canadian cinema releases from Sources and Add Source. |
| `L2-317` | `L1-031` | A family shall be able to see films that open in the next 365 days. |

## Diagrams

The family picks a cinema independently of the feed.

![System context](diagrams/context.png)

The two apps share one API. Only the refresh process contacts TMDB.

![Containers](diagrams/containers.png)

The two read paths meet in the Today handler.

![Components](diagrams/components.png)

The date-only record has no venue or showtime fields.

![Domain model](diagrams/classes.png)

Connection and refresh protect the previous snapshot on failure.

![Refresh sequence](diagrams/refresh.png)

Opening a film rechecks eligibility with the current session.

![Today sequence](diagrams/today.png)
