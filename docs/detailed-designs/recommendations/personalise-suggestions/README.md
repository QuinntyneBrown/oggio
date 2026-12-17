# Personalise suggestions

## Overview

A household chooses which activities Oggio suggests, sets its limits and hides any event it is not interested in. One filter on the server applies those choices to every suggestion except the home page's featured pick.

## Description

Personalisation belongs to the household. It is stored inside the household's own JSON record as `Household.Personalisation`, so it needs no table or migration, and deleting the household deletes it. A household that never changed anything has no stored personalisation and reads `Personalisation.Default`: the mix mode, every activity neutral, any price, every time of day, either setting and balanced discovery. The travel limit is not copied: the page reads and writes the household's own `travel` answer, so Household, Today and Personalisation show one limit.

`Personalisation` maps each setup interest to one of eleven activities (`FromInterest`). `Ranking.Evaluate`, which every day built by `Schedule` passes through, calls `Allows` after the [exclusion rules](../filter-unsuitable-activities/README.md) and `Boost` while [scoring](../score-and-rank-candidates/README.md). `Allows` leaves out a hidden event, a muted organiser, an event whose every activity is Never, an event outside the chosen activities in "Only" mode, an event over the price limit, one that starts outside the chosen times of day and one in the wrong setting. `Boost` adds 22 for a loved activity and 10 for a liked one; for an event with neither it adds 8 under "Surprise us" or takes 12 under "Stick to favourites". Today's picks, every [Today carousel](../fill-todays-carousels/README.md), a carousel's own page, Ahead and the morning email therefore change together. `FilmCatalogue.Interested` also asks `WantsFilms`, so films appear when Films is loved, liked or chosen even if no person picked the Films interest, and never when it is excluded. When the day ends up with no pick, `GetTodayHandler` builds it again without personalisation; if that finds a pick, `OutingDay.PersonalisationFilteredDay` tells Today to say "Nothing fits your personalisation today." with a link to the page. The [featured pick](../../admin/publish-the-home-pick/README.md) is read from `HomePickController`, which never sees a household.

`PersonalisationController` serves `api/personalisation` with `Cache-Control: private, no-store`. `PUT` accepts every choice but the hidden list; unknown fields are refused, and `Problem()` validates the rest. `GET reasons/{eventId}` looks up the full occurrence ID in upcoming events and the recommendation feed and offers the reasons that apply to it: an activity, a trip over 5 minutes, a price, ages and an organiser. `POST not-interested` calls `NotInterested`, which hides the event and applies the reason: Never for its activity (or removal from "Only"), a lower travel limit, a lower price limit or a muted organiser. Films are not listings, so a film is hidden under the key `film-{id}` (reviewed films have negative IDs). Its reasons are only "Just not this one" and "Not into films", `NotInterestedInFilm` applies them, and `GetTodayHandler` drops hidden films from the day's list. The household keeps the state from before as `Household.Undo`, and `POST undo` restores it only while it is still the latest change; any other write clears it, so a late Undo returns 409. The hidden list keeps the newest 200 events and the muted list 50 organisers.

On the web, the `NOT_INTERESTED` token is provided only on household routes (Today, a carousel's page, a film's page, Ahead, Personalisation and the signed-in event view). Where it is missing, `og-not-interested` renders nothing, so Explore and the featured pick have no control. `NotInterested` owns the page's one sheet and its toast. Each change through `PersonalisationClient` increments `revision`, and the outings resources reload when it changes, so a hidden event leaves the screen at once. When a film is hidden from its own page, the page focuses its "This film is no longer on Today." heading. The Personalisation page saves each change as it is made, one request at a time, and sends the latest choices when the previous save returns.

The preview uses `GET /api/personalisation/preview` to load up to six of today’s suggestions with their IDs. The server counts exclusions separately, returning just the reason and count. The form also listens for changes from the shared sheet and Undo while it is open.

For a signed-in household, `/e/:slug` reads the final 16 characters of the public address. [EventPersonalisationController](../../../../backend/src/Oggio.Api/Controllers/EventPersonalisationController.cs) returns the event’s full ID, its hidden state and the eligible nearby suggestions in a private, uncached response. The [event checks](../../../../backend/tests/Oggio.Tests/EventPersonalisationTests.cs) cover visitor access, hiding the same occurrence from different places and refilling the row after a hide. Public pages and caches contain no household choices.

