# Picks adjust

Check that a family can make the full round trip and still keep everyone’s weekly plans. The [journey guide](../videos/02-picks-adjust/README.md) maps the eight criteria to the walkthrough.

## Run the acceptance tests

From the project root with the [.NET SDK installed](../../README.md#local-use), run

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~PicksAdjustTests|FullyQualifiedName~FamilyDayTests|FullyQualifiedName~RankingTests|FullyQualifiedName~TodayTests|FullyQualifiedName~TodayPlan"
```

The [scheduling tests](../../backend/tests/Oggio.Tests/PicksAdjustTests.cs) use fixed times. The [HTTP test](../../backend/tests/Oggio.Tests/FamilyDayTests.cs) saves plans through the API and reads Today, the seven-day forecast and the following Saturday in the thirty-day forecast. It uses the production travel model and catalog with an in-memory household and fixed listings.

| Criterion | Expected result |
|---|---|
| [L2-044](../specs/L2.md#l2-044-exclusion-rules) 1–2 | A 30-minute limit allows 30 minutes and excludes 31. A four-year-old rules out an outing for ages 6–12. |
| L2-044 3 | A Saturday plan from 13:00 to 14:00 blocks a 14:00 outing ten minutes away. A 14:25 start fits exactly with the default buffer. |
| L2-044 4 | A check at 23:59 the previous local day cannot verify Today. A future outing can still qualify with that check. |
| L2-044 5 | At 10:50 an 11:00 start works ten minutes away and fails fifteen minutes away. |
| L2-044 6 | With an 11:00–12:00 swim in today’s plans ten minutes away, an 11:30 outing is excluded and the swim stays. A 12:20 start fits and 12:19 does not. [Through the API](../../backend/tests/Oggio.Tests/TodayPlansTests.cs), the next qualifying outing replaces the clashing pick on Today, while Ahead and search are unchanged. |
| L2-044 7 | Another date is judged with its own weekly plans, never with today’s one-off plan. An evening without the children ignores the age range and the need for a child, and still applies travel and plans. No carousel uses this rule yet. |
| [L2-049](../specs/L2.md#l2-049-plan-buffer-and-who-goes) 1 | Blank or unknown locations reserve 15 minutes before and after the plan. |
| L2-049 2 | A matched city or postal code reserves the whole walk or drive on both sides. The outing limit never shortens that time. |
| L2-049 3 | Leo’s piano lesson can exclude Mia’s swim. Editing or removing the lesson changes the next response for the entire household. |

## Try a schedule change in the app

Start the [local app](../../README.md#local-use) and open **Ahead → Next 30 days**.
Choose an upcoming listing and note its weekday, time and venue. In **Plans**,
add a weekly commitment that overlaps that outing. Reopen the date and confirm
the outing disappears. Remove the commitment and check again while the listing
is still current. If no local listings qualify, use the fixed-clock tests above
to check the travel and scheduling boundaries.
