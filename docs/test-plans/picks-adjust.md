# Picks adjust

Check that a family can make the full round trip and still keep everyone’s weekly plans. The [journey guide](../videos/02-picks-adjust/README.md) maps the eight criteria to the walkthrough.

## Run the acceptance tests

From the project root with the [.NET SDK installed](../../README.md#local-use), run

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~PicksAdjustTests|FullyQualifiedName~FamilyDayTests|FullyQualifiedName~RankingTests|FullyQualifiedName~TodayTests"
```

The [scheduling tests](../../backend/tests/Oggio.Tests/PicksAdjustTests.cs) use fixed times. The [HTTP test](../../backend/tests/Oggio.Tests/FamilyDayTests.cs) saves plans through the API and reads Today, the seven-day forecast and the following Saturday in the thirty-day forecast. It uses the production travel model and catalog with an in-memory household and fixed listings.

| Criterion | Expected result |
|---|---|
| [L2-044](../specs/L2.md#l2-044-exclusion-rules) 1–2 | A 30-minute limit allows 30 minutes and excludes 31. A four-year-old rules out an outing for ages 6–12. |
| L2-044 3 | A Saturday plan from 13:00 to 14:00 blocks a 14:00 outing ten minutes away. A 14:25 start fits exactly with the default buffer. |
| L2-044 4 | A check at 23:59 the previous local day cannot verify Today. A future outing can still qualify with that check. |
| L2-044 5 | At 10:50 an 11:00 start works ten minutes away and fails fifteen minutes away. |
| [L2-049](../specs/L2.md#l2-049-plan-buffer-and-who-goes) 1 | Blank or unknown locations reserve 15 minutes before and after the plan. |
| L2-049 2 | A matched city or postal code reserves the whole walk or drive on both sides. The outing limit never shortens that time. |
| L2-049 3 | Leo’s piano lesson can exclude Mia’s swim. Editing or removing the lesson changes the next response for the entire household. |

## Try a location change in the app

Start the [local app with sample picks](../../README.md#local-use). Use a Toronto household with one car, a 30-minute limit, Mia who likes swimming, and Leo. Choose a weekday in the next six days so the check works at any time of day. In **Ahead**, choose **Next 30 days** and open that date. **Family splash** finishes at noon, seven minutes from home.

In **Plans**, add a piano lesson for Leo on that weekday ending at 13:00. Save each change below, then reopen the date under **Next 30 days**. Check the same weekday next week too. Other weekdays should be unchanged.

| Lesson start | Where | Expected result for Family splash |
|---|---|---|
| 12:22 | Blank | Offered. The family returns at 12:07, exactly 15 minutes before piano. |
| 12:21 | Studio Mouvement | Excluded. The unknown place still requires 15 minutes. |
| 12:21 | Toronto | Offered. The trip to piano takes four minutes. |
| 12:21 | North York | Excluded. The trip to piano takes 34 minutes. |
| 12:41 | North York | Offered. The 34-minute trip fits exactly. |
| 12:40 | M2N | Excluded. The same trip is one minute short. |

Remove the plan and confirm **Family splash** returns. To check **Today** too, repeat with today’s weekday before 10:53 Toronto time. After 10:53 the family has already missed the departure.
