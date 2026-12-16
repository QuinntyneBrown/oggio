# Recognise signed-in devices

[Phone](phone.png) · [Desktop](desktop.png) · [Design](../../detailed-designs/account/list-signed-in-devices/README.md)

## Reproduce the checks

Run at the repository root with the pinned SDK and the frontend dependencies installed.

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release --filter 'FullyQualifiedName~AccountCityTests|FullyQualifiedName~AccountSessionTests|FullyQualifiedName~SessionListTests'
cd frontend
npm run build
npm run e2e -- signed-in-devices sign-out-other account-session
```

On 16 December 2026 all 50 API checks passed, including the 50 ms p95 gate after 30 warmups and 200 measured session reads. All 45 Playwright checks passed. The two [device](../../../frontend/e2e/specs/signed-in-devices.spec.ts) [suites](../../../frontend/e2e/specs/signed-in-devices-quality.spec.ts) use fictional data. Browser accessibility assertions check names and order. The separate listening exercise belongs to L2-208.

| Criteria | Check and expected result |
| --- | --- |
| L2-197.1–4, 8 | The first device is tagged. Rows have a decorative 40 px tile, name and one line for place and time. The section has the only action. Phone and desktop tests check heading placement and keyboard access. |
| L2-197.5–7 | Account session and sign-out tests cover signed-out navigation, one remaining device without an action and a fresh read after sign-out. The device quality suite checks when the request starts. |
| L2-198.1–4 | [AccountSessionTests](../../../backend/tests/Oggio.Tests/AccountSessionTests.cs) cover browser and system combinations, installed Safari, incomplete and unknown agents, and raw storage. [SessionListTests](../../../backend/tests/Oggio.Tests/SessionListTests.cs) cover Brave, desktop and handheld kinds and telemetry. |
| L2-198.5–7 | [AccountCityTests](../../../backend/tests/Oggio.Tests/AccountCityTests.cs) compare the database and response, reject private and unknown addresses, inspect storage, logs and spans and change the address between requests. Only a fresh sign-in changes the city. See the image check below. |
| L2-198.8–9 | The same-name case at 320 px found an empty accessible name before the fix. It now asserts two full names with different places and times, one current tag and a third row with no city or extra separator. |
| L2-199.1–9 | The server clock exercises the five-minute write boundary. The fixed browser clock covers current, future, 4, 5, 59, 60, 119, 1,439 and 1,440 minutes and 29 days. Check the English phrase and ISO time. Thirty idle days remove the row. |
| L2-201.1–5, 8 | SessionListTests verify the exact fields, account isolation, one current device, 401 problem response, cache headers and identical results for an unexpected GET body and query. Ten devices include a tie broken by later sign-in. The eleventh replaces the least recently used device in AccountSessionTests. |
| L2-201.6–7 | The log has no device name or browser signature. TwoHundredWarmReadsMeetTheServerBudget enforces the performance gate above. |
| L2-206.1–7 | Hold the response on each side of 200 ms. Exercise server failure, offline, missing current device, retry focus, one device, stable layout and a single redirect on 401. |

## Offline image check

On 16 December 2026 the [deployment of d1a1cc97](https://github.com/QuinntyneBrown/oggio/actions/runs/49888463392) served all traffic at the time of inspection. The revision had no override for `Accounts__CityDatabase`. The image set it to `/app/cities`. The app user (UID 1654) could read both nonempty maps with networking disabled. The [image check](../../../.github/workflows/verify.yml) checks the configured directory and permissions on each release build.

The immutable Linux image below supplied both files for local tests. The API and sign-in ran locally with a fictional identity. Numeric reference addresses are only lookup inputs. No customer records, live sign-ins or remote location requests are involved.

```sh
set -eu
image=ghcr.io/quinntynebrown/oggio@sha256:3078e826f57ba34b052054242f0391458dbed6a083271657774cf5f99bc186d8
dir=$(mktemp -d)
id=$(docker create --platform linux/amd64 --network none "$image")
trap 'docker rm "$id" >/dev/null; rm -rf "$dir"' EXIT
docker cp "$id:/app/cities" "$dir/maps"
OGGIO_TEST_CITY_MAPS="$dir/maps" dotnet test backend/tests/Oggio.Tests -c Release --filter FullyQualifiedName~AccountCityTests
```

Both sign-ins failed the city assertion when the supplied directory was missing. With the image files all 13 cases passed, including IPv4 and IPv6 lookups returning the stored city through the sessions endpoint. Leaving the variable unset selects the small checked-in fixtures. The [Dockerfile](../../../Dockerfile) verifies the DB-IP archive before extracting either file.
