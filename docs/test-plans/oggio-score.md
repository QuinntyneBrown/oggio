# Check the Oggio score

The public [score design](../detailed-designs/recommendations/compute-the-oggio-score/README.md) covers the engine and the later review and family journeys. The checks here cover the discovery command and its storage. They use fictional publishers, model responses and SQLite. A configured publisher and rating service remain operational prerequisites. This change leaves the nightly schedule, public screens and Admin decisions for their own checks.

## Run the acceptance cases

Run `dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~EventScore` at the repository root. The tests migrate an isolated database and pass synthetic HTTP responses through the production crawler and rating adapter.

| Criteria | Check | Expected result |
|---|---|---|
| L2-121.1, .5 | [ConsentPrecedesEvenRobotsAndDuplicatesCountOnceAcrossOrigins](../../backend/tests/Oggio.Tests/EventScoreEvidenceTests.cs) and `DiscoveryUsesTheAdminEventIdentityAndOnlyExplicitlyApprovedFeeds` | Unapproved origins, blocked automation or reuse, insecure terms and query strings cause no requests. Without a permitted feed the command stops before writing. |
| L2-121.2–.3 | [Evidence cases](../../backend/tests/Oggio.Tests/EventScoreEvidenceTests.cs) and [storage round trip](../../backend/tests/Oggio.Tests/EventScoreStorageTests.cs) | Two mirrors, repeated listings and a repeated review leave five facts. Each carries an origin and UTC read time. The saved document omits reviewer identity, profile, commercial fields and instructions. |
| L2-121.4, L2-123.6 | [Model input](../../backend/tests/Oggio.Tests/EventScoreRatingTests.cs) and [integer engine](../../backend/src/Oggio.Domain/EventScore.cs) | The rating message equals the projected facts. No browser state, search, administrator identity, payment, partner flag or secret enters the evidence. Only counts and ratings enter the engine. |
| L2-123.1–.3 | [FixedWeightsRoundOnceWithHalvesUp](../../backend/tests/Oggio.Tests/EventScoreTests.cs) | Both vectors give 91 and 53. Single-factor vectors give 35, 25, 15, 15 and 10. A half rounds up. Repeating the calculation with 5–104 sources gives the same result. Four yield no number. |
| L2-123.4 | [NewAtFourThenEngineRunsBeneathOverrideAndPreservesProvenance](../../backend/tests/Oggio.Tests/EventScoreStorageTests.cs) | The override of 84 remains live at four and five sources. Another database context reads the underlying 91 with all ratings, model, prompt and time. A stale write fails. |
| L2-123.5 | [Rejection cases](../../backend/tests/Oggio.Tests/EventScoreTests.cs), [rating validation](../../backend/tests/Oggio.Tests/EventScoreRatingTests.cs) and [failed runs](../../backend/tests/Oggio.Tests/EventScoreStorageTests.cs) | Missing, extra, fractional and invalid ratings fail. Three rejected replies, an outage or a timeout preserve the previous version and data. The next event still runs. |

## Configure an isolated run

Use a migrated catalogue with fictional events. Set `LocalDatabase` to a disposable SQLite file and leave `ConnectionStrings__Sql` empty. Run `dotnet run -c Release --project backend/src/Oggio.Discovery -- --score-events`. The scoring command runs independently of calendar refresh and accepts no household or search switches.

- Configure `Scoring__Feeds__0__Url` and `Scoring__Feeds__0__Terms` as public HTTPS URLs without user information, query or fragment. Set `Approved`, `AutomaticReading` and `Reuse` under the same prefix only after reviewing the publisher’s terms for this purpose. Each must be true. Number additional feeds consecutively. Public-calendar approval alone leaves scoring off.
- Configure `Scoring__Endpoint` for an HTTPS chat service, `Scoring__Model` for its model version and `Scoring__Key` through the environment’s secret provider. Never add a key to a feed, URL or command line. The separate rating client uses bearer authentication. The response carries the five named factor objects in `choices[0].message.content` as JSON text. Each object contains only `rating` and `reason`.
- A publisher supplies a JSON array of facts. Substitute the stable Admin event ID for `show` in this example. Use the original review ID on all mirrors. Only the numeric rating survives. Venue facts accept `step-free`, `parking`, `transit` and `changing-table`. Past runs use distinct dates before the current UTC day.

```json
[
  {"event":"show","kind":"listing","minimumAge":3,"price":12},
  {"event":"show","kind":"venue","facility":"step-free"},
  {"event":"show","kind":"run","date":"2025-01-01"},
  {"event":"show","kind":"run","date":"2025-02-01"},
  {"event":"show","kind":"review","id":"A1","stars":5}
]
```

With no licensed feed the process exits with code 2 before opening the database. A configured empty catalogue reports zero events and calls. For five facts, compare the stored result with the model reply and the formula in [L2-123](../specs/L2.md#l2-123-scoring-engine). Remove one fact and verify **New** with no model call. A failed feed refresh stops the pass before any score changes. A failed model call keeps that event’s previous data. Check counts and failure categories in the output without logging evidence or reasons.

The additive `EventScores` migration leaves earlier releases usable. [SQL permissions](../../infra/permissions.sql) grant discovery read, insert and update access, and the API read access. Apply the grants after migrating the target database as described in [deployment](../deployment.md) before enabling the job.
