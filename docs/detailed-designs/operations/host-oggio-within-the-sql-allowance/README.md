# Host Oggio within the SQL allowance

## Overview

The deployment serves the browser and HTTP API from one origin. A second process runs discovery from the same image. The database pauses when its free allowance runs out.

## Description

The multi-stage Docker build places Angular assets under `wwwroot`, the API under `/app` and discovery under `/job`. The final runtime uses the application UID and listens on port 8080. Container Apps ingress redirects HTTP to HTTPS.

The Bicep template sets `useFreeLimit` and `AutoPause`. Operators check the deployed setting before traffic begins. A pause can interrupt database-backed requests while process health remains available. Other service costs follow the [deployment guide](../../../deployment.md).

**Implementation references** — [Dockerfile](../../../../Dockerfile) · [platform.bicep](../../../../infra/platform.bicep) · [Program.cs](../../../../backend/src/Oggio.Api/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-105`](../../../specs/L2.md#l2-105-hosting-and-cost-guard) | `L1-023` | Given the image, when run, then it serves the SPA, deep links and the API from one origin on port 8080 as a non-root user. |

<details>
<summary>L2-105: Hosting and cost guard · Implemented in the spec baseline</summary>

1. Given the image, when run, then it serves the SPA, deep links and the API from one origin on port 8080 as a non-root user.
2. Given Azure SQL, when provisioned, then it uses the free offer with AutoPause when the limit is reached and never paid overage.
3. Given ingress, when an HTTP request arrives, then it is redirected to HTTPS.

</details>

## Diagrams

### System context

The operator deploys both application workloads under a database spending constraint.

![System context — Host Oggio within the SQL allowance](diagrams/c4-context.png)

### Containers

The feature spans the build and test tools, the hosting platform, relational storage and the HTTP API.

![Containers — Host Oggio within the SQL allowance](diagrams/c4-container.png)

### Components

Container Apps forwards requests to the web process on port 8080 after TLS termination.

![Components — Host Oggio within the SQL allowance](diagrams/c4-component.png)

### Class structure

One image contains two entry points and the SQL resource defines its own allowance.

![Class structure — Host Oggio within the SQL allowance](diagrams/class-structure.png)

### Behaviour — Provision the host

One runtime image supplies both workloads and the database has an explicit exhaustion policy.

![Behaviour — Provision the host — Host Oggio within the SQL allowance](diagrams/sequence-provision-the-host.png)

### Behaviour — Serve a deep link

Ingress upgrades the connection before forwarding to the web process.

![Behaviour — Serve a deep link — Host Oggio within the SQL allowance](diagrams/sequence-serve-a-deep-link.png)
