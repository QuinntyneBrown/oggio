# Restaurant records

## Overview

A restaurant is a first-class record beside events and films. It has no start or end: it is open on a weekly pattern and is always eligible to show while it is published ([issue 671](https://github.com/QuinntyneBrown/oggio/issues/671), part of [issue 670](https://github.com/QuinntyneBrown/oggio/issues/670)). This design covers the record, its storage, the admin API and the public read API. The admin screens, the public pages, `og` commands, feeds and collections follow in their own issues.

## Description

### Decisions

- **Its own table, not an event.** An event row needs a date and expires. Reusing it would add exceptions to ranking, verification and import. `Restaurants` is a separate table and `Restaurant` a separate domain type, so no event query changes.
- **Hours are a list of periods, kept as JSON on the restaurant.** Each period is a weekday, an opening time and a closing time in the restaurant's own time zone. A closing time at or before the opening time means it closes after midnight. A weekday with no period is closed. `RestaurantRules` checks the periods and the public read answers "open now" and also checks the previous day's period that runs past midnight.
- **Status, not deletion.** Draft, published and closed. Only published shows publicly. Remove deletes the row, but only for an admin who confirms, and the pictures stay in the image catalogue.
- **Slugs are kept.** A rename adds the old slug to `RestaurantSlugs`. A lookup tries the current slug first, so a slug another restaurant now uses always goes to that restaurant.
- **Prices are 1 to 4** (`$` to `$$$$`). Family details and dietary options are small flag sets stored as text lists, so adding one is not a migration.
- **Pictures reuse the event image path.** `RestaurantPhotos` rows hold the catalogue image ID, alt text, whether it is the cover and its provenance, so the checks, storage and the "Illustration" label of `L2-367` are not repeated.

### Storage

| Table | Holds |
|---|---|
| `Restaurants` | Id, Slug (unique), Name, Cuisine, Summary, Description, Address, Latitude, Longitude, Area, TimeZone, PriceRange, Website, Phone, BookingLink, Status, UpdatedTicks, UpdatedBy, and the JSON lists FamilyDetails, DietaryOptions and Hours |
| `RestaurantSlugs` | Slug (unique), RestaurantId |

| `RestaurantPhotos` | Id (the `AdminPhotos` ID), RestaurantId, Position, IsCover, Alt, Origin (upload or generated), Model, Prompt |

A photo’s bytes are an `AdminPhotos` row, as an event’s are. Uploads use `PhotoUpload` and generated drafts of kind `event` are kept with `GeneratedImages.Take`. The public photo address is `/api/restaurants/{slug}/photos/{id}` and answers only for a published restaurant. A published restaurant needs alt text on every photo. The migration adds these tables only. Nothing in `Events`, films, collections or households changes, and an empty `Restaurants` table changes no page.

### Admin API

`AdminRestaurantsController` (`api/admin/restaurants`) sits under `[Authorize, AdminWrites]` like the collections controller, so only editors and owners (signed in, with the admin header) reach it. `POST` creates a draft, `PUT {id}` saves, `POST {id}/publish`, `/unpublish` and `/close` change status, and `DELETE {id}` removes. Validation answers 400 with one message per problem. Publishing without a name, cuisine or type, summary, address, area and an opening period answers 409 and lists what is missing. Each change records the admin and the time.

### Public API

`RestaurantsController` (`api/restaurants`) is anonymous. `GET ?area=&cuisine=&price=&openNow=` returns published restaurants, ordered by name, as cards. `GET {slug}` returns one with its hours per weekday, family details, dietary options and photos. Draft and closed restaurants are absent from both and their slugs answer 404.

### Dependants

A collection or feed that names a restaurant reads it through the same published query, so a closed, unpublished or removed restaurant leaves the page without a broken card. Telling the collection's editor which restaurant left belongs to [issue 679](https://github.com/QuinntyneBrown/oggio/issues/679).

### Delivery

Thin slices, each starting from a failing backend acceptance test: the record and migration, the admin API, the public read API, then slugs and photos.

### The public pages (L2-385, L2-386)

The [Restaurants](../../../mocks/pages/restaurants/default.html) and [Restaurant](../../../mocks/pages/restaurant/default.html) mocks follow the Magic Patterns design. They read the public API of L2-375 and L2-376. Neither is built yet. The Admin [list](../../../mocks/pages/admin-restaurants/default.html) and [form](../../../mocks/pages/admin-add-restaurant/default.html) (L2-387, L2-388) follow Events and Add event and are not built yet either.

### Restaurants in feeds (L2-389)

`GET /api/restaurants/feed?area=` reads the published restaurants of the area, puts those open now first and orders the rest by a hash of the Toronto date and the slug, so the choice is steady within a day and changes the next. `Restaurants:Feed:Count` sets how many (0 is off, at most 6). It is a deployment setting for now; the Admin switch, pinning and the household's choice follow, and Today and the event page do not call it yet.

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-373`](../../../specs/L2.md#l2-373-a-restaurant-is-its-own-record) | `L1-039` | A restaurant holds its details, never expires and is added by a migration that changes nothing else. |
| [`L2-374`](../../../specs/L2.md#l2-374-manage-restaurants-through-the-admin-api) | `L1-039` | Editors and owners create, publish, close and remove restaurants through the admin API. |
| [`L2-375`](../../../specs/L2.md#l2-375-read-published-restaurants) | `L1-039` | Anyone reads published restaurants by area, filters and slug. |
| [`L2-376`](../../../specs/L2.md#l2-376-visibility-links-and-removal-of-restaurants) | `L1-039` | Closed or unpublished restaurants are never public, old slugs work and dependants do not break. |
| [`L2-377`](../../../specs/L2.md#l2-377-restaurant-photos) | `L1-039` | Photos reuse the event upload, generation and labelling rules. |
| [`L2-385`](../../../specs/L2.md#l2-385-restaurants-page) | `L1-039` | oggio.ca/restaurants shall list the published restaurants of an area with filters kept in the address, each card leading with open or closed now. |
| [`L2-386`](../../../specs/L2.md#l2-386-restaurant-page) | `L1-039` | oggio.ca/r/{slug} shall show a restaurant's photos, hours, address, family details and actions, and say so when it is not available. |
| [`L2-387`](../../../specs/L2.md#l2-387-admin-restaurants-list) | `L1-039` | Oggio Admin shall list restaurants with search, filters, status changes and a confirmed removal. |
| [`L2-388`](../../../specs/L2.md#l2-388-add-and-edit-a-restaurant-in-oggio-admin) | `L1-039` | Oggio Admin shall add and edit a restaurant with hours, family details, photos and a live preview, and say what is left before publishing. |
| [`L2-389`](../../../specs/L2.md#l2-389-restaurants-in-feeds) | `L1-039` | A feed may show a small, daily-changing selection of open published restaurants for the visitor's area, off until a setting turns it on. |
