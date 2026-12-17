# Third-party notices

Oggio’s [MIT License](LICENSE) applies to the project’s own work.
Third-party code, fonts and data retain their respective terms.

## Fonts and icons

- Fredoka, copyright 2016 The Fredoka Project Authors, is distributed under
  the [SIL Open Font License 1.1](docs/videos/assets/fredoka-LICENSE.txt).
  The [Oggio wordmark](frontend/projects/components/src/lib/brand-mark) uses
  Fredoka with Oggio’s ring and sun dot.
- DM Sans, copyright 2014 The DM Sans Project Authors, is distributed under
  the [SIL Open Font License 1.1](docs/videos/assets/dm-sans-LICENSE.txt).
- The [interface icons](frontend/projects/components/src/lib/icon/icon.html)
  include artwork from [Lucide](https://lucide.dev/), including icons derived
  from Feather. See the [ISC and MIT notices](docs/licenses/lucide.txt).

## City at sign-in

IP geolocation by [DB-IP](https://db-ip.com/). The server image includes
[DB-IP City Lite](https://db-ip.com/db/download/ip-to-city-lite) in the
[IPv4 and IPv6 MMDB files from ip-location-db](https://www.npmjs.com/package/@ip-location-db/dbip-city-mmdb).
The data is distributed under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
The server reads the city field with the [MaxMind DB Reader](https://github.com/maxmind/MaxMind-DB-Reader-dotnet)
under the [Apache License 2.0](https://www.apache.org/licenses/LICENSE-2.0).

## Film data and images

This product uses the TMDB API but is not endorsed or certified by TMDB.
See [TMDB data, images and logo](docs/licenses/tmdb.md) for attribution and commercial licensing.

## Calendar and location data

The [shared registry](backend/src/Oggio.Discovery/sources.json) and
[browser directory](frontend/projects/forecast/src/lib/web-calendars/areas.ts)
use public event facts and place data. The following credits apply to
their respective sources.

- Contains information licensed under the Open Government Licence – Toronto.
- Contains information licensed under the Open Government Licence – City of Ottawa.
- Selected Ottawa branch coordinates © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright).
- Contains information licensed under the Open Government Licence – Canada,
  including Canadian Geographical Names Database records.
- Mississauga venue locations are derived from [City of Mississauga open data](https://opendata-mississauga.hub.arcgis.com/)
  (Landmarks, © City of Mississauga), rounded public facility locations and the
  [Churchill Meadows Community Centre](https://en.wikipedia.org/wiki/Churchill_Meadows_Community_Centre)
  location. Local schedule links credit [OnKids](https://onkids.ca/terms/), by Horizonstone Technology.
- Additional approximate EarlyON points © [OpenStreetMap contributors](https://www.openstreetmap.org/copyright)
  via [Elm Drive](https://mapcarta.com/W47161301), [Friendship Community Park](https://mapcarta.com/W1083668395),
  [John Fraser](https://mapcarta.com/W33075535), [Tomken Road](https://mapcarta.com/W274896057),
  [Turtle Creek](https://mapcarta.com/N1881849604) and [Westwood Square](https://mapcarta.com/W442592212).
  [Streetsville](https://opendatamississauga.ca/address/128-queen-street-south)
  and [Brittany Glen](https://cabizdb.com/company/ontario-s-professional-school-of-music-and-arts-63129h61)
  use the street address of the building. Confirm entrances with the organiser.
- Mississauga library programme facts and branch locations come from the public
  [Active Mississauga](https://anc.ca.apm.activecommunities.com/activemississauga/activity/search) catalogue,
  © City of Mississauga, under the [city's terms](https://anc.ca.apm.activecommunities.com/activemississauga/publiccontents/termsofuse).
  Personal, non-commercial planning only.
- Local arts programme links © City of Mississauga, [www.mississauga.ca](https://www.mississauga.ca/arts-and-culture/)
  and [Visit Mississauga](https://www.visitmississauga.ca/). Personal use only under the
  [city's terms](https://www.mississauga.ca/home/privacy-and-terms/).
- Local team schedule © [Coca-Cola Coliseum](https://www.coca-colacoliseum.com/events).
  Approximate point from [Coca-Cola Coliseum](https://en.wikipedia.org/wiki/Coca-Cola_Coliseum).
- Mississauga postal areas use [GeoNames](https://download.geonames.org/export/zip/readme.txt)
  coordinates rounded to two decimals under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).
- Public calendar subscriptions from [Ajax Public Library](https://ajaxlibrary.libnet.info/events),
  [Cambridge Public Library](https://ideaexchange.libnet.info/events),
  [Middlesex County Library](https://middlesex.libnet.info/events),
  [Brampton Library](https://bramlib.libnet.info/events),
  [Oakville Public Library](https://attend.opl.on.ca/events),
  [Hamilton Public Library](https://events.hpl.ca/events) and
  [Waterloo Public Library](https://calendar.wpl.ca/events) via Communico
  supply selected program facts. The libraries retain their respective
  rights. See each program link for conditions and registration.
- For imported [Has Things files](https://toronto.hasthings.com/feeds),
  Data: Has Things (hasthings.com), [Open Database Licence 1.0](https://opendatacommons.org/licenses/odbl/1-0/).
  These files stay on the visitor’s device. Oggio omits the weather data.
- [613cal](https://613cal.ca/) provides Ottawa-area calendar facts.
  [Togather](https://togather.foundation/), [Artsdata](https://www.artsdata.ca/)
  and [Wikidata](https://www.wikidata.org/wiki/Wikidata:Licensing) supply CC0 facts.
- [OttRec](https://ottrec.ca/) drop-ins use compiled data © Patrick Gaskin.
  [Source](https://github.com/ottrec/scraper). Facility information and
  schedules © [City of Ottawa](https://ottawa.ca/en/recreation-and-parks/facilities/place-listing).
  Address data © Patrick Gaskin.
- Contains information licensed under the Open Government Licence – City
  of Calgary and Open Government Licence – City of Edmonton.
- Event openings and venue names adapted from [SIT Québec · Ministère du
  Tourisme](https://www.donneesquebec.ca/recherche/dataset/sit-quebec-evenements)
  under [CC BY 4.0](https://creativecommons.org/licenses/by/4.0/).

See [event sources and attribution](docs/sources.md) for the original datasets,
license links and coverage. Check the publisher’s listing for current event
details.

## Dependencies and development tools

- The [frontend lockfile](frontend/package-lock.json) records the web
  dependencies. The Angular build writes bundled notices to
  `frontend/dist/oggio/3rdpartylicenses.txt`. The production npm builds
  include `notices.txt` in each published browser directory.
- [Central package versions](backend/Directory.Packages.props) and the
  `packages.lock.json` files in each backend project identify the NuGet
  dependencies. Each package provides its own license information.
  [PublicHoliday](https://www.nuget.org/packages/PublicHoliday/4.1.0)
  provides offline holiday calculations under the MIT License.
  Local weekly centre locations are rounded from the public
  [YMCA of Greater Toronto](https://www.ymcagta.org/find-a-y) centre pages.
- The API uses [SkiaSharp](https://github.com/mono/SkiaSharp) to decode and
  re-encode event photos. The published server includes the MIT license and
  native dependency notices from the Linux package in `licenses/SkiaSharp/`.
- The [Angular development skills](skills-lock.json) from the Angular team
  are distributed under the MIT License, copyright 2026 Google LLC.
  The bundled copies of Implementing Incrementally include
  [Addy Osmani’s MIT notice](.agents/skills/implementing-incrementally/LICENSE).
- The [journey film production guide](tools/videos/README.md#production-assets)
  lists media credits and terms for rendering the optional videos. The
  audio and finished video files are excluded from Git.
