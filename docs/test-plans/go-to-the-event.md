# Go to the event

From `frontend`, check the [listing source](../../frontend/projects/components/src/lib/event-card/event-card.spec.ts) and [browser navigation](../../frontend/e2e/specs/listing.spec.ts).

~~~sh
npm run ng -- test components --include=src/lib/event-card/event-card.spec.ts --watch=false
npm run build
npm run e2e -- listing.spec.ts
~~~

The browser test supplies two picks and intercepts both publisher visits locally.

| Criterion | Expected result |
|---|---|
| [L2-039](../specs/L2.md#l2-039-listing-link) 1 | Each card has a **See the listing** link whose accessible name includes the outing title and announces a new tab. Press Enter. The original address opens in a separate tab with no opener and no referrer. Today stays open. |
| [L2-061](../specs/L2.md#l2-061-attribution-on-cards) 1 | Ottawa library cards link to the City of Ottawa licence and credit OpenStreetMap contributors. |
| L2-061 2 | Toronto cards link to the Toronto licence. Both publishers are recognised by hostname, including subdomains. Lookalike names and addresses appearing only in paths do not qualify. |
| [L2-072](../specs/L2.md#l2-072-no-profile-data-to-third-parties) 1 | Neither publisher receives a request before the visitor activates its link. |

In **Ahead**, select **Next 30 days** and open a date with a pick. The same listing and credit rules apply there. With an empty feed store, no listing link appears.
