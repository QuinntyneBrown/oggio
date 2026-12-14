# Azure deployment

**Approval is required before provisioning, publishing an image or deploying.** None of these steps are part of CI.

The [static site](discovery.md#static-site) runs from ordinary file hosting.
Use this option for public event search at the lowest infrastructure cost.
The following Azure setup supports households and personalised picks.

One HTTPS Container App serves Angular, deep links and the API. A scheduled Container Apps Job runs the same image with a different entry point at 10, 12, 16 and 21 UTC. It uses a separate managed identity with no household access. Ingress terminates TLS and redirects HTTP. Probes hit `/health` without waking SQL. The API sends server telemetry to Application Insights using a Key Vault reference. No browser telemetry is installed.

## Budget and limits

- [Azure SQL free tier](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier?view=azuresql) is a proof-of-concept option without an SLA. At rest it costs $0 within the allowance. Each eligible new database includes 100,000 vCore-seconds, 32 GB of data and 32 GB of backup per month. It pauses after 15 minutes idle. The template pauses service for the rest of a month if the free limit is reached. Check eligibility and region before provisioning. Never switch to paid overage as a fallback.
- [Container Apps Consumption](https://learn.microsoft.com/azure/container-apps/billing) scales the API to zero and bills the job while running. Monthly subscription grants are 180,000 vCPU-seconds, 360,000 GiB-seconds and two million requests. The schedule limits SQL wake-ups. Cold starts can be slow.
- Key Vault operations, log ingestion, data transfer, image hosting and excess compute may cost money. Check shared usage and set budget alerts before launch. Azure services can reach the public SQL firewall. Access still requires Entra authentication and database permissions. Review private networking and its extra cost before production.

### Estimate a pilot before enabling it

There are no paid model or search API calls. A 30-day month has 120
scheduled passes. At 60 seconds each, 0.25 vCPU and 0.5 GiB, those jobs
use 1,800 vCPU-seconds and 3,600 GiB-seconds. If every run reaches the 480
second timeout, the example becomes 14,400 vCPU-seconds and 28,800
GiB-seconds before service overhead. Add the separate web workload.

SQL time can dominate even if the job is brief. At a hypothetical 0.5 vCore
minimum, 120 separate 15-minute idle intervals alone mean 54,000 vCore-seconds.
Add active work, memory-based billing, cold starts and interactive use.
Open connections can delay pausing. Check the [serverless billing rules](https://learn.microsoft.com/en-us/azure/azure-sql/database/serverless-tier-overview?view=azuresql)
and the actual minimum and pause settings after provisioning. A free pilot
has no guarantee of a zero-dollar month or production uptime.

Keep `/health` as the probe. Polling household or calendar endpoints for
health can wake the database. The app serves hashed assets with long cache
lives. The public `/toronto-v1.json` and `/calendars/{key}-v1.json` files
have a maximum 15-minute lifetime. The job cancels outstanding publisher
requests after 440 seconds to leave time for shutdown before the 480-second
platform limit. An unfinished feed keeps its previous snapshot until expiry.
Respect Cache-Control and Vary. Never cache `/api/*`.

## After approval

1. Use a subscription where you can deploy resources and assign roles. Install Azure CLI, Azure Developer CLI, .NET 10, Docker, and an Entra-capable sqlcmd. Sign in to both CLIs as the intended Entra user. Run from the repository root.

```sh
azd env new oggio-dev
azd env set AZURE_LOCATION canadacentral
azd env set OGGIO_ADMIN_LOGIN "$(az ad signed-in-user show --query userPrincipalName -o tsv)"
azd env set AZURE_PRINCIPAL_ID "$(az ad signed-in-user show --query id -o tsv)"
azd env set OGGIO_IMAGE disabled
azd provision
```

2. Apply migrations before upgrading either workload. `CalendarRevision` adds nullable `Feeds.CheckedAt` and `CalendarHealth` adds nullable `Feeds.Health`. Older rows stay readable. Each successful refresh populates its timestamp and coverage statistics. Verify the database is on the free tier with AutoPause. Temporarily allow only the migration operator's IP in addition to the Azure services rule. Generate and review the idempotent SQL Server script offline, then run it as administrator and apply the two grants. Use the managed identities' **client** IDs. Remove the temporary IP rule.

```sh
server=$(azd env get-value AZURE_SQL_SERVER)
(cd backend && dotnet tool restore && ConnectionStrings__Sql="Server=tcp:$server;Database=oggio;Authentication=Active Directory Managed Identity" dotnet ef migrations script --idempotent -s src/Oggio.Api -p src/Oggio.Infrastructure -o ../schema.sql)
sqlcmd -G -b -S "$server" -d oggio -i schema.sql
sqlcmd -G -b -S "$server" -d oggio -i infra/permissions.sql -v ApiClientId="$(azd env get-value API_CLIENT_ID)" JobClientId="$(azd env get-value JOB_CLIENT_ID)"
```

3. Build the root Dockerfile for linux/amd64. Use an approved registry and an immutable image reference that Container Apps can pull anonymously. The template creates no registry. A private registry needs an additional pull identity and registry configuration. Only publish after explicit approval. Set `azd env set OGGIO_IMAGE <image-reference>` and run `azd provision` again to enable both workloads. Check the reported origin, `/health`, cold-start behaviour and job logs. Today needs two successful observations of the same event. Check the 7 and 30 day flows, a cold public calendar request, expiry handling, memory, calendar counts and the job duration. Investigate repeated failures or missing data before a snapshot reaches 48 hours. All environments use public feeds. Test data stays in tests.
