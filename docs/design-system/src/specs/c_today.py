"""Components of the Today design (L2-236 to L2-243): the swipeable picks, the top navigation and the add button.

Specimens are lifted from built mocks with mockparts.part(). Source: Magic Patterns project "Curated Family Events", design Today.
The design draws a scroll-snap row, a header with pills and one idle button; every other state is an assumption (L2-240).
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."


def box(markup, width="40rem"):
    return f'<div class="ds-block ds-force" style="max-width: {width}">{markup}</div>'


STRIP = part("pages/today/default", "today-picks", 0)
STRIP_ONE = part("pages/today/one", "today-picks", 0)
CARD = part("pages/today/default", "pick-strip", 0)
MENU = part("pages/today/menu", "pick-strip", 0)
LINE = part("pages/today/default", "today-line", 0)
VIBE = part("pages/today/default", "chip-row", 0)
VIBE_ON = part("pages/today/vibe", "chip-row", 0)
WHEN = part("pages/today/default", "chip-row", 1)
NOMATCH = part("pages/today/no-match", "today-nomatch", 0)
POSTER = part("pages/today/default", "poster", 0)
POSTER_PLAIN = part("pages/today/default", "poster", 10)
TOP10 = part("pages/today/default", "carousel", 0)
ROW = part("pages/today/default", "carousel", 1)
TOP = part("pages/today/default", "app__top", 0)
TOP_SIGNED = part("pages/today/signed-in", "app__top", 0)
BOTTOM = part("pages/today/default", "bottom-nav", 0)
IDLE = part("pages/today/default", "pill-button", 0)
BUSY = part("pages/today/adding", "pill-button", 0)
ADDED = part("pages/today/added", "pill-button", 0)
CLASH = part("pages/today/clash", "pill-button", 1)
CLASH_NOTE = part("pages/today/clash", "pick-strip__note", 0)
FAILED_ALERT = part("pages/today/add-failed", "add-plan__alert", 0)
FAILED = part("pages/today/add-failed", "pill-button", 0)

# ---------------------------------------------------------------- pick-strip ----
pick_strip = {
    "slug": "pick-strip", "name": "Pick strip", "group": "Oggio",
    "lead": "One of today's picks as a slim strip: the facts a family decides on and one action. Everything else waits behind ⋯.",
    "native": "An <code>&lt;article&gt;</code> named by its <code>&lt;h2&gt;</code>, with a <code>role=\"menu\"</code> panel behind ⋯",
    "overview": "<p>Use one or two on Today, under the heading, in the <code>.today-picks</code> grid: one column below LG, two from LG, and half the width for a single pick. "
                "Each strip is about 130px tall: a 104px picture, a facts row with time, price and travel, the title, the venue, the <a href=\"add-to-plans-button.html\">add button</a> and ⋯. "
                "⋯ opens why it fits, the check, See the listing, Share, Save event and Not interested (L2-033, L2-237). The line under the picks names who they are for.</p>",
    "anatomy": {"figure": box(CARD, "36rem"), "callouts": [(10, 50), (45, 14), (45, 36), (45, 56), (40, 82), (66, 82)],
                "parts": [("Picture", "104px tall, 88px wide or 120px from SM; a link named \"Open {title}\"."), ("Facts", "Clock, ticket and car icons."),
                          ("Title", "Display face, 18px, one line; links to the event."), ("Venue", "One line, muted."),
                          ("Add button", "The compact pill."), ("⋯", "Opens the menu; <code>aria-haspopup=\"menu\"</code>.")]},
    "variants": [{"title": "Two picks", "html": box(STRIP, "60rem"), "caption": "Side by side from LG; one under the other below.",
                  "code": '<section class="today-picks" aria-label="Today’s picks">\n  <article class="pick-strip" aria-labelledby="pick-1">…</article>\n  <article class="pick-strip" aria-labelledby="pick-2">…</article>\n</section>'},
                 {"title": "One pick", "html": box(STRIP_ONE, "60rem"), "caption": "Full width below LG, half from LG."},
                 {"title": "Menu open", "html": box(MENU, "36rem") + '<div style="height: 22rem"></div>', "caption": "Why it fits, the check, then four items."},
                 {"title": "Who the picks are for", "html": box(LINE, "60rem"), "caption": "Names, reach, Personalisation and The week ahead."}],
    "sizes": {"na": "One size. The picture is 88px wide below SM and 120px from SM."},
    "states": {"na": "The strip has no states of its own. The <a href=\"add-to-plans-button.html\">add button</a> has its own, and ⋯ is open or closed. Loading shows two 128px blocks."},
    "responsive": ["Below LG the strips stack with a 12px gap.", "From LG two equal columns; a single pick takes half.", "Long titles and venues are cut with an ellipsis."],
    "theming": "The strip sits on <code>--color-bg-subtle</code>; the menu on <code>--color-bg-surface</code> with <code>--shadow-3</code>.",
    "a11y": {"role": "An <code>article</code> labelled by its title; ⋯ opens a <code>menu</code> of <code>menuitem</code>s.",
             "keys": [("Tab", "Picture, title, add button, ⋯."), ("Escape", "Closes the menu; focus returns to ⋯."), ("Arrow keys", "Move between menu items.")], "focus": RING,
             "labelling": "\"Why it fits:\" prefixes the reason for screen readers; the facts carry hidden \"When:\", \"Price:\" and \"Travel:\".",
             "contrast": [("Facts", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Title", "--color-fg-default", "--color-bg-subtle", 4.5)],
             "motion": "The menu fades without scaling under reduced motion.", "touch": "Every control is at least 44px."},
    "content": ["The heading is \"Two good things today, {name}.\" or \"One good thing today, {name}.\"", "Facts read \"11:00 AM – 11:45 AM\", \"Free\", \"6 min drive\".", "Never more than two strips."],
    "dos": [(box(CARD, "36rem"), "Keep one action on the strip.", box(CARD.replace("</div>\n          </div>", "<button class=\"btn btn--sm\">Share</button><button class=\"btn btn--sm\">Save</button></div></div>", 1), "36rem"), "Every action on the strip makes it a card again."),
            (box(MENU, "36rem") + '<div style="height: 22rem"></div>', "Put why it fits behind ⋯ and keep it.", box(CARD, "36rem"), "A pick with no reason anywhere is one Oggio cannot explain.")],
    "code": '<article class="pick-strip" aria-labelledby="pick-1">…</article>',
    "classes": [(".today-picks / --one", "The grid of one or two strips."), (".pick-strip", "One strip."), (".pick-strip__art / __body / __facts / __title / __where / __foot / __note", "Its parts."),
                (".pick-menu / __why / __check / __items / __item", "The menu behind ⋯."), (".round-button", "⋯: a 32px circle in a 44px target."), (".today-line", "The line under the picks.")],
    "sources": ["pages/today/default", "pages/today/one", "pages/today/menu"], "drift": "The app still shows the full pick card until the Today refresh (#797) is built.",
}

# ------------------------------------------------------------------ chip-row ----
chip_row = {
    "slug": "chip-row", "name": "Chip row", "group": "Inputs",
    "lead": "A single-choice row of pill chips that narrows what Today shows: a vibe, or a time in the week.",
    "native": "A <code>role=\"group\"</code> of <code>&lt;button aria-pressed&gt;</code>",
    "overview": "<p>Use it on Today for \"Pick your vibe\" and \"When\" (L2-415). One chip is chosen at a time. The vibe row always has one chosen, starting with All. "
                "The When row starts with none, and pressing the chosen chip again clears it. Below MD the row scrolls sideways to the screen edges; from MD it wraps.</p>",
    "anatomy": {"figure": box(WHEN, "40rem"), "callouts": [(8, 50), (30, 50), (62, 50)],
                "parts": [("Label", "Date icon and \"When\", only on the When row."), ("Chip", "36px pill in a 44px target."), ("Chosen", "Ink with cream text.")]},
    "variants": [{"title": "Vibe", "html": box(VIBE, "60rem"), "caption": "All is chosen at first.",
                  "code": '<div class="chip-row" role="group" aria-label="Vibe">\n  <button class="chip" type="button" aria-pressed="true">All</button>\n  …\n</div>'},
                 {"title": "Vibe, Outdoors chosen", "html": box(VIBE_ON, "60rem"), "caption": "One chip at a time."},
                 {"title": "When", "html": box(WHEN, "40rem"), "caption": "Led by the date icon and \"When\"; nothing chosen at first."},
                 {"title": "Nothing left", "html": box(NOMATCH, "40rem"), "caption": "What Today shows when the chips leave no row."}],
    "sizes": {"na": "One size: 36px high, 14px semibold."},
    "states": {"note": "Rest is outlined; hover tints; chosen is ink.", "columns": [("Rest", ""), ("Hover", "data-state=\"hover\""), ("Chosen", "aria-pressed=\"true\"")],
               "rows": [("Chip", '<div class="chip-row" style="margin: 0; padding: 0"><button class="chip" type="button" {s}>Outdoors</button></div>')]},
    "responsive": ["Below MD one line that scrolls sideways, bleeding to the screen edges.", "From MD the chips wrap."],
    "theming": "Rest uses the chip tokens; chosen uses <code>--color-bg-inverse</code> and <code>--color-fg-inverse</code>.",
    "a11y": {"role": "A <code>group</code> named \"Vibe\" or \"When\" of toggle buttons.", "keys": [("Tab", "Each chip is a stop."), ("Space, Enter", "Chooses it.")], "focus": RING,
             "labelling": "The group's name says what it narrows. Each chip says its value; <code>aria-pressed</code> says which is chosen.",
             "contrast": [("Chosen chip", "--color-fg-inverse", "--color-bg-inverse", 4.5), ("Rest chip", "--color-fg-default", "--color-bg-surface", 4.5)],
             "motion": "Colour changes only.", "touch": "A 44px target around each 36px chip."},
    "content": ["Vibes: All, Outdoors, Animals, Creative, Culture, Music, Active, Free, Little ones.", "When: Today, This weekend, This week."],
    "dos": [(box(VIBE_ON, "60rem"), "One chosen chip.", box(VIBE_ON.replace('aria-pressed="false"', 'aria-pressed="true"', 2), "60rem"), "Several chosen reads as a filter that adds up, which it does not.")],
    "code": '<div class="chip-row" role="group" aria-label="Vibe">…</div>',
    "classes": [(".chip-row / --when", "The row."), (".chip-row__label", "The When label."), (".chip", "Each chip, as the <a href=\"chip.html\">chip</a>."), (".today-nomatch", "The panel when nothing is left.")],
    "sources": ["pages/today/default", "pages/today/vibe", "pages/today/no-match"], "drift": "Not built in the app yet (#797).",
}

# --------------------------------------------------------------- poster-card ----
poster_card = {
    "slug": "poster-card", "name": "Poster card", "group": "Oggio",
    "lead": "A tall 2:3 poster for every Today carousel, with a heart to save and ⋯ for Not interested.",
    "native": "A <code>&lt;div&gt;</code> holding one <code>&lt;a&gt;</code> and two buttons",
    "overview": "<p>Every Today carousel and the Top 10 use it (L2-136, L2-137, L2-416). The picture, title, day and start, and venue and price form one link to the event's page. "
                "The heart and ⋯ sit outside the link, each its own 44px stop. \"New\" marks an event with no Oggio score yet. "
                "In the Top 10 a large rank numeral sits over the bottom-left corner, hidden from screen readers, which hear \"{n}. {title}\".</p>",
    "anatomy": {"figure": box(POSTER, "14rem"), "callouts": [(84, 8), (12, 60), (40, 82), (40, 92), (92, 80)],
                "parts": [("Heart", "36px circle in a 44px target; saves the event."), ("Rank", "Top 10 only; 64, 76 or 88px with a cream stroke."),
                          ("Title", "Up to two lines."), ("Day and start, venue and price", "The price in bold."), ("⋯", "Not interested.")]},
    "variants": [{"title": "Ranked", "html": box(POSTER, "14rem"), "caption": "In the Top 10.",
                  "code": '<div class="poster">\n  <a class="poster__link" href="…" aria-label="1. Dinosaur gallery tour, Today 1:30 PM, …">…</a>\n  <span class="poster__tools"><button class="poster__save" aria-pressed="false">…</button><button class="round-button poster__more">…</button></span>\n</div>'},
                 {"title": "In a carousel", "html": box(POSTER_PLAIN, "14rem"), "caption": "No rank."},
                 {"title": "Top 10 row", "html": box(TOP10, "72rem"), "caption": "Ranked for the household; See all opens Ahead."},
                 {"title": "A carousel", "html": box(ROW, "72rem"), "caption": "About 2.2 across on a phone, 3.25 from SM and 5.25 from LG; edge chevrons from MD."}],
    "sizes": {"na": "The card takes the width the row gives it; the picture is always 2:3."},
    "states": {"na": "The heart is unpressed, busy or pressed (saved). The picture scales to 103% on hover, not with reduced motion."},
    "responsive": ["The rank grows from 64px to 76px at SM and 88px at LG.", "The row's gaps are 12, 16 and 20px."],
    "theming": "The picture frame is <code>--color-bg-subtle</code>; the heart and New sit on <code>--color-bg-surface</code>; a saved heart is <code>--color-fg-accent</code>.",
    "a11y": {"role": "A link and two buttons.", "keys": [("Tab", "Link, heart, ⋯.")], "focus": RING,
             "labelling": "The link's name is \"{title}, {day} {start}, {n}-minute drive, {price}, {venue}\" and the score; ranked cards start \"{n}. \".",
             "contrast": [("Facts", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Rank", "--color-fg-default", "--color-bg-canvas", 3)],
             "motion": "The hover scale is removed under reduced motion.", "touch": "Each target is at least 44px."},
    "content": ["Day and start: \"Today · 1:30 PM\", \"Sun 14 Jun · 12:30 PM\".", "Venue and price: \"Rideau Hall grounds · Free\"."],
    "dos": [(box(POSTER, "14rem"), "Keep the heart and ⋯ outside the link.", box(POSTER.replace('</a><span class="poster__tools">', '<span class="poster__tools">').replace('</span></div>', '</span></a></div>', 1), "14rem"), "A button inside a link is two controls in one stop.")],
    "code": '<div class="poster">…</div>',
    "classes": [(".carousel--poster / --top", "The row of posters."), (".carousel__see", "See all."), (".carousel__edge", "The edge chevrons."),
                (".poster / __link / __art / __img / __new / __rank / __text / __title / __when / __where / __tools / __save / __more", "The card."), (".poster-skeletons", "Five 2:3 placeholders.")],
    "sources": ["pages/today/default", "pages/today/vibe", "pages/today/loading"], "drift": "Not built in the app yet (#797).",
}

# ------------------------------------------------------------ top-navigation ----
top_navigation = {
    "slug": "top-navigation", "name": "Top navigation", "group": "Navigation",
    "lead": "The header of every family page: wordmark, the four destinations as pills from MD, and a slot for the date or the avatar.",
    "native": "A <code>&lt;header&gt;</code> holding a <code>&lt;nav&gt;</code> and links",
    "overview": "<p>It replaces the sidebar from 768px, as the Today design draws it. Below 768px the header keeps only the wordmark and the slot, and the four tabs stay in the "
                "<a href=\"bottom-navigation.html\">bottom bar</a>, so only one <code>nav</code> named Primary is exposed at a time. The header scrolls with the page. "
                "A signed-in family has the <a href=\"account-avatar.html\">avatar</a> at the end of the slot; a household with no account has none. The Oggio Admin shell keeps its <a href=\"sidebar-navigation.html\">sidebar</a>.</p>",
    "anatomy": {"figure": box(TOP, "60rem"), "callouts": [(8, 40), (50, 40), (93, 40)],
                "parts": [("Wordmark", "Links to Today."), ("Pills", "The current one has the lilac surface and a heavier icon."), ("Right slot", "The date on Today; the avatar when signed in.")]},
    "variants": [{"title": "Anonymous household", "html": box(TOP, "60rem"), "caption": "The date on Today, no avatar.",
                  "code": '<header class="app__top">\n  <div class="app__top-inner">\n    <a class="wordmark" …>oggi</a>\n    <nav class="top-nav" aria-label="Primary"><ul><li><a href="/today" aria-current="page">…Today</a></li>…</ul></nav>\n    <span class="app__top-end">…</span>\n  </div>\n</header>'},
                 {"title": "Signed in", "html": box(TOP_SIGNED, "60rem"), "caption": "The avatar follows the date."},
                 {"title": "Below MD", "html": box(TOP, "24rem") + box(BOTTOM, "24rem"), "caption": "Wordmark and slot; the tabs are in the bottom bar."}],
    "sizes": {"na": "Pills are 44px tall; the wordmark is 30px."},
    "states": {"note": "Hover tints the pill; current is the lilac pill and <code>aria-current=\"page\"</code>.", "columns": [("Rest", ""), ("Hover", "data-state=\"hover\""), ("Current", "aria-current=\"page\"")],
               "rows": [("Pill", '<nav class="top-nav"><ul><li><a href="#" {s}>Plans</a></li></ul></nav>')]},
    "responsive": ["Below MD the <code>.top-nav</code> is <code>display: none</code>.", "The date stays on one line. Where it doesn’t fit beside the pills, it moves below them with the avatar.", "The content, header and footer share one maximum width and are centred.", "Not sticky."],
    "theming": "Pills use <code>--color-accent-subtle</code> for the current one and 60% of it on hover; the hairline under the header is <code>--color-border-default</code>.",
    "a11y": {"role": "<code>nav aria-label=\"Primary\"</code> with a list of links.", "keys": [("Tab", "Wordmark, the four tabs, the avatar.")], "focus": RING,
             "labelling": "Icons are decorative; the wordmark link is \"Oggio, Today\". The avatar is \"My account\".",
             "contrast": [("Current pill", "--color-fg-default", "--color-accent-subtle", 4.5), ("Pill", "--color-fg-muted", "--color-bg-canvas", 4.5)], "motion": "Colour fades over <code>--duration-fast</code>.", "touch": "Pills are at least 44px tall."},
    "content": ["One word per tab; the same order as the bottom bar.", "The date reads \"Saturday 13 June\"."],
    "dos": [(box(TOP, "60rem"), "One current pill.", box(TOP.replace('<a href="#">', '<a href="#" aria-current="page">'), "60rem"), "Two current pills leave the person unsure."),
            (box(TOP, "60rem"), "Keep the same four tabs signed in or not.", box(TOP.replace("Household", "My account"), "60rem"), "My Account is the avatar, not a tab.")],
    "code": '<header class="app__top">…</header>',
    "classes": [(".app__top / __top-inner / __top-end", "The header."), (".top-nav", "The pills, from MD."), (".app__date", "The date."), (".app__foot", "Household line and appearance switch, from MD.")],
    "sources": ["pages/today/default", "pages/today/signed-in", "pages/plans/default"], "drift": "none.",
}

# -------------------------------------------------------- add-to-plans-button ----
add_button = {
    "slug": "add-to-plans-button", "name": "Add to plans button", "group": "Actions",
    "lead": "The compact pill at the foot of a pick strip that puts the outing in today's plans.",
    "native": "A <code>&lt;button type=\"button\"&gt;</code>",
    "overview": "<p>The design draws the idle button only. Adding, added, clash and failed are assumptions, built from the plan rules: a today plan is a one-off plan that blocks its time until midnight. "
                "Added is a pressed toggle, so pressing it again removes the plan. A clash disables the button and says what it overlaps.</p>",
    "anatomy": {"figure": box(IDLE, "22rem"), "callouts": [(14, 50), (50, 50)], "parts": [("Plus icon", "Decorative."), ("Label", "\"Add to today’s plans\", then the event title, hidden.")]},
    "variants": [{"title": "Idle", "html": box(IDLE, "22rem"), "caption": "Ink with cream text, a 32px pill inside a 44px target.", "code": '<button class="pill-button" type="button">…Add to today’s plans<span class="visually-hidden">: Animal tales storytime</span></button>'},
                 {"title": "Adding", "html": box(BUSY, "22rem"), "caption": "Busy and disabled."},
                 {"title": "Added", "html": box(ADDED, "22rem"), "caption": "The leaf wash with a check; <code>aria-pressed=\"true\"</code>."},
                 {"title": "Clash", "html": box(CLASH + CLASH_NOTE, "22rem"), "caption": "Disabled; the note says what it overlaps."},
                 {"title": "Failed", "html": box(FAILED_ALERT + FAILED, "22rem"), "caption": "An alert above, and Try again."}],
    "sizes": {"na": "One size: 32px high inside a 44px target."},
    "states": {"na": "Idle, adding, added, clash and failed are shown above; hover lightens, press scales to 98% (not with reduced motion)."},
    "responsive": ["As wide as its label at every width."], "theming": "Ink and cream use <code>--color-bg-inverse</code>; added uses <code>--color-success-bg</code> and <code>--color-success-fg</code>.",
    "a11y": {"role": "A button; added is a toggle with <code>aria-pressed</code>.", "keys": [("Space, Enter", "Presses it.")], "focus": RING,
             "labelling": "The visible label is first in the name; the event title follows it. Results are announced once by the toast region.",
             "contrast": [("Label", "--color-fg-inverse", "--color-bg-inverse", 4.5), ("Added", "--color-success-fg", "--color-success-bg", 4.5)], "motion": "The press scale is removed under reduced motion.", "touch": "A 44px target."},
    "content": ["\"Add to today’s plans\", \"Adding…\", \"In today’s plans\", \"Clashes with your plans\", \"Try again\".", "Clash note: \"It overlaps {title}, {start} – {end}.\""],
    "dos": [(box(ADDED, "22rem"), "Show the added state on the same button.", box(IDLE.replace("Add to today’s plans", "Added!"), "22rem"), "A label that stays \"Add\" after adding invites a second tap."),
            (box(CLASH + CLASH_NOTE, "22rem"), "Say what a clash overlaps.", box(CLASH, "22rem"), "A disabled button with no reason is a dead end.")],
    "code": '<button class="pill-button" type="button">…</button>',
    "classes": [(".pill-button", "The button; <code>aria-pressed=\"true\"</code> once added."), (".pick-strip__note", "The clash line."), (".add-plan__alert", "The failure alert.")],
    "sources": ["pages/today/default", "pages/today/adding", "pages/today/added", "pages/today/clash", "pages/today/add-failed"],
    "drift": "The app still draws the 52px full-width button until the Today refresh (#797) is built.",
}

COMPONENTS = [pick_strip, chip_row, poster_card, top_navigation, add_button]
