# Delivery limits and morning performance

[Design](../../detailed-designs/account/schedule-the-morning-email/README.md) · [Email receipt](README.md) · [Chrome delivery](../push-notifications/README.md)

## Simultaneous morning work

On 16 December 2026 the [queue test](../../../backend/tests/Oggio.Tests/MorningQueueTests.cs) gave 10,000 distinct fictional accounts and households the same Toronto send time, consent from the day before and a checked swim listing. The test uses local SQLite, the normal Today handler, message builders, signed unsubscribe headers and an in-process recipient. The scheduler clock stays at 07:00 during the sweep. A separate stopwatch measures elapsed time, excluding fixture setup.

| Run | Handed to test sender | Waiting in database | Elapsed |
| --- | ---: | ---: | ---: |
| Original worker | 100 | 0 | 1.85 s |
| Queue before throttling | 100 | 9,900 | 3.25 s |
| Shared limit across workers | 100 | 9,900 | 3.63 s |

The last result bounds both the 95th percentile and the maximum preparation time for this workload. Each queued row represents a completed build. It holds only the account key, kind, date and status. A new worker rebuilds fresh content before sending. A preference change cancels waiting work in the same transaction. Address changes take effect on the next attempt.

**Release constraint.** L2-196.4 measures preparation and queueing. L2-184.5 measures actual handoff over a month. At 100 messages a minute, 10,000 simultaneous deliveries require 100 one-minute batches. The 30-minute retry cutoff will skip outstanding messages. Keep delivery disabled pending capacity and provider review. No production mail was sent in these checks.

## Account performance

Two clean Angular production builds used the same sources and dependencies. The control removed the MorningPick import, component registration and its guarded element from the account page. Find the output for `projects/oggio/src/app/account/account.ts` in `dist/oggio/browser-stats.json` and gzip that JavaScript file with Node's `gzipSync` defaults. Before the change the increment was 12,333 − 9,231 = 3,102 bytes. Sharing the heading, preference state and account message component reduced it to 12,326 − 9,341 = 2,985 bytes (2,979 at compression level 9), including the saving indicator. This is the section increment. The whole account route has a separate budget in L2-180.

Five [cold browser runs](../../../frontend/e2e/specs/morning-cold.spec.ts) at 390 × 844 with cache disabled, 4× CPU slowdown, 150 ms latency, 1.6 Mb/s down and 750 kb/s up each requested preferences once while the account response was held. The switch was checked and marked busy after 21, 9, 17, 14 and 24 ms with PATCH still held. These are simulated mobile conditions with fictional API responses.

## Criterion map

| Criteria | Evidence and remaining checks |
| --- | --- |
| L2-193.1–3, 5–8 | [Choices](../../../backend/tests/Oggio.Tests/EmailPreferencesTests.cs), [safeguards](../../../backend/tests/Oggio.Tests/DeliverySafeguardTests.cs), [push](../../../backend/tests/Oggio.Tests/PushTests.cs), [erasure](../../../backend/tests/Oggio.Tests/DeleteAccountTests.cs) and [privacy text](../../../PRIVACY.md) cover consent, minimization, retention and deletion. |
| L2-194.1–5 | Request limits, per-date claims, [lost acknowledgements](../../../backend/tests/Oggio.Tests/MailDeliveryTests.cs), retry, cancellation and restart. Four workers compete for 100 slots. A second worker previously allowed a 21st export. Now 20 exports and 80 other deliveries consume the entire rolling minute, including after a restart. Migration checks exercise SQLite and generate the SQL Server script. Hosted CI exercises a disposable SQL Server. |
| L2-193.4 and L2-194.6–8 | Still need delivery-only terms, retention at most 30 days, tracking off, monitored sender, alignment and complaint/bounce processing. Verify DKIM, SPF and DMARC with a received message. The original listing link required by L2-189.2 conflicts with the Oggio-only rule. |
| L2-195.1–10 | [Layout and focus](../../../frontend/e2e/specs/morning-pick-layout.spec.ts), [changes](../../../frontend/e2e/specs/email-preferences.spec.ts) and [notification states](../../../frontend/e2e/specs/push-notifications.spec.ts) cover sizing, keyboard order, axe and state. With transparent outlines the pixel check failed on all four sides in both themes. With normal outlines each side passed the 3:1 check for the time and three switches. The listening check below covers busy, disabled, the browser hint and both results. |
| L2-196.1–5 | See both measurements above, the no-request check outside My Account, [200 warm GET and PATCH requests each](../../../backend/tests/Oggio.Tests/PushTests.cs) with a 50 ms p95 gate, and the [urgency and expiration checks](../../../backend/tests/Oggio.Tests/DeliverySafeguardTests.cs). |

## Screen reader

On 16 December 2026 we listened to Orca 46.1 with eSpeak NG on Ubuntu 24.04 and headed Chromium using the production build, a fictional account and a blocked notification permission. No real settings changed. With only `aria-busy`, Orca said “on” and “Saved.” without announcing the wait. The switch now has a separate polite live region. Under reduced motion its hint shows a static “…” on [phones](saving-light.png) and [larger screens](saving-dark.png) and the switch changes without a transition.

1. From Email time, Tab through the email switch to Sunday look-ahead and press Space. Delay the preferences PATCH by 3.2 seconds and return 204. Orca said “on”, “Busy”, then “Saved.” once.
2. Start again with the switch off and return 500 instead. Orca said “on”, “Busy”, “off” and “Couldn’t save that. It’s back the way it was.” once. The result took no focus.
3. In browse mode, move down from the email switch to the disabled notification switch. Orca said “Notifications on this device switch off grayed.” followed by “Blocked in this browser. Allow notifications for Oggio in your browser’s site settings.” Orca uses “grayed” for unavailable controls. Tab skips this switch.

## Reproduce locally

```sh
OGGIO_MAIL_LOAD=1 dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~MorningQueueTests --logger 'console;verbosity=detailed'
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release --filter 'FullyQualifiedName~PushTests|FullyQualifiedName~EmailPreferencesTests|FullyQualifiedName~DeliverySafeguardTests|FullyQualifiedName~MorningQueueTests|FullyQualifiedName~MigrationTests|FullyQualifiedName~ExportLoadTests|FullyQualifiedName~MorningEmail|FullyQualifiedName~SundayEmail'
cd frontend
npm run build
npm run e2e -- morning-pick-layout email-preferences push-notifications account-quality signed-in-devices sign-out-others unsubscribe
npm run test:catalog
OGGIO_MAIL_LOAD=1 npm run e2e -- morning-cold --repeat-each 5 --workers 1
```
