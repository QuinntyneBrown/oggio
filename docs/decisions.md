# Decisions

- SQLite in Development keeps setup local. Azure uses SQL Server through EF Core.
- A one-year host-only cookie holds a random token. Only its SHA-256 digest is stored. Submitted answers live together in one versioned household row.
- Unsent drafts live in tab storage to survive reloads without leaving a permanent local copy.
- Angular 22 supplies OnPush and zoneless defaults. The CLI test target runs all library specs in one Vitest invocation.
- The first offline gazetteer covers Toronto and selected Canadian cities and postal prefixes. Elsewhere use device location, rounded before submission, with the browser’s IANA zone. Raw city and postal input is discarded.
- Children are ages 0–17 and adults 18–120. Interest chips and place data come from the local catalog.
- Commitments repeat weekly in household local time, with a required end time. Add each one before finishing setup.
- Walkers and drivers select a one-way limit from 5 to 60 minutes in 5-minute steps. New choices default to 25 minutes. Existing households retain their previous limit until they save the slider. Travel estimates allow for indirect roads. Today requires a matching recheck on the household’s local day. All app environments read public feed snapshots. Only automated tests inject fictional listings.
- The forecast starts today. Fresh checks qualify the next three days as likely, extending through day seven when two sources agree. The strongest pick supplies the day label.
- Store one snapshot per public feed. Check it again before showing anything today. Only enable sources with reviewed terms and a known venue.
- Use one image and one origin on Container Apps Consumption, with separate web and job identities. Azure SQL free tier is for a pilot. Pause at the cap and run migrations out of band.
- Keep deterministic reasons. Only an explicit request on Today loads the browser Prompt API adapter, and only an already available English model runs. No download or remote fallback.
- During setup, revisiting an answer advances to the following question in order. An edit from Household returns to the summary once all applicable answers are present. The server remembers the first missing question and the return destination across reloads. Leaving an edit discards its unsaved draft. Ignore device location responses after leaving the question.
- Read older partner and child flags as one “Who’s at home?” answer. Rewrite them on the next successful save. Remove answers for people who leave. Weekly plans use first names, so a rename updates the attendee and a removed attendee becomes Everyone. A shared name stays in place while someone still uses it.
- The optional faith choice affects ranking inside the API. The [catalog](../backend/src/Oggio.Infrastructure/catalog.json) supplies initial festival and community keywords and the local time windows from [L2-046](specs/L2.md#l2-046-faith-in-ranking). A whole-word title match earns one bonus. Skipping the question removes both adjustments.
- Use Toronto’s open recreation API for explicitly dated all-ages swims and skates. Skip restrictions, ambiguous schedules and unmapped locations.
- Serve the API through attribute-routed `[ApiController]` controllers instead of minimal API endpoint maps. Controllers group each resource's actions in one discoverable type and keep `Program` to hosting concerns. Routes and payloads are unchanged. Binding failures return the same safe 400 ProblemDetails as handler validation, and implicit `[Required]` inference stays off so missing fields reach the application's own checks.
- Dispatch application requests with MediatR 12.5.0, pinned exactly because it is the last Apache-2.0 release; 13.x needs a commercial licence. It replaces the source-generated `Mediator` package. Handlers return `Task`, commands and queries share `IRequest<T>`, and one `AddOggioRequests` call registers handlers and the validation behavior with scoped lifetime in both hosts.
