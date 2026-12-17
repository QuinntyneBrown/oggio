# Check the Oggio score

The public [score design](../detailed-designs/recommendations/compute-the-oggio-score/README.md) covers the engine and the later review and family journeys. The checks here cover the discovery command and its storage. They use fictional publishers, model responses and SQLite. A configured publisher and rating service remain operational prerequisites. The [review checks](#check-review-and-the-admin-screens) add the nightly schedule and the Admin screens. Public screens and Admin decisions have their own checks to come.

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

## Check review and the Admin screens

Run `dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~EventScoreReview|FullyQualifiedName~AdminScoreApi"`, `node --test tools/pipeline.test.mjs` and, from `frontend`, `npx playwright test admin-score`. The browser cases use a fictional catalogue.

| Criteria | Check | Expected result |
|---|---|---|
| L2-124.1–.2, .5 | [Publishing and holding](../../backend/tests/Oggio.Tests/EventScoreReviewTests.cs) | A change of 14 goes live. A change of 15 either way is held behind the earlier number. A later result within 14 clears the hold and records it. |
| L2-124.3–.4 | The same file, first number and override cases | A first number publishes at once. An override stays live and is listed for review when the engine is 15 or more away. |
| L2-124.6 | [Admin reads](../../backend/tests/Oggio.Tests/AdminScoreApiTests.cs) and [times](../../frontend/e2e/specs/admin-score.spec.ts) | Each run updates the score time, shown as day and 24-hour clock in Toronto time. |
| L2-124 schedule | [Nightly job](../../tools/pipeline.test.mjs) | One scheduled job runs `--score-events` each night, apart from the web application, and releases update its image. |
| L2-128.1–.5 | [Events list](../../frontend/e2e/specs/admin-score.spec.ts) | From LG a score column, below it a badge in the summary. Overridden, held and New states, the Score review filter, both ways to the score page, and no sideways scroll from 320 px. |
| L2-129.1–.4, .6–.7 | The same file | Images and Score tabs, the three score sources, weighted breakdown, newest-first history, loading, retry and unavailable states, and the LG and SM layouts in both themes with axe. |
| L2-129.5 | The same file and the [API](../../backend/tests/Oggio.Tests/AdminScoreApiTests.cs) | Re-score reports no change, a new score or a held change. A failure keeps the live number and offers Retry. Writes need the admin header. |

## Check admin decisions

Run `dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~AdminScoreDecision` and, from `frontend`, `npx playwright test admin-score-decisions`.

| Criteria | Check | Expected result |
|---|---|---|
| L2-129.5 | [Decision screens](../../frontend/e2e/specs/admin-score-decisions.spec.ts) | Override score and Re-score now are both disabled while a re-score runs. |
| L2-130.1–.5, .7, .9 | The same file | The sheet starts from the override, engine score or 70. A short reason is refused with its message. A failed save keeps number and reason. Saving publishes, announces and clears a hold. Bottom sheet on a phone, centred from MD. |
| L2-130.6, .8 | [Decision API](../../backend/tests/Oggio.Tests/AdminScoreDecisionTests.cs) | Out-of-range, fractional, short and long input is refused as a problem response. Control characters are removed. Owners and Editors may write. Signed-out and removed accounts get 401. |
| L2-131.1–.5 | Both files | The dialog names both numbers, Keep and Escape change nothing, failure leaves the override live, and history keeps the override and the revert. Another admin may revert. |
| L2-132.1–.5 | Both files | The notice states the direction, numbers and cause. Accept publishes once. Set my own clears the hold. A second decision gets 409 and the first stands. |

## Check the family screens

Run `dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~FamilyScore` and, from `frontend`, `npx playwright test family-scores`.

| Criteria | Check | Expected result |
|---|---|---|
| L2-120.1–.5 | [Family screens](../../frontend/e2e/specs/family-scores.spec.ts) | 85, 84, 60 and 59 get their verdicts and marks. New has no number. The accessible name states the number and verdict. |
| L2-122.6, L2-126.1–.6 | The same file | Five factors in weight order with bars, reasons, the AI line, source count and date. Bottom sheet on a phone, centred from MD. Escape returns focus to the score. |
| L2-125.1–.7 | The same file and [the family API](../../backend/tests/Oggio.Tests/FamilyScoreTests.cs) | Today and Welcome show the short word; Ahead, day details and search show the number. A held number and the admin's name never leave the server. Plans shows no score. |

## Check recommendations and operations

Run `dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~ScoreRecommendation|FullyQualifiedName~ScoreOperations"`.

| Criteria | Check | Expected result |
|---|---|---|
| L2-127.1–.4 | [Recommendations](../../backend/tests/Oggio.Tests/ScoreRecommendationTests.cs) | At 59 an event is picked only for a shared interest and stays in search. 60 and New change nothing. A held number never decides. Today repeats byte for byte. |
| L2-133.1–.6 | [Operations](../../backend/tests/Oggio.Tests/ScoreOperationsTests.cs), [decisions](../../backend/tests/Oggio.Tests/AdminScoreDecisionTests.cs) and [screens](../../frontend/e2e/specs/family-scores.spec.ts) | Each change records both numbers, the engine's, reason, admin and time. Families get no private field. Admin routes need a session and origin and are not stored. Re-score is limited. Markup shows as words. |
| L2-134.1–.5 | [Operations](../../backend/tests/Oggio.Tests/ScoreOperationsTests.cs), [deadline](../../backend/tests/Oggio.Tests/AdminScoreApiTests.cs) and [job](../../tools/pipeline.test.mjs) | No page calls the model. A run of 300 isolates one failure, logs counts alone and stops inside 440 seconds. Re-score ends at 30 seconds. Over budget, only new facts are rated. |

The timings use a model that answers at once. Measure the configured model's throughput after it is set up: four events are rated at once, and a run stops asking after 440 seconds.

## Configure an isolated run

Use a migrated catalogue with fictional events. Set `LocalDatabase` to a disposable SQLite file and leave `ConnectionStrings__Sql` empty. Run `dotnet run -c Release --project backend/src/Oggio.Discovery -- --score-events`. The scoring command runs independently of the source refresh and accepts no household or search switches.

- Configure `Scoring__Feeds__0__Url` and `Scoring__Feeds__0__Terms` as public HTTPS URLs without user information, query or fragment. Set `Approved`, `AutomaticReading` and `Reuse` under the same prefix only after reviewing the publisher’s terms for this purpose. Each must be true. Number additional feeds consecutively. Approving a source for events leaves scoring off.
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

## Enable the nightly job

Pass `scoringConfig` to the Bicep deployment with `env` entries for the `Scoring__` settings above and `secrets` entries that point at Key Vault for the rating key. The template then creates the `score-{suffix}` job at 08:00 UTC and gives the same settings to the API for **Re-score now**. Without it neither scores anything.
