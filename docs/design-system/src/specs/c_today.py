"""Components of the Today design (L2-236 to L2-243): the swipeable picks, the top navigation and the add button.

Specimens are lifted from built mocks with mockparts.part(). Source: Magic Patterns project "Curated Family Events", design Today.
The design draws a scroll-snap row, a header with pills and one idle button; every other state is an assumption (L2-240).
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."


def box(markup, width="40rem"):
    return f'<div class="ds-block ds-force" style="max-width: {width}">{markup}</div>'


STRIP = part("pages/today/default", "pick-swiper", 0)
STRIP_ONE = part("pages/today/one", "pick-swiper", 0)
CARD = part("pages/today/default", "pick-card", 0)
TOP = part("pages/today/default", "app__top", 0)
TOP_SIGNED = part("pages/today/signed-in", "app__top", 0)
BOTTOM = part("pages/today/default", "bottom-nav", 0)
IDLE = part("pages/today/default", "add-plan", 0)
BUSY = part("pages/today/adding", "add-plan", 0)
ADDED = part("pages/today/added", "add-plan", 0)
CLASH = part("pages/today/clash", "add-plan", 1)
CLASH_NOTE = part("pages/today/clash", "add-plan__note", 0)
FAILED_ALERT = part("pages/today/add-failed", "add-plan__alert", 0)
FAILED = part("pages/today/add-failed", "add-plan", 0)

# --------------------------------------------------------------- pick-swiper ----
pick_swiper = {
    "slug": "pick-swiper", "name": "Pick swiper", "group": "Oggio",
    "lead": "Today's one or two picks as a row of cards that snaps as it scrolls, with the next card peeking at the edge.",
    "native": "A <code>&lt;section&gt;</code> that scrolls sideways, holding <code>&lt;article&gt;</code> cards",
    "overview": "<p>Use it once on Today, under the heading. On a phone each <a href=\"pick-card.html\">pick card</a> is 86% wide, so a sliver of the second shows and invites a swipe. "
                "From SM two cards sit side by side and nothing needs scrolling. It has no dots, no arrows and no autoplay: the peek is the only hint. "
                "A keyboard moves with Tab through each card's controls, and focus scrolls the card into view. "
                "The row is not a tab stop, so there is nothing to get trapped in.</p>",
    "anatomy": {"figure": box(STRIP, "24rem"), "callouts": [(4, 30), (92, 30), (50, 96)],
                "parts": [("Active card", "Its leading edge snaps to the page margin."), ("Peek", "The next card, cut by the screen edge."), ("Row", "<code>.pick-swiper</code>: mandatory x snap, no scrollbar.")]},
    "variants": [{"title": "Two picks", "html": box(STRIP, "60rem"), "caption": "Phones scroll; from SM both show.",
                  "code": '<section class="pick-swiper" aria-label="Today’s picks">\n  <article class="pick-card" aria-labelledby="pick-1">…</article>\n  <article class="pick-card" aria-labelledby="pick-2">…</article>\n</section>'},
                 {"title": "One pick", "html": box(STRIP_ONE, "60rem"), "caption": "One full-width card, at most 36rem from SM and 48rem from LG; nothing to scroll."}],
    "sizes": {"na": "Card width, not size, changes: 86% on a phone, half from SM, two columns of image and text from LG."},
    "states": {"na": "The row has no states of its own. Each card's button has its own (<a href=\"add-to-plans-button.html\">add button</a>). Loading shows skeleton cards of the same shape."},
    "responsive": ["Below SM: 86% cards, the first lined up with the 20px margin, scroll-snap start.", "From SM: two cards of <code>calc(50% - 8px)</code>.", "From LG: image 42% at the left of each card.",
                   "The row bleeds to both screen edges with negative margin and matching padding."],
    "theming": "No surface of its own; the card art sits on <code>--color-accent-subtle</code>.",
    "a11y": {"role": "A labelled region (\"Today’s picks\") of articles. Off-screen cards stay in the accessibility tree.",
             "keys": [("Tab", "Moves through the first card's controls, then the second's; focus scrolls its card into view."), ("Arrow keys", "Do nothing special; there are no shortcuts.")], "focus": RING,
             "labelling": "Each article is named by its title. The page's <code>h1</code> says how many picks there are.",
             "contrast": [("Meta text", "--color-fg-muted", "--color-bg-canvas", 4.5)], "motion": "Smooth scrolling only without <code>prefers-reduced-motion</code>; nothing moves by itself.",
             "touch": "Swipe or trackpad; every control is at least 44px."},
    "content": ["The heading is \"Two good things today, {name}.\" or \"One good thing today, {name}.\"", "Never more than two cards."],
    "dos": [(box(STRIP, "24rem"), "Let the next card peek so a swipe is discoverable.", box(STRIP.replace('class="pick-swiper"', 'class="pick-swiper" style="padding-inline-end: 0"').replace("pick-card", "pick-card\" style=\"width:100%"), "24rem"), "A full-width card hides that there is a second pick."),
            (box(STRIP, "24rem"), "Keep one clear way in for a keyboard: Tab through the cards.", box(STRIP.replace("<section", "<section tabindex=\"0\""), "24rem"), "A focusable row adds a stop that does nothing.")],
    "code": '<section class="pick-swiper" aria-label="Today’s picks">…</section>',
    "classes": [(".pick-swiper", "The scrolling row; <code>--one</code> for a single pick."), (".pick-card", "One card.")],
    "sources": ["pages/today/default", "pages/today/second", "pages/today/one"], "drift": "none. The shipped Today has a lead pick and a compact second card; the design replaces both.",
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
    "lead": "The full-width button at the foot of a pick that puts the outing in today's plans.",
    "native": "A <code>&lt;button type=\"button\"&gt;</code>",
    "overview": "<p>The design draws the idle button only. Adding, added, clash and failed are assumptions, built from the plan rules: a today plan is a one-off plan that blocks its time until midnight. "
                "Added is a pressed toggle, so pressing it again removes the plan. A clash disables the button and says what it overlaps.</p>",
    "anatomy": {"figure": box(IDLE, "22rem"), "callouts": [(14, 50), (50, 50)], "parts": [("Plus icon", "Decorative."), ("Label", "\"Add to today’s plans\", then the event title, hidden.")]},
    "variants": [{"title": "Idle", "html": box(IDLE, "22rem"), "caption": "Strong ink, white text, 56px high.", "code": '<button class="btn btn--primary add-plan" type="button">…Add to today’s plans<span class="visually-hidden">: Animal tales storytime</span></button>'},
                 {"title": "Adding", "html": box(BUSY, "22rem"), "caption": "Busy and disabled."},
                 {"title": "Added", "html": box(ADDED, "22rem"), "caption": "Outlined, with a check; <code>aria-pressed=\"true\"</code>."},
                 {"title": "Clash", "html": box(CLASH + CLASH_NOTE, "22rem"), "caption": "Disabled; the note says what it overlaps."},
                 {"title": "Failed", "html": box(FAILED_ALERT + FAILED, "22rem"), "caption": "An alert above, and Try again."}],
    "sizes": {"na": "One size: 56px high, full width of its card."},
    "states": {"na": "Idle, adding, added, clash and failed are shown above; hover lightens, press scales to 98% (not with reduced motion)."},
    "responsive": ["Full width of the card at every width."], "theming": "Ink and white follow the button tokens; added uses a surface with a control border.",
    "a11y": {"role": "A button; added is a toggle with <code>aria-pressed</code>.", "keys": [("Space, Enter", "Presses it.")], "focus": RING,
             "labelling": "The visible label is first in the name; the event title follows it. Results are announced once by the toast region.",
             "contrast": [("Label", "--color-fg-on-accent", "--color-accent", 4.5)], "motion": "The press scale is removed under reduced motion.", "touch": "56px high."},
    "content": ["\"Add to today’s plans\", \"Adding…\", \"In today’s plans\", \"Clashes with your plans\", \"Try again\".", "Clash note: \"It overlaps {title}, {start} – {end}.\""],
    "dos": [(box(ADDED, "22rem"), "Show the added state on the same button.", box(IDLE.replace("Add to today’s plans", "Added!"), "22rem"), "A label that stays \"Add\" after adding invites a second tap."),
            (box(CLASH + CLASH_NOTE, "22rem"), "Say what a clash overlaps.", box(CLASH, "22rem"), "A disabled button with no reason is a dead end.")],
    "code": '<button class="btn btn--primary add-plan" type="button">…</button>',
    "classes": [(".add-plan", "The button; <code>--added</code> for the outlined state."), (".add-plan__note", "The clash line."), (".add-plan__alert", "The failure alert.")],
    "sources": ["pages/today/default", "pages/today/adding", "pages/today/added", "pages/today/clash", "pages/today/add-failed"],
    "drift": "none. The shipped Today has no add button; its states beyond idle are assumptions open to change.",
}

COMPONENTS = [pick_swiper, top_navigation, add_button]
