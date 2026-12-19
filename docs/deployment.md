# Azure deployment

Every commit to `main` that passes its checks is released to Azure. Pull requests never are.

One HTTPS Container App serves the two Angular apps and the API. The family site uses the public web root. Only `admin.oggio.ca` serves the separate admin build and its deep links. A scheduled Container Apps job runs the same image at 10, 12, 16 and 21 UTC to read the sources. A manual job runs it to apply migrations. The app and the two jobs have separate identities. Probes use `/health`, which never opens the database. No browser telemetry is installed.

## First setup

You need the Owner role on the subscription, admin access to the GitHub repository, Azure CLI, GitHub CLI and PowerShell 7. Wait for a `main` commit to publish an image. Its `verified` commit status holds the digest. The GHCR package must be public.

```powershell
az login
gh auth login
./infra/setup.ps1 -Image ghcr.io/quinntynebrown/oggio@sha256:<digest> -Commit <full commit SHA>
```

The [script](../infra/setup.ps1) creates the resources in [Bicep](../infra/main.bicep), opens the SQL firewall to your address while it adds the [database permissions](../infra/permissions.sql), applies migrations, connects GitHub and loads the events. Run it again without arguments after changing the Bicep or the permissions. It keeps the live image and traffic.

GitHub signs in with OIDC from the `production` environment, which accepts only `main`. No Azure secret is stored. Its role can change only the images, traffic and jobs in this resource group. Starting the migration job also gives it that job's schema access.

## Admin site

