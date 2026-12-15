# Azure deployment

Every commit to `main` that passes its checks is released to Azure. Pull requests never are.

The [static site](discovery.md#static-site) runs from ordinary file hosting and is the cheapest option for public event search. The Azure setup supports households and personalised picks.

One HTTPS Container App serves Angular, deep links and the API. A scheduled Container Apps job runs the same image at 10, 12, 16 and 21 UTC to refresh the calendars. A manual job runs it to apply migrations. The app and the two jobs have separate identities. Probes use `/health`, which never opens the database. No browser telemetry is installed.

## First setup

You need the Owner role on the subscription, admin access to the GitHub repository, Azure CLI, GitHub CLI and PowerShell 7. Wait for a `main` commit to publish an image. Its `verified` commit status holds the digest. The GHCR package must be public.

```powershell
az login
gh auth login
./infra/setup.ps1 -Image ghcr.io/quinntynebrown/oggio@sha256:<digest> -Commit <full commit SHA>
```

The [script](../infra/setup.ps1) creates the resources in [Bicep](../infra/main.bicep), opens the SQL firewall to your address while it adds the [database permissions](../infra/permissions.sql), applies migrations, connects GitHub and loads the calendars. Run it again without arguments after changing the Bicep or the permissions. It keeps the live image and traffic.

GitHub signs in with OIDC from the `production` environment, which accepts only `main`. No Azure secret is stored. Its role can change only the images, traffic and jobs in this resource group. Starting the migration job also gives it that job's schema access.

## Releases

1. [CI](../.github/workflows/commit.yml) checks each new commit on `main`, then publishes the tested image.
2. [Deploy](../.github/workflows/deploy.yml) takes verified commits after the live one, oldest first. It waits for a commit whose checks are unfinished and skips a failed one.
3. It applies any new migrations, creates a revision without traffic, and checks `/health` and a public calendar. It then moves the traffic, updates the discovery job and checks again.
4. If a check fails, it restores both workloads to the previous image. The commit's `release` status shows the reason. The schema is not rolled back.

To rehearse a rollback, run the Deploy workflow with **Rehearse a rollback with the live image**. It releases the live image again, moves traffic, reports the final check as failed and confirms that both workloads return to the previous release. Visitors get the same version throughout.

To retry a failed release, run the Deploy workflow with **Try failed releases again**. To undo a release, revert its commit. For an immediate rollback, choose the previous revision, which stays active:

```sh
az containerapp ingress traffic set -g rg-oggio-prod -n <app> --revision-weight <revision>=100
```

Set the discovery job to the same image. The next passing commit moves both forward again.

## Cost

Retail prices for Canada Central in USD, checked on 14 December 2026.

| Database | Monthly | Notes |
| --- | --- | --- |
| Basic | About $5.40 | 5 DTU and a 2 GB limit |
| **S0** | **About $16.20** | Always on, 10 DTU, 250 GB included |
| Serverless, 0.5 vCore minimum | About $15 for the four daily jobs alone, $228 if never paused | A request after a pause waits for the database to resume |

S0 has a fixed price and no cold start. Move to S1, about $32, if the load alert fires repeatedly. Container Apps, logs, Key Vault and data transfer are billed by use. The app scales to zero, so the first visit after a quiet period is slow.

Subscription owners are emailed at 60% of a $40 monthly budget, when the forecast passes it, and when SQL averages over 80% of its capacity for 15 minutes. Budgets do not stop spending.

## Recovery

SQL keeps 14 days of point-in-time backups in the same region. Restore to a new database, check it, then swap the names:

```sh
az sql db restore -g rg-oggio-prod -s <server> -n oggio --dest-name oggio-restored --time <UTC time>
```

Run the setup script afterwards to confirm permissions. Public calendars need no backup. Start the discovery job to load them again.

## Monitoring

| Question | Where to look |
| --- | --- |
| How long do releases take? | The `release` commit status and the Deploy run summary |
| Is SQL busy? | The database's DTU percentage in Azure Monitor |
| Are calendars current? | The discovery job's execution logs |
| Is the public cache fast enough? | The **Load test** workflow sends 50 requests a second for five minutes. `node tools/load.mjs <calendar URL>` does the same from your computer, but a home connection can be the limit |

Each replica keeps public calendars in memory and checks the database for changes at most every 30 seconds. Responses allow shared caches to keep them for up to 60 seconds. Never cache `/api/*`.

In a local five-minute check with 30,000 sessions, 15,000 requests had a p95 of 17 ms and used 9 SQL reads instead of 30,000. On 15 December 2026 the same load ran against production:

| Client | Failed | p50 | p95 | Max |
| --- | --- | --- | --- | --- |
| GitHub runner | 0 of 15,000 | 33 ms | 102 ms | 6.4 s |
| Home connection | 0 of 15,000 | 49 ms | 387 ms | 1.7 s |

The target is a p95 under 200 ms. The server answered in under 3 ms at p95 during the home run, which points to the network. Two more GitHub runs had a p95 of 117 and 90 ms with no failures. Sampled telemetry suggests about 99.9% fewer SQL reads than without the cache. The app added a second replica under load.

A release with no migration and no queue took 223 to 253 s from commit to live in five samples. That is too few for a true p95. Adding the p95 of 10 `main` check runs (155 s), the slowest handover between workflows (24 s) and the slowest of those five deployments (94 s) gives 273 s, inside the five-minute target. Commits pushed close together wait for each other and can take longer.

On 15 December 2026 a rollback rehearsal in production restored the app and the calendar job about 15 s after the check gave up, which takes 45 s of retries. All 80 health requests during the rehearsal succeeded. On a test branch, a commit with one failing test was marked `verified=failure` and published no image, so there was nothing to release.

The app listens about one second after its container starts.

To repeat the local check:

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release --filter ServesFifty --logger "console;verbosity=detailed"
```
