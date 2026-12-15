# Oggio User Journeys

**15 December 2026 · 31% of requirements implemented.** The [L2 register](specs/L2.md) marks 77 of 247 requirements implemented, 37 partial and 133 gaps (one of them superseded and one removed by the Today design). The total rose by 15 when the [Oggio score](specs/L2.md#l2-120-score-scale-verdicts-and-mark) was planned, by 17 when the [Today carousels](#today-carousels) were planned by 17 when the [family accounts](#family-accounts-with-google) were planned, by 13 when [My Account](#my-account-and-the-avatar) was planned by 15 when the [morning pick](#email-and-notifications) was planned by 13 when [devices](#devices-and-remote-sign-out) were planned by 14 when [data export and account deletion](#data-export-and-account-deletion) were planned by 8 when [grouped onboarding](#grouped-onboarding) was planned by 4 when the [inline plan editor](#inline-plan-editor) was planned by 8 when the [swipeable picks, top navigation and today's plans](#swipeable-picks-top-navigation-and-todays-plans) were planned and by 4 when the [saved-event, sitter and weekend carousels](#saved-event-sitter-and-weekend-carousels) were planned. Without those eleven, 77 of 119 are implemented (65%). The new saved events and sitter dates reopened one requirement that was complete: [Delete everything](specs/L2.md#l2-071-delete-everything) (`L2-071`) is now partial, because the household must also erase them and nothing stores them yet; its confirmation text is unchanged because no screen lists them. The inline plan editor also reopened two requirements that were complete: the [plan fields](specs/L2.md#l2-025-plan-fields-and-validation) (`L2-025`) and the [Plans tab list](specs/L2.md#l2-027-plans-tab-list) (`L2-027`) are now partial, because the design renames Activity, replaces the seven-button day picker with a select, and gives the tab a new heading, subline, Add button and week at a glance that the Angular code does not have. Grouped onboarding also reopened 19 requirements that were complete under the one-question-per-screen design: 18 are now partial and the question path (`L2-005`) is a gap, because the Angular wizard still asks one question per screen. The Today design's swipeable picks, top navigation and "Add to today's plans" reverse the earlier decision not to adopt them and reopened 10 requirements that were complete: the [heading](specs/L2.md#l2-032-today-heading-and-pick-count) (`L2-032`), the [pick card](specs/L2.md#l2-033-lead-pick-card) (`L2-033`), the [exclusion rules](specs/L2.md#l2-044-exclusion-rules) (`L2-044`), the [tabs](specs/L2.md#l2-075-tabs) (`L2-075`), the [dark theme](specs/L2.md#l2-080-dark-theme) switch place (`L2-080`) and the XS, MD and LG layouts (`L2-082` to `L2-084`) are now partial, and the [second pick](specs/L2.md#l2-034-second-pick) (`L2-034`) and the [Coming up panel](specs/L2.md#l2-036-coming-up-panel) (`L2-036`) are counted as gaps because the design drops the compact card and the panel. The Angular app still has the lead pick, the side column and the sidebar. Each requirement counts once, even when several journeys use it. Only fully implemented requirements count towards the percentage.

| Area | Requirements | Implemented | Partial | Gaps |
|---|---|---:|---:|---:|
| [Family journeys](#family-journeys) and [discovery](#welcome-and-event-discovery) | `L2-001–L2-077`, `L2-109–L2-112` | 53/81 | 25 | 3 |
| [Oggio Admin](#oggio-admin) | `L2-113–L2-119` | 6/7 | 1 | 0 |
| [Shared requirements](#shared-requirements) | `L2-078–L2-108` | 18/31 | 10 | 3 |
| [Oggio score](specs/L2.md#l2-120-score-scale-verdicts-and-mark), planned | `L2-120–L2-134` | 0/15 | 0 | 15 |
| [Today carousels](#today-carousels), planned | `L2-135–L2-151` | 0/17 | 0 | 17 |
| [Family accounts with Google](#family-accounts-with-google), planned | `L2-152–L2-168` | 0/17 | 0 | 17 |
| [My Account and the avatar](#my-account-and-the-avatar), planned | `L2-169–L2-181` | 0/13 | 0 | 13 |
| [Email and notifications](#email-and-notifications), planned | `L2-182–L2-196` | 0/15 | 0 | 15 |
| [Devices and remote sign-out](#devices-and-remote-sign-out), planned | `L2-197–L2-209` | 0/13 | 0 | 13 |
| [Data export and account deletion](#data-export-and-account-deletion), planned | `L2-210–L2-223` | 0/14 | 0 | 14 |
| [Grouped onboarding](#grouped-onboarding), planned | `L2-224–L2-231` | 0/8 | 0 | 8 |
| [Inline plan editor](#inline-plan-editor), planned | `L2-232–L2-235` | 0/4 | 1 | 3 |
| [Swipeable picks, top navigation and today's plans](#swipeable-picks-top-navigation-and-todays-plans), planned | `L2-236–L2-243` | 0/8 | 0 | 8 |
| [Saved-event, sitter and weekend carousels](#saved-event-sitter-and-weekend-carousels), planned | `L2-244–L2-247` | 0/4 | 0 | 4 |

Apart from the score, the carousels, the accounts, My Account, the morning pick, devices, data export and deletion, grouped onboarding, the inline plan editor, the swipeable picks and top navigation and the saved, sitter and weekend carousels, the three gaps recorded in L2 are [rate limiting](specs/L2.md#l2-092-rate-limiting), [web vitals](specs/L2.md#l2-099-web-vitals) and [acceptance test traceability](specs/L2.md#l2-106-acceptance-test-traceability). [Admin navigation](specs/L2.md#l2-114-admin-navigation-and-appearance) became partial when it gained the Carousels destination.

## Welcome and event discovery

Welcome shows the same editorial pick to every visitor. **Find events** starts household setup. **Browse public events** opens public calendars without creating a household. After setup, **Today** and **Ahead** use the family's answers and plans.

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [See the featured event](test-plans/household-setup.md#start-leave-and-resume) | Check the photo, date, time, venue and price. If the published pick is unavailable, Welcome shows Charlie Brown Christmas. | `L2-001`, `L2-072`, `L2-117` | 67% |
| [Browse public events](test-plans/discovery.md#public-calendars-and-saved-files) | Open `/explore`, choose an area and check one or all calendars. Public listings show their sources and skip household checks. | `L2-061`, `L2-072`, `L2-076`, `L2-102` | 100% |
| [Check more calendars](discovery.md#choosing-a-calendar) | Switch from Ahead to public listings, stop a check early or request the next Togather page. Return to **My schedule** for household matches. | `L2-061`, `L2-072` | 100% |
| [Open saved event files](discovery.md#saved-files) | Search a saved calendar, event page or JSON file on this device without uploading it. | `L2-072` | 100% |
| [Preview the next four days](../frontend/e2e/specs/today.spec.ts) | On tablets and larger screens, check **Coming up** on Today and open the whole week in Ahead. The Today design removes the panel, so this is a gap; Ahead holds the week. | `L2-036` | 0% |
| [Find outings that fit](test-plans/discovery.md#full-app) | Open a date or browse all eligible sessions over 7 or 30 days, including outings below the recommendation threshold. | `L2-040–L2-042`, `L2-044`, `L2-045` | 80% |
| [Filter and plan locally](discovery.md#on-device-search) | Search by date, time, topic or cost. Limit household travel or choose **One per day** for a varied plan. | `L2-041`, `L2-072`, `L2-110` | 100% |
| [Sort by price](specs/L2.md#l2-110-order-outings-by-price) | Compare prices in either direction. Listings with an unknown price stay separate from free events. | `L2-110` | 100% |
| [Sort by occasion](specs/L2.md#l2-111-order-outings-from-memorable-to-casual) | Choose **Memorable** for rarer occasions or **Casual** for everyday activities. | `L2-111` | 100% |
| [Reach every match](specs/L2.md#l2-112-scroll-through-every-outing) | Scroll or tab through the entire list in order without losing focus or loading another page. | `L2-112` | 100% |
| [Ask on-device AI](test-plans/discovery.md#on-device-model) | Refine a search with an installed model. Results come from loaded listings, and ordinary search works without a model. | `L2-072` | 100% |

The [discovery checks](test-plans/discovery.md) use simulated models. Search quality on a particular device still needs a run with its installed model.

## Oggio Admin

Editors and owners manage events and photos. Only owners manage access. The [admin walkthrough](admin.md), [offline mocks](mocks/README.md#oggio-admin) and [browser checks](test-plans/admin.md#automated-browser-coverage) cover the workflow from sign-in to the public Welcome screen.

**22 of 23 journey criteria met (96%).** This review counts the numbered criteria in L2-113 through L2-118. The open criterion is the Carousels link in the navigation, which arrives with the [carousel journeys](#in-oggio-admin). A criterion stays open if a required field disappears on a smaller screen.

| Journey | What you can do | Requirement | Criteria met | Completion |
|---|---|---|---:|---:|
| [Sign in and sign out](admin.md#access) | Use an invited Google account, switch accounts after denial and sign in again after a session expires. | [L2-113](specs/L2.md#l2-113-admin-sign-in-and-sessions) | 4/4 | 100% |
| [Navigate Admin](../frontend/e2e/specs/admin-access.spec.ts) | Move between Events, Home page and Admins, open a direct link and choose Light, Dark or Auto. The Carousels destination is planned. | [L2-114](specs/L2.md#l2-114-admin-navigation-and-appearance) | 2/3 | 67% |
| [Find an event](../frontend/e2e/specs/admin-events.spec.ts) | Search titles, venues and organisers. Filter drafts or events needing image work, then open the gallery. | [L2-115](specs/L2.md#l2-115-admin-event-list) | 3/3 | 100% |
| [Manage event images](admin.md#updating-the-family-landing-page) | Upload photos, retry only the failed files, describe a cover, check both crops and undo a deletion within one minute. | [L2-116](specs/L2.md#l2-116-event-images) | 5/5 | 100% |
| [Publish the Welcome pick](../frontend/e2e/live/admin.spec.ts) | Preview an eligible event on desktop and phone. Discard it or confirm **Put it live**, then check Welcome. | [L2-117](specs/L2.md#l2-117-publishing-the-home-page-pick) | 4/4 | 100% |
| [Manage admin access](../frontend/e2e/specs/admin-accounts.spec.ts) | Review members. Owners can invite editors or owners, share a link, resend or cancel invitations and revoke access. | [L2-118](specs/L2.md#l2-118-admin-directory) | 4/4 | 100% |

The [Events](../frontend/e2e/specs/admin-events.spec.ts) and [Admins](../frontend/e2e/specs/admin-accounts.spec.ts) checks confirm that publication status and the last sign-in or invitation time stay visible from 320 px, including both sides of each layout change.

[L2-119](specs/L2.md#l2-119-separate-admin-application-and-host) covers the separate admin build, host and CI checks. The [local API tests](test-plans/admin.md#automated-browser-coverage) simulate Google sign-in and disable email. Verify DNS, HTTPS and Google OAuth separately during [production setup](deployment.md#admin-site).

## Family journeys

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [Open a saved link](../frontend/e2e/specs/navigation.spec.ts) | Resume the next question if setup is incomplete. Once ready, move between Today, Ahead, Plans and Household. | `L2-011`, `L2-075`, `L2-076` | 67% |
| [Choose an appearance](test-plans/appearance.md) | Choose Light or Dark on this device or follow its settings with Auto. Deleting the household restores Auto. | `L2-109` | 100% |

The following 29 journeys follow the [video series](videos/README.md) in order. Effort is the original estimate in days, including completed work. Newer journeys have no recorded estimates. Completion is the share of a journey’s requirements that are fully implemented, so the 13 setup journeys that touch a [grouped onboarding](#grouped-onboarding) requirement dropped from 100% when that design replaced the one-question screens. The [videos](videos/README.md) and [test plans](test-plans/household-setup.md) still show the shipped flow.

<!-- The video catalogue reads the plain L2 cells below in episode order. Keep its titles and requirement sets paired with the existing films. -->

| Journey | Description | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See today's picks](test-plans/see-todays-picks.md) | Find one or two verified outings that suit your family today, in a lead card and a second pick today, as swipeable cards in the design. | L2-032–L2-034, L2-037, L2-044, L2-045, L2-047, L2-050, L2-051 | 56% | 12 |
| [Picks adjust](test-plans/picks-adjust.md) | Get outings that leave time for weekly plans, round-trip travel and a buffer around each plan. | L2-044, L2-049 | 50% | 3 |
| [Go to the event](test-plans/go-to-the-event.md) | Open the original listing to confirm details before leaving. | L2-039, L2-061 | 100% | 0.5 |
| [See why it fits](test-plans/see-why-it-fits.md) | See who each outing suits, how long the trip takes and which plan it follows. | L2-048 | 100% | 1.5 |
| [Nothing today](test-plans/nothing-today.md) | Know when nothing nearby fits, with the real number checked and tomorrow's pick. | L2-035 | 100% | 1.5 |
| [Week ahead](test-plans/week-ahead.md) | Plan the next seven days with a confidence meter and plan tags. | L2-040, L2-041, L2-043 | 100% | 3 |
| [Change an answer](test-plans/change-an-answer.md) | Review every answer on the Household screen and change any of them. | L2-064, L2-065 | 0% | 3 |
| [Add children](test-plans/household-setup.md#about-you-partner-and-children) | Enter each child’s first name, age and interests, one question at a time today, for up to 10 children. Grouped onboarding puts all the children on one screen. | L2-014–L2-016 | 0% | 2.5 |
| [Location](test-plans/household-setup.md#faith-location-and-travel) | Enter a city or postal code, or share approximate location, and see where Oggio found you. | L2-019–L2-021 | 100% | 3 |
| [Leave and resume](test-plans/household-setup.md#start-leave-and-resume) | Return to a welcome-back screen and carry on from the saved question today, or the saved group once onboarding is grouped. | L2-002, L2-006, L2-008 | 0% | 2.5 |
| [Regular plans](test-plans/weekly-plans.md) | Add weekly plans during setup or finish without any. | L2-030 | 0% | 1 |
| [Travel limit](test-plans/household-setup.md#faith-location-and-travel) | Set car availability and the furthest you’ll travel, from 5 to 60 minutes. | L2-022–L2-024 | 33% | 2 |
| [Add a plan](test-plans/weekly-plans.md) | Add a weekly plan after setup, including who goes and where. | L2-025–L2-027, L2-029, L2-031 | 60% | 2.5 |
| [Check confidence](test-plans/check-confidence.md) | See which days are verified, likely or an early look, and why. | L2-043, L2-050, L2-053 | 100% | 1.5 |
| [Change a plan](test-plans/weekly-plans.md) | Update a weekly plan’s details and see picks follow. | L2-025, L2-026, L2-029 | 67% | 1 |
| [Delete everything](test-plans/household-setup.md#review-privacy-and-delete-everything) | Confirm, then erase your household’s answers, location, plans and drafts. | L2-004, L2-070, L2-071 | 100% | 2 |
| [Add a partner](test-plans/household-setup.md#about-you-partner-and-children) | Enter your partner’s first name, age and interests, one question at a time today. Grouped onboarding puts them on one screen. | L2-005, L2-012, L2-014, L2-015 | 0% | 1 |
| [Remove a plan](test-plans/weekly-plans.md) | Confirm removing a weekly plan, with Undo. | L2-028 | 100% | 1.5 |
| [Month ahead](test-plans/month-ahead.md) | Preview thirty days on a calendar and open any day. | L2-042 | 100% | 2 |
| [Go back](test-plans/household-setup.md#start-leave-and-resume) | Revisit an earlier question (a group, once onboarding is grouped) and change your answer. | L2-007, L2-009 | 0% | 1.5 |
| [Start](test-plans/household-setup.md#start-leave-and-resume) | Choose Find events on Welcome to start household setup without an account. | L2-001 | 0% | 2.5 |
| [Start over](test-plans/household-setup.md#start-leave-and-resume) | Discard an unfinished setup and begin again. | L2-003 | 0% | 0.5 |
| [Keep a draft](test-plans/household-setup.md#start-leave-and-resume) | Reload the current question (a group, once onboarding is grouped) without losing an unfinished answer. | L2-008 | 0% | 0.5 |
| [Finish](test-plans/weekly-plans.md) | Complete setup and land on Today with a welcome message. | L2-030, L2-038 | 50% | 1 |
| [Try again](test-plans/household-setup.md#start-leave-and-resume) | Retry a failed request without starting over. | L2-010, L2-037, L2-077 | 67% | 1 |
| [Review privacy](test-plans/household-setup.md#review-privacy-and-delete-everything) | Check what Oggio stores and who can see it. | L2-066, L2-072 | 100% | 0.5 |
| [About you](test-plans/household-setup.md#about-you-partner-and-children) | Enter your first name and who’s at home, on two screens today and one once onboarding is grouped. | L2-012, L2-013 | 0% | 1 |
| [Faith](test-plans/household-setup.md#faith-location-and-travel) | Choose a faith from a list or skip it, and get picks that respect it. | L2-017, L2-018, L2-046 | 100% | 2 |
| [Rephrase on this device](test-plans/rephrase-on-this-device.md) | Request different wording without sending family details off your device. | L2-073, L2-074 | 100% | 1.5 |

### What supports the family journeys

- [Calendar discovery](sources.md#refresh-rules) uses approved feeds, checks freshness, merges duplicates and tags interests. Only tests can inject fictional listings (`L2-052`, `L2-054–L2-060`).
- [Listing details](sources.md) identify the source and show an unknown end time as “end unlisted”. Oggio reserves the rest of that day when planning (`L2-061–L2-063`).
- [Household access](../backend/tests/Oggio.Tests/HouseholdTests.cs) uses a browser cookie. A conflicting save from a second tab preserves the first change (`L2-067–L2-069`).

## Today carousels

**Planned · 0 of 17 requirements implemented.** Under today’s picks, a family browses everything else that is on today in carousels that the Oggio team manages. Every event in a carousel passes the same checks as a pick, and today’s picks are not repeated. The [requirements](specs/L2.md#l2-135-carousels-on-today) (`L2-135–L2-151`), the [mocks](mocks/index.html), the [design system](design-system/README.md#components) and eight [detailed designs](detailed-designs/README.md#feature-directory) are ready. No code is written yet.

Each journey links its detailed design. Effort is an estimate in days from the designs, for design-complete work: code, tests and browser checks. The ten journeys total 39.5 days.

### On Today

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Browse everything else on today](detailed-designs/today/browse-todays-carousels/README.md) | Scroll past the picks to “Everything else on today”. See how many more events are within your travel limit, in carousels such as “This afternoon” and “Free today”. The picks stay usable while the carousels load, and a failure offers **Try again** without losing the picks. | `L2-135`, `L2-139`, `L2-140`, `L2-141`, `L2-151` | 0% | 8 |
| [Scroll a carousel](detailed-designs/today/scroll-an-event-carousel/README.md) | Swipe a row of event cards, or use the back and forward buttons on a larger screen. Each card shows a photo, the start time, your travel time, the price or a Free label, and the Oggio score. A card opens the original listing in a new tab. Nothing moves by itself. | `L2-136`, `L2-137` | 0% | 4 |
| [See all of a carousel](detailed-designs/today/see-all-of-a-carousel/README.md) | Choose **All 34** or the last card to see every event of one carousel in a grid. Go back to the same place on Today. A carousel that has ended says “Nothing left here today.” | `L2-138` | 0% | 2 |
| [Get carousels made for your family](detailed-designs/recommendations/fill-personal-carousels/README.md) | See carousels built from your own answers, such as “Because Leo loves swimming”, “For Leo and Ava together” or one for your faith. Oggio fills them when you open Today and stores none of them. The Oggio team never sees your names or which carousels you got. | `L2-142` | 0% | 3 |

### In Oggio Admin

| Journey | What the team will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Review the carousel list](detailed-designs/admin/list-and-order-carousels/README.md) | Open **Carousels** between Events and Home page. See every carousel in the order families see them, with its kind, how it is filled, its size and its status. Filter by Live, Drafts or Suggested, and spot “Needs 3 events” or “1 to review”. | `L2-143`, `L2-114` | 0% | 2.5 |
| [Create and edit a carousel](detailed-designs/admin/create-and-edit-a-carousel/README.md) | Choose Hand-picked, Automatic or Personal. Set the title, note, size and dates, pick a rule or a signal, and check “As families see it”. Errors show beside each field, unsaved changes ask before you leave, and a newer copy saved by a colleague is never overwritten. | `L2-144`, `L2-150` | 0% | 6 |
| [Choose events for a carousel](detailed-designs/admin/create-and-edit-a-carousel/README.md#description) | Open **Add events**, search upcoming published events and tick up to 30. Reorder them with Move up and Move down, or remove one. | `L2-145` | 0% | 2 |
| [Publish, pause, reorder and delete](detailed-designs/admin/list-and-order-carousels/README.md#description) | Confirm **Put it live**, pause without a confirmation, move a carousel up or down, or delete it and undo within one minute. Families see each change on their next visit. | `L2-146` | 0% | 3 |
| [Review AI-suggested carousels](detailed-designs/admin/suggest-carousels-with-ai/README.md) | Find up to five suggestions each morning, or choose **Suggest carousels**. Read why each was proposed, then review and publish it or dismiss it. Nothing a model proposes reaches families by itself, and the model reads public event details only. | `L2-147`, `L2-149` | 0% | 5 |
| [Top up a carousel with AI](detailed-designs/admin/suggest-carousels-with-ai/README.md#description) | Get suggested events for a carousel’s title in **Add events**. Choose whether new matches wait for **Add** or **Skip**, join automatically, or are switched off. Everything manual still works when AI is unavailable. | `L2-148`, `L2-149` | 0% | 4 |

### What supports the carousel journeys

- The [carousels API](detailed-designs/recommendations/fill-todays-carousels/README.md) reuses the checks behind today’s picks, leaves the picks out, shows a carousel from 3 events, returns at most 15 carousels of 10 cards, and gives the same answer for the same inputs (`L2-140`, `L2-141`).
- The design system documents the [event carousel](design-system/components/event-carousel.html), the [event card](design-system/components/event-card.html), the [browsing pattern](design-system/patterns/browsing.html) and five Oggio Admin components: [carousel row](design-system/components/carousel-row.html), [admin banner](design-system/components/admin-banner.html), [suggestion card](design-system/components/suggestion-card.html), [event pick list](design-system/components/event-pick-list.html) and [carousel preview](design-system/components/carousel-preview.html).
- The [Today mock comparison](../frontend/e2e/fixtures/visual.ts) leaves the carousel section out until the first carousel is built.
- The Oggio score on each card depends on the [score requirements](specs/L2.md#l2-120-score-scale-verdicts-and-mark), which are also planned. Cards work without a score.

## Family accounts with Google

**Planned · 0 of 17 requirements implemented.** A family can keep using Oggio without an account and can add one at any time. Signing up or signing in with Google attaches the household to the family’s Google identity, so the same household opens on any browser. Oggio takes only the name and email. The [requirements](specs/L2.md#l2-152-sign-up-and-sign-in-page) (`L2-152–L2-168`, with [L1-028](specs/L1.md#l1-028-optional-family-accounts)), the [sign-up](mocks/pages/sign-up/default.html) and [sign-in](mocks/pages/sign-in/default.html) mocks, the [design system](design-system/components/auth-page.html) and two [detailed designs](detailed-designs/README.md#feature-directory) are ready. No code is written yet. My Account, email and push, devices, data export and account deletion are separate areas still to be specified.

Each journey links its detailed design. Effort is an estimate in days from the designs, for design-complete work: code, tests and browser checks. The seven journeys total 23 days.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Sign up with Google](detailed-designs/account/sign-up-with-google/README.md) | Open **Sign up** and choose **Sign up with Google**. Read that Oggio takes only your name and email, then tell Oggio who is in your family. Switch to **Sign in** if you already have an account. | `L2-152`, `L2-153`, `L2-165`, `L2-166` | 0% | 5 |
| [Keep your household when you sign up](detailed-designs/account/sign-up-with-google/README.md#description) | Sign up on a browser that already has a household. Every answer, plan and your place in setup stay. If you sign in on a browser that holds a different household, your account’s household opens and the other is left alone. | `L2-160` | 0% | 3 |
| [Sign in with Google](detailed-designs/account/sign-in-with-google/README.md) | Choose **Sign in with Google** and see **Waiting for Google…** while the window is open. Land on the page you came from, with your household open on this browser. | `L2-154`, `L2-155`, `L2-161`, `L2-162`, `L2-163` | 0% | 6 |
| [Try again when Google doesn’t finish](detailed-designs/account/sign-in-with-google/README.md#description) | Close the Google window and read “The Google window closed before you finished.” If Google is unreachable, read one plain message and try again. After too many tries, wait a minute. Oggio keeps working without an account. | `L2-156`, `L2-158`, `L2-164` | 0% | 3 |
| [Sign up from a sign-in with no account](detailed-designs/account/sign-in-with-google/README.md#description) | Sign in with an email that has no account and read “No Oggio account for that email yet.” Choose **Sign up with** that email, or **Use another Google account**. | `L2-157` | 0% | 2.5 |
| [Find Sign in on Welcome](detailed-designs/account/sign-in-with-google/README.md#description) | See a quiet **Sign in** beside **Find events**, or **I have an account · Sign in** on a phone. After you sign out, read “You’re signed out. Your household is saved for next time.” | `L2-159` | 0% | 1.5 |
| [Use sign-in with a keyboard and screen reader](detailed-designs/account/sign-in-with-google/README.md#requirements) | Reach every control by keyboard, hear waiting and failures announced once, and meet the speed budgets on a phone. | `L2-167`, `L2-168` | 0% | 2 |

### What supports the account journeys

- The sign-in is an OpenID Connect authorization code flow with PKCE, `state` and `nonce`. It asks for no scope beyond `openid email profile`, stores no Google token, and sets a `__Host-oggio-session` cookie (`L2-161`, `L2-162`).
- The design system documents the [Google button](design-system/components/google-button.html) and the [auth page](design-system/components/auth-page.html).
- Accounts change the [Storage decision](specs/L2.md#decisions) and amend [L1-015](specs/L1.md#l1-015-browser-household-optional-account-and-deletion) without ending anonymous households.

## My Account and the avatar

**Planned · 0 of 13 requirements implemented.** A family that has signed in can see who is signed in, reach its account from an avatar on every screen size, and sign out. A household with no account sees no avatar and loses nothing. The morning pick is described in [Email and notifications](#email-and-notifications). The sections for devices and data are drawn in the mocks and belong to later journeys.

Each journey links its detailed design. Effort is an estimate in days from the designs, for design-complete work: code, tests and browser checks. The six journeys total 12.5 days.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See your account](detailed-designs/account/view-my-account/README.md) | Open **My Account** and read your name and email from Google, that you signed in with Google since a date, and that Oggio has no password of its own. **Manage on Google** opens in a new tab. If the page can’t load, try again or sign out. | `L2-169`, `L2-170`, `L2-176`, `L2-177` | 0% | 3 |
| [See your Google photo](detailed-designs/account/view-my-account/README.md#description) | Find your Google photo on the avatar. If there is none, or it doesn’t load, see the first letter of your name. | `L2-181` | 0% | 1.5 |
| [Reach My Account from any screen](detailed-designs/account/navigate-to-my-account/README.md) | Use the avatar beside the date on a phone, or the entry at the foot of the sidebar on a tablet or desktop. The four tabs stay the same. A household with no account sees no avatar. | `L2-173`, `L2-174` | 0% | 2.5 |
| [Open My Account from a link](detailed-designs/account/navigate-to-my-account/README.md#description) | Open `/account` while signed out, sign in, and land back on My Account. | `L2-175` | 0% | 1 |
| [Sign out](detailed-designs/account/sign-out/README.md) | Choose **Sign out**, see **Signing out…**, and land on Welcome with “You’re signed out. Your household is saved for next time.” If it fails, read “Couldn’t sign you out. Please try again.” The old session stops working at once. | `L2-171`, `L2-172` | 0% | 2 |
| [Use My Account on any device](detailed-designs/account/view-my-account/README.md#requirements) | Read the page from a 320 px phone to a wide desktop, by keyboard and screen reader, and meet the speed budgets on a phone. | `L2-178`, `L2-179`, `L2-180` | 0% | 2.5 |

### What supports My Account

- One endpoint, `GET /api/account`, returns the name, email, picture address and creation time of the session’s own account, uncached (`L2-176`).
- The design system documents the [account avatar](design-system/components/account-avatar.html), [account entry](design-system/components/account-entry.html), [account header](design-system/components/account-header.html) and [settings section](design-system/components/settings-section.html), and updates the [app shell](design-system/components/app-shell.html).
- Signing out keeps the browser’s household cookie, so the household opens again on this browser (`L2-171`).

## Email and notifications

**Planned · 0 of 15 requirements implemented.** A signed-in family can choose, from **Your morning pick** on My Account, whether Oggio emails today’s pick each morning, sends a notification to one device and emails a look-ahead on Sunday. Everything is off until the family turns it on. A household with no account gets nothing. The emails, the notification and the unsubscribe page are not in the Magic Patterns design; their mocks are derived from Today and Ahead and open to change.

Each journey links its detailed design. Effort is an estimate in days from the designs, for design-complete work: code, tests and browser checks. The six journeys total 17 days.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [Get today’s pick by email](detailed-designs/account/schedule-the-morning-email/README.md) | Turn on **Email me today’s pick**, choose 06:30, 07:00, 07:30, 08:00 or 09:00, and receive one email at that time in your own time zone, only on a day with a pick, sent to your Google address. | `L2-183`, `L2-184`, `L2-189` | 0% | 5 |
| [Change a setting and see it saved](detailed-designs/account/schedule-the-morning-email/README.md#description) | Flip any switch or time and read “Saved.” once the server has it. If it fails, the setting goes back and you read “Couldn’t save that. It’s back the way it was.” | `L2-182`, `L2-187`, `L2-188` | 0% | 3 |
| [Get a nudge on this device](detailed-designs/account/enable-push-notifications/README.md) | Turn on **Notifications on this device**, answer the browser’s question, and get “Today’s pick is ready” and, if it changes, “Today’s pick changed”. If the browser blocks or can’t do it, read why. | `L2-185`, `L2-191` | 0% | 3.5 |
| [Get the week on Sunday](detailed-designs/account/send-the-sunday-look-ahead/README.md) | Turn on **Sunday look-ahead** and receive Ahead’s seven days with the best bet of each, Sunday at 18:00. | `L2-186`, `L2-190` | 0% | 2 |
| [Stop an email](detailed-designs/account/schedule-the-morning-email/README.md#description) | Use **Unsubscribe** in the mail app or the link in the footer, confirm, and read “You’re unsubscribed”. An expired link sends you to sign in. | `L2-192` | 0% | 1.5 |
| [Trust the messages](detailed-designs/account/schedule-the-morning-email/README.md#requirements) | Nothing is sent until you turn it on, only to you, with no tracking, within limits that stop a flood, on a section that works from a phone to a desktop by keyboard and screen reader. | `L2-193`, `L2-194`, `L2-195`, `L2-196` | 0% | 2 |

### What supports email and notifications

- Three account preferences, read and changed through `GET` and `PATCH /api/account/preferences`; push subscriptions through `PUT` and `DELETE /api/account/push-subscription` (`L2-188`).
- A send log keyed by account, kind and local date or week keeps every email to one (`L2-194`).
- The design system documents the [preference row](design-system/components/pref-row.html), [email preview](design-system/components/email-preview.html) and [push notification preview](design-system/components/push-notification.html).
- The mail and push providers are not chosen; the specs fix the contract (headers, VAPID, DKIM, no tracking).

## Devices and remote sign-out

**Planned · 0 of 13 requirements implemented.** A signed-in family can see, in **Signed in on** on My Account, every browser where the account is signed in, and sign all the others out at once. A lost phone or a computer left signed in stops having access, and this browser stays signed in. A household with no account has no list.

Each journey links its detailed design. Effort is an estimate in days from the designs, for design-complete work: code, tests and browser checks. The six journeys total 14.5 days.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See where you’re signed in](detailed-designs/account/list-signed-in-devices/README.md) | Open **Signed in on** and see this device first, marked **This device**, then your other devices, most recently used first. Each session lapses after 30 idle days and an account keeps ten devices. | `L2-197`, `L2-200`, `L2-201` | 0% | 3 |
| [Recognise a device](detailed-designs/account/list-signed-in-devices/README.md#description) | Read each device as a browser and system, such as “Safari on iPhone”, with a city and when it was last used: “Active now”, “25 minutes ago”, “3 days ago”. | `L2-198`, `L2-199` | 0% | 2.5 |
| [Sign out your other devices](detailed-designs/account/sign-out-other-devices/README.md) | Choose **Sign out of other devices**, read which devices will need to sign in again, and choose **Sign them out**. See **Signing out…**, then only this device and “Signed out of your other devices.” If it fails, read why and try again. | `L2-202`, `L2-203`, `L2-204` | 0% | 4 |
| [Stop a lost device](detailed-designs/account/sign-out-other-devices/README.md#description) | After you sign a device out, its next request is refused. It goes to sign-in or loses its account entry, receives no push, and keeps its household. | `L2-205` | 0% | 1.5 |
| [See the list while it loads or fails](detailed-designs/account/list-signed-in-devices/README.md#requirements) | See a skeleton row while the devices load, or “Couldn’t load your devices.” with **Try again** while the rest of My Account works. | `L2-206` | 0% | 1 |
| [Trust the devices list](detailed-designs/account/sign-out-other-devices/README.md#requirements) | Know that only your own sessions are shown or ended, that no address is kept, that the action is limited and logged without personal data, and that the section works from a phone to a desktop by keyboard and screen reader. | `L2-207`, `L2-208`, `L2-209` | 0% | 2.5 |

### What supports devices

- A session now records a device name, a kind and a city at sign-in, a last-active time written every five minutes, and an end reason (`L2-198`, `L2-200`).
- Two endpoints: `GET /api/account/sessions` and `POST /api/account/sessions/revoke-others`; the second ends sessions and deletes their push subscriptions in one transaction (`L2-201`, `L2-204`). A push subscription is stored with its session (`L2-188`).
- The design system documents the [device row](design-system/components/device-row.html) and reuses the [dialog](design-system/components/dialog.html) and [settings section](design-system/components/settings-section.html).

## Data export and account deletion

**Planned · 0 of 14 requirements implemented.** A signed-in family can ask, in **Your data** on My Account, for everything Oggio holds about its account in one file that is emailed to it, and can delete the account, which erases the household with it. Deleting only the household stays on Household and keeps the account. A household with no account has neither the export nor the account deletion.

Each journey links its detailed design. Effort is an estimate in days from the designs, for design-complete work: code, tests and browser checks. The seven journeys total 17.5 days.

| Journey | What you will be able to do | Requirements | Completion | Effort (days) |
|---|---|---|---:|---:|
| [See your data options](detailed-designs/privacy/export-account-data/README.md) | Open **Your data** and read what the file holds, with **Download my data** apart from **Delete account** by a rule. | `L2-210` | 0% | 1 |
| [Ask for your file](detailed-designs/privacy/export-account-data/README.md#description) | Choose **Download my data**, see **Requesting…**, then “Getting your file ready. We’ll email it to you within an hour.” See a status line if you open My Account again, and a message if a file is already on its way or you have asked three times today. | `L2-211`, `L2-213`, `L2-215` | 0% | 3.5 |
| [Know what is in the file](detailed-designs/privacy/export-account-data/README.md#requirements) | Receive one JSON file with your account, household, plans, picks, settings and devices, and nothing secret or from another family. | `L2-212` | 0% | 2 |
| [Get the file from your email](detailed-designs/privacy/export-account-data/README.md#description) | Open the link in the email, sign in if asked, press **Download my data** and read that the link has been used. An old, used or someone else’s link reads “This link has expired”. | `L2-214` | 0% | 3 |
| [Close your account](detailed-designs/privacy/delete-an-account/README.md) | Choose **Delete account**, read “Delete your Oggio account?”, choose **Delete account** and see **Deleting…**, then Welcome. If it fails, read “Nothing was deleted.” and try again safely. | `L2-216`, `L2-217`, `L2-218` | 0% | 4.5 |
| [Tell the two deletions apart](detailed-designs/privacy/delete-an-account/README.md#description) | Read on My Account and on Household which one erases what: deleting the household keeps the account, closing the account removes both. | `L2-219` | 0% | 1 |
| [Trust the export and the deletion](detailed-designs/privacy/delete-an-account/README.md#requirements) | Know that only your own account is touched, that the actions are limited and logged without personal data, that backups lose the data within 35 days, that PRIVACY.md says so, and that the section works from a phone to a desktop by keyboard and screen reader. | `L2-220`, `L2-221`, `L2-222`, `L2-223` | 0% | 2.5 |

### What supports data export and deletion

- Two tables: an export record with a status, a token hash and an encrypted file, and a deletion ledger of internal ids kept for 35 days (`L2-213`, `L2-218`).
- Three endpoints: `POST /api/account/export`, `POST /api/account/export/download` and `DELETE /api/account` with an idempotency key. The export status rides on `GET /api/account`.
- A background job builds the file and sends the email through the transactional mail the morning email already uses (`L2-193`).
- The design system documents the [data panel](design-system/components/data-panel.html) and reuses the [dialog](design-system/components/dialog.html), [toast](design-system/components/toast.html) and [settings section](design-system/components/settings-section.html).
- [PRIVACY.md](../PRIVACY.md) gains a planned section on accounts, the export and the deletion (`L2-223`).

## Grouped onboarding

Setup asks the questions that belong together on one screen, at most seven screens, instead of one question per screen. The [mocks](mocks/README.md#grouped-onboarding) and [design system](design-system/components/onboarding-shell.html) show the target. **None of it is built:** the Angular wizard, the API contract and the tests still follow the one-question path, so every requirement below is a gap and the requirements it changed are partial.

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [Fill in a group](detailed-designs/onboarding/fill-in-a-grouped-form/README.md) | Answer a group’s questions together. Messages show under the field, Continue waits for what is missing and nothing is saved until the whole group is valid. | `L2-224`, `L2-225`, `L2-230` | 0% |
| [Use any screen size](detailed-designs/onboarding/fill-in-a-grouped-form/README.md#requirements) | Get a progress bar on phones, a side list from large screens and the children beside their fields from extra-large ones. | `L2-226` | 0% |
| [Add a person](detailed-designs/household/record-household-members/README.md) | Enter name, age and interests for a partner or child in one block, with an age stepper. | `L2-227` | 0% |
| [See your reach](detailed-designs/household/configure-travel-limits/README.md) | Watch a drawing and a distance in kilometres follow the travel slider. | `L2-228` | 0% |
| [Edit one group](detailed-designs/household/edit-one-group-from-household/README.md) | Change People, Place and travel or Faith from Household, with the other answers beside it. | `L2-229` | 0% |
| [Use setup with a keyboard or screen reader](detailed-designs/onboarding/fill-in-a-grouped-form/README.md#requirements) | Hear each group announced, tab through its fields and hear counts as they change. | `L2-231` | 0% |

## Inline plan editor

The Plans tab and the plans step of setup follow the design. On the tab a plan is added and changed in a sheet and removed after a confirm, and a week-at-a-glance strip shows the plans from tablet size. In setup, from extra-large screens, the form sits beside the saved plans and removes at once; below that it is the same sheet. The [mocks](mocks/README.md) and [design system](design-system/components/plan-pane.html) show the target. **None of the new behaviour is built:** the Angular editor still shows "What is it?" and a seven-button day picker, and the Plans tab has no week at a glance.

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [Glance at the week](detailed-designs/plans/list-weekly-plans/README.md) | See each plan and its travel time as strips under or beside the list. | `L2-232` | 0% |
| [Change a plan beside the list](detailed-designs/plans/finish-setup-with-plans/README.md) | In setup from XL, pick a saved plan and change or remove it without leaving the page; below XL, use the sheet. | `L2-233` | 0% |
| [Use the plan sheet](detailed-designs/plans/create-and-edit-weekly-plans/README.md) | Add or change a plan in a bottom sheet or a centred panel, and confirm before removing it on the Plans tab. | `L2-234` | 0% |
| [Fill in a plan](detailed-designs/plans/create-and-edit-weekly-plans/README.md) | Enter Activity, who goes, where, the weekday and the times in one order, in the sheet or the pane. | `L2-235` | 0% |

## Swipeable picks, top navigation and today's plans

Today follows the Magic Patterns Today design, reversing the earlier decision not to adopt it. The two picks are cards in a row that snaps as it scrolls, with the second peeking on a phone, each with an "Add to today's plans" button. The sidebar is replaced by a top navigation from tablet size. An added outing becomes a one-off plan for today that blocks its time, shows in Plans under "Today" and ends at midnight. The button's other states, the toasts and the today plan are assumptions, because the design draws only the idle button. The [mocks](mocks/README.md) and [design system](design-system/components/pick-swiper.html) show every state, and none of it is built.

| Journey | What you can do | Requirements | Completion |
|---|---|---|---:|
| [Swipe through today's picks](detailed-designs/today/swipe-through-todays-picks/README.md) | See the first pick with the second peeking, swipe or Tab to the second, and see both side by side from tablet size. | `L2-236`, `L2-237` | 0% |
| [Move between the tabs in the top bar](detailed-designs/experience/navigate-with-the-top-bar/README.md) | Use the wordmark, four tab pills and the date or avatar from tablet size, and the bottom bar on a phone. | `L2-238`, `L2-239` | 0% |
| [Add an outing to today's plans](detailed-designs/plans/add-an-outing-to-todays-plans/README.md) | Press "Add to today's plans" on a pick, see it added, clashing or failed, and undo it. | `L2-240`, `L2-241`, `L2-243` | 0% |
| [See and remove today's plans](detailed-designs/plans/add-an-outing-to-todays-plans/README.md) | Find a plan for today above the weekly plans and remove it. | `L2-242` | 0% |

## Shared requirements

**18 of 31 implemented (58%).** A family can complete a journey while checks across screens, devices and environments remain open.

[Keep sensitive data out of logs](../backend/tests/Oggio.Tests/LoggingTests.cs) (L2-094) sends synthetic cookies, names, ages, faith, coordinates and plan text through success, validation-failure and exception paths, then verifies the captured operational records and request spans name only the operation. The mocks need no change: error copy stays anonymous. The design-system feedback and error patterns keep their anonymous messages with no diagnostic identifiers, so their components are unchanged.

[Announcements](test-plans/announcements.md) (L2-088) are checked once each for loading, errors and results in both apps. The screen reader walkthrough is ready and still needs a person to run it.

| Area | Requirements | Implemented | Partial | Gaps | Completion |
|---|---|---:|---:|---:|---:|
| Brand, themes and motion | `L2-078–L2-081` | 3/4 | 1 | 0 | 75% |
| Layout and reflow | `L2-082–L2-085` | 0/4 | 4 | 0 | 0% |
| [Accessibility](../ACCESSIBILITY.md) | `L2-086–L2-089` | 3/4 | 1 | 0 | 75% |
| [Security](../SECURITY.md) | `L2-090–L2-096` | 3/7 | 3 | 1 | 43% |
| [Performance](test-plans/discovery.md#static-build-and-workload-checks) | `L2-097–L2-100` | 2/4 | 1 | 1 | 50% |
| [Operations and deployment](deployment.md) | `L2-101–L2-105` | 5/5 | 0 | 0 | 100% |
| [Traceability, CI and coverage](specs/L2.md#l2-106-acceptance-test-traceability) | `L2-106–L2-108` | 2/3 | 0 | 1 | 67% |

## Saved-event, sitter and weekend carousels

**Planned · 0 of 4 requirements implemented.** Three more rows join the carousels on Today, from the [Today design](https://www.magicpatterns.com/os/anzSCvfTRBBvq1AtPXcDBE?file=uABYbmPabm1ZtdqukQPDxL): "Because you saved Meet the lambs", "Just the two of you" with a note about a sitter, and "Coming up this weekend". This reverses the earlier decision to leave them out. The [requirements](specs/L2.md#l2-244-saved-event-carousel) (`L2-244–L2-247`), the [mocks](mocks/pages/today/default.html), the [design system](design-system/components/event-carousel.html) and two [detailed designs](detailed-designs/README.md#feature-directory) are ready. No code is written yet.

**The design draws no way to save an event or book a sitter.** There is no heart or save button on a card or a pick, no "Book a sitter" button and no list of either. The requirements specify the two records, the rows that read them and their privacy, and say plainly that how a family creates a record is an open question. Until it is answered no household has either record, so the saved and sitter rows never show; the weekend row does not depend on them.

| Journey | What you will be able to do | Requirements | Completion |
|---|---|---|---:|
| [See events like one you saved](detailed-designs/recommendations/fill-saved-and-sitter-carousels/README.md) | Open Today and see "Because you saved {event}" with today's events that share an interest with the event you saved most recently. Nothing shows if you saved nothing. | `L2-244`, `L2-247` | 0% |
| [Get an evening for two](detailed-designs/recommendations/fill-saved-and-sitter-carousels/README.md) | After booking a sitter in the last two weeks, see "Just the two of you" with evening events for adults and the note "Because you booked a sitter last Friday". | `L2-245`, `L2-247` | 0% |
| [Look at the weekend](detailed-designs/recommendations/show-the-weekend-carousel/README.md) | See "Coming up this weekend" last among the carousels, with Saturday and Sunday events marked "Sat" or "Sun", and open all of them. On a Saturday it holds Sunday only; on a Sunday it is absent. Ahead keeps the one-outing-a-day forecast. | `L2-246` | 0% |
| [Keep saved events and sitter dates with the household](detailed-designs/recommendations/fill-saved-and-sitter-carousels/README.md) | Anonymous and signed-in households keep them the same way. They appear in **Download my data** and are erased with the household or the account. | `L2-247` | 0% |

The [mocks](mocks/pages/today/no-saved.html) show Today for a household with nothing saved or booked, and for a weekend with fewer than three events. The Oggio Admin kit gains the rule "This weekend" and the signals "Something you saved" and "A night out". The [video scripts](videos) and [test plans](test-plans) still describe Today without these rows.
