# Install and update og

## Overview

Oggio operators use `og` to move calendar events between a local database and production. A .NET global tool is a command installed for the current user. The installer builds the tool from a checkout so the operator can identify the version that runs a transfer.

## Description

**Package.** The proposed `backend/src/Oggio.Cli` console project inherits `net10.0` from [Directory.Build.props](../../../../backend/Directory.Build.props). It sets `PackAsTool=true`, `PackageId=Oggio.Cli` and `ToolCommandName=og`. The package carries the managed dependencies and platform assets for both supported systems. Release checks exercise the installed command outside the checkout, including the native SQLite provider. The repository's Linux container runtime identifier alone does not cover those checks.

**Installation.** Both root scripts run from the checkout and use the SDK selected by [global.json](../../../../global.json).

| Windows PowerShell | macOS shell |
|---|---|
| `./install-og.ps1` | `./install-og.sh` |

1. The script resolves `dotnet`, checks the selected SDK and inspects `dotnet tool list --global` plus shell command resolution. An unrelated package, alias or executable owning `og` stops installation. Diagnostics identify the collision or missing prerequisite.
2. A locked restore and Release pack produce one package in a new private temporary directory. The script reads the version from its package manifest. A failed build leaves the installed command intact.
3. The script installs the exact version from that directory for the current user. It uses a temporary NuGet configuration with only that package source and an isolated package cache. An older version uses the global tool update path. An identical version uses a reinstall of `Oggio.Cli` alone, so a rebuild with the same version takes effect.
4. The script checks the installed launcher and `og --version` against the packed version. A missing tools directory on `PATH` produces a shell-specific correction. Each failure returns a nonzero exit code with the failed step and a retry instruction. The script cleans up its own temporary files on exit.

**Command entry.** The proposed `CliHost` parses arguments before it constructs a database connection or an identity provider. `--version` reads the package version embedded at pack time. `--help` prints the command forms, target flags, confirmation rules, examples and [exit codes](../import-events/README.md#description). Both commands work offline.

```text
og --version
og --help
og events export --local --output events.json
og events validate --input events.json
og events import --production --input events.json --dry-run
```

The package includes no database credentials. [Export](../export-events/README.md), [offline validation](../validate-event-files/README.md) and [import](../import-events/README.md) share one command definition so help and parsing agree.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-253`](../../../specs/L2.md#l2-253-installable-command) | `L1-029` | Given the packaged Oggio.Cli .NET global tool, when installed on Windows or macOS, then `og --version` prints the installed package version and exits successfully. |
| [`L2-254`](../../../specs/L2.md#l2-254-installation-and-updates) | `L1-029` | Given a checkout and the repository's required .NET SDK, when an operator runs `./install-og.ps1` in PowerShell on Windows or `./install-og.sh` on macOS from the repository root, then the script builds and installs the checkout's global tool for the current user and verifies its version. |

<details>
<summary>L2-253: Installable command · Implemented</summary>

1. Given the packaged Oggio.Cli .NET global tool, when installed on Windows or macOS, then `og --version` prints the installed package version and exits successfully.
2. Given no database configuration, when an operator runs `og --help`, then it lists export, import and validate with examples, flags and exit codes without contacting a database.

</details>

<details>
<summary>L2-254: Installation and updates · Implemented</summary>

1. Given a checkout and the repository's required .NET SDK, when an operator runs `./install-og.ps1` in PowerShell on Windows or `./install-og.sh` on macOS from the repository root, then the script builds and installs the checkout's global tool for the current user and verifies its version.
2. Given an earlier or identical installed version, when the script runs again, then it updates or reinstalls the tool and leaves one working `og` command.
3. Given a missing SDK, command collision with another package or failed installation, when the script runs, then it exits nonzero with corrective instructions and never removes an unrelated tool.

</details>

## Diagrams

### System context

The operator installs a personal command from the Oggio checkout. The .NET SDK supplies packaging and installation.

![System context — Install and update og](diagrams/c4-context.png)

### Containers

The two scripts share a package identity. The installed launcher runs independently of the checkout.

![Containers — Install and update og](diagrams/c4-container.png)

### Components

The command host handles help and version before constructing any transfer services.

![Components — Install and update og](diagrams/c4-component.png)

### Class structure

The installer models a package and its current owner. The host reads the same version that the installer verifies.

![Class structure — Install and update og](diagrams/class-structure.png)

### Install or update the command

Ownership checks precede any change to the user's tools. Installation ends with a version check.

![Install or update the command — Install and update og](diagrams/sequence-install.png)

### Inspect the installed command

Help and version return through the terminal without opening a database.

![Inspect the installed command — Install and update og](diagrams/sequence-help.png)
