# Oggio User Journeys

**18 December 2026 · 370 of 415 requirements implemented (89%).** The [L2 register](specs/L2.md) lists **0 gaps** and **38 partial requirements**. The planned requirements cover [the Today refresh](#today-carousels), [admin imports](#admin-event-imports), [collections](#collections) and [CLI collections](#cli-event-images). Completion counts each active requirement once, even when several journeys use it. The Retired column preserves the history of requirements excluded from these totals.

| Area | Requirements | Implemented / active | Partial | Gaps | Retired |
|---|---|---:|---:|---:|---:|
| [Family journeys](#family-journeys) and [discovery](#welcome-and-event-discovery) | `L2-001–L2-077`, `L2-109–L2-112`, `L2-390` | 79/81 | 2 | 0 | 1 |
| [Oggio Admin](#oggio-admin) | `L2-113–L2-119`, `L2-353–L2-356`, `L2-360`, `L2-363–L2-367`, `L2-369`, `L2-402`, `L2-403`, `L2-404`, `L2-405`, `L2-407`, `L2-409–L2-411` | 26/26 | 0 | 0 | 0 |
| [Shared requirements](#shared-requirements) | `L2-078–L2-108` | 31/31 | 0 | 0 | 0 |
| [Oggio score](#oggio-score) | `L2-120–L2-134` | 15/15 | 0 | 0 | 0 |
| [Today carousels](#today-carousels) | `L2-135–L2-151`, `L2-368`, `L2-412–L2-416` | 16/23 | 7 | 0 | 0 |
| [Family accounts with Google](#family-accounts-with-google) | `L2-152–L2-168` | 17/17 | 0 | 0 | 0 |
| [My Account and the avatar](#my-account-and-the-avatar) | `L2-169–L2-181` | 11/13 | 2 | 0 | 0 |
| [Email and notifications](#email-and-notifications) | `L2-182–L2-196` | 10/15 | 5 | 0 | 0 |
| [Devices and remote sign-out](#devices-and-remote-sign-out) | `L2-197–L2-209` | 13/13 | 0 | 0 | 0 |
| [Data export and account deletion](#data-export-and-account-deletion) | `L2-210–L2-223` | 9/14 | 5 | 0 | 0 |
| [Grouped onboarding](#grouped-onboarding) | `L2-224–L2-231` | 8/8 | 0 | 0 | 0 |
| [Inline plan editor](#inline-plan-editor) | `L2-232–L2-235` | 4/4 | 0 | 0 | 0 |
| [Swipeable picks, top navigation and today's plans](#swipeable-picks-top-navigation-and-todays-plans) | `L2-236–L2-243` | 7/8 | 1 | 0 | 0 |
| [Saved-event, sitter and weekend carousels](#saved-event-sitter-and-weekend-carousels) | `L2-244–L2-247` | 2/4 | 2 | 0 | 0 |
| [Shared event picker](#shared-event-picker) | `L2-248–L2-252` | 5/5 | 0 | 0 | 0 |
| [CLI event transfers](#cli-event-transfers) | `L2-253–L2-264` | 12/12 | 0 | 0 | 0 |
| [CLI event images](#cli-event-images) | `L2-345–L2-352`, `L2-357–L2-359`, `L2-361`, `L2-362`, `L2-370–L2-372` | 11/16 | 4 | 0 | 0 |
| [Admin event imports](#admin-event-imports) | `L2-265–L2-276` | 2/12 | 4 | 0 | 0 |
| [Canadian films](#canadian-films) | `L2-277–L2-280`, `L2-317` | 5/5 | 0 | 0 | 0 |
| [Find events](#find-events) | `L2-281–L2-284` | 4/4 | 0 | 0 | 0 |
| [Share an event](#share-an-event) | `L2-285–L2-292` | 8/8 | 0 | 0 | 0 |
| [Event pages](#event-pages) | `L2-293–L2-304` | 9/12 | 3 | 0 | 0 |
| [Personalisation](#personalisation) | `L2-305–L2-316` | 12/12 | 0 | 0 | 0 |
| [You may also like](#you-may-also-like) | `L2-318–L2-324`, `L2-344` | 8/8 | 0 | 0 | 0 |
| [Collections](#collections) | `L2-325–L2-343`, `L2-384` | 17/20 | 3 | 0 | 0 |
| [Restaurants](#restaurants) | `L2-373–L2-383`, `L2-385–L2-389` | 16/16 | 0 | 0 | 0 |
| [Tags](#tags) | `L2-391–L2-401`, `L2-406`, `L2-408` | 13/13 | 0 | 0 | 0 |

The counts and percentages come from the register. `./ci` fails when they differ, and `node tools/tracker.mjs --write` corrects them.

### What still needs to change

- **Share.** Email [an event](#share-an-event) to family and friends.
- **Event pages.** Give [every event its own page](#event-pages) with a link to share.
- **Collections.** Build [themed collections](#collections) with their own page, link and email list, and let them fill carousels on Today. Each card on a collection page opens [the event’s own page](#event-pages).
- **Collections from og.** Once [collections](https://github.com/QuinntyneBrown/oggio/issues/555) exist, give them [pictures and updates from the command line](#cli-event-images).
- **Today.** Extend [Today’s responsive navigation](#swipeable-picks-top-navigation-and-todays-plans) to the other family pages. Add one-off plans, then account for their time when choosing picks and filling [carousels](#today-carousels).
- **Scores and personalisation.** The [Oggio score](#oggio-score) now shows on family screens and has admin review tools. Families can save picks and record sitter dates. The [personal rows](#saved-event-sitter-and-weekend-carousels) still need to use those records. The weekend row can work independently.
- **Accounts.** [Optional Google sign-in](#family-accounts-with-google) opens [My Account](#my-account-and-the-avatar). Add [messages](#email-and-notifications), [devices](#devices-and-remote-sign-out) and [data controls](#data-export-and-account-deletion).

Completion counts only fully implemented requirements. A journey at 0% can already have working parts. The [Admin review](#oggio-admin) also tracks individual acceptance criteria. Estimates cover only the journeys with an effort column.

## Welcome and event discovery

**79 of 81 implemented (98%).** This total covers discovery and [family journeys](#family-journeys) together.

Welcome shows the same editorial pick to every visitor. **Find events** starts household setup. **Browse public events** opens [Explore](#find-events) without creating a household. After setup, **Today** and **Ahead** use the family's answers and plans.

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [See the featured event](test-plans/household-setup.md#start-leave-and-resume) | Check the photo, date, time, venue and price. If the published pick is unavailable, Welcome shows Charlie Brown Christmas. | `L2-001`, `L2-072`, `L2-117` | 100% |
| [Find outings that fit](test-plans/discovery.md#full-app) | Open a date or browse all eligible sessions over 7 or 30 days, including outings below the recommendation threshold. | `L2-040–L2-042`, `L2-044`, `L2-045` | 100% |
| [Filter and plan locally](discovery.md#on-device-search) | Search by date, time, topic or cost. Limit household travel or choose **One per day** for a varied plan. | `L2-041`, `L2-072`, `L2-110` | 100% |
| [Sort by price](specs/L2.md#l2-110-order-outings-by-price) | Compare prices in either direction. Listings with an unknown price stay separate from free events. | `L2-110` | 100% |
| [Sort by occasion](specs/L2.md#l2-111-order-outings-from-memorable-to-casual) | Choose **Memorable** for rarer occasions or **Casual** for everyday activities. | `L2-111` | 100% |
| [Reach every match](specs/L2.md#l2-112-scroll-through-every-outing) | Scroll or tab through the entire list in order without losing focus or loading another page. | `L2-112` | 100% |
| [Keep finding an event until it ends](specs/L2.md#l2-390-events-stay-listed-until-they-end) | An outing stays on Today, in Ahead, in carousels and in Oggio Admin when its source has not been read for days. Admin Events says when it was last checked. | `L2-058`, `L2-115`, `L2-390` | 100% |
| [Ask on-device AI](test-plans/discovery.md#on-device-model) | Refine a search with an installed model. Results come from loaded listings, and ordinary search works without a model. | `L2-072` | 100% |

**Retired.** Today no longer shows the [Coming up panel (L2-036)](specs/L2.md#l2-036-coming-up-panel). The [Today tests](../frontend/e2e/specs/today.spec.ts) cover its removal. The quiet-day card still previews tomorrow and Ahead has the full forecast.

The [discovery checks](test-plans/discovery.md) use simulated models. Search quality on a particular device still needs a run with its installed model.

## Find events

**4 of 4 implemented (100%).** Anyone can search every stored event in an area, with no household or account. [Detailed design](detailed-designs/explore/find-events/README.md)

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [Find events in an area](mocks/pages/explore/results.html) | Open `/explore`, choose an area and press **Find events**. Everything coming up there shows on the same page, however far ahead. | `L2-281`, `L2-282`, `L2-284` | 100% |
| [Search the events](mocks/pages/explore/filters.html) | Search by words or a date. Filter by day, time, activity or price and change the order. Each card says when the event was last checked. | `L2-283` | 100% |

## Share an event

**8 of 8 implemented (100%).** A signed-in family can email an event to people at home and to anyone else it adds. Each person gets their own email and needs no account. [Detailed design](detailed-designs/share/share-an-event/README.md) · [#532](https://github.com/QuinntyneBrown/oggio/issues/532)

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Start from an event](mocks/pages/today/default.html) | Press **Share** on Today, a film, a carousel card, Ahead or Explore. If you are signed out, sign in and come back to the same event. | `L2-285` | 100% |
| [Share with your family](mocks/pages/share/default.html) | Add an email for anyone at home, if you like. It is saved for next time. Tick who should get this one. | `L2-286` | 100% |
| [Share with other people](mocks/pages/share/adding.html) | Add a grandparent or friend. Save them for next time or use the address once. | `L2-287` | 100% |
| [Send it](mocks/pages/share/sent.html) | Add a note and press **Share with 2 people**. Read who it went to. If it fails, your choices are still there. | `L2-288`, `L2-292` | 100% |
| [Get the email](mocks/notifications/share-email/default.html) | See who sent it, their note, and when and where the event is. Open [its page on Oggio](#event-pages), or oggio.ca. A [film](mocks/notifications/share-email/no-link.html) links only to oggio.ca. | `L2-289` | 100% |
| [Stop the emails](mocks/pages/unsubscribe/share.html) | Stop emails from one family or from everyone on Oggio, without an account. | `L2-290` | 100% |
| [Trust it with addresses](detailed-designs/share/share-an-event/README.md#stopping) | Contacts stay private to the account, come with **Download my data** and go when the account is deleted. Limits stop floods of email. | `L2-291` | 100% |

Sharing has been on at oggio.ca since 17 December 2026. It stays hidden on a server without a [mail provider](deployment.md#mail-provider) or a mailing address.

## Event pages

**9 of 12 implemented (75%).** Every event has a page at `oggio.ca/e/…` that anyone can open, with no account. Cards link to it, and to the organiser's listing when there is one. The page leaves out whatever Oggio does not hold. [Detailed design](detailed-designs/events/open-an-event-page/README.md) · [Admin design](detailed-designs/admin/edit-event-details/README.md) · [#536](https://github.com/QuinntyneBrown/oggio/issues/536)

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Open an event](mocks/pages/event/default.html) | Press an event's title on Today, a carousel, Ahead or Explore. See photos, when, where, the price, the score and when it was last checked. An event with [nothing added](mocks/pages/event/bare.html) shows only what Oggio holds. | `L2-293`, `L2-294`, `L2-300`, `L2-302` | 75% |
| [Decide and go](mocks/pages/event/phone.html) | Book or read more on the organiser's site, add the event to your calendar, or get directions. On a phone the main button stays at the bottom. | `L2-295` | 100% |
| [Send the link](mocks/dialogs/event-share/default.html) | Press **Share**. Copy the link, or send it by WhatsApp, email or your phone's own menu. The link shows the event's photo and title where you paste it. | `L2-297`, `L2-299` | 100% |
| [Open a link someone sent](mocks/pages/event/shared.html) | Read the page with no account. As a [household](mocks/pages/event/member.html), also see why it fits your family and how long it takes to get there. | `L2-296`, `L2-301` | 50% |
| [Find out it has changed](mocks/pages/event/sold-out.html) | See at once that an event is sold out, [cancelled](mocks/pages/event/cancelled.html) or [finished](mocks/pages/event/past.html), and when it next runs. A finished event keeps its page for a month. | `L2-298` | 100% |
| [Add details in Oggio Admin](mocks/pages/admin-event-details/default.html) | Open **Details** on an event. Add a summary, a description, things to know, notes on getting there, or mark it sold out or cancelled. Every field is optional. | `L2-303`, `L2-304` | 50% |

A card on Explore gets its link after [#519](https://github.com/QuinntyneBrown/oggio/issues/519). "Maya shared this with you" and the Email button's Share page arrive with [sharing by email](#share-an-event).

## You may also like

**8 of 8 implemented (100%).** An event page ends with up to fifteen events like the one you are reading, best match first. Oggio picks them from the event itself, or from the event and your choices once you have set up your family. [Detailed design](detailed-designs/recommendations/recommend-similar-events/README.md) · [#544](https://github.com/QuinntyneBrown/oggio/issues/544)

Oggio finds events that are alike in what they actually are, using vectors of each event's text, not a points system ([#584](https://github.com/QuinntyneBrown/oggio/issues/584)). A pottery class and a kids' craft fair appear together even though they share no activity tag.

Live on oggio.ca since 17 December 2026: production answers `vector-events-v2` from the Azure OpenAI account `oai-<suffix>`, and every upcoming event has been embedded.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Find something similar](mocks/pages/event/default.html) | Swipe the row, or use the buttons beside it, at the end of any event. Each card says in a few words why it is there: "Also at Rockcliffe Park branch", "Same weekend", "Similar to Clay for little hands". Press one to open its page. | `L2-318`, `L2-319`, `L2-320`, `L2-344` | 100% |
| [Keep reading while it loads](mocks/pages/event/also-like-loading.html) | The event shows first. If suggestions [fail to load](mocks/pages/event/also-like-error.html), press **Try again**. With [nothing similar](mocks/pages/event/also-like-none.html) nearby, the row is left out. | `L2-321`, `L2-323`, `L2-324` | 100% |
| [Get suggestions for your family](mocks/pages/event/member.html) | See only events that fit your ages, plans and [personalisation](#personalisation). Press ⋯ on a card, then **Hide it**, and it leaves the row. | `L2-322` | 100% |

## Oggio Admin

**26 of 26 implemented (100%).** This includes the separate Admin application and host.

Editors and owners manage events, photos and [carousel drafts](#in-oggio-admin). Only owners manage access. The [admin walkthrough](admin.md), [offline mocks](mocks/README.md#oggio-admin) and [browser checks](test-plans/admin.md#automated-browser-coverage) cover the workflow from sign-in to the public Welcome screen. [Score review](#review-scores-in-oggio-admin) is planned.

**34 of 34 journey criteria met (100%).** This review counts the numbered criteria in L2-113 through L2-118. Both roles can open Carousels and return to a saved draft using a direct link or browser history.

| Journey | What you can do | Requirement | Criteria met | Completion |
|---|---|---|---:|---:|
| [Sign in and sign out](admin.md#access) | Use an invited Google account, switch accounts after denial and sign in again after a session expires. | [L2-113](specs/L2.md#l2-113-admin-sign-in-and-sessions) | 4/4 | 100% |
| [Navigate Admin](../frontend/e2e/specs/admin-access.spec.ts) | Move between Events, Carousels, Home page and Admins. Open a direct link, use Back and Forward, and choose Light, Dark or Auto. | [L2-114](specs/L2.md#l2-114-admin-navigation-and-appearance) | 4/4 | 100% |
| [Find an event](../frontend/e2e/specs/admin-events.spec.ts) | Search titles, venues and organisers. [Combine any review tab](../frontend/e2e/specs/admin-event-search.spec.ts) with activities, dates, time, ages, price, score and a sorted query. Save a query, ask for help or share the filtered URL, then open the gallery. Blank rows hold the place while the list loads, and a failure offers **Try again**. | [L2-115](specs/L2.md#l2-115-admin-event-list) | 9/9 | 100% |
| [Manage event images](admin.md#updating-the-family-landing-page) | Upload photos, retry only the failed files, describe a cover, check both crops and undo a deletion within one minute. | [L2-116](specs/L2.md#l2-116-event-images) | 6/6 | 100% |
| [Publish the Welcome pick](../frontend/e2e/live/admin.spec.ts) | Preview an eligible event on desktop and phone. Discard it or confirm **Put it live**, then check Welcome. | [L2-117](specs/L2.md#l2-117-publishing-the-home-page-pick) | 7/7 | 100% |
| [Manage admin access](../frontend/e2e/specs/admin-accounts.spec.ts) | Review members. Owners can invite editors or owners, share a link, resend or cancel invitations and revoke access. | [L2-118](specs/L2.md#l2-118-admin-directory) | 4/4 | 100% |

| Working through events | What you can do | Requirement | Completion |
|---|---|---|---:|
| [Come back to the list](../frontend/e2e/specs/admin-events-return.spec.ts) | Open an event, work on it, then press **< Events** or Back to find the list with the same search, filters and scroll, the event in view. A direct link returns to the plain list. | `L2-402` | 100% |
| [Scroll through every event](../frontend/e2e/specs/admin-events-scroll.spec.ts) | Scroll Events to the last match with no "Show more events" button. "412 of 1,240" says how many match. The list starts again from the top when the search, filters or order change, and rows stay reachable with the keyboard. | [L2-403](specs/L2.md#l2-403-scroll-through-every-admin-event) | 100% |
| [Hide an event and similar ones](detailed-designs/admin/hide-similar-events/README.md) | Choose "Hide similar" on a "Leisure Swim" row, untick any proposed title to keep, and hide Leisure Swim, Leisure Skate, Basketball and the other drop-ins with one `NOT title IN (…)` condition. Remove the chip to bring them back. | [L2-404](specs/L2.md#l2-404-hide-an-event-and-similar-ones-from-admin-events) | 100% |
| [Ask from your query](../frontend/e2e/specs/admin-events-ask.spec.ts) | Write `price = 0` in Query, press **Ask** and type "in the GTA tomorrow". Ask starts from your query and adds the dates and cities to it. **Start fresh** writes a new one from the words alone, and Query keeps your text until **Use query**. | `L2-405` | 100% |
| [Swipe through events](detailed-designs/admin/swipe-through-events/README.md) | Switch Events from **List** to **Swipe** and go through the same events one large card at a time, by dragging, with **Skip** and **Tag**, or with `<`, `>` and `U`. "12 of 84" says how far you are, and the last card ends the round. **Organiser site** on the card opens the organiser's page in a new tab. | `L2-407`, `L2-409` | 100% |
| [Fix an image in place](detailed-designs/admin/swipe-through-events/README.md#an-image-in-place) | Press **Generate image** on a row or on the Swipe card, see the picture in place, then **Save image** or **Discard**, without opening the event. | `L2-410` | 100% |
| [See the cards move](detailed-designs/admin/swipe-through-events/README.md#graphics) | Drag a card to see it tilt over a glow in the tag’s colour, drawn with WebGPU, WebGL or plain CSS, whichever the browser has. With reduced motion the cards change at once. | `L2-411` | 100% |

| Sources | What you can do | Requirement | Completion |
|---|---|---|---:|
| [See how the sources are doing](admin-sources.md#what-the-page-shows) | Open Sources to see what fails, what to check and how many events are live. Compare the last 7 or 14 days by type of source, then retry a failure or review a new source. | `L2-353` | 100% |
| [Find and run sources](admin-sources.md#the-list) | Filter the list or query it, and save the query. See how each source is read and how often it fails, then run or retry one or several. | `L2-354` | 100% |
| [Look into one source](admin-sources.md#one-source) | Open a source over the list to see what failed, its facts and its last runs. Retry, pause, resume or edit it, then close it and carry on where you were. | `L2-355` | 100% |
| [Look into one run](admin-sources.md#one-run) | Open a run to see whether it worked, what it changed and how each source did. Follow one under way, then retry the sources that failed. | `L2-360` | 100% |
| [Add a source](admin-sources.md#adding-and-managing-a-source) | Give an address, see the events as families would, fill in the settings that the feed leaves out and approve. Owners can also save a draft, edit a source and restore its last version. | `L2-356` | 100% |

| Manual events and generated images | What you can do | Requirement | Completion |
|---|---|---|---:|
| [Add an event](admin.md#adding-an-event) | Draft an outing, mix uploaded and generated photos and publish for families. | `L2-369` | 100% |
| [Generate an image](detailed-designs/admin/generate-images/README.md) | Wherever Admin takes an upload, describe a picture instead. Nano Banana returns two options. Pick one, change it with a short instruction, or ask for new ones. | `L2-363`, `L2-366` | 100% |
| [Give an event a generated picture](detailed-designs/admin/generate-images/README.md#an-event) | Choose "Generate" in Event Images, add the option you like, then check its alt text. The gallery and the details say it was generated and with which prompt. | `L2-364` | 100% |
| [Give a collection a generated hero](detailed-designs/admin/generate-images/README.md#a-hero) | Choose "Generate one" in the Hero image sheet and use the wide picture as the hero. | `L2-365` | 100% |
| [See that a picture is an illustration](detailed-designs/admin/generate-images/README.md#for-families) | Families see "Illustration" on a generated photo on an event's page and on a generated hero on a collection's page. | `L2-367` | 100% |

The [Events](../frontend/e2e/specs/admin-events.spec.ts) and [Admins](../frontend/e2e/specs/admin-accounts.spec.ts) checks confirm that publication status and the last sign-in or invitation time stay visible from 320 px, including both sides of each layout change.

[L2-119](specs/L2.md#l2-119-separate-admin-application-and-host) covers the separate admin build, host and CI checks. The [local API tests](test-plans/admin.md#automated-browser-coverage) simulate Google sign-in and disable email. Verify DNS, HTTPS and Google OAuth separately during [production setup](deployment.md#admin-site).

## Family journeys

**79 of 81 implemented (98%).** This total includes [Welcome and discovery](#welcome-and-event-discovery).

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [Open a saved link](../frontend/e2e/specs/navigation.spec.ts) | Resume the next question if setup is incomplete. Once ready, move between Today, Ahead, Plans and Household. | `L2-011`, `L2-075`, `L2-076` | 100% |
| [Choose an appearance](test-plans/appearance.md) | Choose Light or Dark on this device or follow its settings with Auto. Deleting the household restores Auto. | `L2-109` | 100% |

The following 29 journeys match the [video series](videos/README.md) in episode order. The videos and [setup tests](test-plans/household-setup.md) show the shipped flow. The percentages reflect the revised requirements for grouped answers, plans and Today. Effort includes work already completed.

<!-- The video catalogue reads the plain L2 cells below in episode order. Keep its titles and requirement sets paired with the existing films. -->

| Journey | Description | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See today's picks](test-plans/see-todays-picks.md) | See one or two verified outings that fit your family’s day. Swipe or tab to the second pick on a phone. Each card explains why it fits and links to its original listing. | L2-032–L2-034, L2-037, L2-044, L2-045, L2-047, L2-050, L2-051 | 78% | 12 |
| [Picks adjust](test-plans/picks-adjust.md) | Get outings that leave time for weekly plans, round-trip travel and a buffer around each plan. | L2-044, L2-049 | 100% | 3 |
| [Go to the event](test-plans/go-to-the-event.md) | Open the original listing to confirm details before leaving. | L2-039, L2-061 | 100% | 0.5 |
| [See why it fits](test-plans/see-why-it-fits.md) | See who each outing suits, how long the trip takes and which plan it follows. | L2-048 | 100% | 1.5 |
| [Nothing today](test-plans/nothing-today.md) | Know when nothing nearby fits, with the real number checked and tomorrow's pick. | L2-035 | 100% | 1.5 |
| [Week ahead](test-plans/week-ahead.md) | See each of the next seven days on a card of its own: the pick, one line about it, how sure Oggio is and the weekly plan it follows. | L2-040, L2-041, L2-043 | 100% | 3 |
| [Change an answer](test-plans/change-an-answer.md) | Review every answer on the Household screen and change any of them. | L2-064, L2-065 | 100% | 3 |
| [Add children](test-plans/household-setup.md#about-you-partner-and-children) | Add up to ten children in order. Age zero means under one. Interests are optional. | L2-014–L2-016 | 100% | 2.5 |
| [Location](test-plans/household-setup.md#faith-location-and-travel) | Enter a city or postal code, or share approximate location, and see where Oggio found you. Type a city whenever you like, even while the device is still looking. | L2-019–L2-021 | 100% | 3 |
| [Leave and resume](test-plans/household-setup.md#start-leave-and-resume) | See the next group on Welcome and carry on with the answers already saved. | L2-002, L2-006, L2-008 | 100% | 2.5 |
| [Regular plans](test-plans/weekly-plans.md) | Add a weekly plan, check how many have been saved, or finish with a free week. | L2-030 | 100% | 1 |
| [Travel limit](test-plans/household-setup.md#faith-location-and-travel) | Choose the number of cars and set a one-way limit of 5 to 60 minutes together. Changing car availability keeps the time. | L2-022–L2-024 | 100% | 2 |
| [Add a plan](test-plans/weekly-plans.md) | Choose Activity, Who goes, Where, a weekday and times in the Plans editor. | L2-025–L2-027, L2-029, L2-031 | 100% | 2.5 |
| [Check confidence](test-plans/check-confidence.md) | See which days are verified, likely or an early look. What each one means is beside the days, or behind **How sure?** on a phone. | L2-043, L2-050, L2-053 | 100% | 1.5 |
| [Change a plan](test-plans/weekly-plans.md) | Change a weekly plan, correct a rejected time without retyping, and see picks follow. | L2-025, L2-026, L2-029 | 100% | 1 |
| [Delete everything](test-plans/household-setup.md#review-privacy-and-delete-everything) | Erase answers, location, weekly and one-off plans, saved events, sitter dates and this tab’s drafts. Return to Welcome. An attached account stays open. | L2-004, L2-070, L2-071 | 100% | 2 |
| [Add a partner](test-plans/household-setup.md#about-you-partner-and-children) | Enter your partner’s name and age together. Choose any interests, or leave them blank. | L2-005, L2-012, L2-014, L2-015 | 100% | 1 |
| [Remove a plan](test-plans/weekly-plans.md) | Confirm removing a weekly plan, with Undo. | L2-028 | 100% | 1.5 |
| [Month ahead](test-plans/month-ahead.md) | Look over the next thirty days in one grid. Choose a day to see its picks, with the place, time, travel and price. | L2-042 | 100% | 2 |
| [Go back](test-plans/household-setup.md#start-leave-and-resume) | Go back without saving. Revisit earlier answers on [all four paths](../frontend/e2e/live/setup-navigation.spec.ts). Removing someone keeps the other people’s answers in order. | L2-007, L2-009 | 100% | 1.5 |
| [Start](test-plans/household-setup.md#start-leave-and-resume) | Choose Find events on Welcome to start household setup without an account. | L2-001 | 100% | 2.5 |
| [Start over](test-plans/household-setup.md#start-leave-and-resume) | Discard an unfinished setup and begin again. | L2-003 | 100% | 0.5 |
| [Keep a draft](test-plans/household-setup.md#start-leave-and-resume) | Reload the same tab to recover an unfinished group, including the open child card and travel settings. | L2-008 | 100% | 0.5 |
| [Finish](test-plans/weekly-plans.md) | Complete setup and land on Today with a welcome message. | L2-030, L2-038 | 100% | 1 |
| [Try again](test-plans/household-setup.md#start-leave-and-resume) | Keep typed answers through a failed save. Correct any highlighted fields and retry without starting over. | L2-010, L2-037, L2-077 | 67% | 1 |
| [Review privacy](test-plans/household-setup.md#review-privacy-and-delete-everything) | Check what Oggio stores and who can see it, from any setup question or from Household. | L2-066, L2-072, L2-226 | 100% | 0.5 |
| [About you](test-plans/household-setup.md#about-you-partner-and-children) | Enter your first name and choose who’s at home. Only the people you select need details. | L2-012, L2-013 | 100% | 1 |
| [Faith](test-plans/household-setup.md#faith-location-and-travel) | Choose a faith from a list or skip it, and get picks that respect it. | L2-017, L2-018, L2-046 | 100% | 2 |
| [Rephrase on this device](test-plans/rephrase-on-this-device.md) | Request different wording without sending family details off your device. | L2-073, L2-074 | 100% | 1.5 |

### What supports the family journeys

- [Discovery](sources.md#refresh-rules) uses approved feeds, keeps every event until it ends, merges duplicates and tags interests. Only tests can inject fictional listings (`L2-052`, `L2-054–L2-060`, `L2-390`). A large feed, such as Toronto's drop-in programs, gets two minutes to save.
- [Listing details](sources.md) identify the source and show an unknown end time as “end unlisted”. Oggio reserves the rest of that day when planning (`L2-061–L2-063`).
- [Household access](../backend/tests/Oggio.Tests/HouseholdTests.cs) uses a browser cookie. A conflicting save from a second tab preserves the first change (`L2-067–L2-069`).

## Oggio score

**15 of 15 implemented (100%).** The [Oggio score](specs/L1.md#l1-026-oggio-score) rates an event for families on a scale of 0 to 100. Every household sees the same verdict. The existing [household ranking](detailed-designs/recommendations/score-and-rank-candidates/README.md) measures how well an outing fits one family.

The [requirements](specs/L2.md#l2-120-score-scale-verdicts-and-mark), [mocks](mocks/README.md#oggio-score), [score mark](design-system/components/oggio-score.html) and [breakdown](design-system/components/score-breakdown.html) define the experience. The [detailed design](detailed-designs/recommendations/compute-the-oggio-score/README.md) covers all 15 requirements. The opt-in [discovery command](test-plans/oggio-score.md) collects licensed facts and computes a score. The nightly schedule and screens remain planned.

### Check a score as a family

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Compare outings](mocks/pages/score-concept/default.html) | See a mark, number and short verdict on Welcome and Today picks. Ahead, day details and search use the compact mark and number. With fewer than five sources and no override, see [New](mocks/pages/score-concept/new.html) without a number. Weekly plans carry no score. | `L2-120`, `L2-125` | 100% |
| [Understand a verdict](specs/L2.md#l2-126-score-breakdown-for-families) | Open the score by touch or keyboard. Read the five ratings, weights and AI-written reasons, source count and last update. An [override](mocks/pages/score-concept/overridden.html) shows **Reviewed by Oggio** and the team’s reason. **New** explains why evidence is limited. Closing returns focus to the score. | `L2-126`, `L2-133` | 100% |
| [Find a lower-scoring outing](specs/L2.md#l2-127-score-in-recommendations) | Find eligible outings below 60 in search. Today and the forecast can recommend one only when it matches a household member’s interest. The reason names that person and interest. Other verdicts leave the ranking unchanged. | `L2-127` | 100% |

### Review scores in Oggio Admin

| Journey | What editors and owners will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Find scores awaiting review](mocks/pages/admin-events/review.html) | Filter Events by **Score review**. Compare the live and proposed numbers. Open the score or choose **Score and override** to reach `/events/:id/score`. | `L2-128` | 100% |
| [Inspect and re-score an event](mocks/pages/admin-event-score/default.html) | Switch between Images and Score. Compare the live score, engine breakdown and history. Without an override, choose [Re-score now](mocks/pages/admin-event-score/rescoring.html). Failure or a 30-second timeout leaves the live score in place and offers a retry. The page, breakdown and re-score [work in Admin](../frontend/e2e/specs/admin-score.spec.ts). | `L2-129`, `L2-134` | 100% |
| [Set or change an override](mocks/dialogs/admin-override-score/default.html) | Choose a whole number from 0 to 100 different from the engine’s score and give a public reason of 20–280 characters. A [failed save](mocks/dialogs/admin-override-score/failed.html) keeps both fields. Saving publishes the override and clears any hold. | `L2-130`, `L2-133` | 100% |
| [Revert to the engine](mocks/dialogs/admin-revert-score/default.html) | Confirm what families will see. Remove the override and its reason, restore the latest engine score or **New**, and keep both decisions in history. Cancelling leaves the override live. | `L2-131` | 100% |
| [Decide on a held change](mocks/pages/admin-event-score/review.html) | Read why the engine proposes a change such as 71 → 53. Families keep seeing 71 until you choose **Accept 53** or save an override through **Set my own**. If two admins decide at once, the first decision stands. | `L2-124`, `L2-132` | 100% |

### What supports the score journeys

- [Evidence and ratings](specs/L2.md#l2-121-evidence-and-sources) (`L2-121`, `L2-122`) count each approved source once. AI rates five factors using only event evidence. Invalid or unavailable results leave earlier ratings in place.
- The [engine](specs/L2.md#l2-123-scoring-engine) (`L2-120`, `L2-123`) weights **What families say** (35%), **Made for children** (25%), **Value** (15%), **Runs as listed** (15%) and **Easy to get to** (10%). It rounds halves up. Scores of 85–100 mean **Family favourite**, 60–84 mean **Worth the trip** and 0–59 mean **Not for most**.
- [Nightly scoring](specs/L2.md#l2-124-nightly-re-scoring-and-held-changes) (`L2-124`) publishes the first number at five sources. Changes of 15 points or more in either direction go to review. An override stays live while the engine keeps scoring. A result within 14 points clears a hold.
- [Access and history](specs/L2.md#l2-133-score-integrity-privacy-and-audit) (`L2-133`) restrict changes to signed-in admins and record every decision. Family responses exclude admin identities, raw evidence and pending changes. Household data, payments and partnerships never influence the score.
- [Score operations](specs/L2.md#l2-134-score-performance-and-operations) (`L2-134`) serve stored results without model calls during page loads. The job continues past individual failures and limits scoring to events with new evidence once the monthly budget is reached.

## Today carousels

**16 of 23 implemented (70%).** Admins can prepare, publish, order and remove carousels, and Today shows all live rows by default, even on days without picks. Each row has its own [See all page](mocks/README.md#today-carousels). Automatic and personal rows fill themselves for each family. The [sitter and weekend rules](#saved-event-sitter-and-weekend-carousels) adjust who attends and which dates qualify.

The original ten journeys total **39.5 estimated days** for code, tests and browser checks.

### On Today

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Browse live carousels](https://github.com/QuinntyneBrown/oggio/issues/665) | Browse every live row by default, including on a day without picks. Follow a collection title to its public page. Turn on visibility rules to restore household filtering. | `L2-368` | 100% |
| [Browse everything else on today](detailed-designs/today/browse-todays-carousels/README.md) | With rules on, scroll past the picks to “Everything else on today”. See how many more events are within your travel limit, in carousels such as “This afternoon” and “Free today”. The picks stay usable while the carousels load behind blank cards of the same size. A failure says the picks are fine and offers **Try again**. | `L2-135`, `L2-139`, `L2-140`, `L2-141`, `L2-151` | 60% | 8 |
| [Scroll a carousel](detailed-designs/today/scroll-an-event-carousel/README.md) | Swipe a row of event cards, or use the back and forward buttons on a larger screen. Each card shows the cover photo the Oggio team chose (or the listing’s own picture), start time, travel time, price or **Free**, and the score when available. A card opens the original listing in a new tab. Nothing moves by itself. | `L2-136`, `L2-137` | 0% | 4 |
| [See all of a carousel](detailed-designs/today/see-all-of-a-carousel/README.md) | Choose **All 34** or the last card to see every event of one carousel in a grid. Back restores the scroll position and focus to the count link. A carousel that has ended says “Nothing left here today.” | `L2-138` | 100% | 2 |
| [Get carousels made for your family](detailed-designs/recommendations/fill-personal-carousels/README.md) | See carousels built from your own answers, such as “Because Leo loves swimming”, “For Leo and Ada together” or one for your faith. Oggio fills them when you open Today and stores none of them. The Oggio team never sees your names or which carousels you got. | `L2-142` | 100% | 3 |
| [Browse events, films and places to eat in one carousel](detailed-designs/recommendations/fill-carousels-from-tags-and-queries/README.md) | Scroll a carousel such as “Date night” that holds an event, then a film, then a restaurant in turn. A film card opens the film’s page and a restaurant card the restaurant’s. The carousel’s own page lists them all. | `L2-414` | 0% | 3 |
| [Narrow Today by vibe and day](https://github.com/QuinntyneBrown/oggio/issues/797) | Under compact pick strips, whose **⋯** holds why each fits, the source check, Share, Save and Not interested, and a line saying who they were picked for, choose a vibe such as **Outdoors** or **Little ones**, see your household’s **Top 10 for you this week** with large ranks, then choose **Today**, **This weekend** or **This week** for the rows below. Every row has tall poster cards with a heart to save and **⋯** for Not interested, **See all** beside its title, and arrows at its edges on wider screens. **Clear filters** brings everything back. | `L2-033`, `L2-034`, `L2-037`, `L2-135`–`L2-137`, `L2-139`, `L2-236`, `L2-237`, `L2-240`, `L2-244`, `L2-415`, `L2-416` | 33% | 6 |

### In Oggio Admin

| Journey | What the team will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Review the carousel list](detailed-designs/admin/list-and-order-carousels/README.md) | Open **Carousels** between Events and Home page. Filter drafts, check the kind, fill, size and status, act on each row and spot “Needs 3 events” or events waiting for review. | `L2-143`, `L2-114` | 100% | 2.5 |
| [Create and edit a carousel](detailed-designs/admin/create-and-edit-a-carousel/README.md) | Save and publish Hand-picked, Automatic or Personal carousels. Set the title, note, size and dates. Preview real listings with their scores, or a sample family. Saved changes to a live carousel reach families on their next visit. Check history, protect unsaved work and recover from a [conflicting edit](mocks/pages/admin-carousel/stale.html). | `L2-144`, `L2-150` | 100% | 6 |
| [Fill a carousel from tags or a query](detailed-designs/recommendations/fill-carousels-from-tags-and-queries/README.md) | Choose **From tags** and pick one or more tags, or **From a query** and write one, such as select cities, in the evening, with a set of tags. Tick Events, Films and Restaurants, set how many show, and check the preview. [Issue 793](https://github.com/QuinntyneBrown/oggio/issues/793). | `L2-412`, `L2-413` | 100% | 5 |
| [Choose events for a carousel](detailed-designs/admin/create-and-edit-a-carousel/README.md#description) | Open **Add events**, search upcoming published events and tick up to 30. Reorder them with Move up and Move down, or remove one. | `L2-145` | 100% | 2 |
| [Publish, pause, reorder and delete](detailed-designs/admin/list-and-order-carousels/README.md#description) | Confirm **Put it live**, pause with **Undo**, move a carousel by its menu or drag handle, or delete it and undo within one minute. Families see each change on their next visit. | `L2-146` | 100% | 3 |
| [Review AI-suggested carousels](detailed-designs/admin/suggest-carousels-with-ai/README.md) | Find up to five suggestions each morning, or choose **Suggest carousels**. Read why each was proposed, then review and publish it or dismiss it. Only published drafts reach Today. The model reads public event facts and carousel text. | `L2-147`, `L2-149` | 100% | 5 |
| [Top up a carousel with AI](detailed-designs/admin/suggest-carousels-with-ai/README.md#description) | Get suggested events for a carousel’s title in **Add events**. Review matches by default, switch them off or explicitly allow up to five automatic additions per night for that carousel. Everything manual still works when AI is unavailable. | `L2-148`, `L2-149` | 100% | 4 |

### What supports the carousel journeys

- With visibility rules on, the [carousels API](detailed-designs/recommendations/fill-todays-carousels/README.md) excludes the picks and returns up to 15 rows of at least three qualifying events each. Show up to ten cards per row and up to 200 in the full grid, in a stable order (`L2-140`, `L2-141`).
- The design system documents the [event carousel](design-system/components/event-carousel.html), the [event card](design-system/components/event-card.html), the [browsing pattern](design-system/patterns/browsing.html) and five Oggio Admin components: [carousel row](design-system/components/carousel-row.html), [admin banner](design-system/components/admin-banner.html), [suggestion card](design-system/components/suggestion-card.html), [event pick list](design-system/components/event-pick-list.html) and [carousel preview](design-system/components/carousel-preview.html).
- The [Today mock comparison](../frontend/e2e/fixtures/visual.ts) compares a day with no qualifying rows. The [carousel checks](test-plans/today-carousels.md) cover the section itself.
- The Oggio score on each card depends on the [score journeys](#oggio-score). Cards work without a score. **Family favourites** needs a live score of at least 85.

## Family accounts with Google

**17 of 17 implemented (100%).** [Family accounts](specs/L1.md#l1-028-optional-family-accounts) are optional. [Sign up](mocks/pages/sign-up/default.html) to keep a household across browsers or [sign in](mocks/pages/sign-in/default.html) to reopen it. Families can still start setup anonymously with **Find events**.

A first visit to Welcome [offers **Sign in**](../frontend/e2e/specs/welcome-sign-in.spec.ts). A signed-in family skips Welcome and the [sign-in pages](../frontend/e2e/specs/sign-in.spec.ts). After signing out from [My Account](#my-account-and-the-avatar), Welcome says so once. The [household checks](../backend/tests/Oggio.Tests/AccountSessionTests.cs) cover what happens when a family signs in on a browser with existing answers (`L2-160`).

The [sign-up checks](test-plans/google-sign-in.md#verify-optional-sign-up) cover the privacy notice, the terms and what happens to your household. Oggio recognises your Google ID. A matching email alone never opens another account.

If Google returns a new identity with an unused email, you have ten minutes to sign up without another trip to Google. You can also choose another Google account or leave. Leaving asks the server to discard the [pending identity](test-plans/google-sign-in.md#verify-the-no-account-choice). The choice expires even if the tab stays open (`L2-157`). Your household still works without signing in.

The seven journeys total **23 estimated days** for code, tests and browser checks.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Sign up with Google](detailed-designs/account/sign-up-with-google/README.md) | Check what Oggio gets from Google. Open the [terms](../TERMS.md) or [privacy policy](../PRIVACY.md) in a new tab. Choose **Sign up with Google** or switch to **Sign in**. | `L2-152`, `L2-153`, `L2-165`, `L2-166` | 100% | 5 |
| [Keep your household when you sign up](detailed-designs/account/sign-up-with-google/README.md#description) | Keep your answers, plans and place in setup. On a browser with a different household, your account’s household opens. The other household stays separate and reopens when you sign out. | `L2-160` | 100% | 3 |
| [Sign in with Google](detailed-designs/account/sign-in-with-google/README.md) | Choose **Sign in with Google** and see **Waiting for Google…**. Resume any unfinished setup, then open the requested page with your household. You can open My Account before setup is complete. | `L2-154`, `L2-155`, `L2-161`, `L2-162`, `L2-163` | 100% | 6 |
| [Try again when Google doesn’t finish](detailed-designs/account/sign-in-with-google/README.md#description) | Cancel or use Back at Google, then retry without losing the page you asked for. If Google or Oggio is unavailable, read the alert and try again. After too many tries, wait a minute. Oggio keeps working without an account. | `L2-156`, `L2-158`, `L2-164` | 100% | 3 |
| [Sign up from a sign-in with no account](detailed-designs/account/sign-in-with-google/README.md#description) | Sign in with an email that has no account and read “No Oggio account for that email yet.” Choose **Sign up with** that email, or **Use another Google account**. | `L2-157` | 100% | 2.5 |
| [Find Sign in on Welcome](detailed-designs/account/sign-in-with-google/README.md#description) | See a quiet **Sign in** beside **Find events**, or **I have an account · Sign in** on a phone. After you sign out, read “You’re signed out. Your household is saved for next time.” | `L2-159` | 100% | 1.5 |
| [Use sign-in with a keyboard and screen reader](detailed-designs/account/sign-in-with-google/README.md#requirements) | Reach every control by keyboard, hear waiting and failures announced once, and meet the speed budgets on a phone. | `L2-167`, `L2-168` | 100% | 2 |

### What supports the account journeys

- [Cold sign-in and sign-up](test-plans/web-vitals.md) meet the phone budget in the latest local run. On 16 December 2026 production completed 321 sign-ins with Google. Warm p95 was 26 ms for a start and 217 ms for a return, of which 81 ms was Oggio’s own work ([measurement](test-plans/google-sign-in.md#release-measurement), `L2-168`).
- The sign-in is an OpenID Connect authorization code flow with PKCE, `state` and `nonce`. It asks for no scope beyond `openid email profile`, stores no Google token, and sets a `__Host-oggio-session` cookie (`L2-161`, `L2-162`).
- The [sign-in and return checks](test-plans/google-sign-in.md#verify-sign-in-and-return) cover the page you came from, including after setup. A [session](../PRIVACY.md#optional-family-accounts) records the browser and system, and the approximate city at sign-in if known. Review the [signed-in devices](detailed-designs/account/list-signed-in-devices/README.md) (`L2-162`, `L2-163`).
- The [callback and retry checks](test-plans/google-sign-in.md) cover one use per attempt and a fresh attempt on retry. Google has 10 seconds for the exchange and signing keys together. The page has a separate 15-second wait (`L2-158`).
- After 10 starts or 30 callbacks in a minute from the same IP, the next request of that kind [returns 429](../backend/tests/Oggio.Tests/AccountCallbackResponseTests.cs). The page says “Too many tries. Wait a minute, then try again.” (`L2-164`).
- The [terms](../TERMS.md) name the operator of `oggio.ca` and say who Oggio is for, what a family must not do, what Oggio does not promise, how the terms change, which law applies and where to ask. The [document checks](../frontend/e2e/specs/legal-documents.spec.ts) read every section at `/terms` (`L2-165`).
- The log names the check that stopped a sign-in, and for a sign-out its result and a salted hash of the session. It never holds an email, a name, a code or a cookie ([checks](../backend/tests/Oggio.Tests/AccountSessionTests.cs)).
- The design system documents the [Google button](design-system/components/google-button.html) and the [auth page](design-system/components/auth-page.html).
- The sign-in pages and My Account hold at 320 px and 200% zoom in each theme, with a long name and a 60-character email ([checks](../frontend/e2e/specs/account-reflow.spec.ts)).
- Every control on them shows its whole focus ring at 3:1 or more, and text and control edges keep their contrast, on a phone and a desktop in both themes ([rings](../frontend/e2e/specs/focus-ring.spec.ts), [contrast](../frontend/e2e/specs/contrast.spec.ts)). The Google button’s edge was too faint in the dark theme and now meets 3:1.
- Since 16 December 2026 production has the Google client, the database grants and the two settings of the [deployment guide](deployment.md#family-accounts), so the API accepts sign-ins at `oggio.ca`. A sign-up, a sign-out and a sign-in were run there that day: the new account opened setup, My Account showed the name, email and photo from Google, and the household opened again each time.
- Accounts change the [Storage decision](specs/L2.md#decisions) and amend [L1-015](specs/L1.md#l1-015-browser-household-optional-account-and-deletion) without ending anonymous households.

## My Account and the avatar

**11 of 13 implemented (85%).** Open [My Account](mocks/pages/account/default.html) to check the connected Google account or sign out. [Notifications](#email-and-notifications), [devices](#devices-and-remote-sign-out) and [your data](#data-export-and-account-deletion) are planned.

[My Account](../frontend/e2e/specs/account.spec.ts) shows the Google name, email and account creation date. If Google supplies no name, the heading uses the part of the email before “@”. **Manage on Google** opens a new tab. The [avatar](../frontend/e2e/specs/account-entry.spec.ts) and header keep the uppercase initial if a photo is missing, fails or takes more than three seconds. The photo loads without a referrer.

The [protected link](../frontend/e2e/live/family-profile.spec.ts) works even before setup is complete. Sign in and return to the name heading. A [restored tab](../frontend/e2e/specs/account-session.spec.ts) clears the old profile before checking the session again. If the session has ended, the browser goes to sign-in once. If another window signs in as a different person, the open account switches to that person. Late replies cannot bring back the earlier photo or household. Signing out opens Welcome and tells other open windows to clear the old profile. The [test plan](test-plans/my-account.md) maps these checks to the requirements.

The six journeys total **12.5 estimated days** for code, tests and browser checks.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See your account](detailed-designs/account/view-my-account/README.md) | Open **My Account** to see your Google name, email, when you joined and why Oggio has no password of its own. **Manage on Google** opens in a new tab. If the page can’t load, try again or sign out. | `L2-169`, `L2-170`, `L2-176`, `L2-177` | 100% | 3 |
| [See your Google photo](detailed-designs/account/view-my-account/README.md#description) | Find your Google photo on the avatar. If there is none or it doesn’t load within three seconds, see the first letter of your name. | `L2-181` | 100% | 1.5 |
| [Reach My Account from any screen](detailed-designs/account/navigate-to-my-account/README.md) | After setup, use the avatar at the right of the [header](mocks/pages/today/signed-in.html) at every width, after the date on Today. The four tabs stay the same. Anonymous households see no avatar. During setup signed-in visitors can still open `/account` directly. | `L2-173`, `L2-174` | 100% | 2.5 |
| [Open My Account from a link](detailed-designs/account/navigate-to-my-account/README.md#description) | Open `/account` while signed out, sign in, and land back on My Account. | `L2-175` | 100% | 1 |
| [Sign out](detailed-designs/account/sign-out/README.md) | Choose **Sign out** from the profile or error page, see **Signing out…**, and land on Welcome with “You’re signed out. Your household is saved for next time.” On success, the old session stops working at once. On failure, read “Couldn’t sign you out. Please try again.” | `L2-171`, `L2-172` | 100% | 2 |
| [Use My Account on any device](detailed-designs/account/view-my-account/README.md#requirements) | Read the page from a 320 px phone to a wide desktop, by keyboard and screen reader, and meet the speed budgets on a phone. | `L2-178`, `L2-179`, `L2-180` | 33% | 2.5 |

### What supports My Account

- [Account checks](../backend/tests/Oggio.Tests/AccountDetailsTests.cs) cover `GET /api/account`, which returns only the session owner’s name, email, picture address and creation time. Responses are never cached. The [local timing check](test-plans/my-account.md#private-account-response) measured 12.04 ms at the 95th percentile across 200 warm server reads. The [account client](../frontend/projects/api/src/lib/accounts-client.spec.ts) shares the read across ordinary navigation and skips it when the sign-in hint is absent.
- Registering an account removes pending choices for the same Google identity. The photo address lives on the account row and disappears with it. The [storage test](test-plans/my-account.md#photo-privacy-and-fallback) deletes rows in SQLite. The account deletion flow is still planned.
- My Account is measured at each breakpoint, by keyboard and for 44 px targets ([checks](../frontend/e2e/specs/account.spec.ts)).
- The design system documents the [account avatar](design-system/components/account-avatar.html), [top navigation](detailed-designs/experience/navigate-with-the-top-bar/README.md), [account header](design-system/components/account-header.html) and [settings section](design-system/components/settings-section.html), and updates the [app shell](design-system/components/app-shell.html).
- [Sign out](test-plans/my-account.md#signing-out-of-this-browser) ends this session, clears account data and leaves the household cookie and plan drafts in place. Other signed-in browsers keep working. The [live check](../frontend/e2e/live/family-sign-out.spec.ts) also covers Back after sign-out and returning to setup.
- A [profile retry](test-plans/my-account.md#loading-and-retrying-a-profile) shows placeholders only after 200 ms. If the profile cannot load, Try again and Sign out remain available.
- The API retires [push subscriptions for this session](test-plans/my-account.md#shared-device-subscriptions). Browser registration, delivery and a real two-device notification check still belong to [notifications](#email-and-notifications).

## Email and notifications

**10 of 15 implemented (67%).** [Your morning pick](mocks/README.md#your-morning-pick) lets signed-in families choose daily email, notifications on this device and a Sunday preview independently. All start off. The [preference and unsubscribe checks](test-plans/email-preferences/README.md) cover saving, confirmation and one-click cancellation for each email. Email choices stay hidden unless delivery is enabled with a configured relay, sender and usable signing key.

The six journeys total **17 estimated days** for code, tests and browser checks.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Get today’s pick by email](detailed-designs/account/schedule-the-morning-email/README.md) | Turn on **Email me today’s pick**, choose 06:30, 07:00, 07:30, 08:00 or 09:00, and receive one email at that time in your own time zone, only on a day with a pick, sent to your Google address. [SMTP delivery](test-plans/morning-email/README.md) is verified in a test inbox. A month of deployed timing is still open. | `L2-183`, `L2-184`, `L2-189` | 67% | 5 |
| [Change a setting and see it saved](detailed-designs/account/schedule-the-morning-email/README.md#description) | Flip any switch or time and read “Saved.” once the server has it. If it fails, the setting goes back and you read “Couldn’t save that. It’s back the way it was.” | `L2-182`, `L2-187`, `L2-188` | 67% | 3 |
| [Get a nudge on this device](detailed-designs/account/enable-push-notifications/README.md) | Turn on **Notifications on this device**, answer the browser’s question, and get “Today’s pick is ready” and, if it changes, “Today’s pick changed”. If the browser blocks or can’t do it, read why. [Two Chrome profiles](test-plans/push-notifications/README.md) verified independent subscriptions. The production sender is pending. | `L2-185`, `L2-191` | 50% | 3.5 |
| [Get the week on Sunday](detailed-designs/account/send-the-sunday-look-ahead/README.md) | Turn on **Sunday look-ahead** and receive [Ahead’s seven days](test-plans/sunday-email/README.md) at 18:00 local time if the week has a pick. The morning email stays independent. | `L2-186`, `L2-190` | 100% | 2 |
| [Stop an email](detailed-designs/account/schedule-the-morning-email/README.md#description) | Use **Unsubscribe** in the mail app or the link in the footer, confirm, and read “You’re unsubscribed”. An expired link sends you to sign in. | `L2-192` | 100% | 1.5 |
| [Trust the messages](detailed-designs/account/schedule-the-morning-email/README.md#requirements) | Nothing is sent until you turn it on, only to you, with no tracking, within limits that stop a flood, on a section that works from a phone to a desktop by keyboard and screen reader. | `L2-193`, `L2-194`, `L2-195`, `L2-196` | 50% | 2 |

### What supports email and notifications

- Three account preferences, read and changed through `GET` and `PATCH /api/account/preferences`; push subscriptions through `PUT` and `DELETE /api/account/push-subscription` (`L2-188`).
- The [morning queue](test-plans/morning-email/safeguards.md) keeps one entry per account, kind and local date. Workers share 100 sends per rolling minute. At peak load the queue can outlast the retry window (`L2-184`, `L2-194`, `L2-196`).
- The design system documents the [preference row](design-system/components/pref-row.html), [email preview](design-system/components/email-preview.html) and [push notification preview](design-system/components/push-notification.html).
- The mail and push providers are not chosen; the specs fix the contract (headers, VAPID, DKIM, no tracking).

## Devices and remote sign-out

**13 of 13 implemented (100%).** Review [Signed in on](mocks/README.md#signed-in-on) and [confirm remote sign-out](mocks/dialogs/account-sign-out-others/default.html). Other browsers lose account access and push notifications but keep local household access. The current session stays active.

The six journeys total **14.5 estimated days** for code, tests and browser checks.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See where you’re signed in](detailed-designs/account/list-signed-in-devices/README.md) | Open **Signed in on** and see this device first, marked **This device**, then your other devices, most recently used first. Each session lapses after 30 idle days and an account keeps ten devices. | `L2-197`, `L2-200`, `L2-201` | 100% | 3 |
| [Recognise a device](detailed-designs/account/list-signed-in-devices/README.md#description) | Read each device as a browser and system, such as “Safari on iPhone”, with a city and when it was last used: “Active now”, “25 minutes ago”, “3 days ago”. | `L2-198`, `L2-199` | 100% | 2.5 |
| [Sign out your other devices](detailed-designs/account/sign-out-other-devices/README.md) | Choose **Sign out of other devices**, read which devices will need to sign in again, and choose **Sign them out**. See **Signing out…**, then only this device and “Signed out of your other devices.” If it fails, read why and try again. | `L2-202`, `L2-203`, `L2-204` | 100% | 4 |
| [Stop a lost device](detailed-designs/account/sign-out-other-devices/README.md#description) | After you sign a device out, its next request is refused. It goes to sign-in or loses its account entry, receives no push, and keeps its household. | `L2-205` | 100% | 1.5 |
| [See the list while it loads or fails](detailed-designs/account/list-signed-in-devices/README.md#requirements) | See a skeleton row while the devices load, or “Couldn’t load your devices.” with **Try again** while the rest of My Account works. | `L2-206` | 100% | 1 |
| [Trust the devices list](detailed-designs/account/sign-out-other-devices/README.md#requirements) | Know that only your own sessions are shown or ended, that no address is kept, that the action is limited and logged without personal data, and that the section works from a phone to a desktop by keyboard and screen reader. | `L2-207`, `L2-208`, `L2-209` | 100% | 2.5 |

### What supports devices

- [Sign-in](test-plans/google-sign-in.md#verify-the-session) records a device name and, when known, the approximate city. The [device list checks](test-plans/signed-in-devices/README.md) cover offline maps, equal names, unknown cities and activity times (`L2-198`, `L2-200`).
- Two endpoints: `GET /api/account/sessions` and `POST /api/account/sessions/revoke-others`; the second ends sessions and deletes their push subscriptions in one transaction (`L2-201`, `L2-204`). A push subscription is stored with its session (`L2-188`).
- The design system documents the [device row](design-system/components/device-row.html) and reuses the [dialog](design-system/components/dialog.html) and [settings section](design-system/components/settings-section.html).

## Data export and account deletion

**9 of 14 implemented (64%).** In [Your data](mocks/README.md#your-data-and-closing-the-account), request an emailed [download link](mocks/pages/export-download/default.html) that works once within seven days for the signed-in owner. [Closing the account](mocks/dialogs/account-delete/default.html) also erases the household. Deleting only the household keeps the account.

The seven journeys total **17.5 estimated days** for code, tests and browser checks.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See your data options](detailed-designs/privacy/export-account-data/README.md) | Open **Your data** and read what the file holds, with **Download my data** apart from **Delete account** by a rule. | `L2-210` | 0% | 1 |
| [Ask for your file](detailed-designs/privacy/export-account-data/README.md#description) | Choose **Download my data**, see **Requesting…**, then “Getting your file ready. We’ll email it to you within an hour.” See a status line if you open My Account again, and a message if a file is already on its way or you have asked three times today. | `L2-211`, `L2-213`, `L2-215` | 100% | 3.5 |
| [Know what is in the file](detailed-designs/privacy/export-account-data/README.md#requirements) | Receive one JSON file with your account, household, plans, saved events, sitter dates, picks, settings and devices, and nothing secret or from another family. | `L2-212` | 100% | 2 |
| [Get the file from your email](detailed-designs/privacy/export-account-data/README.md#description) | Open the link in the email, sign in if asked, press **Download my data** and read that the link has been used. If the transfer stops before the server finishes sending, try again. An old, used or someone else’s link reads “This link has expired”. | `L2-214` | 0% | 3 |
| [Close your account](detailed-designs/privacy/delete-an-account/README.md) | Choose **Delete account**, read “Delete your Oggio account?”, choose **Delete account** and see **Deleting…**, then Welcome. If it fails, read “Nothing was deleted.” and try again safely. [Recovery checks](test-plans/account-recovery.md) keep a closed account out of a restored copy. | `L2-216`, `L2-217`, `L2-218` | 100% | 4.5 |
| [Tell the two deletions apart](detailed-designs/privacy/delete-an-account/README.md#description) | Read on My Account and on Household which one erases what: deleting the household keeps the account, closing the account removes both. | `L2-219` | 100% | 1 |
| [Trust the export and the deletion](detailed-designs/privacy/delete-an-account/README.md#requirements) | Know that only your own account is touched, that the actions are limited and logged without personal data, that backups lose the data within 35 days, that PRIVACY.md says so, and that the section works from a phone to a desktop by keyboard and screen reader. | `L2-220`, `L2-221`, `L2-222`, `L2-223` | 25% | 2.5 |

### What supports data export and deletion

- The export table holds a status, a token hash and an encrypted file. The deletion table keeps retry digests for 24 hours and internal account IDs for 35 days (`L2-213`, `L2-218`).
- Three endpoints: `POST /api/account/export`, `POST /api/account/export/download` and `DELETE /api/account` with an idempotency key. The export status rides on `GET /api/account`.
- A background job builds the file and sends the email through the planned transactional email service (`L2-193`).
- The design system documents the [data panel](design-system/components/data-panel.html) and reuses the [dialog](design-system/components/dialog.html), [toast](design-system/components/toast.html) and [settings section](design-system/components/settings-section.html).
- [PRIVACY.md](../PRIVACY.md) describes sign-in as it works today, and keeps email, notifications, the export and account deletion as planned (`L2-223`).

## Grouped onboarding

**8 of 8 implemented (100%).** The [setup path](specs/L2.md#l2-005-question-path) starts with [About you](mocks/pages/setup-about/default.html). [Grouped onboarding](mocks/README.md#grouped-onboarding) includes Partner and Children only when applicable. Faith, location, travel and weekly plans follow. The [onboarding shell](design-system/components/onboarding-shell.html) tracks five to seven groups. [Back and Continue](test-plans/household-setup.md#navigate-setup) keep their place while the answers scroll. The next heading takes focus at the top.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Start, resume or restart](detailed-designs/onboarding/save-and-restore-answers/README.md) | **Find events** and **Start over** open About you. Resume at the saved group, including from an old question link. Keep completed answers, prefill incomplete groups and restore unsent edits after reload. | `L2-001–L2-003`, `L2-005–L2-010`, `L2-230` | 100% |
| [Fill in a group](detailed-designs/onboarding/fill-in-a-grouped-form/README.md) | Save one complete group on **Continue**. A rejection opens the affected child and shows [errors beside fields](mocks/pages/setup-children/invalid.html). Correct one answer at a time and keep earlier groups. Back revisits the previous group. Changing who lives at home removes answers that no longer apply. | `L2-012`, `L2-013`, `L2-224`, `L2-225`, `L2-230` | 100% |
| [Use any screen size](detailed-designs/onboarding/fill-in-a-grouped-form/README.md#requirements) | Start at the question on a phone, with Back, the progress bar and Privacy on one row above it. Follow the [step list on larger screens](test-plans/setup-navigation/children-dark.png). At 1200 px, edit a child or weekly plan beside the list. The cards, tiles and fields [keep the design’s shape](test-plans/household-setup.md#how-the-answers-look) at every width. | `L2-226` | 100% |
| [Add a person](detailed-designs/household/record-household-members/README.md) | Enter a partner’s or child’s name, age and optional interests together. Use the age stepper and add up to ten [child cards](mocks/pages/setup-children/default.html). | `L2-014–L2-016`, `L2-227` | 100% |
| [See your reach](detailed-designs/household/configure-travel-limits/README.md) | See [how far you can go](test-plans/household-setup.md#cars-time-and-reach) by car or on foot. From 768 px the [reach figure](mocks/pages/setup-driving/default.html) shows the distance for the selected time. | `L2-022`, `L2-023`, `L2-228` | 100% |
| [Edit one group](detailed-designs/household/edit-one-group-from-household/README.md) | Open a prefilled group from People, Place and travel or Faith. Cancel without saving or [save changes](mocks/pages/household/saved.html). [Read whose answers go](mocks/pages/household-edit/removes.html) before you save a smaller household. The other answers stay [one press away](test-plans/change-an-answer.md#layout-and-shortcuts). New answers affect tomorrow’s picks. Today’s picks stay. | `L2-064`, `L2-065`, `L2-229` | 100% |
| [Use setup with a keyboard or screen reader](detailed-designs/onboarding/fill-in-a-grouped-form/README.md#requirements) | Tab through each group and [hear changes once](test-plans/announcements.md#grouped-setup), including the first saved plan. If you move to **Back** while adding a child, focus stays there. Return to earlier answers without saving. | `L2-231` | 100% |

## Inline plan editor

**4 of 4 implemented (100%).** The [plan sheet](specs/L2.md#l2-234-plan-sheet-and-removal-confirm) and [wide setup pane](design-system/components/plan-pane.html) share their fields and preserve drafts across layout changes. From 768 px [Plans](../frontend/e2e/specs/plans-week.spec.ts) also draws the week at a glance.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Glance at the week](detailed-designs/plans/list-weekly-plans/README.md) | Open [Plans](mocks/pages/plans/default.html) and choose **Add a plan**. From 768 px, see weekly plans and travel time below the list, moving beside it at 992 px. If the plans cannot load, read that they are safe and **Try again**. | `L2-027`, `L2-232` | 100% |
| [Change a plan beside the list](detailed-designs/plans/finish-setup-with-plans/README.md) | From 1200 px, [edit beside the setup list](mocks/pages/setup-plans/editing.html). Move straight to **Where** after selecting a plan and type without changing **Activity**. Resize to the sheet and back without losing the draft. Cancel a change or remove a plan immediately during setup. Finish with saved plans or skip plans entirely. | `L2-030`, `L2-233` | 100% |
| [Use the plan sheet](detailed-designs/plans/create-and-edit-weekly-plans/README.md) | On Plans, open [Add a regular plan](mocks/dialogs/plan-editor/default.html) or **Change plan** in a bottom sheet below 768 px or a centred dialog from 768 px. Answer a small centred question to return to the draft with **Keep it** or confirm removal, then choose **Undo**. | `L2-234` | 100% |
| [Fill in a plan](detailed-designs/plans/create-and-edit-weekly-plans/README.md) | Use **Activity**, **Who goes**, **Where**, **Every**, **From** and **Until** in that order. Choose the weekday from a menu in both editors. | `L2-025`, `L2-235` | 100% |

## Swipeable picks, top navigation and today's plans

**7 of 8 implemented (88%).** [Today](../frontend/projects/today/src/lib/today/today.html) uses a [swipeable strip](design-system/components/pick-swiper.html) with the same full card for the [second pick (L2-034)](specs/L2.md#l2-034-second-pick). Today also shows the date, and [Plans lists today's one-off outings](../frontend/e2e/specs/today-plans.spec.ts). Every family page moves the tabs into the header from 768 px and puts the household line and appearance switch in the footer ([checks](../frontend/e2e/specs/header-tabs.spec.ts)). The [one-off plan rules and feedback](specs/L2.md#l2-240-add-to-todays-plans-button) are proposed behaviour.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Swipe through today's picks](detailed-designs/today/swipe-through-todays-picks/README.md) | Below 576 px, swipe or tab to the [second full card](mocks/pages/today/second.html). From 576 px see both side by side. Keep the reason, verification and original listing on each card. A single pick needs no scrolling. | `L2-032`, `L2-033`, `L2-236`, `L2-237` | 50% |
| [Move between the tabs in the top bar](detailed-designs/experience/navigate-with-the-top-bar/README.md) | Keep four bottom tabs below 768 px and move them into the header from 768 px. Show the date on Today and the [signed-in avatar](mocks/pages/today/signed-in.html) at the right. Move appearance to the footer on larger screens. Admin keeps its sidebar. | `L2-075`, `L2-080`, `L2-082–L2-084`, `L2-238`, `L2-239` | 100% |
| [Add an outing to today's plans](detailed-designs/plans/add-an-outing-to-todays-plans/README.md) | Choose **Add to today’s plans** on a pick. [Undo an addition](mocks/pages/today/added.html), see [which plan clashes](mocks/pages/today/clash.html) or [retry a failure](mocks/pages/today/add-failed.html). On reload keep the planned pick and exclude overlaps, including travel and buffers, from other picks and carousels. | `L2-044`, `L2-240`, `L2-241`, `L2-243` | 100% |
| [See and remove today's plans](detailed-designs/plans/add-an-outing-to-todays-plans/README.md) | Find up to five [Today only outings](mocks/pages/plans/today-plan.html) above weekly plans. Remove immediately and undo within eight seconds. One-off plans expire at local midnight and stay out of Ahead and the weekly limit. | `L2-242` | 100% |

## Saved-event, sitter and weekend carousels

**2 of 4 implemented (50%).** The [updated Today mock](mocks/pages/today/default.html) adds two personal signals and one automatic rule to the [carousel design](#today-carousels). Each row needs at least three qualifying events.

**Household inputs.** [Save event](mocks/pages/today/saved.html) on a pick and [Record date](mocks/pages/plans/sitter-recorded.html) on Plans are optional. Both [stay private and are erased with the household](test-plans/household-setup.md#review-privacy-and-delete-everything). Matching rows now reach Today. Export and restore checks remain open. With no matching records, [omit both personal rows](mocks/pages/today/no-saved.html). The weekend rule works independently.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [See events like one you saved](detailed-designs/recommendations/fill-saved-and-sitter-carousels/README.md) | Try the five most recent saves, newest first. Use the first current listing with at least three [similar events](mocks/pages/today-carousel/saved.html) sharing an interest tag. Exclude the saved listing itself and today’s picks. | `L2-244`, `L2-247` | 100%
| [Get an evening for two](detailed-designs/recommendations/fill-saved-and-sitter-carousels/README.md) | For a household with a partner, children and a sitter date in the previous 14 days, show [Just the two of you](mocks/pages/today-carousel/two-of-you.html). Include adult events with a minimum age of at least 16 starting from 17:00. Keep travel and plan checks, skipping the child requirements. | `L2-245`, `L2-247` | 100%
| [Look at the weekend](detailed-designs/recommendations/show-the-weekend-carousel/README.md) | Browse [Saturday and Sunday](mocks/pages/today-carousel/weekend-both.html) on weekdays, Sunday only on Saturday and no row on Sunday. Check each day’s plans and show only Likely or Verified events. Exclude these from today’s count. Ahead keeps its daily forecast. | `L2-246` | 100%
| [Keep saved events and sitter dates with the household](detailed-designs/recommendations/fill-saved-and-sitter-carousels/README.md) | Keep up to 50 saves and 20 sitter dates per household, with or without an account. Remove sitter dates after 60 days. Keep both records out of Admin and logs, include them in exports and erase them with the household or account. | `L2-071`, `L2-212`, `L2-218`, `L2-247` | 75% |

In Admin, choose **Something you saved** or **A night out** for a personal carousel, or **This weekend** for an automatic one. Previews use a fictional household. Compare [Today without enough weekend events](mocks/pages/today/no-weekend.html).

## Shared requirements

**31 of 31 implemented (100%).**

The [hosted SQL Server run](test-plans/discovery.md#hosted-sql-acceptance) met all four [95th percentile targets](detailed-designs/performance/measure-api-response-times/README.md) with 200 successful warm samples each. Today took 76.5 ms, the 30-day forecast 66.5 ms, setup saves 2.3 ms and plan edits 3.0 ms (`L2-097`, [#177](https://github.com/QuinntyneBrown/oggio/issues/177)).

Every shipped screen passes the [small-screen, zoom and axe checks](test-plans/small-screens.md) in both themes (`L2-085`, `L2-086`). Each planned screen needs the same checks when it is built.

[Keep sensitive data out of logs](../backend/tests/Oggio.Tests/LoggingTests.cs) (L2-094) sends synthetic cookies, names, ages, faith, coordinates and plan text through success, validation-failure and exception paths, then verifies the captured operational records and request spans name only the operation. The mocks need no change: error copy stays anonymous. The design-system feedback and error patterns keep their anonymous messages with no diagnostic identifiers, so their components are unchanged.

[Announcements](test-plans/announcements.md) (L2-088) are checked once each for loading, errors and results in both apps. The screen reader walkthrough is ready and still needs a person to run it.

| Area | Requirements | Implemented | Partial | Gaps | Completion |
|---|---|---:|---:|---:|---:|
| Brand, themes and motion | `L2-078–L2-081` | 4/4 | 0 | 0 | 100% |
| Layout and reflow | `L2-082–L2-085` | 4/4 | 0 | 0 | 100% |
| [Accessibility](../ACCESSIBILITY.md) | `L2-086–L2-089` | 4/4 | 0 | 0 | 100% |
| [Security](../SECURITY.md) | `L2-090–L2-096` | 7/7 | 0 | 0 | 100% |
| [Performance](test-plans/discovery.md#workload-checks) | `L2-097–L2-100` | 4/4 | 0 | 0 | 100% |
| [Operations and deployment](deployment.md) | `L2-101–L2-105` | 5/5 | 0 | 0 | 100% |
| [Traceability, CI and coverage](specs/L2.md#l2-106-acceptance-test-traceability) | `L2-106–L2-108` | 3/3 | 0 | 0 | 100% |

## Shared event picker

**5 of 5 implemented (100%).**

| Journey | What editors and owners can do | Requirements | Completion |
|---|---|---|---:|
| [Choose events](detailed-designs/admin/choose-events/README.md) | Stage a row or preview Welcome and check the fictional household. | `L2-248–L2-249` | 100% |
| [Search](mocks/dialogs/admin-carousel-events/query.html) | Filter, query, save a search or ask Chrome for a proposal. Narrow to a date range or to an hour’s drive of a postal code, and sort by highest price or the most memorable occasion. | `L2-250–L2-252` | 100% |

## CLI event transfers

**12 of 12 implemented (100%).** All trace to [L1-029](specs/L1.md#l1-029-event-transfers). On 16 December a production export under an operator's Entra sign-in wrote 11,916 events. The file validated, a production dry run reported all of them unchanged, and an import without `--confirm` was refused. No confirmed production import has been run.

Operators use [`og`](detailed-designs/cli/README.md) to copy events from local SQLite to production Azure SQL, bring production events back to a workstation or reimport a file into its original environment. Choose exactly one target (`--local` or `--production`) for each database operation. Validation works offline. Pictures for events are a [separate journey](#cli-event-images). Effort is the estimated days left for one intermediate developer to implement and test each journey, 0 days in total.

| Journey | What operators can do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Install or update og](detailed-designs/cli/install-og/README.md) | Run `./install-og.ps1` on Windows or `./install-og.sh` on macOS. Rerun to update or reinstall. Check `og --version` and explore commands, examples and exit codes with `og --help` before configuring a database. | `L2-253–L2-254` | 100% | 0 |
| [Export a snapshot](detailed-designs/cli/export-events/README.md) | Run `og events export --local --output events.json` or select production. Save every stored listing by source, including expired, overlapping and unverified events. Exports omit private and operational data and leave existing files intact. | `L2-255` | 100% | 0 |
| [Write or edit a file](detailed-designs/cli/validate-event-files/README.md) | Start from the version 1 JSON example or edit an export. Preserve source identities, timestamps with offsets and verification history. Listings without verification evidence default to unverified. | `L2-256` | 100% | 0 |
| [Check the file offline](detailed-designs/cli/validate-event-files/README.md) | Run `og events validate --input events.json` and fix errors at the reported JSON paths. Import repeats the same checks across the entire file before writing. | `L2-258` | 100% | 0 |
| [Check access and source approval](detailed-designs/cli/preview-an-import/README.md) | Use Microsoft Entra read access for production exports and previews. Review excluded sources against the destination’s approved sources and former URLs. A local source needs explicit production publication approval. | `L2-261` | 100% | 0 |
| [Preview changes](detailed-designs/cli/preview-an-import/README.md) | Run `og events import --production --input events.json --dry-run` or select local. Review additions, updates, unchanged copies, older copies, conflicts and rejections by source without writing or confirming. | `L2-259–L2-260` | 100% | 0 |
| [Resolve conflicting listings](detailed-designs/cli/preview-an-import/README.md) | Compare occurrences by normalized title, start instant and venue within each source. The newest check wins. If equally recent copies disagree, reconcile the file and preview again. Any unresolved conflict blocks the whole import. | `L2-259`, `L2-262` | 100% | 0 |
| [Apply the transfer](detailed-designs/cli/import-events/README.md) | Check the target and database name. Run `og events import --local --input events.json` or use `--production --confirm` with separate write access. Import merges eligible listings and leaves events omitted from the file in place. | `L2-257`, `L2-261` | 100% | 0 |
| [Recover and retry](detailed-designs/cli/import-events/README.md) | Cancellation, storage failure or a concurrent source change before commit rolls back the transfer. If the commit outcome is unknown, follow the suggested retry command. Each retry compares again and skips unchanged records. | `L2-259`, `L2-262` | 100% | 0 |
| [Check results or automate a transfer](detailed-designs/cli/import-events/README.md) | Compare proposed and committed counts. Follow progress on standard error or capture one `--json` summary on standard output. Use exit codes to distinguish success, exclusions, invalid input or conflicts, access failures and operational failures. | `L2-260`, `L2-263` | 100% | 0 |
| [Check what families see](detailed-designs/cli/show-imported-events/README.md) | After cache expiry, check attribution, verification and duplicates in discovery. Import preserves each listing’s age. A successful full refresh replaces that source’s listings. A failed refresh keeps them until they end. | `L2-264` | 100% | 0 |

## CLI event images

**11 of 16 implemented (69%).** All trace to [L1-038](specs/L1.md#l1-038-event-images-from-the-command-line), tracked in [issue 563](https://github.com/QuinntyneBrown/oggio/issues/563). Generating a collection's hero is tracked in [issue 632](https://github.com/QuinntyneBrown/oggio/issues/632).

Operators use [`og events images`](detailed-designs/cli/attach-event-images/README.md) to give events pictures without opening Oggio Admin, one event at a time or in batches. Each picture passes the checks of Event Images and appears there with where it came from. Choose exactly one target (`--local` or `--production`), preview with `--dry-run` and confirm production changes with `--confirm`. Effort is the estimated days left for one intermediate developer to implement and test each journey.

| Journey | What operators can do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Add a picture from a file](detailed-designs/cli/attach-event-images/README.md) | Run `og events images set --event <id> --file poster.jpg --alt "…"`. The picture is checked and encoded again like an upload, becomes the cover if the event has none, or with `--cover`, and shows in Event Images. Running it again changes nothing. | `L2-345`, `L2-346`, `L2-347` | 100% | 0 |
| [Add pictures in a batch](detailed-designs/cli/attach-event-images/README.md#description) | List events and their pictures in a manifest and run `og events images apply --input images.json`. A manifest with any problem is reported by JSON path and changes nothing. | `L2-347` | 100% | 0 |
| [Take the organiser's picture](detailed-designs/cli/attach-event-images/README.md#description) | Run `og events images fetch --event <id>` or `--missing-only --limit 50`. og reads the event's own listing, keeps to robots.txt and takes the picture the organiser published, with its credit and address. Events without one are skipped with the reason. | `L2-348` | 100% | 0 |
| [Generate a picture with Nano Banana](detailed-designs/cli/attach-event-images/README.md#description) | Set `GEMINI_API_KEY`, preview with `og events images generate --missing-only --limit 20 --dry-run` to see the cost, then run it. Prompts use only public facts and ask for no people, logos or text. Pictures are labelled AI-generated in Event Images. | `L2-349` | 100% | 0 |
| [Remove a picture or recover from a clash](detailed-designs/cli/attach-event-images/README.md#description) | Run `og events images remove --event <id> --image <image id>`. The next described picture becomes the cover. If Oggio Admin saves at the same time, og merges into the newer catalogue instead of overwriting it. | `L2-350` | 100% | 0 |
| [Change pictures in production](detailed-designs/cli/attach-event-images/README.md#security) | Join `oggio_image_writer` and use your Microsoft Entra sign-in. The role reads the catalogue through one view and writes through two procedures. | `L2-351` | 100% | 0 |
| [Read and export collections](detailed-designs/cli/manage-collections/README.md#read-and-export) | Run `og collections list`, `show --collection <slug>` or `export --output collections.json`. Each collection shows its link, status, how its events are chosen, how many families can see and how many are left out for lack of a picture. No subscriber or address appears. | `L2-352`, `L2-358`, `L2-362` | 0% | 2 |
| [Update, publish and schedule collections](detailed-designs/cli/manage-collections/README.md#update) | Edit an export and run `og collections update --input collections.json --dry-run`, then `--confirm`. The editor's own rules and history apply. A stale copy is refused and never overwritten. Add `--publish` or `--schedule <time>` to make it live. | `L2-352`, `L2-359`, `L2-362` | 0% | 4 |
| [Give a collection pictures](detailed-designs/cli/manage-collections/README.md#pictures) | Set a hero from a file with `og collections hero set`, or fill in the pictures of a collection's events with `og collections images generate --collection <slug> --events --missing-only --limit 20`, or `--all`. The run reports how many events were left out before and after. | `L2-352`, `L2-361`, `L2-362` | 0% | 2 |
| [Generate a collection's hero](detailed-designs/cli/generate-collection-hero/README.md) | Set `GEMINI_API_KEY`, preview with `og collections hero generate --production --collection <slug> --dry-run` to see the prompt and the cost, then run it with `--confirm`. The hero is made from the collection's name, tagline and description, checked like an upload and saved to the draft with alt text and Keep in view. The team reviews and publishes it in Oggio Admin. | `L2-357` | 100% | 0 |
| [Create an event](detailed-designs/cli/manage-events/README.md#create) | Write one listing in the import file shape and run `og events create --local --input event.json --dry-run`, then run it again with `--confirm` in production. Add `--image-file poster.jpg --alt "…"` or `--generate-image` to give it a cover. Running it again changes nothing. If the picture fails, og keeps the event and prints the command that adds one. | `L2-370` | 100% | 0 |
| [Remove an event](detailed-designs/cli/manage-events/README.md#remove) | Run `og events remove --event <id> --dry-run` to see the collections that list it, then `--confirm`. The event leaves Find events, Today, collections and Oggio Admin. An event that only a source publishes is refused, because the source would add it back. | `L2-371` | 100% | 0 |
| [Add or remove events in a collection](detailed-designs/cli/manage-collections/README.md#membership) | Run `og collections events add --collection <slug> --event <id>,<id>` or `remove`. The editor's rules and history apply, rule-based and scheduled collections are refused, and families see the change once the collection is published. | `L2-372` | 100% | 0 |

## Admin event imports

**2 of 12 implemented (17%).** These [planned requirements](specs/L2.md#l2-265-enter-through-sources) describe the browser workflow in Sources. The offline mocks use sample data.

Admins can now open **Import events** from Sources, read the file format, download the template and choose a destination. Editors can choose drafts only. They can choose or drop files of any kind, watch them upload, cancel, retry after a dropped connection and see how many events each holds. Nothing is rejected. No events are written. The row preview, confirmation, history and sample file are not built yet.

The design system documents the [file upload](design-system/components/file-upload.html), [import progress](design-system/components/import-progress.html), [import stats](design-system/components/import-stats.html), [import table](design-system/components/import-table.html), [import checks](design-system/components/import-checks.html) and the [importing pattern](design-system/patterns/imports.html), including its file format help.
It also documents the Admin [logo](design-system/components/admin-logo.html), [account menu](design-system/components/account-menu.html), [status flag](design-system/components/status-flag.html) and [back link](design-system/components/back-link-admin.html).
For Sources it documents the [source list](design-system/components/source-list.html), [source attention](design-system/components/source-attention.html), [activity chart](design-system/components/activity-chart.html) and [source wizard](design-system/components/source-wizard.html).
For event images it documents the [image gallery](design-system/components/image-gallery.html) and [image details](design-system/components/image-details.html).
For the home page it documents the [home preview](design-system/components/home-preview.html), [event chooser](design-system/components/event-chooser.html) and [publish bar](design-system/components/publish-bar.html).
For admins it documents the [member row](design-system/components/member-row.html) and [role choice](design-system/components/role-choice.html).
For Admin scores it documents the [score panel](design-system/components/score-panel.html), [score factors](design-system/components/score-factors.html) and [score swing notice](design-system/components/score-swing.html).
The [form layout](design-system/components/form-layout.html), [slider](design-system/components/slider.html), [row link](design-system/components/row-link.html), [welcome screen](design-system/components/welcome-screen.html) and [layout](design-system/foundations/layout.html) pages now show the remaining shared styles.

| Journey | Expected result | Requirements | Implemented |
|---|---|---|---:|
| [Upload a file](mocks/pages/admin-import/default.html) | Choose a destination, download the template, select or drop a file and monitor or cancel the upload. | `L2-265–L2-268`, `L2-276` | 40% |
| [Review rows](mocks/pages/admin-import/preview.html) | Inspect notes, possible duplicates and updates before confirming. | `L2-269–L2-271` | 0% |
| [Review notes](mocks/pages/admin-import/success.html) | Reconcile the totals and download the rows that need attention. | `L2-272` | 0% |
| [Find an earlier upload](mocks/pages/admin-import/selected.html) | Search and page through history, retry an interrupted upload or undo a specific import. | `L2-273–L2-275` | 0% |

## Canadian films

**5 of 5 implemented (100%).** [Detailed design](detailed-designs/discovery/recommend-theatrical-openings/README.md) · [Film row](design-system/patterns/browsing.html) · [Operator guide](admin-sources.md#canadian-films)

| Journey | Expected result | Requirements | Implemented |
|---|---|---|---:|
| [Connect a source](mocks/pages/admin-film-feed/no-key.html) | The owner connects TMDB from Sources or Add source, reviews the next 30 days, chooses a certificate and saves the release window. | `L2-277`, `L2-280` | 100% |
| [Find a film](mocks/pages/today/films.html) | Luca chooses Films. Before TMDB connects, Oggio selections link to Alberta ratings. A PG opening appears even without a nearby listing. A 14A film stays hidden while either child is under 14. | `L2-278` | 100% |
| [Choose a cinema](mocks/pages/film/default.html) | The family reads the running time and rating, then checks a cinema or follows an optional external search. Returning to Today leaves plans unchanged. | `L2-279` | 100% |
| [See what’s coming](mocks/pages/films/default.html) | In December, Luca opens “See what’s coming to theatres” from Today and finds next summer’s films by month. Films without a Canadian rating say “Not yet rated”. | `L2-317` | 100% |

## Personalisation

**12 of 12 implemented (100%).** [Detailed design](detailed-designs/recommendations/personalise-suggestions/README.md) · [Level picker](design-system/components/level-picker.html) · [Not interested](design-system/components/not-interested.html) · [Checks](../frontend/e2e/specs/personalisation.spec.ts)

A household opens Personalisation from Household or My Account. The preview updates after each save and explains exclusions. The family can hide a suggestion in the preview, on Today or Ahead, in a carousel or on a film’s page. Signed-in families can also hide the event they opened and any nearby suggestions. The home page’s featured pick stays the same for every family.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Choose what you’re into](mocks/pages/personalisation/default.html) | Open Personalisation from Household. Love, Like or Never each activity, or switch to [only the activities you choose](mocks/pages/personalisation/films-only.html) and see nothing but films. The preview lists today’s suggestions and groups exclusions by reason. Each change saves at once, and a [failed save](mocks/pages/personalisation/failed.html) can be tried again. | `L2-305`, `L2-306`, `L2-316` | 100% |
| [Set your limits](mocks/pages/personalisation/default.html) | Set how far you’ll travel (shared with Household), a price per child, times of day and indoors or out, and how adventurous suggestions should be. | `L2-307`, `L2-308` | 100% |
| [See only what fits](mocks/pages/today/default.html) | Today’s picks, every carousel, Ahead and the morning email leave out what you excluded and lead with what you love. When that leaves nothing, Today [says so](mocks/pages/today/personalised.html) and links to Personalisation. The [featured pick](mocks/pages/welcome/default.html) is unchanged. | `L2-309`, `L2-310` | 100% |
| [Say "Not interested"](mocks/dialogs/not-interested/default.html) | Press ⋯ on a card, or Not interested on a pick, choose why, and hide it. The reason teaches Oggio: no more of an activity, a shorter trip, a lower price or a muted organiser. [Undo](mocks/notifications/not-interested-toast/success.html) from the toast. Hide a film, or every film, from [its page](mocks/pages/film/default.html). | `L2-311`, `L2-312` | 100% |
| [Bring something back](mocks/pages/personalisation/default.html) | See everything hidden and every muted organiser, bring one back, or [start again](mocks/pages/personalisation/reset.html). Personalisation is in the data export and goes with the household. | `L2-313`, `L2-314`, `L2-315` | 100% |

## Collections

**17 of 20 implemented (85%).** The Oggio team gathers events into themed collections, such as “Summer by the Water”. Each has a page at its own link that anyone can open and share, an email list that anyone can join, and it can fill carousels on Today. [Detailed designs](detailed-designs/README.md#feature-directory) · [#555](https://github.com/QuinntyneBrown/oggio/issues/555)

### For families and visitors

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Open a collection](mocks/pages/collection/default.html) | Open oggio.ca/c/summer-by-the-water from a link, a search or an email, with no account and no household. See the hero, why the team made it, its carousels and its pick. A family that uses Oggio gets [**Today**](mocks/pages/collection/member.html) to go back. The page loads quickly on a phone and works by keyboard and screen reader. | `L2-332`, `L2-342`, `L2-343` | 67% |
| [Browse every collection](mocks/pages/collections-page/default.html) | Open oggio.ca/collections with no account, see the collection the team features and the rest as cards with their events and places to eat, and open one. Staff choose which one leads and the order. [Loading](mocks/pages/collections-page/loading.html), [empty](mocks/pages/collections-page/empty.html) and [error](mocks/pages/collections-page/error.html) states are covered. | `L2-384` | 100% |
| [Follow any link](mocks/pages/collection/unavailable.html) | An old link still opens the page after the team changes it. A collection that isn’t published says so and points to what’s on near you. | `L2-333` | 100% |
| [Share it](mocks/dialogs/collection-share/default.html) | Copy the link, or send it by WhatsApp or email. Messaging apps show the hero and the name. | `L2-334` | 100% |
| [Sign up for updates](mocks/pages/collection/signup-sent.html) | Leave your email in the signup box and [confirm](mocks/pages/collection-confirm/default.html) from your inbox. Nothing else arrives until you do. Oggio keeps only what it needs to send what you asked for. | `L2-335`, `L2-340` | 50% |
| [Get the update email](mocks/notifications/collection-email/default.html) | Hear from a collection only when new events join, at the time the team chose. See up to six of them, each linking to its page. | `L2-336`, `L2-337` | 100% |
| [Stop the emails](mocks/pages/unsubscribe/collection.html) | Stop one collection, or every Oggio email, in one click and without an account. | `L2-338` | 0% |

### In Oggio Admin

| Journey | What the team will be able to do | Requirements | Completion |
|---|---|---|---:|
| [Find and start collections](mocks/pages/admin-collections/default.html) | Open **Collections** after Carousels, or from [**More**](mocks/pages/admin-collections/more.html) on a phone. Filter by status, search by name, copy a link and start a new collection from its name. | `L2-325` | 100% |
| [Build the page](mocks/pages/admin-collection/default.html) | Write the name, tagline, introduction and link. Choose a [hero image](mocks/dialogs/admin-collection-hero/default.html) with alt text. Arrange carousels, text, a featured pick and a signup box, and watch the page follow as you type. | `L2-326`, `L2-327`, `L2-329` | 100% |
| [Choose the events](mocks/pages/admin-collection/events.html) | Write a rule in the event picker’s language so new events join by themselves, or [hand-pick](mocks/pages/admin-collection/hand-picked.html) up to 100 in order. | `L2-328` | 100% |
| [Publish it](mocks/dialogs/admin-publish-collection/default.html) | Save a draft, publish now or [at a time](mocks/dialogs/admin-publish-collection/schedule.html), unpublish or delete. Every change is in the history, and a second admin’s save never overwrites the first. | `L2-330`, `L2-341` | 100% |
| [Fill a Today carousel](mocks/pages/admin-carousel/collections.html) | Choose up to five collections, mix them or show one after another, and see the order a sample family would get. | `L2-331` | 100% |
| [Run the email list](mocks/pages/admin-collection/email.html) | Turn signups on or off, choose how often updates go, write the next headline and send yourself a test. See counts only, never an address. | `L2-339` | 100% |

### What supports the collection journeys

- Collections are built in thin slices behind `Collections:Enabled`, in the order the [Manage collections](detailed-designs/collections/manage-collections/README.md) design gives.
- The design system documents 14 components for them, from the [collection editor](design-system/components/collection-editor.html) and [collection source](design-system/components/source-panel.html) in Oggio Admin to the [collection page](design-system/components/collection-page.html), [signup box](design-system/components/signup-box.html) and [collection email](design-system/components/collection-email.html). Share reuses the event page’s [share sheet](design-system/components/share-sheet.html).
- Every card on the page opens [the event’s own page](#event-pages), with the organiser’s listing beside it.
- Emails need the same mail provider, sender and postal address as [sharing](#share-an-event). Ending subscriptions after a bounce or complaint waits for the provider hook that [`L2-194`](specs/L2.md#l2-194-sending-safeguards) also needs.

## Restaurants

**16 of 16 implemented (100%).** Restaurants are a place to eat that Oggio always has to recommend. A restaurant has no date: it is open on a weekly pattern and shows whenever it is published. [Detailed designs](detailed-designs/README.md#feature-directory) · [#670](https://github.com/QuinntyneBrown/oggio/issues/670)

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| Keep restaurants | The Oggio team creates, edits, publishes, unpublishes, closes and removes a restaurant with its hours, family details, dietary options and photos. Only editors and owners can write. | `L2-373`, `L2-374` | 0% |
| Find somewhere to eat | A family sees published restaurants for their area, filters them by cuisine, price range and open now, and opens one at its own link. A closed or unpublished one never shows, and an old link still works after a rename. | `L2-375`, `L2-376` | 0% |
| See what it looks like | A restaurant’s cover photo and gallery show with alt text, generated pictures are labelled Illustration, and a restaurant with no photo still looks complete. | `L2-377` | 0% |
| Read restaurants from the command line | An operator lists restaurants by area, cuisine and status and shows one with its hours and photos, in the local or the production database, with `og restaurants list` and `show`. | `L2-378` | 0% |
| Change a restaurant from the command line | An operator publishes, unpublishes, closes or removes a restaurant with `og restaurants`, previews it first and, in production, confirms it and needs the writer role. | `L2-379` | 0% |
| Create a restaurant from the command line | An operator writes a restaurant in a JSON file and creates it as a draft, or published, with `og restaurants create`, previews it first, and can run it again safely. | `L2-380` | 0% |
| Edit restaurants in bulk from the command line | An operator exports every restaurant, edits the file and saves it back with `og restaurants update`, previews it first, and is refused if anyone changed a restaurant after the export. | `L2-381` | 0% |
| Add photos from the command line | An operator adds a photo from a file with its alt text, chooses the cover, lists a restaurant's photos and removes one with `og restaurants images`. Generating photos is still to come. | `L2-382` | 0% |
| Put restaurants in a collection | An editor adds restaurants to a collection, puts them in order and removes them. Families see the published ones beside the events. A closed or removed restaurant disappears from the page and the editor is told. | `L2-383` | 0% |
| [Find somewhere to eat](mocks/pages/restaurants/default.html) | A family opens oggio.ca/restaurants with no account, narrows by cuisine, price, family details and open now, and opens a place. The [restaurant page](mocks/pages/restaurant/default.html) shows its hours, address and what it offers for children. | `L2-385`, `L2-386` | 100% |
| [Manage restaurants](mocks/pages/admin-restaurants/default.html) | An editor finds a restaurant, publishes, unpublishes, closes or removes it, and [adds or edits](mocks/pages/admin-add-restaurant/default.html) one with hours, family details and photos, seeing what families will see. | `L2-387`, `L2-388` | 100% |
| Always find somewhere to eat | A family opening Today or an event sees a small row of places to eat for their area, open ones first and different from day to day, even on a day with few events. Staff turn it on and choose how many. | `L2-389` | 0% |

## Tags

**13 of 13 implemented (100%).** Staff label events, restaurants and films in their own words and find things by those labels. Tags are for the team only and never show to families. [Detailed designs](detailed-designs/README.md#feature-directory) · [#724](https://github.com/QuinntyneBrown/oggio/issues/724) · [#756](https://github.com/QuinntyneBrown/oggio/issues/756) · [#768](https://github.com/QuinntyneBrown/oggio/issues/768) · [#772](https://github.com/QuinntyneBrown/oggio/issues/772)

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| Tag an event, a restaurant or a film | An editor types a tag such as “Date Night” on an item, picks from tags already in use so one tag is not spelled several ways, and removes one. The tags stay when the source is read again. Families never see them. | `L2-391`, `L2-392`, `L2-393` | 100% |
| Filter a list by tags | An editor narrows Events, Restaurants or the films to the rows that carry all of the chosen tags, or any of them, leaves some tags out, and shares the address of what they see. | `L2-394` | 100% |
| Find everything with a tag | An editor opens Tags, picks “Date Night” and “18+”, and gets the events, restaurants and films that carry both in one list, each opening its own page. | `L2-395` | 100% |
| Select by tag in a query | An editor writes `tag = "Date Night" AND NOT tag = "Fitness"` in the event picker, in the Events query or as the rule of a collection, and the browser and the server choose the same events. | `L2-396` | 100% |
| Tag from the command line | An operator lists, adds and removes tags with `og tags`, previews a change first, and finds the tags in exported files. | `L2-397` | 100% |
| Keep tags tidy | An editor opens Manage tags, sees how many events, restaurants and films carry each tag, renames “Date night” to “Date Night”, merges a duplicate into it and deletes a tag nobody needs. | `L2-398`, `L2-399` | 100% |
| See tags by colour | An editor gives “18+” the Rose colour and a line on what it means, and sees it in Rose on every list and field in Admin. | `L2-400` | 100% |
| Rename and delete tags from the command line | An operator renames or deletes a tag everywhere with `og tags rename` and `og tags delete`, previewing first. | `L2-401` | 100% |
| Tag events from the list | An editor goes down the Events list, presses “Add tags” on a row, picks “Family day out” or types a new tag, and moves on to the next row without losing the search or the place. | `L2-406` | 100% |
| Tag events by swiping | An editor opens Swipe, picks “Date Night” and “Rainy day”, swipes right on each event that suits both and left on the rest, and undoes a slip with `U`. Each right swipe saves the tags and shows the next event. | `L2-408` | 0% |
