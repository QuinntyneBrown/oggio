# Event sources

See [Admin Sources](admin-sources.md) for run history, retries and owner review of additional calendars.

[Household picks](discovery.md#household-results) come from an operator-reviewed
registry. Public search can also check specific calendars from the visitor's
browser. Coverage varies by area, time of year and publisher. A mapped location
is no guarantee that a calendar has events there. Check the linked organiser
for changes, closures, prices, registration and admission rules.

## Canadian theatrical releases

[TMDB](https://www.themoviedb.org/) supplies location-free openings. The [owner-managed feed](admin-sources.md#canadian-films) reads [Now Playing](https://developer.themoviedb.org/reference/movie-now-playing-list) and [Upcoming](https://developer.themoviedb.org/reference/movie-upcoming-list) for Canada, then [release dates](https://developer.themoviedb.org/reference/movie-release-dates), [movie details](https://developer.themoviedb.org/reference/movie-details) and posters. Requests use public catalogue parameters and IDs. The family’s place, age, interests, identifiers and plans stay out of these requests. Posters are served by Oggio. An optional user-initiated Google search shares the title and any place explicitly entered. Cinema availability, showtimes and streaming are outside this feed.

This product uses the TMDB API but is not endorsed or certified by TMDB. Free use is non-commercial with attribution. Obtain a commercial licence before commercial launch. See [licence and logo requirements](licenses/tmdb.md).

### Oggio selections before connection

The [reviewed list](../backend/src/Oggio.Application/Outings/GetToday/ReviewedFilms.cs) contains factual Canadian openings checked on 16 December 2026. Oggio supplies the summaries and original title art. The links document the dates, runtimes, certificates and advisories. There is no automated collection from these sites.

| Release | Canadian opening | Alberta classification |
|---|---|---|
| Flavia Girl Detective | [4 December 2026](https://www.cineplex.com/movie/flavia-girl-detective) | [PG, 96 min](https://www.alberta.ca/search-movie-ratings.aspx?fid=33906) |
| Ink | [11 December 2026](https://www.cineplex.com/movie/ink) | [14A, 116 min](https://www.alberta.ca/search-movie-ratings.aspx?fid=33933) |
| Dune: Part Three | [18 December 2026](https://www.cineplex.com/movie/dune-part-three) | [PG, 150 min](https://www.alberta.ca/search-movie-ratings.aspx?fid=33856) |

Each entry expires 21 days after opening. Actual cinema availability varies. Check both sources and add local artwork before including another release. A connected TMDB catalogue takes precedence even when disabled, empty or stale.

## Optional school calendar

The [family search](../tools/families/README.md#school-holidays) can read a school year table once
on request. Source and table settings are in `SchoolCalendars` in the registry. Scheduled
refreshes exclude this table. Only the [Ontario Ministry of Education calendar](https://www.ontario.ca/page/school-year-calendars)
is configured. © King's Printer for Ontario. Use it for private, non-commercial planning and retain
the credit. See the [copyright information](https://www.ontario.ca/page/copyright-information).
The release time, age range and vacation months are local planning assumptions.

## Shared calendars

[The registry](../backend/src/Oggio.Discovery/sources.json) lists the
shared entries, [local programmes](#local-programmes), personal
drop-in boards and [sports and music sources](#sports-and-music). Four shared
entries cover different categories at the same provider.

| Source | What qualifies for household matching |
| --- | --- |
| [Toronto recreation](https://open.toronto.ca/dataset/registered-programs-and-drop-in-courses-offering/) | Reviewed activities and family variants, including recreation, dance, chess and skating. Family sessions require a child and preserve the published age limits. Each session needs a single date, matching weekday, times, age limits and one of 203 [mapped facilities](https://open.toronto.ca/dataset/parks-and-recreation-facilities/). Skip ambiguous, age-restricted or unmapped sessions we cannot match safely. |
| [Toronto Public Library programs](https://open.toronto.ca/dataset/library-branch-programs-and-events-feed/) | In-person events at 100 [mapped branches](https://open.toronto.ca/dataset/library-branch-general-information/). Require an active or upcoming event, open registration flags, a recognised audience and local times. Link straight to the event. Exclude full, closed and unrecognised listings. |
| [Ottawa Public Library RSS](https://booking.biblioottawalibrary.ca/en/rss-events) | Programs at 25 mapped branches. Require a start and an explicit audience such as all ages, adults or one age range. Ignore publication dates and ambiguous ages. |
| [Brampton](https://bramlib.libnet.info/events), [Hamilton](https://events.hpl.ca/events), [Oakville](https://attend.opl.on.ca/events) and [Waterloo](https://calendar.wpl.ca/events) public libraries | Selected in-person programs from each Communico **Add To Calendar** subscription. The maps cover 9, 24, 7 and 4 branches respectively. A subscription includes up to 500 sessions before filtering. Later dates may be missing. |
| [Ajax](https://ajaxlibrary.libnet.info/events), [Cambridge](https://ideaexchange.libnet.info/events) and [Middlesex County](https://middlesex.libnet.info/events) public libraries | The same subscription checks cover 4, 5 and 14 locations respectively, including River Heights EarlyON in Middlesex. Exclude placeholder locations even when they have coordinates. |
| [613cal](https://613cal.ca/agents.txt) | Ottawa-area single, timed events with known venues, coordinates and a family, all-ages or adult audience. Exclude nightlife, conferences and incomplete calendars. [613cal](https://613cal.ca/) invites readers to use and cite the event feed. Show the source and original listing. |
| [Togather](https://togather.foundation/llms.txt) | Greater Toronto music, arts, culture and community events. Query a fixed 75 km area around Toronto. Require published in-person events with usable coordinates and a [CC0](https://creativecommons.org/publicdomain/zero/1.0/) declaration on each record. Leave library events to the direct feed. Assume no child eligibility without all-ages evidence. The [public Toronto node](https://staging.toronto.togather.foundation/api/v1/events) is a staging service. Availability and identifiers can change. |
| [Artsdata](https://docs.artsdata.ca/architecture/overview.html) | Canadian performances and cultural events at [59 mapped venues](arts-venues.md). Query the [public knowledge graph](https://docs.artsdata.ca/architecture/sparql.html) with known place identifiers. Check the municipality, time zone, attendance mode and status. Titles alone never determine a location. Artsdata and the underlying Wikidata coordinate statements use CC0. |

Contains information licensed under the [Open Government Licence – Toronto](https://open.toronto.ca/open-data-licence/)
and the [Open Government Licence – City of Ottawa](https://ottawa.ca/en/city-hall/open-transparent-and-accountable-government/open-data/open-data-licence-version-20).
Ottawa locations use the [city facilities layer](https://maps.ottawa.ca/arcgis/rest/services/City_Facilities/MapServer/0)
and existing rounded branch coordinates © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright).
See the [Canadian place directory](discovery-places.md) for the Natural Resources Canada
records, terms and time zones. The app makes no geocoding requests.

### Library subscriptions

Each `library-ical` source has a specific library, publisher host, export
identifier and branch map. Keep confirmed, individually timed UTC sessions
at a known branch. Both coordinates must match the branch to within 0.001
degrees. Build the publisher's event link from the numeric iCalendar UID.
The earliest export timestamp limits freshness. Skip closures, virtual,
private, recurring and unrecognised programs. Discard descriptions after
checking the audience and availability. Use the listing for registration,
accessibility, fees and capacity. The subscription can omit changes to
availability. These calendars do not carry a municipal open data licence.

[Audience rules](../backend/src/Oggio.Infrastructure/Discovery/LibraryAudience.cs)
vary by library. Check [Brampton's children's guide](https://www.bramptonlibrary.ca/children),
[Movers and Shakers](https://bramlib.libnet.info/event/17171492),
[school age programs](https://bramlib.libnet.info/event/17156335),
[Game On!](https://bramlib.libnet.info/event/17171328) and
[Hamilton's program listings](https://events.hpl.ca/event/17526600)
before changing title mappings. [Oakville](https://attend.opl.on.ca/event/17413214)
and [Waterloo](https://www.wpl.ca/policies/programming/) also specify
audiences in their exports. Check a child's age in months with the branch
when a whole year overlaps a boundary. Library membership alone is no
evidence that materials, registration or admission are free.

Other reference listings include Ajax's [Family Storytime](https://ajaxlibrary.libnet.info/event/4417961)
and [EarlyON music](https://ajaxlibrary.libnet.info/event/4418243),
[Cambridge meet-ups](https://ideaexchange.libnet.info/event/17507112) and
[Middlesex Play & Learn](https://middlesex.libnet.info/event/16771062).
A title like Holiday LEGO has a children's audience without a precise range.
Use the school-age band for matching and ask the visitor to check ages.
Exclude series with known unreported waitlists. The subscription's
`CONFIRMED` status means the program is scheduled. All seats may be taken.
For instance, compare the event pages for [Makerspace Coding Club](https://ajaxlibrary.libnet.info/event/4418469)
and [Mahjong Morning](https://ideaexchange.libnet.info/event/17137868).
See [Lambton County Library](https://lclibrary.libnet.info/events) directly.
Most of its branch entries lacked coordinates when checked.

### Age and admission rules

- Request Toronto recreation by local date in two 15-day windows.
  Keep the activity rules in the reader so a new programme category does
  not require a matching change to an upstream title filter. Both windows
  must be complete before the saved calendar changes.
- Check [public swimming](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/swim-water-activities/drop-in-swimming/),
  [skating and ice programs](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/ice-snow-activities/public-leisure-skating/)
  and [free recreation centres](https://www.toronto.ca/explore-enjoy/parks-recreation/how-to-use-our-services/how-to-register-for-recreation-programs/free-lower-cost-recreation-options/)
  when changing [the city's free admission rules](../backend/src/Oggio.Infrastructure/Discovery/TorontoAdapter.cs).
  Toronto lists [no admission fee for child or youth drop-in sports](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/sports/sports-activities/).
  For those sports, request the CKAN `Section` column alongside both age limits.
  The regular sports section must end before the adult day rate begins at 19.
  In the [Enhanced Youth Spaces](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/youth-recreation/)
  sports section, require a range inside the [13 to 24 youth band](https://www.toronto.ca/explore-enjoy/parks-recreation/how-to-use-our-services/recreation-program-policies-procedures/).
  Both rules require a minimum age below 18. A family or caregiver session,
  a reservation, a missing section or an open age range needs independent
  price evidence. A free child place cannot establish the cost for an adult.
  The new column changes the source URL. Refresh the calendar after updating.
  Toronto's swimming policy also specifies ages zero through five with
  caregivers for preschool swim. An explicit younger maximum still applies.
  Only the reviewed source can replace a missing upper bound. Conflicting
  numeric values disqualify the row.
  For age-specific shinny and leisure skating, use the intersection of
  the facility ages and the city's published audience band. A narrower
  local session keeps its limits. Skip sessions with no ages in common.
  A reviewed `Activity` may also include a `Qualifier` in the source registry.
  Match the entire drop-in category, including its subtitle after a colon or
  in parentheses. The row must still supply compatible ages, date and times.
  The open swim and skate categories above require all-ages admission.
  [Youth spaces](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/youth-recreation/)
  and [dance drop-ins](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/arts-hobbies-interests/dance-programs/)
  keep their published limits. A [fitness class](https://www.toronto.ca/explore-enjoy/parks-recreation/program-activities/fitness/)
  may have a lower age limit only. These mappings cannot set prices.
  A free admission label covers the session. Equipment, rentals and reservations may have separate conditions.
- For swimming, `PoolSupervision` records the applicable city's age bands.
  Check Toronto's swimming policy above and [Mississauga's wristband rules](https://www.mississauga.ca/recreation-and-sports/sports-and-activities/swimming/swimming-wristbands/)
  when updating these limits. Use the category on a community calendar
  or a recognized municipal swim programme to attach the rules. Family
  search plans for the strictest ratio among the supervised children
  present without assuming swim tests or extra equipment. Review the
  linked policy for mixed groups and current admission conditions.
- When the recreation windows contain ice sessions, two optional requests
  check the [indoor arena list](https://open.toronto.ca/dataset/indoor-ice-rinks/)
  and [rink service notices](https://www.toronto.ca/data/parks/live/skate_allupdates.json).
  Match the exact municipal location ID. Missing data and empty notice
  lists are distinct. Neither proves a rink is open. The status of one
  pad cannot establish a future closure or a pool's availability.
  Check [current alerts](https://www.toronto.ca/explore-enjoy/parks-recreation/places-spaces/parks-recreation-service-alerts/outdoor-rink-closures-service-alerts/)
  before leaving. Both supplements are limited to 512 KiB each within
  the same calendar budget. Their absence preserves the schedule.
- [Library matching](../backend/src/Oggio.Infrastructure/Discovery/LibraryAdapter.cs)
  narrows audience bands using published titles and [Ready for Reading](https://tpl.ca/ready-for-reading/programs/),
  [After School Club](https://tpl.ca/programs-and-classes/programs-for-kids-families/after-school-clubs/)
  and [children's program](https://tpl.ca/programs-and-classes/programs-for-kids-families/) guidance.
  Ages in setup are whole years. For a one-year-old, check the exact month range
  on the listing. When only a broad audience group is available, confirm
  exact ages on the event page. A title can narrow the published group,
  but a school grade or number of months cannot be read as years.
  Check prerequisites for an advanced or intermediate session.
  Only explicitly identified free programs, including selected
  [EarlyON](https://www.ontario.ca/page/early-child-development) sessions and
  [Leading to Reading](https://tpl.ca/using-the-library/services/leading-to-reading/),
  receive a zero price.
- A missing price or a range never qualifies as free by itself. When a source
  omits the finish time and its adapter supports that case, reserve the rest
  of the local day and show that the end is unlisted.
- A map pin does not establish that visitors can attend. Both paths reject
  explicit virtual events, placeholder venues and holiday closures, even
  when an aggregator marks them as in person. A class about online safety or
  virtual reality can still take place at a branch.

## Local programmes

For personal use, run `./ingest --region "Greater Toronto"` (Windows
`.\ingest.cmd --region "Greater Toronto"`). Development with SQLite also
reads a small set of reviewed publisher pages. The local API needs a restart
after a registry change. Hosted discovery, SQL Server, calendar exports and
browser fetches exclude these sources. Keep these facts local and check
publisher terms before any other use.

| Calendar | Selection |
| --- | --- |
| [BurlOak Theatre Group](https://www.botg.ca/holidaypantomime) · [access rules](https://www.botg.ca/robots.txt) · [Visit Oakville](https://visitoakville.com/events/) · [access rules](https://visitoakville.com/robots.txt) | For personal search, credit both hosts. Read the all-ages series and its current show, then one directory and at most one matching article. The directory supplies a title and dated range. Require the same venue, street, town, booking link and a shared passage. Keep only the producer’s explicit starts inside that range. Discard the description. Leave price and end time unknown. Never request the box office or images. |
| [Evergreen](https://www.evergreen.ca/evergreen-brick-works/explore/) · [copyright notice](https://www.evergreen.ca/privacy-accessibility-policies/) | Credit Evergreen and the authors. Keep the notice with the data. Use the text for personal or community planning only. No resale or commercial use. No images. Read up to two featured programme pages and check their dates, venue and separate daily schedules. A free activity can still require payment at the entrance. Check parking and the shuttle before leaving. |
| [Burlington IQ](https://burlingtoniq.ca/holiday-events/) · [privacy](https://burlingtoniq.ca/privacy/) · [park location](https://mapcarta.com/W25795899) © OpenStreetMap contributors | A single seasonal guide may publish dates without times in its event record. Read daily hours only when the visible answer, structured answer, weekday, date range and reviewed street agree. Require an invitation to families or all ages. Skip exceptions and leave admission unknown. Check the linked organiser before travelling. |
| [The Oakville Digest](https://oakvilledigest.ca/events/) · [terms](https://oakvilledigest.ca/terms/) | Read up to eight upcoming pages. A matched article can confirm a minimum age, a fee per participant or a family spectator game when its date, hours, place and age evidence agree with the structured listing. Leave tiered admission unpriced. This uses the same pages without opening ticket links. The [lab](https://visitoakville.com/partner/steamulation-lab-2/) pin estimates the street block from neighbouring addresses in the [Oakville address layer](https://skfd.github.io/oakville-address-layer/). Contains information licensed under the [Open Government Licence — Town of Oakville](https://www.oakville.ca/town-hall/town-studies-plans-projects/town-initiatives/open-data/open-data-licence/). |
| [Kakiout](https://kakiout.com/toronto) · [API](https://kakiout.com/openapi.yaml) · [terms](https://kakiout.com/terms) | Read public family events through the next 30 days, including events already underway. Require a published, in-person listing with a confirmed duration or explicit daily programme hours that agree with both endpoints. Skip ambiguous dates, booking status and age limits. Check availability and age suitability with the organiser. Credit Kakiout and retain the link to its listing. |
| [Experience Brampton](https://experiencebrampton.ca/events/) · [city terms](https://www.brampton.ca/EN/Online-Services/Pages/TermsofUse.aspx) | Compare the monthly calendar with each linked event. Require the same title, start time and a known venue for a family programme. Check admission and duration separately with the organiser. |
| [Sauga Arts HUB](https://www.saugaartshub.com/events/month/) · [content policy](https://www.saugaartshub.com/content-policy/) | Read the published month grid and structured events. Confirm the title, dates, times, address, venue, age guidance and cost against the linked page. Check the organiser’s listing for tickets and age recommendations. |
| [Live Port Credit](https://liveportcredit.com/feed/) | Read the community RSS feed once. Use dated, family-friendly entries with explicit hours, a recognised address and clear admission information. Individual vendors may charge separately. |
| [Voice Linking Association](https://www.voicelinking.org/newslist) · [RSS](https://www.voicelinking.org/newslist?format=rss) · [access rules](https://www.voicelinking.org/robots.txt) | Personal planning only. Read the public feed once, with no requests for articles, images or registration pages. Keep the link to the organiser. Confirm registration and availability. The [municipal centre directory](https://www.oakville.ca/parks-recreation-culture/facilities-rentals/facility-locations/community-centres/) names the site. The [pool location](https://www.places2swim.com/locations/queen-elizabeth-park-pool-in-oakville-ontario-canada/c76ca2fe-8079-4022-b774-c93a7ca82641) approximates the building, so check the correct entrance. |
| [TaDa Treats](https://www.tadatreats.ca/workshops) | Match upcoming workshop cards to the full date, venue, time, age band and per-child fee. Confirm adult attendance and availability at booking. |
| [Tinker Trail](https://tinkertrail.ca/) · [venue](https://tinkertrail.ca/schedule/) · [map](https://mapcarta.com/N6556403973) | Read one featured programme page and at most two linked ticket pages. Require a single class with a mapped venue, explicit ages and per-child cost. Verify the full date, local hours, currency, offer window and positive inventory on the event page. Check remaining tickets and caregiver rules before leaving. No poster downloads, checkout or term passes. |
| [Riverdale Farm](https://riverdalefarmtoronto.ca/) | Check the family audience, address, free access, year-round hours including holidays and explicit daily activity start. Skip exceptions and leave the end time unknown. |
| [Ontario Parks](https://www.ontarioparks.ca/events) · [© King's Printer for Ontario](https://www.ontario.ca/page/copyright-information) · [map](https://mapcarta.com/W151891140) | Read one public agenda. Match the date, weekday, start and mapped park to the corresponding panel. Require a family invitation and end time. Skip conflicting times, restricted ages and webinars. Check park admission, weather and the exact meeting place with the park. |
| [Downsview Park](https://downsviewpark.ca/events) · [terms](https://downsviewpark.ca/terms-and-conditions) | Follow upcoming single dates. Verify each against its full Smart Date fields, title, park zone and any linked [programme rules](https://downsviewpark.ca/nature-connection). Free admission requires an explicit tag. Register with the park and check the meeting point. |
| [Toronto and Region Conservation Authority](https://calendar.trca.ca/) · [terms](https://trca.ca/terms-of-service/) | Read current programmes for temporary personal planning. Match a reviewed address, venue, title, times, admission type and age guidance across the index and detail page. Verify tickets with the organiser. Keep these facts local. |
| [Christmas Fair Etobicoke](https://christmasfair.ca/) | Read dates from the organiser’s calendar link on its public homepage. Confirm the address and displayed market hours for each day. Admission and the hours for individual attractions are separate. |
| [The Riverwood Conservancy](https://theriverwoodconservancy.org/) · [privacy](https://theriverwoodconservancy.org/privacy-policy/) | Follow links directly under the events menu. Match the heading, weekday, complete date, start and end times, family eligibility and meeting point. Check registration and donations on the event page. |
| [Harbourfront Centre](https://harbourfrontcentre.com/whats-on/) · [privacy policy](https://harbourfrontcentre.com/privacy-policy/) | For free family programmes, corroborate the date and first start on the weekly board with the venue, admission and individual performance times. Use numbered notes to distinguish topics within one programme. Venue points approximate the campus location from [Wikidata](https://www.wikidata.org/wiki/Q126485614). |
| [Peel Art Gallery, Museum and Archives](https://pama.imiscloud.com/PAMA/PAMA/Events/Events_List.aspx) · [privacy](https://www.pama.peelregion.ca/about/privacy) · [Peel website terms](https://www.peelregion.ca/about/privacy/terms-use) | Read public iMIS calendar facts for personal use. Validate event and site keys against the public list. Confirm the date, timezone, title, age guidance and reviewed address on the registration page. Keep each booking separate. Membership discounts do not establish free admission. Confirm the finish time and check availability with the museum. The [museum location](https://en.wikipedia.org/wiki/Peel_Art_Gallery%2C_Museum_and_Archives) is approximate. |
| [Toronto International Ballet Theatre](https://www.torontoballet.ca/) · [terms](https://www.torontoballet.ca/terms-conditions) | Match a current season and venue to individual performance times and audience information. Check ticket dates in the page without contacting sellers. Confirm seats and duration at booking. |
| [The Christmas Story](https://www.thechristmasstory.ca/faq) | Match the weekday and time on reservation links with the year in the booking path. Children are welcome. Suggested donations are optional. |
| [Second City Toronto](https://ca.tickets.secondcity.com/agb) | Public ticket calendar, single on-sale Kids performances at the Mainstage. Use the displayed minute. Record a published starting price as a lower bound and leave hidden end times unknown. |
| [Royal Botanical Gardens](https://www.rbg.ca/events-experiences/) · [terms](https://www.rbg.ca/website-terms-policies/) | Follow featured experiences and read structured events at Hendrie Park. For the winter operating calendar, account for the January rollover and closures. |
| [Downey’s Farm](https://downeysfarm.com/) | Check linked festival and farm event pages for structured schedules. Use explicit Santa dates and farm hours where published. Individual activities can require separate reservations. |
| [Mississauga neighbourhood schedules](https://onkids.ca/mississauga/) · [personal use terms](https://onkids.ca/terms/) | Use small public boards for local, non-commercial planning only. Read the dated sessions for reviewed locations. The publication date must be fresh. Do not fetch the individual calendar downloads. These boards never request the booking system. Library programmes come from the city's catalogue instead. Check the linked schedule and confirm exceptions with the operator. |
| [Mississauga recreation locations](https://www.mississauga.ca/recreation-and-sports/locations-and-rentals/locations/) · [indoor facility types](https://www.mississauga.ca/recreation-and-sports/locations-and-rentals/) · [terms](https://www.mississauga.ca/home/privacy-and-terms/) | © City of Mississauga. For private study, share one directory read across approved pool and skating boards. Match a reviewed programme, venue name, street and facility type. The directory can flag a general site notice. Check the linked location for affected dates and activities. |
| [Active Mississauga](https://anc.ca.apm.activecommunities.com/activemississauga/activity/search) · [city terms](https://anc.ca.apm.activecommunities.com/activemississauga/publiccontents/termsofuse) · [vendor terms](http://www.activenetwork.com/information/terms-of-use.htm) | Read the city's public registration catalogue directly, without an account. Search only library drop-in programmes for the next 14 days at 16 mapped branches. Take single dates from the search. Take a weekly programme's dates only from its own date page, including breaks and exception dates. Each pass reads the 20 date pages with the soonest sessions. Skip full sessions, older adult programmes, unmapped branches and any date page with an unfamiliar layout. Never read fees, enrolment or participant data. A price is never assumed. Confirm closures with the branch. |
| [City of Mississauga](https://www.mississauga.ca/arts-and-culture/) · [terms](https://www.mississauga.ca/home/privacy-and-terms/) | © City of Mississauga. Combine featured links with the current guide linked by [Visit Mississauga](https://www.visitmississauga.ca/). The city supplies the Family or All Ages designation, venue and either the session list or a matching structured performance. Check Adamson Estate, Benares Historic House, Bradley Museum, Meadowvale Theatre and Living Arts Centre. Local searches use recognised activity terms from the programme text. |

For compact sports cards, compare the visible title, month and day, weekday,
local start and venue with the structured event and its mapped street address.
The scheduled, in-person event must give both times on the same local day.
The description must name a single sport and explicitly welcome families.
Require separate adult and youth admission on every copy of the sports card.
Leave the price unknown. Skip truncated descriptions, conflicting copies and
age restrictions. A shortened card without the workshop description cannot
confirm a child's minimum age or a per-person price. This uses the existing
calendar pages without opening event details.

The adapter reads public listing facts only. It never follows ticket links.
The calendar template reader does not contact the calendar provider.
For an event details panel, it accepts one UTC interval or an explicit
daily repeat of up to seven dates. If the local hours, date span or venue
disagree, it skips the whole repeat. The organiser page is the source.
Garden and farm hours describe the entire event window. Confirm timed entry,
seats and fees with the organiser. These pages and their markup can change.
The index can follow new links automatically. Review empty or partial
results when publishers change their markup or publish a new programme.

For a required iMIS booking, check the separate registration deadline
against the event start and local time zone. A date alone leaves the exact
cutoff unknown. A precise deadline expires a recommendation even if a
second calendar omits the cutoff. A short instructor-led making workshop
with a registration deadline can show the booked class window. Leave the
finish unconfirmed for performances, receptions and conflicting schedules.
When the listing gives a per-project charge with tax and separate admission,
show that base fee and flag the additional costs.

The month reader checks up to four individual event pages per refresh. It
only requests the linked next month when the next 14 local days cross a month
boundary. A free family outing can include paid children's classes. For a
dated class line with explicit times, a per-child fee and advance enrolment,
check [Stay Happening](https://stayhappening.com/mississauga--kids)
([privacy](https://stayhappening.com/privacy.php)) for a matching public
listing. A refresh can use one category page and one linked event there.
Require the same location, host, event hours, class times and price, and
independent age and duration evidence. Skip conflicting sessions. No
registration portal is contacted. Keep the original calendar link and
confirm the total charge with the organiser.

For a dated series included in venue admission, the same monthly reader
can check all qualifying dates against one approved
[public museum timetable](https://pama.imiscloud.com/PAMA/PAMA/Events/Events_Calendar.aspx).
The venue, address and day must match. Compare both local times and
the visible title with the corresponding appointment, then recheck
the event page under the same four-page limit. Skip a date if the venue
closes early, omits the session or gives conflicting hours. The registration
page is public and no form is submitted. Membership benefits do not make
general admission free.

For a near-term link in a guide that names a configured venue, the importer
can check one public venue calendar such as
[Celebration Square](https://www.mississauga.ca/arts-and-culture/locations/celebration-square/).
It follows a new city event URL only when the venue heading, event title,
schedule identifier and local start agree. It reads the venue page once
even for several referrals. The destination must independently confirm its
canonical URL, family audience, address, date and both times. Conflicting
or missing links leave the original URL in place. Programme names and
dates come from the calendars. The detail cap stays at eight pages.

On a recurring City programme page, use shared descriptions and activity
lists for search topics. A heading with a separate date or a date in its
first paragraph introduces a special programme. Omit that section and
its subheadings when assigning topics to regular opening hours.

When the City of Mississauga omits the audience panel on a repeating
drop-in, the reader can use the programme's own description. It must
explicitly invite children and caregivers and require adult supervision.
Each visible session must match the date and time in its link. A separate
statement of free admission or free family activities in the introduction
can establish the price when there is no price field or conflicting cost.
A title alone cannot establish age eligibility or admission.
An explicit statement that no advance registration is needed can accompany
the supervision notice. Omit this notice when another booking instruction
or link could qualify it. Confirm space on arrival.

For City of Mississauga programmes the importer also checks the
[MississaugaIQ City Hall feed](https://mississaugaiq.ca/feeds/town-hall.xml)
([privacy](https://mississaugaiq.ca/privacy/)). At most one recent notice
with a matching publication date and a City citation can exclude sessions
that overlap a reported closure. Times are local to the venue. A notice
does not supply events or establish that a venue is open. On a failed
check, the importer flags partial coverage and can retain the previous
closure information for up to 48 hours from its original check.

For visits at [Dundas EarlyON](https://cdrcp.com/dundas-earlyon/)
the local reader uses one published month from Modern Events Calendar.
It matches the timetable to the embedded event, including the centre,
address, two local times, date, title and public link. It skips all-day
entries, restricted audiences and ambiguous bookings. The
[centre's EarlyON policy](https://cdrcp.com/earlyon/) covers children
from birth to six with a caregiver. Admission must also be zero on the
calendar. Check space before leaving. No account access, registration
links or event detail requests are needed. See the
[publisher's privacy policy](https://cdrcp.com/privacy-policy/).

The centre reader also accepts groups whose description pairs their name
with a range from birth to at least 12 and less than 24 months. Only the
first full year is eligible. Check the precise cut-off with the centre.
For recurring groups, each local day needs one timetable entry and one
matching event record. A repeated family activity can also qualify when
its description pairs its own title with the entire published age range
from birth in years. Other recurring programmes stay on the directory
feed. The optional centre qualifier identifies the operator as written
in the directory. If both calendars agree on the programme, location,
times, admission and eligible ages, the directory entry gains a direct
centre link. Each source retains its own verification history. If both
calendars show exactly one session on the local day and agree on duration
but give different starts, the centre time is shown with a warning and both
links. The visit stays unconfirmed. Multiple possible matches remain separate.

The [citywide EarlyON board](https://onkids.ca/mississauga/earlyon/) can show just
the next two days. It supplements the Valley, Dundas,
[Floradale](https://onkids.ca/mississauga/earlyon-floradale-ps/),
[Mineola](https://onkids.ca/mississauga/earlyon-mineola-ps/) and
[Elm Drive](https://onkids.ca/mississauga/earlyon-elm-drive-ps/) boards
without repeating their venues. Read only displayed dates. Never project a
class into following weeks. A configured street requires a matching name
and address on the venue page. On a shared board, verify the same details
in the venue directory and require the session link to agree. The reader skips
ambiguous or moved locations. Check the provider for closures and exact entrances.
If a board shows a weekday and date above the sessions, both must agree
with the calendar day ID. Ignore repeated day IDs and hidden times. The
displayed publication date must also be visible and unambiguous.

The [swim](https://onkids.ca/mississauga/drop-in-swim/) and
[skating](https://onkids.ca/mississauga/public-skating/) boards each cover
several facilities in one request. The Valley centre already has a separate
feed, so each shared map omits that venue. The local reader requires the
directory address and session link to agree at every mapped facility.

An open drop-in may still have a minimum age. For any category with a
general `All ages` programme policy, require an exact qualifier, activity, audience
and approved booking link for open sessions. Skip unfamiliar variants until
reviewed. [Mississauga's swimming guidance](https://www.mississauga.ca/recreation-and-sports/sports-and-activities/swimming/)
opens lane and leisure sessions to ages eight and up. Its recreational and
sensory-friendly swims welcome all ages under the pool admission standards.
[Fun Skate](https://www.mississauga.ca/recreation-and-sports/sports-and-activities/skating-and-hockey/)
starts at age three. The free variant needs its own matching booking link.
Check these rules against the operator when the programme changes.

Use `Venue` on a programme policy when the same activity has a higher
minimum at one branch. The venue must be mapped on the board. For example,
the [branch listings for chess](https://scoutmyspot.com/mississauga/stem-classes/chess-club)
specify six and up at Mississauga Valley despite the general all-ages
description. Check the session with the branch before travelling. The rule
only narrows eligibility. It cannot supply a price or create a session.

For neighbourhood schedules, the booking path limits direct links to
the approved provider and municipality. The link must identify the same
activity as the board. Standard audience rules are scoped to a category,
an audience label and a qualifier such as baby or family. A narrower
published range wins. Reject an ambiguous age, incompatible label or
conflicting limit. Never count an unspecified charge as free.
Set `RequireSessionAges` on a drop-in policy if the provider splits its
audience between sessions. The policy can still establish admission and
check the outer age limits. Each session must supply its own age range.
For example, the same youth sports programme at one gym can have different
age groups on successive days. A shared price or a booking link alone
cannot establish that siblings can attend together.
For multilingual family library programmes, the entire booking link
must agree with the title, including the language. Apply the audience
rule to the underlying activity only when the suffix names a recognised
language. Keep that language visible to families.

An unnamed drop-in can have the same subject across a provider's branches.
For example, the [Mississauga library programme](https://anc.ca.apm.activecommunities.com/activemississauga/activity/search?activity_keyword=family%20drop&activity_select_param=2&locale=en-US&viewMode=list)
describes family drop-ins as literacy activities. Where the operator confirms
a shared subject, set `DropInTopic` on the reviewed audience policy. Check it
again when descriptions change. Omit it for mixed programmes.

The category, audience, qualifier and booking link must agree. Only a title
composed of that audience and the drop-in format can use this topic.
Named sessions such as a chess club or a building workshop keep their own
subjects. The topic passes through the usual interest vocabulary. It never
changes the title, ages, fee or verification status. No registration page
is fetched.

The Active Mississauga catalogue has no public file or feed. The reader
posts the same search the public page sends, at most 12 pages of 20, then
makes one request per weekly programme. All requests share the 10 s host
delay, so a pass checks only the 20 weekly programmes whose next session
is soonest. Later ones wait for a later pass and stay unlisted until then.
A typical pass makes about 25 requests in a little over four minutes. The
host's `robots.txt` redirects to the vendor's marketing site. The fetcher
treats that one host as having no policy and never follows the redirect.
Branch coordinates are the catalogue's own, rounded. Review the vendor and
city terms before widening the search beyond library drop-ins.

Check the municipal policies for [pool sessions](https://www7.mississauga.ca/departments/rec/aquatics/docs/swim_descriptions.pdf),
[free youth recreation](https://www.mississauga.ca/recreation-and-sports/sports-and-activities/free-youth-programs/sauga-at-play/)
and the [family court programme](https://scoutmyspot.com/mississauga/drop-in/drop-in-basketball)
when reviewing these rules. For a programme ending at 18 months,
only age zero is entirely within the range when given whole years.

Rounded locations use [Living Arts Centre](https://mapcarta.com/W142306241)
and [Sixteen Mile Sports Complex](https://mapcarta.com/W137173079)
(© [OpenStreetMap contributors](https://www.openstreetmap.org/copyright))
and [Oakville Centre for the Performing Arts](https://en.wikipedia.org/wiki/Oakville_Centre_for_the_Performing_Arts).

### Checking family weekend coverage

Run `dotnet test backend/tests/Oggio.Tests --filter FullyQualifiedName~LocalProgramTests`
for offline examples. The December 2026 comparison can also replay privately
captured responses from that week. Set `OGGIO_PROGRAM_REPLAY` to an absolute
directory with one `<hostname>.html` per local programme. Use the current
calendar format for Oakville and detail pages for linked sources.
The replay supplies synthetic index links for those pages. Set
`OGGIO_PROGRAM_RUNS` to 1–400 (default 300). The test shuffles publisher order,
clears its temporary SQLite feeds, runs discovery, reads the merged index and
checks seven sessions, the Boxing Day closure and both Saturday forecasts.
Only the HTTP fetcher and clock are substituted. Replays measure repeatability
on the same inputs. They cannot establish ongoing publisher availability.
Keep raw pages out of version control and discard them after testing.

### Sports and music

Run `./ingest --region "Greater Toronto"` then `./ingest --lineup Mississauga`
or use `.\ingest.cmd` on Windows. The second command searches the local merged
index without sending the origin to publishers or saving a household. It
selects live sports and music for an adult aged 25–45, today through day 14
inclusive, using the usual verification checks. It estimates up to 120
minutes each way from an approximate origin. Allow for traffic and parking.
Games, tours and publisher-designated headliners lead the results. This
indicates editorial selection, not ticket sales. The command combines
matching headliner and ticket listings at the same venue and start time.

The following sources are for personal use in development SQLite only.
They have no general open-data licence. The links below document the
publishers' calendars and policies. The [registry](../backend/src/Oggio.Discovery/sources.json)
lists exact venue names and rounded coordinates.

| Publisher | Scope |
| --- | --- |
| [CAA Centre](https://caacentre.com/event-type/hockey/) · [guest policy](https://caacentre.com/guest-information/) · [access rules](https://caacentre.com/robots.txt) · [venue coordinates](https://mapcarta.com/W225955971) © OpenStreetMap contributors | The hockey category lists home games on one page. Compare the visible day, start, team names and puck drop with the structured event and its timestamp. Require a link to the reviewed guest policy and ticket information. Check prices, seat availability and finish time separately. |
| [West End YMCA](https://www.ymcagta.org/find-a-y/west-end-ymca) and [Mississauga YMCA](https://www.ymcagta.org/find-a-y/mississauga-ymca) · [terms](https://www.ymcagta.org/terms-of-use) | Read only public, dated Virtuagym child and youth programme facts with an explicit age range. Skip registered sessions and public holidays. Confirm day-pass access, fees, adult supervision and space with the centre. |
| [Scotiabank Arena](https://www.scotiabankarena.com/events) · [policy](https://www.scotiabankarena.com/privacy-policy) | On-sale games with a dated start and a venue detail link on the upcoming page. The arena schedule takes precedence over syndicated game times. For cards marked as team games without an overriding age restriction, apply the [arena child ticket policy](https://www.scotiabankarena.com/plan-your-visit/plan-your-visit-faq). Check seats and adult accompaniment before attending. |
| [Coca-Cola Coliseum](https://www.coca-colacoliseum.com/events) · [policy](https://www.coca-colacoliseum.com/privacy-policy) | Same schedule checks for home games. The [children's ticket policy](https://www.coca-colacoliseum.com/plan-your-visit/faq) requires an adult and a ticket for children older than 24 months. Use the [Coliseum coordinates](https://en.wikipedia.org/wiki/Coca-Cola_Coliseum). |
| [Destination Toronto](https://www.destinationtoronto.com/events) · [policy](https://www.destinationtoronto.com/privacy-policy) | Share one embedded calendar across music, nightlife, arts, family events, festivals and guided tours that name a mapped sports venue. Require coordinates near the mapped venue or inside the approved area for new venues. For direct listings treat inverted ends, one-hour placeholders and long spans as unknown. Family screenings require a specific duration, the film and children’s categories, a readable description and no conflicting restriction. Confirm the rating before booking. |
| [TTC service updates](https://www.ttc.ca/riding-the-ttc/Updates) · [website terms](https://www.ttc.ca/transparency-and-accountability/policies/web-site-terms-and-conditions-of-use) | For personal, non-commercial use only. When a tourism calendar lists workshops, check the current TTC events article if available. Require a matching city listing link, programme name, venue and first start. Interpret only printed dates and times within verified calendar rows. The schedule can narrow a run but cannot introduce an event. Store no article text. No request goes to the embedded city link. |
| [Tonightlife](https://tonightlife.co/events) · [listing checks](https://tonightlife.co/about/how-we-check) | Headliner cards at CODA, the Phoenix and REBEL. Require the link date and section date to agree. Check ID and doors with the club. |
| [Tourism Hamilton](https://tourismhamilton.com/events-calendar/partner/td-coliseum/) · [city terms](https://www.hamilton.ca/terms-use) | Read the venue grid for the next 30 local days. Ignore unrelated suggestions, then check each listed title, venue and day against the performance page for the start time. The card alone does not establish age limits. No automated requests to the league or Coliseum. |

For other single-day family activities, require the children’s category,
an explicit family invitation, a definite duration and no conflicting
restriction. Confirm age suitability with the organiser. A second sitting
on that date needs two complete, non-overlapping time ranges and an exact
match between the first range and the dated entry. A price of zero requires
an explicit free flag without conflicting payment language. These checks
use the same calendar response and retain no description.

Keep library announcements from that calendar out of the search results
unless the library independently lists the session. For a unique match
on branch, coordinates, heading and both times, show the announcement
as a second link. The library supplies ages, cost, registration status
and the date of the last update. A second link cannot verify availability.

For a multi-day exhibition at a reviewed venue, the tourism calendar
can include the venue name or its initials in the title. Check the
[TorontoDo venue calendar](https://torontodo.com/venues/royal-ontario-museum-toronto)
([privacy](https://torontodo.com/privacy)) and at most one event page.
Use its heading only when the words also identify the organiser’s event
URL and the title, venue and full date range agree. Keep the tourism
calendar’s explicit sessions, original heading and link. A stated
surcharge is separate from admission. A starting price is only a lower
bound. Check the cost of tickets for the whole household before booking.

To run the offline tests use
`dotnet test backend/tests/Oggio.Tests --filter FullyQualifiedName~LocalVenueTests`.
The same replay process as above accepts `OGGIO_VENUE_REPLAY` and
`OGGIO_VENUE_RUNS` for the six December 2026 responses. Use
`tourismhamilton.com.html` for the game and
`tourismhamilton.com-performance.html` for the concert. It checks nine
highlights, their times, venues and absence of duplicates in the lineup.

## Public calendars in the browser

[The area directory](../frontend/projects/forecast/src/lib/web-calendars/areas.ts)
defines the places visitors can select. Opening the picker makes no publisher
request. After **Check calendars**, these additional rules apply.

| Selection | Source and restrictions |
| --- | --- |
| Toronto recreation and library | Read `toronto-v1.json` from the Oggio origin only. Same municipal terms as above. |
| Seven Communico subscriptions | Read only the selected `calendars/{key}-v1.json` on the Oggio origin. **All calendars** adds the participating libraries for the selected region. Each file expires independently. |
| Other public searches | Check Artsdata for named municipalities. Check province and country where supplied and require a province for ambiguous names such as Richmond and Melbourne. Preserve the venue's local time. Unmapped venues can appear as public leads. |
| Greater Toronto, Togather | Choose music, arts, community, culture, education, sports or general. The broad scan checks each category before following any cursors. Only CC0 entries qualify. **All calendars** also includes the city file. A matching city session takes precedence for price and age limits. |
| Ottawa & Gatineau | Also check 613cal and [OttRec](https://ottrec.ca/). [OttRec's simplified export](https://data.ottrec.ca/docs) supplies date ranges and daily timetables. Skip facility warnings, parse errors, unknown exceptions and sessions on or after a change to special hours. Require a current facility observation. Confirm reservations with the city. |
| Calgary | [City of Calgary](https://data.calgary.ca/resource/n625-9k5x.json) event dates, including separately published sessions. Contains information licensed under the [Open Government Licence – City of Calgary](https://data.calgary.ca/stories/s/Open-Calgary-Terms-of-Use/u45n-7awa/). |
| Edmonton | [City of Edmonton](https://data.edmonton.ca/resource/64u3-c7bh.json) event openings. A multi-day span only supplies the first day. Contains information licensed under the [Open Government Licence – City of Edmonton](https://data.edmonton.ca/stories/s/Open-Government-Licence-Edmonton/msh8-if28/). |
| Selected Québec regions | Confirmed opening dates and venues adapted from [SIT Québec · Ministère du Tourisme](https://www.donneesquebec.ca/recherche/dataset/sit-quebec-evenements), [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/). Filter the provincial download by municipality. |

In Greater Toronto a single category starts with one Togather page.
The broad search checks up to ten Togather pages within three minutes.
Each **Check next Togather page** activation requests one additional page
using the next token on the same publisher endpoint. A search is limited
to 30 Togather pages, 20 minutes from the first check, 4 MiB per file and
12 MiB of downloaded data overall. Requests to a given external publisher
are spaced at least ten seconds apart. Repeated tokens cannot loop.
Stopping early keeps the results marked as partial.

[OttRec data attribution](https://data.ottrec.ca/) applies to Ottawa drop-ins.
Compiled data © Patrick Gaskin. [github.com/ottrec/scraper](https://github.com/ottrec/scraper).
Facility information and schedules © City of Ottawa. [City facility listings](https://ottawa.ca/en/recreation-and-parks/facilities/place-listing).
Address data © Patrick Gaskin.

Some sites appear only as links. These include [Mississauga's library pages](https://www.mississauga.ca/library/programs/)
under the [city's terms](https://www.mississauga.ca/home/privacy-and-terms/)
and [Mississauga Drop-In](https://mississaugadropin.com/) whose
[policy](https://mississaugadropin.com/robots.txt) excludes API crawling.
Library programme dates come from the Active Mississauga catalogue above.
The Toronto Festivals & Events file is on a
[disallowed download path](https://ckan0.cf.opendata.inter.prod-toronto.ca/robots.txt).
The app has no automated access to Eventbrite, paywalls, private calendars or
general search results. A visitor can open their own saved calendar or structured
event page. Oggio never republishes those files.

For user-saved [Has Things JSON](https://toronto.hasthings.com/feeds),
Data: Has Things (hasthings.com), [Open Database Licence 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
Only the visitor opens a download. The crawler and the automatic calendar
checks never read this feed. The importer checks the Canadian city, time
zone, licence, time of export and count. It uses scheduled showtimes, skips
cancellations and sold-out listings, and treats an unknown time as a date
only. It ignores weather and does not follow ticket links. Recheck details
on the linked event page. This data stays on the device.

## Refresh rules

Saved calendars are stored by address, query included. When a source needs a
different request, such as more columns, change `Url` and put the old address in
`Formerly`. The release then uses the calendar already saved until the next
refresh. Without it the new version starts with no calendar, the release check
fails, and the refresh job that would fetch one is never installed. Remove
`Formerly` after the new address has been refreshed in production. It must
share the scheme, host and path of `Url`.

Run `./ingest --estimate` to inspect the next local refresh offline. Add
`--region "Greater Toronto"` to narrow the estimate. This reads an existing
development SQLite calendar without running migrations. A missing database
gives a first-run estimate. The JSON identifies sources by the same short
ID as `--health` and groups network limits by host.

For activity boards sharing the same approved indoor directory, the estimate
assigns its one request to the first board due. The refresh reads the schedule
and directory together on each pass that needs them. A failed directory read
leaves the current schedule available without any old indoor or notice claims.
Individual location links do not add requests.

To select by travel time across region boundaries, use
`./ingest --estimate --for-families tools/families/households.tsv`.
The optional [family selector](../tools/families/README.md#refresh-fewer-calendars)
also works for local refreshes, `--list` and `--health`. It keeps feeds with
unrestricted new locations. A reader with a geographic limit can skip
a feed only when its whole accepted area and any mapped exceptions are
out of reach. Drives and walks use the same approximate travel model
as search. The selector leaves request URLs and cached data alone.

To budget a later run, use `./ingest --estimate --in-minutes 120`. The
JSON `asOf` is the projected time. The calculation checks the due dates,
local day and month boundaries against the current snapshot. It assumes
no intervening refresh, configuration change or publisher update. Use
0–527040 whole minutes. This option never schedules a job, changes a
stored timestamp or advances the clock for an actual refresh.

Use `./ingest --estimate --source <id>` with one of those ten-character
IDs to inspect an individual calendar. Run `./ingest --source <id> --traffic`
to refresh just that calendar if due or if its mapping has changed. This
keeps the normal publication, caching, request and delay rules, including
any approved companion pages. You can also combine the selector with
`--region` or `--health`. To select several calendars for one pass,
give `--source` a comma-separated list of IDs without spaces. A repeated,
unknown, ambiguous or disabled ID stops the entire command before it
reads a publisher. Selections respect the current region and household
reach filters. The [local recheck planner](../tools/families/README.md#recheck-the-calendars-behind-current-results)
can produce a verified group for a saved set of family choices.
Use the normal broad refresh to find newly published activities.

- `new` means there is no usable saved revision, `due` means the regular
  refresh interval has elapsed, and `changed` means the current reader
  settings or local date invalidate the stored revision.
- `cached` and `disabled` cost zero requests at the reported instant.
  `toRefresh` counts the remaining sources.
- `pageLimit` includes all possible pages, secondary guides, service
  notices and admission checks. `policyLimit` allows one robots check per
  distinct publisher. `requestLimit` is the sum. These are ceilings for
  the current set of due sources. A clock change, new local day, registry
  edit or another process updating the cache can change that set.

Use the traffic report for actual request and byte counts. Publishers
can return fewer pages, and calendar indexes can save individual visits.

The job checks robots once per host per pass and applies its rules to each URL.
Each refresh prints aggregate `Calendar traffic` counters. `Requests`
includes policy fetches and attempts without a response. `Policies` counts
robots requests. `Conditional` and `NotModified` count requests with
validators and HTTP 304 responses. `BodyBytes` uses available buffered
body lengths, excluding 304s. `UnknownSize` counts other responses with
no length. Use these figures to compare refreshes. They exclude headers
and cannot measure compressed network traffic or a bill.
Run `./ingest --traffic` for a second JSON line, `Calendar publishers`,
with those counts per host. `RequestedDelaySeconds` is the sum of
rate-limit pauses requested on that host. Multiple hosts can be
waiting at once, so the sum can exceed elapsed time. When present,
the publisher's `Problems` field counts transport failures by category,
timeouts, cancellations, HTTP errors and publisher restrictions. A
robots exclusion can count as a problem without making a page request.
These totals omit exception messages, event URLs and family information.

The reader checks each requested URL against the publisher's robots policy.
It combines groups naming Oggio, or all wildcard groups when there is no
named match, and gives more specific paths priority under
[RFC 9309](https://www.rfc-editor.org/rfc/rfc9309.html#section-2.2.1).
It also recognizes crawler names containing digits as separate names.
It waits at least 10 seconds or the longest applicable crawl delay between requests,
refuses redirects and noindex responses, and stops contacting a host on 429
or 503 for the rest of that pass. At most four hosts run concurrently. Queues
with more expected requests start first, including detail and guide pages.
The estimate only affects queue order. It never changes when a feed is due
or how many pages can be requested. Each response has a 30 second and
4 MiB limit. A paged feed must complete within
12 pages and 12 MiB. An incomplete page, failed cursor or truncated city
response cannot replace a good snapshot. Each pass has 440 seconds for
refresh work. The hosted job allows 480 seconds including startup and shutdown.

The local macOS launcher accepts up to 8,192 characters in a calendar
request, including encoded filters such as a full venue list. The
endpoint through the path and all public event links retain their
2,048-character limit. A paged query must use its registered endpoint.

For the local macOS launcher, a rejected TLS protocol version during
the connection handshake can trigger a verified TLS 1.3 connection
using the Node runtime already running the CLI. It sends the same
public GET through the same host queue and keeps that transport for
that host in this pass. It does not retry certificate or HTTP errors.
Both transports enforce the same size, timeout, redirect and robots
constraints. Traffic counters cover HTTP requests, excluding failed
TLS handshakes. This path is disabled for hosted runs and SQL Server.

An empty feed or one with near events becomes due after two hours. A feed
with distant events waits a day. A snapshot expires 48 hours after the
earlier of its check and publisher generation time, when supplied. A first
observation can appear on a future date. A second matching title, venue,
start and end verifies it. A valid HTTP 304 can confirm an unchanged feed.
Changing a mapping invalidates HTTP validators and triggers a fresh read.
An early refresh keeps the last confirmation time of an unchanged session.
It cannot verify a new or rescheduled session. Today needs verification on
the household's local date.

The index of a linked calendar always gets a fresh request. A detail page
can reuse its own ETag or modification date for up to 48 hours when the
full URL, published card, reader settings and venue rules still agree.
The cache stores a digest of the index evidence alongside the validators.
It keeps the parsed sessions and their topics after a valid 304. Pages
that need a separate admission check still require a full read. An
unrequested 304 cannot confirm any session.

For city programmes, a recurring drop-in may describe the invitation to
children and adults and the requirement for supervision in the programme
itself. That can establish a family audience if the age panel is absent.
The calendar also checks the date and time in each session link. A free
activity needs an explicit offer with no conflicting fee or condition.

When the age, category and accessibility labels all disappear, an unchanged
detail can keep its earlier audience for one observation. This requires the
same index evidence, reader settings, canonical URL and a matching digest
of the complete main section and structured data outside those labels.
The previous session must already have been verified. Starts and booking
deadlines must be beyond the six-hour reuse window. The entry says to
confirm the earlier age label and loses its verification, excluding it
from same-day plans. It expires at most six hours after that earlier
check. A second omission, a change in the page or an explicit replacement
age group prevents reuse. A first visit cannot use this path.

When reuse is unavailable, the local inventory can explain a missing
audience without turning the timetable into listings. The approved page
and its canonical link must identify the same event and session. Visible
details must agree with a scheduled, in-person event in the page metadata.
Every repeated date needs a matching start in its own link. The reader
applies link and closure checks and stores at most 512 upcoming times
per source for the next 30 days. No age, price or page text is retained
with those times. A fresh detail observation replaces them, and deferred
or removed pages cannot carry them forward. Only a local
[`--all --inventory` search](../tools/families/README.md) exposes this
evidence. It never participates in recommendations or public exports.

When the same index card publishes a matching schedule and every remaining
session on the page is more than 48 hours away, a refresh can keep the
detail result for six hours from its original check. This frees requests
for unseen programmes. Bare links, menu titles, date hints, changed cards
and pages with no current sessions do not qualify. The refresh reports
reused pages separately from deferred work. Reuse never bumps the date
of a check or confirms a session for today.

Some seasonal menus link to past festivals all year. For an undated
menu link or a seasonal directory filtered by suffix, two successful
reads at least two hours apart with no remaining dates allow a six-hour
pause from the last visit. The index is still checked each time. A new
link, revised menu label, published date, changed reader settings or
failed request restarts the check. This stores only the card digest,
attempt time and a count capped at two. The log reports these skips
separately from reused sessions.

The same two-read pause applies to an unchanged, named appointment
when the calendar rules out a start in the next 48 hours. The index is
still read on every due refresh. A registration with a date but no time
protects the whole local day at that boundary. A dated timetable must
have all its published days beyond the cutoff. Count an empty result
only when the detail reader completes without yielding a session.
Network failures and parsed sessions that conflict with the card do
not count. A matching new session after a pause still requires a
second observation for verification.

On an index with more than eight details, four requests favour high
priority events. Other slots go to unvisited pages and then the oldest
attempts. A failed or empty page keeps only the card digest and attempt
time. For the next 12 hours the same card participates in the rotation
without using a priority slot. An edited card can immediately qualify
again. Deferral never renews the check time of a saved event.

For a recurring programme with individually dated cards, the last
published date can link to a further session of the same programme.
Read at most one such page per refresh and only after the selected
calendar cards. A full queue defers this lead. A previous result keeps
its original timestamp only while the same parent page links to it
and the title, venue, admission type and time window still agree.
Removing the link removes that result.

The job stores the source URL, freshness and revalidation information, a
mapping digest and public listing facts. It discards the original body,
descriptions and images. Removed and unapproved URLs stop contributing to
the index. Keep publisher examples in tests only.

## Monitoring coverage

`./ingest --health` reads stored diagnostics for approved calendars. Add
`--region` to narrow the report. The source ID is a short hash of the
registered URL so multiple feeds at one host can be distinguished without
logging their query strings. Routine refreshes print warnings automatically.

Request Toronto library schedules in one rolling window by local date.
The central 30 days supply the listings. Seven comparison days on each
side inform the holiday check below, including at a month or year boundary.
Request only the fields needed for scheduling, eligibility and checks.
The feed includes a recurrence flag and a record update time.
A change to the requested columns requires a new download because
the query URL changes. `LastUpdatedOn` describes the individual record.
It can predate the latest HTTP response by weeks. When a record is at
least 48 hours old, or claims a future update, it gets no verification or
freshness bonus. The schedule remains useful for planning future days.
Same-day suggestions require a current record and a verified schedule.
`olderRecords` counts upcoming entries needing this check. If all of them
do, health reports `partial` unless a stronger warning applies.

The library can change an event identifier while keeping the same session.
For a mapped location, `BranchCode` comes from the city's [branch directory](https://open.toronto.ca/dataset/library-branch-general-information/).
When updating the map, match the physical location by name and coordinates.
Keep codes unique within the feed. They supply a branch calendar link
for people to check if the event page moves. The reader never fetches
that page or uses it as evidence of a match or registration status.

For this feed, `uncertainHours` counts upcoming sessions retained for audit
but withheld from recommendations and public exports. It is part of
`upcoming`. The count does not establish that a branch is closed.

The optional Ontario holiday check uses provincial dates and their observed
dates offline. It compares the number of mapped branches with active sessions
before filtering for registration or audience. It requires known recurrence
flags across the day and one of two patterns.

- On a holiday or adjacent weekend day, activity covers at most a fifth as
  many branches as on three comparison days within a week. Each comparison
  needs at least 16 branches, with at least one date later than the quiet day.
  At least three quarters of the sessions repeat and the rest cover at most
  one branch.
- On the day before a holiday, at least 16 branches have activity and eight
  offer single sessions. If the last single session ends between 11 a.m. and
  3 p.m. exclusive of 3, round up to the hour. Withhold only sessions starting
  from that time when they all repeat and cover at most a fifth of the branches.

This can omit real programmes or miss a local exception. A fresh timetable
without these signals restores the sessions. No branch pages are fetched.

- `ok` means the latest observation has upcoming dates within 30 days.
- `unobserved` or `missing` means no recorded health or no successful
  download. A migration alone cannot reconstruct historical counts.
- `failed` and `stale` flag a failed attempt and expired data respectively.
  Check the last error type, attempt time, data timestamp and failure count.
- `partial` indicates inaccessible or incomplete details. Good pages remain
  usable. A fully failed index preserves the previous snapshot until expiry.
  For city programmes, `missingAudiences` counts pages missing the whole
  group of labels. `earlierAudiences` counts pages using the limited
  fallback at the last check. A volume drop or empty feed can also show
  these counts.
- `empty` and `no-near-dates` may be normal between seasons. Check the
  publisher before changing matching rules. A `drop` means 30-day volume
  fell to a quarter or less of a baseline of at least ten. The baseline is
  the larger of today's peak and the median of up to 14 previous UTC daily
  peaks. Source counts precede cross-calendar deduplication.

The health command exits 1 if any selected source needs review. The
7- and 30-day counts are snapshots at the last successful observation.
Classified, venue and category counts describe that 30-day window.
They measure available supply before household filters. Watch for a
decline in matching or venue diversity even when total volume is stable.
Raw keyword tags are discarded after matching against the setup catalog.

Run `dotnet test backend/tests/Oggio.Tests --filter FullyQualifiedName~YearRoundDiscoveryTests`
to replay changing event links, locations, categories and dates across
27 months, including leap day and daylight-saving transitions. Synthetic
calendars verify the pipeline, while live reports measure publisher supply.

## Adding a source

1. Review publication terms, rate limits, attribution, robots and the data
   format. Enable a named HTTPS endpoint with no secrets. Record its scope
   here. A browser source also needs CORS, user-facing disclosure and a
   specific origin in the [connection policy](../backend/src/Oggio.Api/BrowserPolicy.cs).
2. For shared discovery, use a supported adapter or implement one with a
   bounded response. The registry accepts `ical`, `rss` (including Atom),
   `jsonld`, `toronto-drop-in`, `toronto-library`, `library-ical`, `613cal`, `shared-events`
   and `artsdata`. All `local-` formats are restricted to personal use
   with the local database. Use exact venue keys where the feed omits coordinates.
   A single-venue team calendar can specify `AccompaniedTeamGames`
   with a reviewed on-site policy URL. This enables the arena schedule
   reader. Confirm the publisher allows children with an adult and
   identifies team games separately from concerts and private events.
   The reader can check two linked category or team schedules on the
   same host. They can add a sport when the venue, game, timestamp
   and detail link agree. They cannot add games or change eligibility.
   If two schedules give different starts for one match, retain the
   primary listing for planning and report the conflicting time and
   page. Require two fresh, consistent checks for same-day use.
   For a complete EventON sport category on a single venue’s site, set
   `SinglePage` on `local-venue` with `AccompaniedTeamGames` and a public
   `/event-type/<sport>/` URL. Verify the category applies only to home
   games at that venue. This reader checks the policy link in each game
   and never follows ticket links. It accepts only confirmed starts in the
   venue’s time zone. It leaves hidden administrative end times out of
   trip planning. A single conditional request covers the entire board.
   When changing adapter semantics independently of the registry, update
   the mapping version in [RefreshHandler](../backend/src/Oggio.Application/Discovery/Refresh/RefreshHandler.cs).
   For a local publisher that embeds schema.org Event objects, start with
   `local-schema`. When one approved page contains the whole listing,
   set `SinglePage` to true. This caps the estimate at one calendar request
   and lets a validator cover that document. Leave it off for paginated
   listings, where a validator can only describe the first page.
   For a calendar that links to events, configure
   `DetailPath` as the approved path prefix. The reader accepts one plain
   slug below that path on the same HTTPS host. Root paths require
   `DetailSuffixes` or the exact same-site URL of an `EventMenu`.
   Menu discovery stays within immediate children in navigation and
   requires each menu label to match its event heading, allowing an
   optional leading year matching the session. Two query formats have
   separate rules. A city occurrence selector still belongs to the same
   schedule. A `local-imis` calendar uses the event and website keys from
   each dated row as separate detail identities. Configure the reviewed
   directory for the public display endpoint and map full addresses to
   named venues. For a single registered venue, the street and postal
   code can also match across period and postcode spacing differences.
   An invalid Canadian postal code with two adjacent characters swapped
   requires a second copy of the correct address in the public footer.
   A different well-formed code fails the check.
   The reader checks four leading links plus four
   unseen or least recently attempted pages per pass. Deferred pages keep
   their original expiry. Use `ConfirmStarts` when a monthly grid lists
   the exact times. The page and grid must agree on the title and local
   start, including during a refresh that defers the detail request.
   For Drupal cards with only a month and day, use `DayCards`. The
   nearest matching day in the next 30 days determines which pages to
   check. Require the full date, times and venue on the detail page.
   `AdmissionPages` can name up to two exact same-site programme URLs.
   Check one only if explicitly linked as the FAQ for that programme,
   once per run and within the same download budget. Other links on
   detail pages never add crawl targets.
   A reviewed local index can also specify a single optional `Guide` with
   its own homepage, terms and approval. Set `ArticlePrefix` to a bounded
   recurring column path ending in a hyphen. The first matching article
   can supply links to the original publisher within the same detail
   scope and request limits. A guide failure is recorded as partial
   coverage. An occurrence date in a link can help prioritise new or
   recurring programmes, but every session must come from a detail page.
   With WP Event Manager, set `CategoryPath` on a local structured
   calendar to the publisher’s category archive prefix. The index can
   suggest one category when two distinct upcoming titles begin with
   the same words as a published category tag. Require a matching
   canonical URL, the same vetted locations and the same eight detail
   requests across the two indexes. Read the complete local date,
   hours, address and admission type from the event card, compare the
   detail page with its embedded schema and reject disagreements.
   A `local-venue` calendar can also use `Series` to expand multi-day runs.
   The first group spans venues, allowing a second programme at a venue
   when its heading names an additional family activity. Priorities
   use publisher categories. The series reader
   checks family categories and descriptions, or the specific exhibition
   category at a venue with a reviewed [child admission policy](https://www.rom.on.ca/visit/visit-kids).
   It compares the visible title and description with the structured
   data and requires matching URLs, coordinates and venue names. Each
   actual start and end must agree with the localized timetable. Classes
   also need matching weekdays and hours in their descriptions. If a
   `Schedule` is configured, explicit appointment times inside those
   hours can instead come from one linked schedule with an exact first
   start, venue, subject, end date and independent municipal reference.
   Keep only the listed starts and indicate the finish is unknown.
   A changed guide invalidates old appointment counts and cached details.
   Index dates alone never establish individual sessions of a series.
   Direct listings remain available if a separate detail page fails.
   A `local-timetable` board can publish several performances on the
   same date. Match the first start and programme heading across pages,
   then keep the age, admission and category evidence for each time.

   Use `local-news` for a reviewed news index with a full-text RSS 2.0
   alternate at `?format=rss`. Review the channel URL and map venue names.
   Each article must have its own link under the channel, a single full
   date and time range in one paragraph, then a known venue on the next
   line. A room name may follow the venue. Require both free admission
   and a clear all-ages invitation. Ignore publication times and skip
   conflicting schedules, restricted events, excerpts without the
   required facts and duplicate article links. An event can fall out of
   the feed. Check coverage again when the publisher changes its layout.

   For an embedded `local-weekly` timetable, review the centre, full
   street address and the exact embedded URL for the family programme.
   On each due check, confirm all three on the public centre page. This
   matters for [locations that move](https://www.ymcagta.org/health-and-fitness/mississauga-YMCA-q-and-as).
   The application adds Monday dates to the approved URL for the two
   or three weeks covering the next 14 local dates. It caps the centre
   and timetable responses at 4 MiB combined. Verify the venue name,
   ISO week, seven headings and full date on every slot. The Ontario
   configuration uses [PublicHoliday](https://www.nuget.org/packages/PublicHoliday/)
   offline to exclude holiday and observed dates when regular hours
   may be unreliable. This can leave out real holiday programmes. No
   booking, membership or payment pages are requested. A missing or
   changed centre page fails the check and never renews stale listings.

   Optional `NewVenues` bounds accept coordinates within a reviewed area
   of at most one degree per axis. A mapped venue still has to agree with
   supplied coordinates within 0.002 degrees.
3. Test missing and contradictory facts, closures, capacity, age limits,
   time zones, partial responses and expiry. Follow the [walkthrough](test-plans/discovery.md).
   Revisit approval, age and price rules when the publisher changes them.
