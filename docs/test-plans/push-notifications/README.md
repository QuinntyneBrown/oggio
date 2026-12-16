# Push on this browser

Traces to: L2-185, L2-188 and L2-191.

The [default](../../mocks/pages/account/default.html), [asking](../../mocks/pages/account/push-asking.html), [enabled](../../mocks/pages/account/push-on.html), [blocked](../../mocks/pages/account/push-blocked.html) and [unsupported](../../mocks/pages/account/push-unsupported.html) rows keep their copy. Configuration and delivery tests require no changes to the [switch](../../design-system/components/switch.html), preference row, busy state or [notification](../../mocks/notifications/push-notification/default.html).

## Independent Chrome profiles

Run this opt-in check only with Chrome installed and network access to its push service. It launches two fresh headless profiles, uses only a fictional identity on the loopback family host, grants notifications to that local origin and registers real endpoints. It leaves existing profiles alone. The host generates an ephemeral P-256 pair for the test and uses a reserved test address. No endpoint, private key or subscription secret belongs in an artifact.

```sh
cd frontend
npm run build
npm run e2e -- -c e2e/chrome-push.config.ts
```

On 16 December 2026, [the Chrome test](../../../frontend/e2e/chrome-push/device.spec.ts) failed with the switch missing on the ordinary unconfigured host. With the isolated signing pair, two Chrome 159.0.8154.60 profiles signed in to the same account. Neither had loaded a worker on entry. Space on each switch registered a real subscription and received HTTP 204 from the API. The on state survived reload. Signing out removed the first subscription and left the second on. Turning off the second returned 204 and removed it. The test also exposed an ambiguous sign-out locator when two devices were present. The page object now distinguishes local sign-out from signing out other devices.

## Delivery and replacement

A separate manual check used a fresh Chrome profile, the built [worker](../../../frontend/projects/oggio/public/push-worker.js) on loopback, a fresh server-only key pair and [WebPush.Build](../../../backend/src/Oggio.Api/Push/WebPush.cs) from the Release API. The recipient was this profile alone. For each synthetic payload the push service returned HTTP 201. Reading the registration’s notifications after each delivery showed exactly one notification.

| Stage | Title | Body | Tag | Icon | Actions |
|---|---|---|---|---|---|
| First | Today’s pick is ready | Test swim · 11:00 AM | oggio-today | /apple-touch-icon.png | 0 |
| Replacement | Today’s pick changed | Test skate · 1:00 PM | oggio-today | /apple-touch-icon.png | 0 |

The session ended by closing the notification, unsubscribing and unregistering the worker. The address used for this test is fictional. Production needs a verified monitored operator address and its own secret-store key pair. A physical phone tap and the installed iPhone experience were not observed.

## Criterion map

| Criteria | Evidence |
|---|---|
| L2-185.1–6 | [Browser states](../../../frontend/e2e/specs/push-notifications.spec.ts) cover permission only after activation, busy feedback, dismissal, denial, unsupported capability, accessible hints, keyboard and axe. Chrome above checks the granted path. |
| L2-185.7–9 | Chrome above plus [sign-out](../../../backend/tests/Oggio.Tests/AccountSignOutTests.cs) and browser states verify reload, permission changes, opt-out and session isolation. |
| L2-188.1–5, 7–10 | [Preference tests](../../../backend/tests/Oggio.Tests/EmailPreferencesTests.cs) and [push tests](../../../backend/tests/Oggio.Tests/PushTests.cs) check ownership, validation, limits, refresh, sessions, origin, logs and 200 warm GET and PATCH requests each with the 50 ms p95 limit enabled. |
| L2-188.6 and L2-191.1–4 | Push tests cover the two-per-day cap, quiet days, 404/410 cleanup, two retries, decryption, signature and minimal fields. The API incorrectly offered push for an invalid point, a short secret, an unrelated pair and an empty mailto address. All four controls now withhold the key. Contact ownership is a deployment check. |
| L2-191.5–8 | The worker test covers opening or focusing Today, no caching, fallback display and replacement. The two real deliveries above also confirm the tag, icon and zero actions. |

From the repository root, run `OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~PushTests`. For the ordinary offline browser checks run `npm run e2e -- push-notifications morning-pick-layout` in frontend. [Phone](phone.png) and [desktop](desktop.png) show fictional UI states.