| Mock | States |
|---|---|
| Personalisation | [default](../../../mocks/pages/personalisation/default.html) · [films only](../../../mocks/pages/personalisation/films-only.html) · [nothing chosen](../../../mocks/pages/personalisation/nothing-chosen.html) · [nothing hidden](../../../mocks/pages/personalisation/empty.html) · [loading](../../../mocks/pages/personalisation/loading.html) · [error](../../../mocks/pages/personalisation/error.html) · [saving](../../../mocks/pages/personalisation/saving.html) · [save failed](../../../mocks/pages/personalisation/failed.html) · [start again](../../../mocks/pages/personalisation/reset.html) |
| Not interested | [default](../../../mocks/dialogs/not-interested/default.html) · [reason](../../../mocks/dialogs/not-interested/reason.html) · [busy](../../../mocks/dialogs/not-interested/busy.html) · [invalid](../../../mocks/dialogs/not-interested/invalid.html) |
| Today and Film | [personalised](../../../mocks/pages/today/personalised.html) · [film](../../../mocks/pages/film/default.html) · [film gone](../../../mocks/pages/film/empty.html) |
| Not interested toast | [success](../../../mocks/notifications/not-interested-toast/success.html) · [danger](../../../mocks/notifications/not-interested-toast/danger.html) |

**Implementation references** — [Personalisation.cs](../../../../backend/src/Oggio.Domain/Personalisation.cs) · [Household.cs](../../../../backend/src/Oggio.Domain/Household.cs) · [Ranking.cs](../../../../backend/src/Oggio.Domain/Ranking.cs) · [Film.cs](../../../../backend/src/Oggio.Domain/Film.cs) · [PersonalisationController.cs](../../../../backend/src/Oggio.Api/Controllers/PersonalisationController.cs) · [ExportBuilder.cs](../../../../backend/src/Oggio.Api/Accounts/ExportBuilder.cs) · [personalisation.ts (client)](../../../../frontend/projects/api/src/lib/personalisation.ts) · [not-interested.ts](../../../../frontend/projects/components/src/lib/not-interested/not-interested.ts) · [not-interested-host.ts](../../../../frontend/projects/oggio/src/app/not-interested/not-interested-host.ts) · [personalisation.ts (page)](../../../../frontend/projects/oggio/src/app/personalisation/personalisation.ts) · Design system: [Level picker](../../../design-system/components/level-picker.html) · [Not interested](../../../design-system/components/not-interested.html)

## Requirements

