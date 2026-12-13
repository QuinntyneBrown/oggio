# Export service telemetry

## Overview

Service telemetry provides server-side traces, metrics and logs for operating Oggio. Configuration determines whether an exporter exists.

## Description

The API checks `APPLICATIONINSIGHTS_CONNECTION_STRING` at startup. A nonempty value registers Azure Monitor through OpenTelemetry with offline storage and live metrics disabled. An absent value skips registration.

The platform configuration supplies the connection through Key Vault. The design applies the logging allowlist before export. Browser pages contain no monitoring client.

**Implementation references** — [Program.cs](../../../../backend/src/Oggio.Api/Program.cs)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-103`](../../../specs/L2.md#l2-103-telemetry) | `L1-023` | Given `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, when the API runs, then server traces, metrics and logs go to Azure Monitor. When it is not set, no exporter is registered. |

<details>
<summary>L2-103: Telemetry · Implemented in the spec baseline</summary>

1. Given `APPLICATIONINSIGHTS_CONNECTION_STRING` is set, when the API runs, then server traces, metrics and logs go to Azure Monitor. When it is not set, no exporter is registered.

</details>

## Diagrams

### System context

Operators can collect server health signals through an optional monitoring integration.

![System context — Export service telemetry](diagrams/c4-context.png)

### Containers

The Oggio API boundary contains `Program` and `OpenTelemetry`.

![Containers — Export service telemetry](diagrams/c4-container.png)

### Components

The server registers `OpenTelemetry` with the Azure Monitor exporter only in configured environments.

![Components — Export service telemetry](diagrams/c4-component.png)

### Class structure

The exporter receives server diagnostics only when configuration enables it.

![Class structure — Export service telemetry](diagrams/class-structure.png)

### Behaviour — Configure monitoring

Only the configured deployment exports server signals.

![Behaviour — Configure monitoring — Export service telemetry](diagrams/sequence-configure-monitoring.png)
