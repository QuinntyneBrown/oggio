# See why it fits

The [journey](../journeys.md) covers the four [L2-048 criteria](../specs/L2.md#l2-048-reasons). Each pick explains the trip and, when applicable, names the most recent plan it follows.

## Check the wording

From the repository root, run the [formatter tests](../../backend/tests/Oggio.Tests/ReasonTextTests.cs) and [API walkthrough](../../backend/tests/Oggio.Tests/ReasonApiTests.cs) with the [local prerequisites](../../README.md#local-use).

```sh
dotnet test backend/tests/Oggio.Tests -c Release --filter "FullyQualifiedName~ReasonTextTests|FullyQualifiedName~ReasonApiTests|FullyQualifiedName~RankingTests"
```

| Criterion | Example | Expected result |
|---|---|---|
| 1 | Leo likes Swimming and the drive takes nine minutes. | “Leo loves swimming, a 9-minute drive away.” Only the first match is named. |
| 2 | No interest matches. | “A 9-minute walk that fits your schedule.” A household with a car sees “drive” in place of “walk”. |
| 3 | An 11:00 swim follows Choir ending at 09:00 and Leo’s Ballet ending at 10:00. | The reason ends with “It starts after Leo's Ballet.” Changing Ballet to Piano for Everyone gives “It starts after Piano.” Removing it restores Choir at the inclusive two-hour boundary. |
| 4 | The title includes markup, punctuation or a long word with combining characters. | The reason stays plain, contains one or two sentences and uses at most 135 characters. The full plain title remains in `afterPlan`. |

Repeat the timing check at two hours and one minute and across local midnight. Neither case should mention the earlier plan. The tests also exercise daylight-saving transitions in Toronto.

## Check the screens

From `frontend`, run the [browser checks](../../frontend/e2e/specs/reasons.spec.ts) against a production build.

```sh
npm run build
npm run e2e -- reasons.spec
```

1. At 320 and 1280 pixels, read the lead and second cards on Today. Each reason follows the outing details and comes before verification. Check the accessibility tree for “Why it fits” and confirm the decorative mark stays silent.
2. Open Ahead. The first date shows “After Ballet”. The next date shows the complete rehearsal title even when the prose is shortened. A plan attached only to the second pick leaves the date without a tag.
3. Select **Next 30 days** and use Enter to select the rehearsal date on the calendar. Check the explanation, the listing link and the absence of horizontal scrolling. On a quiet Today, tomorrow’s preview also identifies the explanation to screen readers.

The browser fixtures control layout and wording. The API tests independently verify how plan edits change the result in Today and both forecast ranges.