| L2 ID | Refines (L1) | Requirement |
|---|---|---|
| [`L2-305`](../../../specs/L2.md#l2-305-personalisation-page) | `L1-035` | Personalisation page |
| [`L2-306`](../../../specs/L2.md#l2-306-activities-and-modes) | `L1-035` | Activities and modes |
| [`L2-307`](../../../specs/L2.md#l2-307-limits) | `L1-035` | Limits |
| [`L2-308`](../../../specs/L2.md#l2-308-something-new) | `L1-035` | Something new |
| [`L2-309`](../../../specs/L2.md#l2-309-filtering-every-suggestion) | `L1-035` | Filtering every suggestion |
| [`L2-310`](../../../specs/L2.md#l2-310-featured-pick-exception) | `L1-035` | Featured pick exception |
| [`L2-311`](../../../specs/L2.md#l2-311-not-interested) | `L1-035` | Not interested |
| [`L2-312`](../../../specs/L2.md#l2-312-toast-and-undo) | `L1-035` | Toast and Undo |
| [`L2-313`](../../../specs/L2.md#l2-313-not-interested-list) | `L1-035` | Not interested list |
| [`L2-314`](../../../specs/L2.md#l2-314-start-again) | `L1-035` | Start again |
| [`L2-315`](../../../specs/L2.md#l2-315-storage-export-and-deletion) | `L1-035` | Storage, export and deletion |
| [`L2-316`](../../../specs/L2.md#l2-316-personalisation-layout-and-accessibility) | `L1-035` | Personalisation layout and accessibility |

<details>
<summary>L2-305: Personalisation page · Implemented</summary>

Mocks: [default](../../../mocks/pages/personalisation/default.html), [films only](../../../mocks/pages/personalisation/films-only.html), [nothing hidden](../../../mocks/pages/personalisation/empty.html), [nothing chosen](../../../mocks/pages/personalisation/nothing-chosen.html), [loading](../../../mocks/pages/personalisation/loading.html), [error](../../../mocks/pages/personalisation/error.html), [saving](../../../mocks/pages/personalisation/saving.html), [save failed](../../../mocks/pages/personalisation/failed.html).

**Acceptance Criteria:**
1. Given a household that has finished setup, when it opens `/personalisation`, then the page shows a "Household" back link, the heading "Personalisation", the line "What you’re into decides your For You row and every suggestion. Changes save as you make them." and the sections "What you’re into", "Your limits", "Something new?" and "Not interested", in that order.
2. Given a completed household, when Household opens, then a group "What you see" after the saved answers holds one row, "Personalisation", that links to the same page as the Personalisation link on My Account. The row sums up the choices: "Loves nature, animals", "A bit of everything" when nothing is loved, "Only films, nature" or "Nothing chosen yet" in "Only" mode, then "· up to {n} min", then "· {n} hidden" when events are hidden. It reads "What you’re into" until the choices arrive and when they cannot be read.
3. Given any control on the page is changed, when the change is made, then it is saved with `PUT /api/personalisation` without a Save button. While saving the status reads "Saving…", then "Saved" with a check, announced politely.
4. Given a save fails, when the API answers with an error or not at all, then the status reads "Couldn’t save. Try again." with a "Try again" button that resends the latest choices, and the controls keep what was chosen.
5. Given the page is loading, when the household has not answered yet, then each section shows a placeholder of its own height and no control can be used.
6. Given a household that has not finished setup, when it opens the page, then it is sent to the first missing setup question, as other household pages are.
7. Given the API, when `GET /api/personalisation` answers, then it returns `mode`, `level`, `only`, `priceMax`, `timesOfDay`, `setting`, `discovery`, `mutedOrganisers`, `hidden`, `travel`, `canUndo` and the activity catalogue, with `Cache-Control: private, no-store`.

</details>

<details>
<summary>L2-306: Activities and modes · Implemented</summary>

The activity catalogue is exactly: Films, Nature, Animals, Arts & crafts, Books & stories, Museums, Music & dance, Theatre, Sport, Swimming, Festivals. Each [L2-015](../../../specs/L2.md#l2-015-interests) interest belongs to one activity: Films to Films; Nature walks to Nature; Animals to Animals; Painting, Lego and Cooking to Arts & crafts; Books to Books & stories; Dinosaurs and Science to Museums; Live music and Dancing to Music & dance; Theatre to Theatre; Football and Cycling to Sport; Swimming to Swimming; Markets to Festivals. An event's activities are those of its interests. A film is Films.

**Acceptance Criteria:**
1. Given "What you’re into", when it renders, then a radio group named "How to use your activities" offers "A mix, led by what you love" ("Loves come first, the rest fills in. Never means never.") and "Only the activities I choose" ("Pick films, and all you’ll see is films."). A new household has the mix.
2. Given the mix, when it renders, then each activity is a card with its name, its hint and a radio group named "{activity}: how much" with "Love", "Like" and "Never". Pressing the chosen one again returns it to neutral. A Love card is tinted and a Never card's name is struck through.
3. Given "Only the activities I choose", when it renders, then each activity is a toggle card with `aria-pressed`, a check box drawn beside its name and its hint.
4. Given "Only" with no activity chosen, when it renders, then "Choose at least one activity, or only the featured pick will show." shows as an alert.
5. Given the mix, when events are suggested, then an event whose every activity is Never is left out, an event with a Love activity gains 22 points and one with a Like activity gains 10. An event with no activity is kept.
6. Given "Only", when events are suggested, then an event is kept only when one of its activities is chosen. An event with no activity is left out.
7. Given Films is Never, or "Only" without Films, when Today is built, then no film is suggested. Given Films is Love or Like, or chosen under "Only", then films are suggested even if no person picked the Films interest.
8. Given a level or activity outside the catalogue, or an activity chosen twice, when saved, then the API returns 400 "Choose an option."
9. Under every mode, the line "Today’s featured pick is the same for every family, so it always shows." is shown below the radio group.

</details>

<details>
<summary>L2-307: Limits · Implemented</summary>

**Acceptance Criteria:**
1. Given "Your limits", when it renders, then it shows "How far you’ll travel" with a slider from 5 to 60 minutes in steps of 5 and the value "Up to {n} min", "Price per child" with "Free only", "Up to $5", "Up to $10", "Up to $20" and "Any", "Times of day" with "Morning", "Afternoon" and "Evening" toggles, and "Indoors or out" with "Either", "Indoors" and "Outdoors".
2. Given the travel slider is saved, when the household is read, then its own travel answer is the new value, so Household, Today and this page show one limit.
3. Given a price limit, when events are suggested, then an event whose price is above it is left out. An event with no known price is kept.
4. Given times of day, when events are suggested, then an event is kept only when its local start is in a chosen time: Morning before 12:00, Afternoon from 12:00 to before 17:00, Evening from 17:00.
5. Given "Indoors" or "Outdoors", when events are suggested, then an event with a facility check is indoors when the check confirms it. Without one it is indoors when all its activities are Films, Arts & crafts, Books & stories, Museums or Theatre. An event with no activity counts as outdoors.
6. Given a travel time outside 5 to 60 or not a multiple of 5, a price other than 0, 5, 10, 20 or none (unchanged limits learned through Not interested can be kept), a time of day or setting outside the lists, when saved, then the API returns 400 with the matching message.

</details>

<details>
<summary>L2-308: Something new · Implemented</summary>

**Acceptance Criteria:**
1. Given "Something new?", when it renders, then a radio group named "How adventurous" offers "Stick to favourites" ("Mostly what you love"), "Balanced" ("Favourites, plus a few others") and "Surprise us" ("More things you haven’t tried"). A new household is Balanced.
2. Given the mix, when an event has activities but none is Love or Like, then it loses 12 points under "Stick to favourites", gains 8 under "Surprise us" and is unchanged under Balanced.
3. Given "Only", when events are suggested, then this choice changes nothing.

</details>

<details>
<summary>L2-309: Filtering every suggestion · Implemented</summary>

**Acceptance Criteria:**
1. Given a household's personalisation, when Today's picks, any Today carousel (automatic, editorial or personal), a carousel's own page, Ahead, the weekend row, related event suggestions, the morning email or push notifications are built, then every rule in L2-306 to L2-308 and every hidden event and muted organiser in L2-311 is applied before ranking, in one place on the server.
2. Given a pick kept from earlier today (L2-034), when the household then hides it or excludes its activity, then it no longer shows.
3. Given a carousel has fewer than three events left, when Today renders, then the carousel is left out, as with any thin carousel.
4. Given Today has no picks left because of personalisation, when it renders, then it says "Nothing fits your personalisation today." with a "Change personalisation" link. Personalisation is to blame only when the same day without it would have had a pick; `GET /api/today` then has `personalisationFilteredDay: true`. [Mock](../../../mocks/pages/today/personalised.html).
5. Given Explore's area search, which has no household, when it is used, then personalisation changes nothing.
6. Given no suggestions remain, when Today, Ahead, a film or a carousel shows its empty state, then a Change personalisation link opens the settings.
7. Given a household opens an event, when “You may also like” loads, then the household rules are applied on the server before the events are ranked, and the answer is sent separately from the public event with private, no-store caching (L2-322).
8. Given an event address ending in a 16-character public ID, when a member hides it or another suggestion, then the full occurrence ID is used across Today, Ahead and Undo. A visitor makes no request for private suggestions.

</details>

<details>
<summary>L2-310: Featured pick exception · Implemented</summary>

**Acceptance Criteria:**
1. Given any personalisation, including "Only" with nothing chosen, when the home page's featured pick (`/api/home-pick`) is read, then it is the same pick every family sees.
2. Given the featured pick, when it renders, then it has no "Not interested" control.

</details>

<details>
<summary>L2-311: Not interested · Implemented</summary>

Mocks: [sheet](../../../mocks/dialogs/not-interested/default.html), [reason chosen](../../../mocks/dialogs/not-interested/reason.html), [hiding](../../../mocks/dialogs/not-interested/busy.html), [hide failed](../../../mocks/dialogs/not-interested/invalid.html).

**Acceptance Criteria:**
1. Given a household, when an event card renders in a Today carousel or on a carousel's own page, then it has a 36 px "⋯" button named "Not interested: {title}". Today’s film cards, the “Tomorrow looks good” card, Ahead’s week, alternatives and household search also offer ⋯. Today’s picks, Ahead’s day panel, an event page and a film’s own page have a labelled "Not interested" button with an eye-off icon. A visitor without a household sees neither.
2. Given the button is pressed, when the sheet opens, then its title is "Not interested?", it shows the event's image, title and time, and a radio group with the legend "Tell us why, and we’ll get it right next time" offering, in order: "Just not this one" ("Hides this only"), "Not into {activity}" ("Stops suggesting {activity}", or "Takes {activity} out of your activities" under "Only"), "Too far ({n} min)" when the trip is over 5 minutes, "Too expensive (${price})" when it has a price, "Not right for our ages ({ages})" ("Hides this and learns from it") and "Not {organiser}" ("Mutes everything from {organiser}"). "Just not this one" is chosen when it opens.
3. Given "Hide it", when it is pressed, then `POST /api/personalisation/not-interested` with the event ID and reason hides the event at once wherever it shows, and adds it to the top of the hidden list with the reason's label and the time.
4. Given "Not into {activity}", when applied, then that activity becomes Never in the mix, or leaves the chosen activities under "Only".
5. Given "Too far", when applied, then the household's travel limit becomes five minutes below the trip, with a minimum of 5. It never increases.
6. Given "Too expensive", when applied, then the price limit drops to a dollar below the price, rounded down to whole dollars, with a minimum of zero. The current limit never increases.
7. Given "Not {organiser}", when applied, then every event from that organiser is left out. The organiser is the event's provider, or its venue when it has none.
8. Given "Cancel", Escape or the backdrop, when used, then the sheet closes, nothing changes and focus returns to the button that opened it.
9. Given an unknown or expired event ID, when hidden, then the API returns 404. Given an unknown reason, it returns 400 "Choose a reason."
10. Given a film, when the sheet opens, then it shows the film's title and "In cinemas" and offers only "Just not this one" and "Not into films". A hidden film, keyed `film-{id}`, leaves Today's film list and its page says "This film is no longer on Today." with focus on that heading. Any other reason returns 400.

</details>

<details>
<summary>L2-312: Toast and Undo · Implemented</summary>

Mocks: [toast](../../../mocks/notifications/not-interested-toast/success.html), [Undo failed](../../../mocks/notifications/not-interested-toast/danger.html).

**Acceptance Criteria:**
1. Given an event is hidden, when the sheet closes, then a toast reads "Hidden. We won’t suggest it again." for "Just not this one", "No more {activity} suggestions." for "Not into", "Muted {organiser}." for an organiser and "Hidden, and your picks are updated." otherwise, followed by a "Personalisation" link and an "Undo" button. It is announced politely and stays 5 seconds, or while focused or hovered.
2. Given "Undo", when pressed, then `POST /api/personalisation/undo` restores the personalisation and travel limit from before that "Not interested", the event returns and the toast closes.
3. Given any other change after a "Not interested", when Undo is then sent, then the API returns 409 and nothing changes. The page shows "Couldn’t undo. Your latest change is kept." as an alert toast, as it does when Undo fails for any reason.

</details>

<details>
<summary>L2-313: Not interested list · Implemented</summary>

**Acceptance Criteria:**
1. Given the "Not interested" section, when it renders, then it reads "Everything you’ve hidden from anywhere in Oggio. Bring any of it back.", then "Muted organisers" with a chip for each, named "Unmute {organiser}", then one row per hidden event with its title, "{reason} · {date}" and a "Bring back" button, newest first.
2. Given nothing is hidden or muted, when it renders, then it reads "Nothing hidden. Tap ⋯ on any event or film and choose “Not interested”."
3. Given "Bring back", when pressed, then `DELETE /api/personalisation/hidden/{id}` removes the row and the event can be suggested again. Focus moves to the next row, or to the section heading when none is left.
4. Given "Unmute {organiser}", when pressed, then the organiser leaves the list and its events can be suggested again.

</details>

<details>
<summary>L2-314: Start again · Implemented</summary>

Mocks: [dialog](../../../mocks/pages/personalisation/reset.html).

**Acceptance Criteria:**
1. Given "Start personalisation again", when pressed, then a dialog titled "Start personalisation again?" reads "Every interest goes back to neutral and everything you hid comes back. Your household and weekly plans stay as they are." with "Keep it" and "Start again".
2. Given "Start again", when pressed, then `DELETE /api/personalisation` returns every choice to its default, empties the hidden and muted lists, and keeps the household's answers, travel limit and plans.
3. Given "Keep it" or Escape, when used, then nothing changes and focus returns to "Start personalisation again".

</details>

<details>
<summary>L2-315: Storage, export and deletion · Implemented</summary>

**Acceptance Criteria:**
1. Given a household, when personalisation is saved, then it is stored in the household's own record, so no other household, admin screen or public page can read it, and deleting the household or account deletes it.
2. Given a household that never changed personalisation, when it is read, then it has the defaults and the stored record has no personalisation.
3. Given the hidden list has 200 events or the muted list 50 organisers, when another is added, then the oldest drops off.
4. Given a data export (L2-212), when it is built, then it has a `personalisation` section with the mode, levels, chosen activities, price, times, setting, discovery, muted organisers and each hidden event's title, reason and date, and the `about` text describes it.
5. Given a `PUT` that names `hidden` or any unknown field, when saved, then the API returns 400. Hidden events change only through Not interested, Bring back, Undo and Start again.

</details>

<details>
<summary>L2-316: Personalisation layout and accessibility · Implemented</summary>

**Acceptance Criteria:**
1. Given any viewport, when the page opens or a save succeeds, then “What you’ll see” shows the unchanged featured pick, the number of suggestions, up to six of today’s picks and films, and expandable counts grouped by exclusion reason. On XL the preview sits beside the form. On narrower screens it follows the form. Each suggestion can be hidden from the preview. Films link to their own pages and signed-in members can open a suggested event. Hide and Undo update the open form and the preview together. Only the private, uncached preview returns counts. It never returns excluded event records.
2. Given 320 px or 200% zoom, when the page renders, then nothing scrolls sideways. Activity cards are one column on XS, two on SM and three on XL in the mix, and two, three and four under "Only".
3. Given the keyboard, when it is used, then every radio group moves with the arrow keys, every toggle is a button with `aria-pressed` and focus is always visible.
4. Given both themes and every state, when axe runs, then it finds nothing. Every target is at least 44 px tall, except the 36 px "⋯" button, which has 24 px of space around it.
5. Given a screen reader, when a save, a hide, an Undo or a Bring back completes, then it is announced once.

</details>

## Diagrams

### System context

A household member tells Oggio what to suggest, and Oggio keeps it with the household.

![System context — Personalise suggestions](diagrams/c4-context.png)

### Containers

The web app reads and changes personalisation through the API, which stores it in the household record.

![Containers — Personalise suggestions](diagrams/c4-container.png)

### Components

`Ranking` is the one place that applies personalisation; the controller only validates and stores it.

![Components — Personalise suggestions](diagrams/c4-component.png)

### Class structure

Personalisation and its Undo live inside the household.

![Class structure — Personalise suggestions](diagrams/class-structure.png)

### Behaviour — Hide an event

The sheet offers reasons for this event, the hide applies one, and Undo restores the state from before while nothing else has changed.

![Behaviour — Hide an event — Personalise suggestions](diagrams/sequence-hide-an-event.png)

### Behaviour — Filter a suggestion

Every candidate that survives the exclusion rules is checked and then boosted by personalisation before it is ranked.

![Behaviour — Filter a suggestion — Personalise suggestions](diagrams/sequence-filter-a-suggestion.png)
