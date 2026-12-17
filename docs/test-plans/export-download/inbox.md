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

The check runs the application in process against isolated SQLite storage with simulated sign-ins. It starts the regular one-minute export worker and sends through the SMTP client. A monotonic stopwatch measures from each request through the first observation of its message, polling the inbox every 250 ms. The fixture advances its clock between sign-in groups and between download groups, outside measurement, because all clients share one address. The timing includes the worker wait. Follow the [relay and sender checks](../../deployment.md#family-emails) before turning exports on in production.

## Coverage

| Criteria | Evidence |
| --- | --- |
| L2-211.1–8 and L2-215.1–6 | [Account states](../../../frontend/e2e/specs/your-data.spec.ts) cover focus, feedback, duplicates, errors, retries and returning to the page. [Account traffic](../../../frontend/e2e/specs/your-data-quality.spec.ts) and the [API tests](../../../backend/tests/Oggio.Tests/ExportTests.cs) check the status response. |
| L2-212.1–10 | [File checks](../../../backend/tests/Oggio.Tests/ExportTests.cs) and [field checks](../../../backend/tests/Oggio.Tests/ExportDetailTests.cs) cover isolation, omitted secrets, empty arrays, plans, dates, filename, version and size failure. |
| L2-213.1–6 | The timed check above covers the SMTP handoff and owner redemption. [Request and job tests](../../../backend/tests/Oggio.Tests/ExportTests.cs) exercise duplicate requests, a failed sender, the daily cap, encrypted storage, token hashing and expiry. |
| L2-213.7–9 | The same tests check cleanup, the account response and the structured audit fields across request, send and download. [Deletion tests](../../../backend/tests/Oggio.Tests/DeleteAccountTests.cs) cover removing the file with the account. [Deployment checks](../../../backend/tests/Oggio.Tests/OperationsChecksTests.cs) restrict mail slot reservations to the API. |

## From the email to one completed download

On 16 December 2026 the expanded inbox check passed with 20 messages (p95 60.24 seconds, maximum 60.30 seconds). Each signed-in owner read file details without consuming the link, downloaded the matching file and received 404 on replay. It passed again on 17 December 2026, when the email took the look of its [design](https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=aQ8ubYwBrzPzDynCHkE7CT) (p95 and maximum 60.38 seconds).

| L2-214 criteria | Evidence |
| --- | --- |
| 1–2 | The inbox check above verifies the display name and addresses, exact copy, subject, untracked fragment link, single button, account link, the wordmark as the only picture, and absence of a tracking pixel, file data or unsubscribe controls. [Browser checks](../../../frontend/e2e/specs/emails.spec.ts) hold its look to the [mock](../../mocks/notifications/export-email/default.html). [Email and audit tests](../../../backend/tests/Oggio.Tests/ExportTests.cs) check the token stays out of application records. |
| 3–5 | [Browser checks](../../../frontend/e2e/specs/export-download.spec.ts) open the link, remove the fragment, wait for an explicit action, use the keyboard to sign in, clear tab storage on return and reject a ten-minute-old attempt. The same page covers both themes, axe and 320 px reflow. |
| 6–7 | [Server checks](../../../backend/tests/Oggio.Tests/ExportTests.cs) exercise concurrent posts, the attachment headers, cleanup and indistinguishable 404s for wrong-owner, unknown, expired and used tokens. |
| 8 | `CuttingTheCompressedTransferBeforeItsLastByteAllowsOneRetry` fails the write of the final gzip trailer byte outside compression. The claim clears and the file and hash survive. Exactly one retry succeeds. Completion measures what the server sent. A browser closing after that point cannot restore the link. |
| 9 | [Shell checks](../../../backend/tests/Oggio.Tests/StaticTests.cs) verify no-store, no-referrer and noindex on the actual fallback response. The browser also checks the robots meta element. |

For the remaining part of criterion 1, use an approved test recipient on the configured relay. Check the receiving system’s authentication results for SPF and DKIM with aligned domains and a DMARC pass for the visible sender. Record only the verdicts and domains. Keep the raw message and token out of evidence. Loopback SMTP cannot certify these results.
