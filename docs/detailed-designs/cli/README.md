# Oggio.Cli event transfers

The proposed `og` command moves events between local SQLite and production Azure SQL through a versioned JSON file. The operator chooses a database on each export, preview or import. Validation runs offline.

| Operator task | Design | Requirements |
|---|---|---|
| Set up a workstation | [Install and update og](install-og/README.md) | `L2-253`, `L2-254` |
| Download all events or create a file locally | [Export all events](export-events/README.md) | `L2-255` |
| Prepare JSON by hand or check an export | [Write and validate an event file](validate-event-files/README.md) | `L2-256`, `L2-258` |
| Check publication permissions and duplicates | [Preview an import](preview-an-import/README.md) | `L2-259` to `L2-261` |
| Apply changes and recover from failures | [Import events](import-events/README.md) | `L2-257`, `L2-262`, `L2-263` |
| Trace what families see after a transfer | [Show imported events in the catalogue](show-imported-events/README.md) | `L2-264` |
| Give events pictures from a file, their listing or Nano Banana | [Add pictures to events](attach-event-images/README.md) | `L2-345` to `L2-351` |
| Create one event with a picture, remove events, add or remove events in a collection | [Create and remove events from og](manage-events/README.md) | `L2-370` to `L2-372` |
| Generate a collection's hero with Nano Banana | [Generate a collection's hero](generate-collection-hero/README.md) | `L2-357` |
| List, export, update, publish and schedule collections; set a hero from a file; fill in member events' pictures | [Manage collections from og](manage-collections/README.md) | `L2-352`, `L2-358`, `L2-359`, `L2-361`, `L2-362` |
| List, add and remove the tags of an event, a restaurant or a film | [Manage tags from og](manage-tags/README.md) | `L2-397` |

**Local to production.** The first three commands prepare a file and compare it with production. The last command requests a production write.

```text
og events export --local --output events.json
og events validate --input events.json
og events import --production --input events.json --dry-run
og events import --production --input events.json --confirm
```

The destination checks approval independently of the file. A local-only source requires an explicit production publication grant. The command reports excluded sources separately from conflicts. A conflict blocks the whole write.

**Production to local.** A production export requires read access. The local import applies the same comparison rules against SQLite.

```text
og events export --production --output production.json
og events import --local --input production.json --dry-run
og events import --local --input production.json
```

**Pictures.** The same tool adds pictures to events in either database. Generating needs `GEMINI_API_KEY`.

```text
og events images fetch --production --missing-only --limit 50 --dry-run
og events images generate --production --missing-only --limit 20 --confirm
```

[All detailed designs](../README.md) · [Event transfer requirements](../../specs/L2.md#l2-253-installable-command)
