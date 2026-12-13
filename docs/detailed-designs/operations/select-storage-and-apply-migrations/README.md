# Select storage and apply migrations

## Overview

The application uses a relational store for household documents and public snapshots. Development and hosted deployments share the EF Core model.

## Description

`DataServices.AddOggioData` selects SQL Server with transient retry when a SQL connection exists. Otherwise SQLite uses the configured file or the local application data directory. `FamilyDb` maps separate Families and Feeds tables.

The Development API runs migrations on startup. The local job migrates its SQLite database before work. In Azure the operator reviews and applies an idempotent SQL script before granting runtime permissions. The [deployment guide](../../../deployment.md) gives the command order.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs) · [DataServices.cs](../../../../backend/src/Oggio.Infrastructure/DataServices.cs) · [FamilyDb.cs](../../../../backend/src/Oggio.Infrastructure/FamilyDb.cs) · [platform.bicep](../../../../infra/platform.bicep)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-104`](../../../specs/L2.md#l2-104-data-stores-and-migrations) | `L1-023` | Given `ConnectionStrings:Sql`, when the API starts, then it uses SQL Server with retry on transient failure. Otherwise it uses SQLite at `LocalDatabase`, or `oggio.db` in local application data. |

<details>
<summary>L2-104: Data stores and migrations · Implemented in the spec baseline</summary>

1. Given `ConnectionStrings:Sql`, when the API starts, then it uses SQL Server with retry on transient failure. Otherwise it uses SQLite at `LocalDatabase`, or `oggio.db` in local application data.
2. Given Development, when the API starts, then EF migrations run. In Azure, migrations are not applied at startup.

</details>

## Diagrams

### System context

An operator selects storage and establishes the schema before hosted traffic arrives.

![System context — Select storage and apply migrations](diagrams/c4-context.png)

### Containers

The feature spans the HTTP API and relational storage.

![Containers — Select storage and apply migrations](diagrams/c4-container.png)

### Components

`DataServices` chooses a provider for `FamilyDb`. The startup environment controls schema migration.

![Components — Select storage and apply migrations](diagrams/c4-component.png)

### Class structure

The same database model supports local and hosted providers.

![Class structure — Select storage and apply migrations](diagrams/class-structure.png)

### Behaviour — Start a local database

The development process applies migrations before serving requests.

![Behaviour — Start a local database — Select storage and apply migrations](diagrams/sequence-start-a-local-database.png)

### Behaviour — Prepare hosted storage

The operator applies the reviewed schema before starting the hosted API.

![Behaviour — Prepare hosted storage — Select storage and apply migrations](diagrams/sequence-prepare-hosted-storage.png)
