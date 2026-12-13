# Decisions

- SQLite in Development keeps setup local. Azure uses SQL Server through EF Core.
- A one-year host-only cookie holds a random token. Only its SHA-256 digest is stored. Submitted answers live together in one versioned household row.
- Unsent drafts live in tab storage to survive reloads without leaving a permanent local copy.
- Angular 22 supplies OnPush and zoneless defaults. The CLI test target runs all library specs in one Vitest invocation.
- The first offline gazetteer covers Toronto and selected Canadian cities and postal prefixes. Elsewhere use device location, rounded before submission, with the browser’s IANA zone. Raw city and postal input is discarded.
- Children are ages 0–17 and adults 18–120. Interest chips and place data come from the local catalog.
- Commitments repeat weekly in household local time, with a required end time. Add each one before finishing setup.
- Walkers and drivers select a one-way limit from 5 to 60 minutes in 5-minute steps. New choices default to 25 minutes. Existing households retain their previous limit until they save the slider. Travel estimates allow for indirect roads. Today requires a matching recheck on the household’s local day. Development samples are marked.
- The forecast starts today. Fresh checks qualify the next three days as likely, extending through day seven when two sources agree. The strongest pick supplies the day label.
- Store one snapshot per public feed. Check it again before showing anything today. Only enable sources with reviewed terms and a known venue.
- Use one image and one origin on Container Apps Consumption, with separate web and job identities. Azure SQL free tier is for a pilot. Pause at the cap and run migrations out of band.
- Keep deterministic reasons. Only an explicit request on Today loads the browser Prompt API adapter, and only an already available English model runs. No download or remote fallback.
- After revisiting an answer, move through the following questions in order and keep applicable prior answers. Discard location responses that arrive after leaving the step.
- Use Toronto’s open recreation API for explicitly dated all-ages swims and skates. Skip restrictions, ambiguous schedules and unmapped locations.
