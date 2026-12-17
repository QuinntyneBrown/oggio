# Restrict database permissions

## Overview

The API and scheduled job use different managed identities. Each identity receives only the table operations needed by its workload.

## Description

After migrations an administrator applies [permissions.sql](../../../../infra/permissions.sql) with the managed identities’ client IDs. The script creates external users when absent and applies grants to each table. `setup.ps1` then lists any table [without a grant](../../../../infra/tables-without-grants.sql) and any named table that does not exist yet, and fails if it finds one.

The API reads and changes Families and reads Feeds. The worker reads, inserts and updates Feeds. A permission review also checks inherited rights because reapplying a grant alone does not remove additional privileges.

**Implementation references** — [permissions.sql](../../../../infra/permissions.sql) · [platform.bicep](../../../../infra/platform.bicep)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-096`](../../../specs/L2.md#l2-096-least-privilege-data-access) | `L1-021` | Given Azure, when permissions are applied, then the web identity has CRUD on Families and SELECT on Feeds, and the job identity has SELECT, INSERT and UPDATE on Feeds and nothing on Families. |

<details>
<summary>L2-096: Least-privilege data access · Implemented in the spec baseline</summary>

1. Given Azure, when permissions are applied, then the web identity has CRUD on Families and SELECT on Feeds, and the job identity has SELECT, INSERT and UPDATE on Feeds and nothing on Families.

</details>

## Diagrams

### System context

Operators grant distinct permissions to the web and discovery identities.

![System context — Restrict database permissions](diagrams/c4-context.png)

### Containers

The feature spans the hosting platform and relational storage.

![Containers — Restrict database permissions](diagrams/c4-container.png)

### Components

The permissions script binds each client identifier to a database user and explicit table grants.

![Components — Restrict database permissions](diagrams/c4-component.png)

### Class structure

Each grant binds a principal to permitted operations on one table.

![Class structure — Restrict database permissions](diagrams/class-structure.png)

### Behaviour — Apply table grants

The database separates private household writes from public feed ingestion.

![Behaviour — Apply table grants — Restrict database permissions](diagrams/sequence-apply-table-grants.png)
