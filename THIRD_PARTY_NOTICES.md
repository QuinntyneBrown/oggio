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

## Calendar and location data

The [source registry](backend/src/Oggio.Discovery/sources.json) includes
Toronto recreation facilities and Ottawa Public Library branches.

- Contains information licensed under the Open Government Licence – Toronto.
- Contains information licensed under the Open Government Licence – City of Ottawa.
- Ottawa branch coordinates © OpenStreetMap contributors.

See [event sources and attribution](docs/sources.md) for the original datasets,
license links and coverage. Check the publisher’s listing for current event
details.

## Dependencies and development tools

- The [frontend lockfile](frontend/package-lock.json) records the web
  dependencies. The Angular build writes bundled notices to
  `frontend/dist/oggio/3rdpartylicenses.txt`.
- [Central package versions](backend/Directory.Packages.props) and the
  `packages.lock.json` files in each backend project identify the NuGet
  dependencies. Each package provides its own license information.
- The [Angular development skills](skills-lock.json) from the Angular team
  are distributed under the MIT License, copyright 2026 Google LLC.
  The bundled copies of Implementing Incrementally include
  [Addy Osmani’s MIT notice](.agents/skills/implementing-incrementally/LICENSE).
- The [journey film production guide](tools/videos/README.md#production-assets)
  lists media credits and terms for rendering the optional videos. The
  audio and finished video files are excluded from Git.