Run `./infra/admin-domain.ps1` to see the DNS targets for the production app that already serves `oggio.ca`. Add the two records at the domain registrar. The `admin` CNAME must point directly to the generated Container App hostname. Put the verification code in the `asuid.admin` TXT record. After both resolve, run `./infra/admin-domain.ps1 -Bind` to request and bind an [Azure managed certificate](https://learn.microsoft.com/en-us/azure/container-apps/custom-domains-managed-certificates). Keep the DNS records in place for renewal.

The release runs the migration job automatically. For an existing installation, apply the new SQL grants after the first admin migration with `./infra/setup.ps1 -PermissionsOnly` as the SQL server's Entra administrator. This uses the recorded deployment identities and closes its temporary firewall rule on exit. Later runs of `setup.ps1` preserve the domain bindings, the admin configuration and the [family account settings](#family-accounts).

### Google sign-in

Register a Google OAuth web client with the exact redirect URI `https://admin.oggio.ca/api/admin/google/callback`. In the Container App, add a [Key Vault reference](https://learn.microsoft.com/en-us/azure/container-apps/manage-secrets) named `admin-google-secret` for its client secret using the API's user-assigned identity. Set these environment variables on the API container. The sign-in service stays disabled until all three are set.

| Setting | Value |
| --- | --- |
| `Admin__Owner` | Verified Google email for the first owner. Bootstrap applies only to an empty directory. |
| `Admin__Google__ClientId` | Google web client ID |
| `Admin__Google__ClientSecret` | Reference to `admin-google-secret` |

For example, from PowerShell with `$appName`, `$ownerEmail` and `$googleClientId` set locally, use

```powershell
az containerapp update -g rg-oggio-prod -n $appName --set-env-vars `
  "Admin__Owner=$ownerEmail" "Admin__Google__ClientId=$googleClientId" `
  "Admin__Google__ClientSecret=secretref:admin-google-secret" -o none
```

To send invitations by email, add `Admin__Smtp__Host`, `Admin__Smtp__From` and optionally `Admin__Smtp__Port` (default 587), `Admin__Smtp__Username` and a Key Vault reference for `Admin__Smtp__Password`. Without a relay, an owner can share the sign-in link directly.

Changing environment variables creates a revision. Production traffic stays pinned until a release switches it. The next deployment copies these settings. Verify that the admin sign-in page opens both at `/` and on a fresh visit to `/events`, that Google returns an invited account to the admin app, and that `https://oggio.ca/api/admin/google` returns 404.

### Family accounts

Family accounts are optional and stay off until a Google client is set. The same Google web client can serve both sites. Add the exact redirect URI `https://oggio.ca/auth/google/callback` to it, then set these on the API container. The secret can be the Key Vault reference the admin site already uses.

| Setting | Value |
| --- | --- |
| `Accounts__Google__ClientId` | Google web client ID |
| `Accounts__Google__ClientSecret` | Reference to `admin-google-secret` |

```powershell
az containerapp update -g rg-oggio-prod -n $appName --set-env-vars `
  "Accounts__Google__ClientId=$googleClientId" `
  "Accounts__Google__ClientSecret=secretref:admin-google-secret" -o none
```

Do this in order, because each step depends on the one before:

1. Release the migration that adds the account tables. While accounts are off, the API never reads them.
2. Apply the grants with `./infra/setup.ps1 -PermissionsOnly`.
3. Set the two settings, then move traffic to the new revision, as for the admin settings.

For an existing installation, apply the [API grants](../infra/permissions.sql) again with `./infra/setup.ps1 -PermissionsOnly` after the [push subscription migration](../backend/src/Oggio.Infrastructure/Migrations/20261216102932_PushSubscriptions.cs). The API identity needs SELECT, INSERT, UPDATE and DELETE on `dbo.PushSubscriptions` for session cleanup and subscription storage. This migration enables storage only. [Browser registration and delivery](test-plans/push-notifications/README.md) are opt-in. Configure `Push__PublicKey` and `Push__PrivateKey` from the secret store as the unpadded base64url P-256 point (65 bytes, uncompressed) and scalar (32 bytes). Set `Push__Subject` to a monitored operator mailto address. Leave push unconfigured until that address and key custody are verified. Invalid or unrelated keys keep push unavailable.

Verify that `https://oggio.ca/api/auth/state` answers `"configured":true`, that `/sign-in` leaves for Google and returns signed in, and that `https://admin.oggio.ca/api/auth/state` returns 404. Later runs of `setup.ps1` keep every `Admin__`, `Accounts__`, `Email__`, `Export__`, `Push__` and `Share__` setting.

The API image sets `Accounts__CityDatabase=/app/cities`. The [Docker build](../Dockerfile)
checks the SHA-256 of a pinned [DB-IP City Lite](https://db-ip.com/db/download/ip-to-city-lite)
archive before extracting the IPv4 and IPv6 maps and their licence. To refresh
the data, update the archive version and checksum together, check both maps
and rebuild the image. See the [data credits](../THIRD_PARTY_NOTICES.md#city-at-sign-in).

At sign-in the server uses the last address supplied by the ingress, or the
connection address when no forwarding header is present. Keep the API behind
the ingress that appends this address. The in-process lookup stores only the
approximate city on the new session. Never use it for access decisions.
Without a map or a match, the session has no city. A local checkout can set
`Accounts__CityDatabase` to a directory containing `dbip-city-ipv4.mmdb` and
`dbip-city-ipv6.mmdb`. Keep the small synthetic files under
`backend/tests/Oggio.Tests/cities` for tests only.

Keep the family callback separate from `/api/admin/google/callback`. Preserve HTTP 429 and `Retry-After` at the proxy. A rate-limited browser callback uses `Refresh` to return to `/sign-in?state=limited`. API clients get ProblemDetails. Use the [local sign-in checks](test-plans/google-sign-in.md) for rate limits, replay and timeouts.

When a sign-in stops, the log identifies the check that stopped it.

| Check | What happened |
| --- | --- |
| `attempt` | The browser has no open attempt: its ten minutes passed, it was used already, or it started in another browser. |
| `answer` | Google answered with an error. Closing the Google window is not logged. |
| `exchange` | The code exchange or token check failed, or the exchange and key retrieval reached their shared 10-second deadline. The page has a separate 15-second wait. |
| `identity` | The email belonged to another Google subject, the stored subject did not match exactly, or a pending identity expired or was consumed during acceptance. No session was issued. |
| `limit` | The browser exceeded the permitted attempts for its IP address. |
| `server` | Oggio could not process the callback. |
| `held` | No valid pending sign-up was found when the browser asked to accept it. |

A sign-out logs `ended` or `none` with a hash of the session that is salted when the container starts, so it cannot be matched to the database. No record holds an email, a name, a code or a cookie.

### Family emails

After the [item tags migration](../backend/src/Oggio.Infrastructure/Migrations/20261218122838_ItemTags.cs), reapply [SQL permissions](../infra/permissions.sql) with `./infra/setup.ps1 -PermissionsOnly`. The API and the discovery job need `dbo.ItemTags` for staff's tags (L2-391). Until then every page works as before and only saving a tag fails, because nothing reads the table before the first tag is stored.

After the [tag styles migration](../backend/src/Oggio.Infrastructure/Migrations/20261218190000_TagStyles.cs), reapply SQL permissions the same way. The API needs `dbo.TagStyles` for each tag's colour and meaning (L2-400). Until then tags list, rename and delete as before and only saving a colour or a meaning fails, because nothing reads the table before the first one is saved.

After the [mail slot migration](../backend/src/Oggio.Infrastructure/Migrations/20261216203107_MailSlots.cs), reapply [SQL permissions](../infra/permissions.sql) on existing installations with `./infra/setup.ps1 -PermissionsOnly` as the SQL server’s Entra administrator. Both the picks and export workers need the API identity to read and update the existing slots. Verify [isolated export delivery](test-plans/export-download/inbox.md) before enabling sends.

The morning email and the Sunday look-ahead stay off, and their section of My Account hidden, until all of these are set on the API container. Choose a relay first: it must sign with DKIM, add no open or click tracking, rewrite no links and keep no copy beyond 30 days (L2-193, L2-194).

| Setting | Value |
| --- | --- |
| `Email__Delivery` | `true` |
| `Email__Smtp__Host` | The relay's host. TLS is always used unless it is this machine. |
| `Email__Smtp__From` | The monitored `picks@` address |
| `Email__Smtp__Port` | Optional, default 587 |
| `Email__Smtp__Username`, `Email__Smtp__Password` | Optional. The password is a Key Vault reference. |
| `Email__UnsubscribeKey` | Key Vault reference to 32 random bytes as base64. Changing it breaks the links in emails already sent. |
| `Email__SiteUrl` | Optional, default `https://oggio.ca` |

The data export (L2-211 to L2-215) also needs `Export__Enabled` set to `true`. It needs `Email__UnsubscribeKey`: each stored file is also sealed with a key derived from it, so the database alone cannot open one. Changing that secret strands files that are still waiting. The relay must be allowed to send from `account@oggio.ca`, sign it for SPF, DKIM and DMARC, and add no tracking. Before leaving it on, ask for one export and download it from the email.

### Mail provider

Production sends through [Azure Communication Services Email](https://learn.microsoft.com/azure/communication-services/concepts/email/email-overview). The email service `oggio-email` and the communication service `oggio-acs` are in `rg-oggio-prod` with data location Canada. The customer-managed domain `oggio.ca` has user engagement tracking turned off and the senders `hello`, `picks` and `account`. The app signs in at `smtp.azurecomm.net:587` as `oggio-acs.<app ID>.<tenant ID>`. The Entra app `oggio-smtp` holds only *Communication and Email Service Owner* on `oggio-acs`. Its client secret is stored in Key Vault as `email-smtp-password` and expires two years after it was issued on 17 December 2026. Renew it with `az ad app credential reset` and then update the secret.

The DNS records are at Namecheap. The domain verification TXT record, the two `selector1`/`selector2-azurecomm-prod-net._domainkey` CNAMEs and `_dmarc` (`p=quarantine`) sit beside a single SPF record that keeps Namecheap email forwarding: `v=spf1 include:spf.efwd.registrar-servers.com include:spf.protection.outlook.com -all`. Never add a second SPF record. `picks@`, `hello@` and `account@` forward to the owner, so they are monitored.

### Sharing and admin imports

The [share migration](../backend/src/Oggio.Infrastructure/Migrations/20261217035206_Shares.cs) adds `dbo.ShareContacts`, `dbo.Shares` and `dbo.ShareStops`. Apply the grants before releasing anything that reads them. Account deletion and the data export will use these tables, and both would fail without the grants.

The same run grants `dbo.ImportRuns` and `dbo.ImportParts`, which an earlier migration added without any. Until then, uploading an event file in Oggio Admin fails in production.

Sharing stays hidden, and `GET /api/share` answers `{"available":false}`, until Google sign-in, the [family email settings](#family-emails) and these are all set:

| Setting | Value |
| --- | --- |
| `Share__Enabled` | `true` |
| `Email__PostalAddress` | Oggio's mailing address on one line. Every share email shows it in the footer. |

The relay must also be allowed to send from `hello@oggio.ca`, sign it for SPF, DKIM and DMARC, and add no tracking. Before leaving it on, share one event to an address you own, open its links, stop the emails and check that a second share is refused.

**Never change `Email__UnsubscribeKey` once sharing is on.** Oggio keeps only a hash of each address that asked for no more emails, made with this key. A new key forgets them all, and Oggio would write to those people again.

### Carousel visibility

Leave `Carousels__ApplyVisibilityRules` unset or set it to `false` on the API container to show all live rows and every published source match. This is the default in every environment. Set it to `true` to restore display dates, household eligibility, exclusion of picks, minimum counts and limits. Roll out the new revision and reload Today and Oggio Admin. Existing definitions need no edits or republication. The editor preview names the unfiltered mode. Daily picks, publication status, collection emails and household access do not change.

### Collections

Production sets `Collections__Enabled` to `true`, so Oggio Admin shows collections. The [template](../infra/platform.bicep) sets it on provisioning, and [each release](../tools/deploy.mjs) sets it on the new revision. Elsewhere collections stay hidden until it is set. Published collections need no setting: their pages answer as soon as one is published.

The [collection subscriptions migration](../backend/src/Oggio.Infrastructure/Migrations/20261217194406_CollectionSubscriptions.cs) adds `dbo.CollectionSubscriptions` and `dbo.CollectionSends`, and the [collection updates migration](../backend/src/Oggio.Infrastructure/Migrations/20261217202615_CollectionUpdates.cs) `dbo.CollectionMembers` and `dbo.CollectionMailings`. Until `Collections__Emails` is `true`, nothing reads them except deleting a collection, which carries on without the grants. Before setting it, reapply [SQL permissions](../infra/permissions.sql) with `./infra/setup.ps1 -PermissionsOnly` as the SQL server’s Entra administrator.

`Collections__Emails` set to `true` switches on email updates from collections: the signup box, confirmation emails and updates. Without it Oggio Admin says that updates can’t go out yet, and no page shows a signup box. It is off in production. Before setting it:

1. Reapply the SQL permissions, as above.
2. Set up [email delivery](#family-emails) with `Email__PostalAddress` and `Email__UnsubscribeKey`. The relay must sign with DKIM and add no open or click tracking. **Never change the key** once an address has stopped all Oggio emails: Oggio keeps only a hash made with it.
3. Sign up on a published collection with an address you own, confirm it, send yourself a test from Oggio Admin and stop the emails from a real update.

Oggio does not hear of bounces or spam complaints from the relay, so it cannot yet end a subscription for either ([L2-338](specs/L2.md#l2-338-stop-collection-emails) criterion 6). Watch the relay’s reports once this is on.

### Generated images

Oggio Admin can make a picture with Nano Banana wherever it takes an upload ([L2-363](specs/L2.md#l2-363-generate-an-image) to [L2-366](specs/L2.md#l2-366-image-generation-on-the-server)). It stays off, and no "Generate" action shows, until the API has a Gemini API key. Create the key at [aistudio.google.com](https://aistudio.google.com/apikey) in a project with billing, and set a budget alert on that project.

Store the key in the production Key Vault, add a [Key Vault reference](https://learn.microsoft.com/en-us/azure/container-apps/manage-secrets) named `gemini-api-key` to the Container App with the API's user-assigned identity, and point the setting at it. From PowerShell, with `$appName`, `$vaultName` and `$identityId` (the API identity's resource ID) set locally:

```powershell
az keyvault secret set --vault-name $vaultName -n gemini-api-key --file ./gemini-key.txt -o none
az containerapp secret set -g rg-oggio-prod -n $appName -o none `
  --secrets "gemini-api-key=keyvaultref:https://$vaultName.vault.azure.net/secrets/gemini-api-key,identityref:$identityId"
az containerapp update -g rg-oggio-prod -n $appName -o none `
  --set-env-vars "Images__Gemini__ApiKey=secretref:gemini-api-key"
```

Keep the key out of the command line and the shell history: read it from a file that you delete afterwards, as above. `setup.ps1` keeps the setting on later runs and refuses it in plain text. The key never reaches a browser, a log or a stored document.

| Setting | Value |
| --- | --- |
| `Images__Gemini__ApiKey` | Reference to `gemini-api-key` |

Each request makes two pictures. An event's pictures come from `gemini-2.5-flash-image` at about US$0.04 each, and a hero's from `gemini-3-pro-image-preview` at about US$0.13 each. Each admin can ask 3 times a minute and 40 times a day. The same key serves `og events images generate` as `GEMINI_API_KEY` on an operator's computer. For local development, keep the key in user secrets, outside the repository:

```sh
dotnet user-secrets set "Images:Gemini:ApiKey" "<key>" --id oggio-api
```

To check a release, sign in to `admin.oggio.ca`, open an event's Images tab and choose "Generate". Two options should arrive within about 20 seconds.

### What CI proves

CI runs both builds against an isolated API. It sets the host name itself and replaces Google with a local responder, so a green run says nothing about the live domain.

| Concern | In CI | On the live site |
| --- | --- | --- |
| Host split, private routes and caching | [Host tests](../backend/tests/Oggio.Tests/AdminHostTests.cs), [cookie and cache tests](../backend/tests/Oggio.Tests/AdminApiTests.cs) and the [release image check](../.github/workflows/verify.yml) | `https://oggio.ca/api/admin/google` returns 404 |
| Sign-in, invitations and publishing | [Browser journeys](../frontend/e2e/live/admin.spec.ts) with simulated Google consent and email off | Sign in with an invited account |
| DNS | Not checked | Both records resolve and `admin-domain.ps1` reports them |
| HTTPS | Not checked. The tests use HTTP on this computer or an in-memory server. | The browser accepts the certificate for `admin.oggio.ca` |
| Google OAuth registration | Not checked | Google accepts the redirect URI and returns to `/events` |
| Invitation email | Not checked | An invited address receives the message, if a relay is configured |

## Releases

A pull request targeting `main` checks its proposed merge. The trace job records both parent commits and the Git tree ID in a small artifact name for seven days. Changes to `Dockerfile` or `.dockerignore` also exercise the container smoke test on the PR.

1. For each new commit on `main`, [CI](../.github/workflows/ci.yml) looks up the [latest matching PR run](../tools/pr-checks.mjs). When CI succeeded in this repository and both parents and the entire tree match, the release reuses trace, backend, frontend and browser test results. If a merge arrives while those checks are still running, `pr_checks` waits up to a minute for the matching record and up to ten minutes total for success. The audit, release build and image smoke test proceed in parallel. The job logs the PR run ID and checks the record again before reusing the result. Direct pushes, squash or rebase merges, changed trees, stale bases, missing records, timeouts, failed checks and lookup errors take the full verification path.
2. Every release audits dependencies, rebuilds the clients and the production image from the merged commit, and smoke tests that image. Only the main workflow exports and publishes it. The lookup reads GitHub metadata and downloads no PR files.
3. [Deploy](../.github/workflows/deploy.yml) takes verified commits after the live one, oldest first. It waits for a commit whose checks are unfinished and skips a failed one.
4. It applies any new migrations, creates a revision without traffic, and checks `/health`, a public event score and the areas that have events (`/api/events/areas`). The area list loads the same events Today uses, without creating a household. When the live site lists areas, the new version must too. A live site with no events does not block its fix. It then moves traffic, updates the discovery job and checks again.
5. Once the live check succeeds, deactivate older revisions so that only the serving revision keeps a replica running. If a check fails, it restores both workloads to the previous image. The commit's `release` status shows the reason. The schema is not rolled back.

### When Today or Admin events returns HTTP 500

The list of areas on Explore can still load when the API cannot read `dbo.EventScores`. The release checks an unknown occurrence through `/api/scores/` followed by 64 zeroes. This reads the table without a household or a write. Expect HTTP 200 with a null number, zero sources and an empty list of factors.

If Azure Monitor reports a denied SQL permission, check the table against [the grants](../infra/permissions.sql). Migrations create tables before the identities have access. After a migration adds a table, pull `main`, because the script reads the grants from your checkout. Then run `./infra/setup.ps1 -PermissionsOnly` as the SQL server’s Entra administrator. It ends with “Every table has its grants.” or names the tables that were left out. Confirm the temporary firewall rule is gone, check the score response and reload Today with a completed household. Retry the release if it rolled back.

### Event pages

After the [event pages migration](../backend/src/Oggio.Infrastructure/Migrations/20261217035544_EventPages.cs), reapply [SQL permissions](../infra/permissions.sql) on existing installations with `./infra/setup.ps1 -PermissionsOnly` as the SQL server’s Entra administrator. The API reads `dbo.KeptEvents` and reads and writes `dbo.EventDetails`. The discovery job writes `dbo.KeptEvents` and erases expired rows from both. Until the grants are applied, event pages still open, without added details and without events that have left their source.

Verify that `https://oggio.ca/sitemap.xml` lists events, that one of its addresses answers 200 with the event's title in `<title>`, and that `https://oggio.ca/e/nothing` answers 404.

### Recommendations

"You may also like" and Today's saved-event row use `vector-events-v2` ([detailed design](detailed-designs/recommendations/recommend-similar-events/README.md)). The Bicep adds an Azure OpenAI account `oai-<suffix>` with keys turned off and a GlobalStandard deployment of `text-embedding-3-small`, the only kind Canada Central offers. The account stays in the app's region, and Azure may process a request in another one. The API and job identities hold *Cognitive Services OpenAI User* on it. `Embeddings__Endpoint`, `Embeddings__Deployment` and `Embeddings__ClientId` are set on the API and the discovery and score jobs. Only public event text is sent.

For an existing installation:

1. Run `./infra/setup.ps1` without arguments to add the account, the deployment and the settings.
2. After the [embeddings migration](../backend/src/Oggio.Infrastructure/Migrations/20261217134103_EventEmbeddings.cs), apply the grants with `./infra/setup.ps1 -PermissionsOnly`. The API reads and adds rows in `dbo.EventEmbeddings`. The discovery job also deletes them.
3. `setup.ps1` then runs the discovery job once with `--embed-events` to embed every stored event. Each scheduled run after that embeds only events whose text changed, and records the counts in its job history.

Production always uses the vector engine. Until the grants are applied, event pages and Today leave these suggestions out. Until the backfill finishes, an event without a vector is embedded when its page asks, and the others are left out of its row. Locally, set `Embeddings__Endpoint` and sign in with `az login` to use the same account, or leave it unset to keep the points engine `similar-events-v1`. `Recommendations__Engine=points` forces the points engine on a local run.

### Operator event transfers

[`og`](detailed-designs/cli/README.md) reads and writes production with the operator's own Microsoft Entra identity. Set it up once:

1. Apply the grants with `./infra/setup.ps1 -PermissionsOnly`. This gives the web app and discovery job access to the source directory, and creates the roles in [transfer-roles.sql](../infra/transfer-roles.sql).
2. As the SQL server's Entra administrator, create a database user for the operator with `CREATE USER [name@example.com] FROM EXTERNAL PROVIDER`. Add it to `oggio_transfer_reader` for export and preview, or to `oggio_transfer_writer` for import as well. Add it to `oggio_image_writer` to add or remove event pictures with `og events images` (L2-351). Add it to `oggio_collection_writer` to generate a collection's hero with `og collections hero generate` (L2-357).
3. Allow the operator's address through the SQL firewall for the length of the transfer, then remove the rule.
4. Install with `./install-og.ps1` or `./install-og.sh`. Set `ConnectionStrings__Sql` to `Server=tcp:<server>.database.windows.net,1433;Database=oggio` and sign in with `az login`.
5. Run `og events import --production --input events.json --dry-run` before any run with `--confirm`.

An import publishes events from a local source only when [publication-grants.json](../backend/src/Oggio.Discovery/publication-grants.json) lists that source in the released image.

#### Creating and removing events, and changing a collection's events

`og events create`, `og events remove` and `og collections events add|remove` ([design](detailed-designs/cli/manage-events/README.md), L2-370 to L2-372) add no role, view or procedure. Each needs the roles of the steps it takes. Without one, og exits 3 before it changes anything.

| Command | Roles |
|---|---|
| `og events create` | `oggio_transfer_writer` (`dbo.ApplyEventImport`); with `--image-file` or `--generate-image` also `oggio_image_writer` |
| `og events remove` | `oggio_transfer_writer` and `oggio_collection_writer`, because it also takes the events out of hand-picked collections |
| `og collections events add`, `remove` | `oggio_collection_writer` (`dbo.SaveCollectionEdits`) |
| `og tags list` | `oggio_tag_reader` (`SELECT` on `dbo.ItemTags` and `dbo.TaggableFilms`, and what a transfer and a restaurant reader read, to name an item; L2-397) |
| `og tags add`, `remove` | `oggio_tag_writer` (`dbo.SetItemTags`) |
| `og tags rename`, `delete` | `oggio_tag_writer` (`dbo.RenameItemTag`, `dbo.DeleteItemTag`; L2-401) once `./infra/setup.ps1 -PermissionsOnly` has run after the [tag rename migration](../backend/src/Oggio.Infrastructure/Migrations/20261218203654_TagRenameProcedures.cs) |
| `og events export`, `og restaurants export` with tags | their usual reader role, which can read `dbo.ItemTags` once `./infra/setup.ps1 -PermissionsOnly` has run after the [tag commands migration](../backend/src/Oggio.Infrastructure/Migrations/20261218132847_TagCommands.cs). Before that the file has no tags and og says so |
| `og events import`, `og restaurants update` of a file with tags | their usual writer role, which can run `dbo.SetItemTags` after the same step |
| `og restaurants list`, `show` | `oggio_restaurant_reader` (`SELECT` on the restaurant tables; L2-378) |
| `og restaurants create`, `update`, `images set`, `images remove`, `publish`, `unpublish`, `close`, `remove` | `oggio_restaurant_writer` (`dbo.CreateRestaurant`, `dbo.UpdateRestaurant`, `dbo.AddRestaurantPhoto`, `dbo.RemoveRestaurantPhoto`, `dbo.SetRestaurantStatus`, `dbo.RemoveRestaurant`; L2-379 to L2-382) |

A created event is saved as an event of the source `https://www.oggio.ca/` and is published at once, so run it with `--dry-run` first. A removed event must be one that og or an import added: an event that a source publishes comes back at that source's next refresh, so og refuses it.

### Rollback and retry

To rehearse a rollback, run the Deploy workflow with **Rehearse a rollback with the live image**. It releases the live image again, moves traffic, reports the final check as failed and confirms that both workloads return to the previous release. Visitors get the same version throughout.

To retry a failed release, run the Deploy workflow with **Try failed releases again**. To undo a release, revert its commit. For a manual rollback, find the previous successful revision in the Deploy logs. Reactivate it and wait for its health and area checks to pass before moving traffic. Check its minimum replica count because revisions from before 17 December 2026 can still scale to zero.

```sh
az containerapp revision activate -g rg-oggio-prod -n <app> --revision <revision>
az containerapp revision show -g rg-oggio-prod -n <app> --revision <revision> --query "properties.{host:fqdn,min:template.scale.minReplicas,health:healthState}"
curl -fsS https://<revision-host>/health
curl -fsS https://<revision-host>/api/events/areas
az containerapp ingress traffic set -g rg-oggio-prod -n <app> --revision-weight <revision>=100
```

Set the discovery and configured score jobs to the same image. Verify the live site, then deactivate the superseded revision with `az containerapp revision deactivate -g rg-oggio-prod -n <app> --revision <superseded-revision>`. The next passing commit moves the workloads forward again.

## Cost

Retail prices for Canada Central in USD, checked on 14 December 2026.

| Database | Monthly | Notes |
| --- | --- | --- |
| Basic | About $5.40 | 5 DTU and a 2 GB limit |
| **S0** | **About $16.20** | Always on, 10 DTU, 250 GB included |
| Serverless, 0.5 vCore minimum | About $15 for the four daily jobs alone, $228 if never paused | A request after a pause waits for the database to resume |

S0 has a fixed price and no cold start. Move to S1, about $32, if the load alert fires repeatedly. Container Apps, logs, Key Vault and data transfer are billed by use. The API keeps one 0.25 vCPU, 0.5 GiB replica running and can scale to two. This avoids waking the app after idle periods and keeps background work running. [Azure bills active and idle replicas](https://learn.microsoft.com/azure/container-apps/billing). During a release both revisions run until the checks finish. After a release, check that only the live revision is active, with a minimum of one and 100% of traffic. The [startup probe](https://learn.microsoft.com/en-us/azure/container-apps/health-probes) checks `/health` every two seconds during startup. This avoids waiting for a failed early readiness check to repeat. Keep the regular ten-second readiness and thirty-second liveness intervals once running. Allow at least a minute for a cold diagnostic request and record the first and second timings separately.

Subscription owners are emailed at 60% of a $40 monthly budget, when the forecast passes it, and when SQL averages over 80% of its capacity for 15 minutes. Budgets do not stop spending.

## Recovery

SQL keeps 14 days of point-in-time backups. Keep the original `oggio` database as an independent, readable source for [deletion replay](test-plans/account-recovery.md). Pause writes and scheduled jobs for the final restore and reconciliation. Do not replace the source in place. Restore to the reserved offline name on the same server.

```sh
az sql db restore -g rg-oggio-prod -s <server> -n oggio --dest-name oggio-restored --time <UTC time>
```

Before swapping names, build the current recovery command. Supply `ConnectionStrings__Sql` securely for the **original** database with an operator identity that can read the source and write the copy. Keep credentials out of arguments and logs. The command derives the destination from the source and never accepts a destination argument.

```sh
dotnet run --project backend/src/Oggio.Discovery -c Release --no-launch-profile -- --replay-deletions
```

Require exit code zero and the line `Removed N accounts from oggio-restored.` with the observed count. A second pass must report zero. The normal API and workers refuse the reserved database name. A missing source, unsupported schema, unexplained account or failed replay means the copy must stay offline. Confirm the copy contains no erased households or expired data before promotion. Keep writes paused through the swap. Resume jobs and traffic only after verification.

Run the setup script afterwards to confirm permissions. Then start the discovery job to bring the events up to date.

## Monitoring

| Question | Where to look |
| --- | --- |
| How long do releases take? | The `release` commit status and the Deploy run summary |
| Is SQL busy? | The database's DTU percentage in Azure Monitor |
| Are the events current? | The discovery job's execution logs |
| Is Explore fast enough? | The **Load test** workflow asks for one area's events 50 times a second for five minutes. `node tools/load.mjs "https://oggio.ca/api/events?area=greater-toronto"` does the same from your computer, but a home connection can be the limit |

Each replica keeps the public events in memory and checks the database for changes at most every 30 seconds. The answers under `/api/events` allow shared caches to keep them for up to 60 seconds. Never cache anything else under `/api/`.

In a local five-minute check with 25,000 events in one area, 15,000 requests had a p95 of 16 ms and used 27 SQL reads instead of 90,000. On 17 December 2026 a GitHub runner sent the same load to production for the 17,060 events in Greater Toronto, which are 392 KB compressed:

| Failed | p50 | p95 | Max |
| --- | --- | --- | --- |
| 0 of 15,000 | 36 ms | 189 ms | 16.4 s |

The target is a p95 under 200 ms. Azure Monitor showed the server answering in 3 to 4 ms on average, apart from one minute. Azure added a second replica in that minute, and a new replica reads every source on its first request. The slow requests fall in that minute.

A release with no migration and no queue took 223 to 253 s from commit to live in five samples. That is too few for a true p95. Adding the p95 of 10 `main` check runs (155 s), the slowest handover between workflows (24 s) and the slowest of those five deployments (94 s) gives 273 s, inside the five-minute target. Commits pushed close together wait for each other and can take longer.

On 17 December 2026 a rollback rehearsal in production restored the app and the discovery job about 15 s after the check gave up, which takes 45 s of retries. All 58 health requests during the rehearsal succeeded. On a test branch, a commit with one failing test was marked `verified=failure` and published no image, so there was nothing to release.

The app listens about one second after its container starts.

To repeat the local check:

```sh
OGGIO_PERF=1 dotnet test backend/tests/Oggio.Tests -c Release --filter ServesFifty --logger "console;verbosity=detailed"
```
