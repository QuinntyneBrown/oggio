# Azure deployment

**Approval is required before provisioning, publishing an image or deploying.** None of these steps are part of CI.

One HTTPS Container App serves Angular, deep links and the API. A scheduled Container Apps Job runs the same image with a different entry point at 10, 12, 16 and 21 UTC. It uses a separate managed identity with no household access. Ingress terminates TLS and redirects HTTP. Probes hit `/health` without waking SQL. The API sends server telemetry to Application Insights using a Key Vault reference. No browser telemetry is installed.

## Budget and limits

- [Azure SQL free tier](https://learn.microsoft.com/azure/azure-sql/database/free-offer) is a proof-of-concept option without an SLA. At rest it costs $0 within the allowance. Each eligible new database includes 100,000 vCore-seconds, 32 GB of data and 32 GB of backup per month. It pauses after 15 minutes idle. The template pauses service for the rest of a month if the free limit is reached. Check eligibility and region before provisioning. Never switch to paid overage as a fallback.
- [Container Apps Consumption](https://learn.microsoft.com/azure/container-apps/billing) scales the API to zero and bills the job while running. Monthly subscription grants are 180,000 vCPU-seconds, 360,000 GiB-seconds and two million requests. The schedule limits SQL wake-ups. Cold starts can be slow.
- Key Vault operations, log ingestion, data transfer, image hosting and excess compute may cost money. Check shared usage and set budget alerts before launch. Azure services can reach the public SQL firewall. Access still requires Entra authentication and database permissions. Review private networking and its extra cost before production.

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

2. Verify the database is on the free tier with AutoPause. Temporarily allow only the migration operator's IP in addition to the Azure services rule. Generate and review the idempotent SQL Server script offline, then run it as administrator and apply the two grants. Use the managed identities' **client** IDs. Remove the temporary IP rule.

```sh
server=$(azd env get-value AZURE_SQL_SERVER)
(cd backend && dotnet tool restore && ConnectionStrings__Sql="Server=tcp:$server;Database=oggio;Authentication=Active Directory Managed Identity" dotnet ef migrations script --idempotent -s src/Oggio.Api -p src/Oggio.Infrastructure -o ../schema.sql)
sqlcmd -G -b -S "$server" -d oggio -i schema.sql
sqlcmd -G -b -S "$server" -d oggio -i infra/permissions.sql -v ApiClientId="$(azd env get-value API_CLIENT_ID)" JobClientId="$(azd env get-value JOB_CLIENT_ID)"
```

3. Build the root Dockerfile for linux/amd64. Use an approved registry and an immutable image reference that Container Apps can pull anonymously. The template creates no registry. A private registry needs an additional pull identity and registry configuration. Only publish after explicit approval. Set `azd env set OGGIO_IMAGE <image-reference>` and run `azd provision` again to enable both workloads. Check the reported origin, `/health`, cold-start behaviour and job logs. Today needs two successful observations of the same event. No development samples are served in Azure.
