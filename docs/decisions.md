# Decisions

- SQLite in Development keeps setup local. Azure uses SQL Server through EF Core.
- A one-year host-only cookie holds a random token. Only its SHA-256 digest is stored. Submitted answers live together in one versioned household row.
- Unsent drafts live in tab storage to survive reloads without leaving a permanent local copy.
- Angular 22 supplies OnPush and zoneless defaults. The CLI test target runs all library specs in one Vitest invocation.
