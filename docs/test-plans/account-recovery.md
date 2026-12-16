# Account deletion and recovery

Use fictional accounts in an isolated database. The [recovery runbook](../deployment.md#recovery) applies to a side-by-side point-in-time restore. It requires the original database to remain available. A recovery copy cannot supply its own missing history.

## Reproduce

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release \
  --filter 'FullyQualifiedName~DeleteAccountTests|FullyQualifiedName~DataSafeguardTests|FullyQualifiedName~RecordsPrivacyTests|FullyQualifiedName~MigrationTests' \
  --logger 'console;verbosity=detailed'
```

[AnOlderCopyReplaysSourceDeletionsAtomicallyAndCanBeCheckedAgain](../../backend/tests/Oggio.Tests/DeleteAccountTests.cs) creates two households, a one-off skating plan and an encrypted-file placeholder. It copies the SQLite database before deleting Maya’s account. The original database supplies the deletion record. An injected failure at the account row rolls back earlier writes. A clean replay removes the account, file and household including the plan, preserves Omar’s rows and copies the original deletion time. A second replay removes zero accounts. A snapshot that still holds an account absent from the source after the ledger expires fails reconciliation.

[SQL Server coverage](../../backend/tests/Oggio.Tests/MigrationTests.cs) uses two separate, randomly named databases on GitHub’s disposable SQL Server. A local run without `OGGIO_TEST_SQL` does not exercise that provider. The [API and worker configuration](../../backend/src/Oggio.Infrastructure/DataServices.cs) refuses the recovery database name. The operator command rejects a missing or incorrect source and writes only to the reserved copy on the same server.

## Evidence on 16 December 2026

Read-only Azure checks showed 14-day point-in-time retention, transparent data encryption enabled and no weekly, monthly or annual long-term retention. The live database was not restored. The 35-day record contains only an internal account ID and deletion time. It shares storage with the one-day retry digests using a separate key prefix that cannot match a SHA-256 digest. The recovery command never copies retry digests from the original.

[Load checks](../../backend/tests/Oggio.Tests/DataSafeguardTests.cs) used ten children and thirty weekly plans in each of 25 local households. After five warmups, the 19th fastest of the remaining 20 requests took 2.8 ms for deletion and 1.1 ms for export queuing. These timings cover the local HTTP test host and SQLite.

| Criteria | Checks |
| --- | --- |
| L2-210.1–7 | [Your data](../../frontend/e2e/specs/your-data.spec.ts), [page requests](../../frontend/e2e/specs/your-data-quality.spec.ts) and [the dialog](../../frontend/e2e/specs/delete-account.spec.ts) cover order, labels, activation and anonymous traffic. The download action needs the configured export service. |
| L2-216.1–6 and L2-217.1–7 | [Dialog scenarios](../../frontend/e2e/specs/delete-account.spec.ts) cover cancel, initial focus, busy, failure and retry, session expiry, completion, phone and tablet layouts, both themes and axe. |
| L2-218.1–6 | [Two-account tests](../../backend/tests/Oggio.Tests/DeleteAccountTests.cs) check record counts, cookie expiry, the second browser, sign-up after closure, queued and in-flight exports, old links and retry keys. |
| L2-218.7–10 | Replay and timing checks above, transactional rollback and the deletion audit test cover retention, counts including one-off plans, a salted session reference and exclusion of names and addresses. |
| L2-219.1–6 | [Household tests](../../backend/tests/Oggio.Tests/HouseholdRecordsTests.cs) and [record isolation](../../backend/tests/Oggio.Tests/RecordsPrivacyTests.cs) exercise the separate erasure scopes and the unaffected family. |
