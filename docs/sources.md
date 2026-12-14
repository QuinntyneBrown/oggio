# Event sources

[Household picks](discovery.md#household-results) come from an operator-reviewed
registry. Public search can also check specific calendars from the visitor's
browser. Coverage varies by area, time of year and publisher. A mapped location
is no guarantee that a calendar has events there. Check the linked organiser
for changes, closures, prices, registration and admission rules.

## Shared calendars

[The registry](../backend/src/Oggio.Discovery/sources.json) currently has nine
entries. Four cover different categories at the same provider.

| Source | What qualifies for household matching |
| --- | --- |
| [Toronto recreation](https://open.toronto.ca/dataset/registered-programs-and-drop-in-courses-offering/) | 49 named drop-in activities, from badminton and family play to dance, chess and skating. Each session needs a single date, matching weekday, times, age limits and one of 203 [mapped facilities](https://open.toronto.ca/dataset/parks-and-recreation-facilities/). Skip ambiguous, age-restricted or unmapped sessions we cannot match safely. |
| [Toronto Public Library programs](https://open.toronto.ca/dataset/library-branch-programs-and-events-feed/) | In-person events at 100 [mapped branches](https://open.toronto.ca/dataset/library-branch-general-information/). Require an active or upcoming event, open registration flags, a recognised audience and local times. Link straight to the event. Exclude full, closed and unrecognised listings. |
| [Ottawa Public Library RSS](https://booking.biblioottawalibrary.ca/en/rss-events) | Programs at 25 mapped branches. Require a start and an explicit audience such as all ages, adults or one age range. Ignore publication dates and ambiguous ages. |
| [613cal](https://613cal.ca/agents.txt) | Ottawa-area single, timed events with known venues, coordinates and a family, all-ages or adult audience. Exclude nightlife, conferences and incomplete calendars. [613cal](https://613cal.ca/) invites readers to use and cite the event feed. Show the source and original listing. |
| [Togather](https://togather.foundation/llms.txt) | Greater Toronto music, arts, culture and community events. Query a fixed 75 km area around Toronto. Require published in-person events with usable coordinates and a [CC0](https://creativecommons.org/publicdomain/zero/1.0/) declaration on each record. Leave library events to the direct feed. Assume no child eligibility without all-ages evidence. The [public Toronto node](https://staging.toronto.togather.foundation/api/v1/events) is a staging service. Availability and identifiers can change. |
| [Artsdata](https://docs.artsdata.ca/architecture/overview.html) | Canadian performances and cultural events at [59 mapped venues](arts-venues.md). Query the [public knowledge graph](https://docs.artsdata.ca/architecture/sparql.html) with known place identifiers. Check the municipality, time zone, attendance mode and status. Titles alone never determine a location. Artsdata and the underlying Wikidata coordinate statements use CC0. |

Contains information licensed under the [Open Government Licence – Toronto](https://open.toronto.ca/open-data-licence/)
and the [Open Government Licence – City of Ottawa](https://ottawa.ca/en/city-hall/open-transparent-and-accountable-government/open-data/open-data-licence-version-20).
Ottawa locations use the [city facilities layer](https://maps.ottawa.ca/arcgis/rest/services/City_Facilities/MapServer/0)
and existing rounded branch coordinates © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright).
See the [Canadian place directory](discovery-places.md) for the Natural Resources Canada
records, terms and time zones. The app makes no geocoding requests.

### Age and admission rules

- Check [public swimming](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/swim-water-activities/drop-in-swimming/),
  [skating and ice programs](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/ice-snow-activities/public-leisure-skating/)
  and [free recreation centres](https://www.toronto.ca/explore-enjoy/parks-recreation/how-to-use-our-services/how-to-register-for-recreation-programs/free-lower-cost-recreation-options/)
  when changing [the city's free admission rules](../backend/src/Oggio.Infrastructure/Discovery/TorontoAdapter.cs).
  A free admission label covers the session. Equipment, rentals and reservations may have separate conditions.
- [Library matching](../backend/src/Oggio.Infrastructure/Discovery/LibraryAdapter.cs)
  narrows audience bands using published titles and [Ready for Reading](https://tpl.ca/ready-for-reading/programs/),
  [After School Club](https://tpl.ca/programs-and-classes/programs-for-kids-families/after-school-clubs/)
  and [children's program](https://tpl.ca/programs-and-classes/programs-for-kids-families/) guidance.
  Ages in setup are whole years. For a one-year-old, check the exact month range
  on the listing. Only explicitly identified free programs, including selected
  [EarlyON](https://www.ontario.ca/page/early-child-development) sessions and
  [Leading to Reading](https://tpl.ca/using-the-library/services/leading-to-reading/),
  receive a zero price.
- A missing price or a range never qualifies as free by itself. When a source
  omits the finish time and its adapter supports that case, reserve the rest
  of the local day and show that the end is unlisted.

## Public calendars in the browser

[The area directory](../frontend/projects/forecast/src/lib/web-calendars/areas.ts)
defines the places visitors can select. Opening the picker makes no publisher
request. After **Check calendars**, these additional rules apply.

| Selection | Source and restrictions |
| --- | --- |
| Toronto recreation and library | Read `toronto-v1.json` from the Oggio origin only. Available in the full app and the optional Toronto [static build](discovery.md#static-site). Same municipal terms as above. |
| Other public searches | Check Artsdata for named municipalities. Preserve the venue's local time. Unmapped venues can appear as public leads. |
| Greater Toronto, Togather | Choose music, arts, community, culture, education, sports or general. The broad scan checks each category before following any cursors. Only CC0 entries qualify. **All calendars** also includes the city file. A matching city session takes precedence for price and age limits. |
| Ottawa & Gatineau | Also check 613cal and [OttRec](https://ottrec.ca/). [OttRec's simplified export](https://data.ottrec.ca/docs) supplies date ranges and daily timetables. Skip facility warnings, parse errors, unknown exceptions and sessions on or after a change to special hours. Require a current facility observation. Confirm reservations with the city. |
| Calgary | [City of Calgary](https://data.calgary.ca/resource/n625-9k5x.json) event dates, including separately published sessions. Contains information licensed under the [Open Government Licence – City of Calgary](https://data.calgary.ca/stories/s/Open-Calgary-Terms-of-Use/u45n-7awa/). |
| Edmonton | [City of Edmonton](https://data.edmonton.ca/resource/64u3-c7bh.json) event openings. A multi-day span only supplies the first day. Contains information licensed under the [Open Government Licence – City of Edmonton](https://data.edmonton.ca/stories/s/Open-Government-Licence-Edmonton/msh8-if28/). |
| Selected Québec regions | Confirmed opening dates and venues adapted from [SIT Québec · Ministère du Tourisme](https://www.donneesquebec.ca/recherche/dataset/sit-quebec-evenements), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Filter the provincial download by municipality. |

[OttRec data attribution](https://data.ottrec.ca/) applies to Ottawa drop-ins.
Compiled data © Patrick Gaskin. [github.com/ottrec/scraper](https://github.com/ottrec/scraper).
Facility information and schedules © City of Ottawa. [City facility listings](https://ottawa.ca/en/recreation-and-parks/facilities/place-listing).
Address data © Patrick Gaskin.

Some sites appear only as links. The Toronto Festivals & Events file is on a
[disallowed download path](https://ckan0.cf.opendata.inter.prod-toronto.ca/robots.txt).
The app has no automated access to Eventbrite, paywalls, private calendars or
general search results. A visitor can open their own saved calendar or structured
event page. Oggio never republishes those files.

## Refresh rules

The job checks robots once per host per pass and applies its rules to each URL.
It waits at least 10 seconds or the requested crawl delay between requests,
refuses redirects and noindex responses, and stops contacting a host on 429
or 503 for the rest of that pass. At most four hosts run concurrently. Each
response has a 30 second and 4 MiB limit. A paged feed must complete within
12 pages and 12 MiB. An incomplete page, failed cursor or truncated city
response cannot replace a good snapshot.

An empty feed or one with near events becomes due after two hours. A feed
with distant events waits a day. A snapshot expires 48 hours after the
earlier of its check and publisher generation time, when supplied. A first
observation can appear on a future date. A second matching title, venue,
start and end verifies it. A valid HTTP 304 can confirm an unchanged feed.
Changing a mapping invalidates HTTP validators. Today needs verification
on the household's local date.

The job stores the source URL, freshness and revalidation information, a
mapping digest and public listing facts. It discards the original body,
descriptions and images. Removed and unapproved URLs stop contributing to
the index. Keep publisher examples in tests only.

## Adding a source

1. Review publication terms, rate limits, attribution, robots and the data
   format. Enable a named HTTPS endpoint with no secrets. Record its scope
   here. A browser source also needs CORS, user-facing disclosure and a
   specific origin in the [static](../frontend/projects/oggio/src/calendars.html)
   and [app](../backend/src/Oggio.Api/BrowserPolicy.cs) connection policies.
2. For shared discovery, use a supported adapter or implement one with a
   bounded response. The registry accepts `ical`, `rss` (including Atom),
   `jsonld`, `toronto-drop-in`, `toronto-library`, `613cal`, `shared-events`
   and `artsdata`. Use exact venue keys where the feed omits coordinates.
   When changing adapter semantics independently of the registry, update
   the mapping version in [RefreshHandler](../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs).
3. Test missing and contradictory facts, closures, capacity, age limits,
   time zones, partial responses and expiry. Follow the [walkthrough](test-plans/discovery.md).
   Revisit approval, age and price rules when the publisher changes them.
