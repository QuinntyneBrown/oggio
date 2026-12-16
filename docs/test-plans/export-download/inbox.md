# Request an export and download it from an isolated inbox

Run from the repository root with .NET 10 and Mailpit (verified with v1.35.1). Use a fresh, empty, in-memory instance without forwarding or relaying. Bind both listeners to loopback. Stop Mailpit when finished to discard the messages.

```sh
mailpit --listen 127.0.0.1:18955 --smtp 127.0.0.1:18956 \
  --smtp-allowed-recipients '^export-[0-9]+@example[.]test$' --disable-version-check
```

In a second terminal run

```sh
OGGIO_EXPORT_INBOX=1 dotnet test backend/tests/Oggio.Tests -c Release \
  --filter FullyQualifiedName~TimedExportsReachOnly --logger 'console;verbosity=detailed'
```

On 16 December 2026 all 20 fictional families received a single message from `account@oggio.ca`. The 19th fastest receipt took 60.22 seconds (p95). The slowest took 60.25 seconds. Each message held the same link in HTML and plain text. All 20 owners opened the right gzip file. All 20 replays returned 404.

The check runs the application in process against isolated SQLite storage with simulated sign-ins. It starts the regular one-minute export worker and sends through the SMTP client. A monotonic stopwatch measures from each request through the first observation of its message, polling the inbox every 250 ms. The fixture advances its clock between sign-in groups and between download groups, outside measurement, because all clients share one address. The timing includes the worker wait. Production mail stays off pending the [relay and sender checks](../../deployment.md#family-emails).

## Coverage

| Criteria | Evidence |
| --- | --- |
| L2-211.1–8 and L2-215.1–6 | [Account states](../../../frontend/e2e/specs/your-data.spec.ts) cover focus, feedback, duplicates, errors, retries and returning to the page. [Account traffic](../../../frontend/e2e/specs/your-data-quality.spec.ts) and the [API tests](../../../backend/tests/Oggio.Tests/ExportTests.cs) check the status response. |
| L2-212.1–10 | [File checks](../../../backend/tests/Oggio.Tests/ExportTests.cs) and [field checks](../../../backend/tests/Oggio.Tests/ExportDetailTests.cs) cover isolation, omitted secrets, empty arrays, plans, dates, filename, version and size failure. |
| L2-213.1–6 | The timed check above covers the SMTP handoff and owner redemption. [Request and job tests](../../../backend/tests/Oggio.Tests/ExportTests.cs) exercise duplicate requests, a failed sender, the daily cap, encrypted storage, token hashing and expiry. |
| L2-213.7–9 | The same tests check cleanup, the account response and the structured audit fields across request, send and download. [Deletion tests](../../../backend/tests/Oggio.Tests/DeleteAccountTests.cs) cover removing the file with the account. [Deployment checks](../../../backend/tests/Oggio.Tests/OperationsChecksTests.cs) restrict mail slot reservations to the API. |
