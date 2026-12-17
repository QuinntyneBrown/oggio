"""Navigation and container components."""
from kit import icon, wordmark
from mockparts import part

X = icon("x")
PLUS = icon("plus")
CLOCK = icon("clock")
LOCK = icon("lock")
CHECK = icon("check")
BACK = icon("arrow-left")
CHEV = icon("chevron-right")
DOWN = icon("chevron-down", "icon person-card__chev")
INFO = icon("info")
TRASH = icon("trash")

DEFAULT, HOVER, FOCUS, ACTIVE = ("Default", ""), ("Hover", 'data-state="hover"'), ("Focus", 'data-state="focus"'), ("Active", 'data-state="active"')
CURRENT = ("Current", 'aria-current="page"')
LINK_STATES = [DEFAULT, HOVER, FOCUS, ACTIVE, CURRENT]
BTN_STATES = [DEFAULT, HOVER, FOCUS, ACTIVE, ("Disabled", "disabled"), ("Busy", 'aria-busy="true" disabled')]

FOCUS_TEXT = "A 2px <code>--color-focus-ring</code> outline with a 2px offset, on <code>:focus-visible</code>."
REDUCED = "Reduced motion cuts transitions and animations to 0.01ms."
THEME = "Reads semantic colour tokens only, so dark theme needs no extra rules."
TAB_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."),
            ("<kbd>Enter</kbd>", "Follows the focused link.")]


def block(html):
    return f'<div class="ds-block">{html}</div>'


def contain(html, height="20rem"):
    return f'<div class="ds-block"><div class="ds-contain ds-force" style="height: {height}">{html}</div></div>'


# ------------------------------------------------------------------ top bar ----
APP_TOP = '<header class="app__top">' + wordmark("", "#") + '</header>'
TOPBAR_LINKS = ('<nav class="topbar__nav" aria-label="Primary {n}"><a class="nav-link" href="#" aria-current="page">Today</a>'
                '<a class="nav-link" href="#">Ahead</a><a class="nav-link" href="#">Plans</a><a class="nav-link" href="#">Household</a></nav>')
TOPBAR = ('<header class="topbar"><a class="topbar__brand" href="#">Oggio</a>' + TOPBAR_LINKS +
          '<span class="topbar__spacer"></span><button class="btn btn--ghost btn--sm topbar__menu" type="button" aria-expanded="false" aria-controls="menu-{n}">Menu</button></header>'
          '<div id="menu-{n}" hidden></div>')
TOPBAR_SEARCH = ('<header class="topbar"><a class="topbar__brand" href="#">Oggio</a>'
                 '<div class="search"><label class="visually-hidden" for="q-{n}">Search picks</label><input class="input" id="q-{n}" type="search" placeholder="Search picks"></div>'
                 '<button class="btn btn--primary btn--sm" type="button">Add<span class="visually-hidden"> a weekly plan</span></button></header>')

top_bar = {
    "slug": "top-bar", "name": "Top bar", "group": "Navigation",
    "lead": "The header: the wordmark on phones in the app, or a full bar with links and actions.",
    "native": "Native <code>&lt;header&gt;</code> and <code>&lt;nav&gt;</code>",
    "overview": "<p>Every app screen uses the compact header, <code>.app__top</code>: the wordmark alone, below 768px. From there the "
                "<a href=\"sidebar-navigation.html\">side rail</a> carries the brand. <code>.topbar</code> is the core-set sticky bar for a layout "
                "without a rail; no mock uses it.</p><ul><li><b>Compact</b>: brand, optionally <code>.app__date</code>.</li>"
                "<li><b>Bar</b>: brand, links, spacer, menu button or actions.</li></ul>",
    "anatomy": {
        "figure": contain(TOPBAR, "5rem"),
        "callouts": [(6, 40), (30, 40), (93, 40)],
        "parts": [("Brand", "A link home. The compact header uses the <a href=\"footer.html\">wordmark</a> link labelled “Oggio, Today”."),
                  ("Links", "<code>.topbar__nav</code>, shown from 768px."),
                  ("Menu or actions", "<code>.topbar__menu</code> hides from 992px; place actions after <code>.topbar__spacer</code>.")],
    },
    "variants": [
        {"title": "Compact (mobile)", "html": contain(APP_TOP + '<div class="app__main"><h1 class="page-title">Every week</h1></div>', "12rem"),
         "caption": "What the mocks use. It scrolls away with the page.", "code": APP_TOP},
        {"title": "With links and menu", "html": contain(TOPBAR, "6rem"), "caption": "Sticky, on the surface colour, with a hairline below."},
        {"title": "With search and an action", "html": contain(TOPBAR_SEARCH, "6rem"), "caption": "The search field takes the free width."},
    ],
    "sizes": {"na": "One height: at least <code>--layout-topbar-height</code> (56px)."},
    "states": {"note": "The bar has no state of its own; these are the controls inside it.",
               "columns": LINK_STATES[:4] + [("Current / expanded", 'aria-current="page" aria-expanded="true"')],
               "rows": [("Nav link", '<a class="nav-link" href="#" {s}>Ahead</a>'),
                        ("Menu button", '<button class="btn btn--ghost btn--sm" type="button" {s}>Menu</button>'),
                        ("Brand", '<a class="topbar__brand" href="#" {s}>Oggio</a>')],
               "extra": "<p>Active has a visual change on the button only. Current and expanded are set together here; each control uses one of them.</p>"},
    "responsive": ["<code>.app__top</code> is hidden from 768px.", "<code>.topbar__nav</code> appears from 768px; <code>.topbar__menu</code> hides from 992px, so both show between the two.",
                   "Side padding follows <code>--layout-margin</code>."],
    "theming": THEME,
    "a11y": {
        "role": "<code>&lt;header&gt;</code> landmark; links sit in <code>&lt;nav aria-label&gt;</code>. A menu button sets <code>aria-expanded</code> and <code>aria-controls</code>; opening the menu needs script.",
        "keys": TAB_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd>", "On the menu button, toggles the menu.")],
        "focus": FOCUS_TEXT, "labelling": "The brand link says where it goes (“Oggio, Today”). The search field has a visually hidden label.",
        "contrast": [("Brand on bar", "--color-fg-default", "--color-bg-surface", 4.5), ("Link on bar", "--color-fg-muted", "--color-bg-surface", 4.5),
                     ("Current link", "--color-fg-accent", "--color-accent-subtle", 4.5)],
        "motion": "Link colour fades over <code>--duration-fast</code>. " + REDUCED,
        "touch": "Links and buttons are at least 44px tall.",
    },
    "content": ["Use the four product names: Today, Ahead, Plans, Household.", "Name the menu button “Menu”; do not rely on an unlabelled glyph."],
    "dos": [
        (contain(APP_TOP, "5rem"), "On phones keep only the brand; destinations live in the bottom bar.",
         contain('<header class="app__top">' + wordmark("", "#") + '<nav aria-label="Extra {n}"><a class="nav-link" href="#">Today</a><a class="nav-link" href="#">Plans</a></nav></header>', "5rem"),
         "Do not repeat the bottom bar’s links in the header."),
        ('<a class="nav-link" href="#" aria-current="page">Plans</a>', "Mark the current page with <code>aria-current</code>.",
         '<a class="nav-link" href="#">Plans (current)</a>', "Do not spell the state out in the label."),
    ],
    "code": '<header class="topbar">\n  <a class="topbar__brand" href="#">Oggio</a>\n  <nav class="topbar__nav" aria-label="Primary">…</nav>\n  <span class="topbar__spacer"></span>\n  <button class="btn btn--ghost btn--sm topbar__menu" type="button" aria-expanded="false" aria-controls="menu">Menu</button>\n</header>',
    "classes": [(".app__top", "Compact phone header."), (".app__date", "Muted date label."), (".topbar", "Sticky bar."), (".topbar__brand / __nav / __spacer / __menu", "Parts."), (".topbar .search", "Flexible search field.")],
    "tokens": ["--layout-topbar-height"],
    "sources": ["pages/today/default", "pages/plans/default", "pages/household/default"],
}

# ------------------------------------------------------------------ sidebar ----
def rail(current="Today"):
    items = [("home", "Today"), ("calendar", "Ahead"), ("repeat", "Plans"), ("users", "Household")]
    links = "".join(f'<a href="#"{" aria-current=" + chr(34) + "page" + chr(34) if n == current else ""}>{icon(i)}{n}</a>' for i, n in items)
    return ('<div class="adm"><aside class="app__side" style="width: 14rem"><div class="app__brand">' + wordmark("lg", "#") + '</div>'
            f'<nav class="side-nav" aria-label="Primary {{n}}">{links}</nav><p class="app__household">Maya’s household · Ottawa</p></aside></div>')


GROUPED = ('<aside class="sidebar" style="width: 14rem" aria-label="Household sections {n}"><nav class="stack stack--sm" aria-label="Grouped {n}">'
           '<p class="sidebar__group">Family</p><a class="nav-link" href="#" aria-current="page">' + icon("users") + 'Household</a>'
           '<a class="nav-link" href="#">' + icon("repeat") + 'Plans <span class="badge badge--count" aria-label="3 weekly plans">3</span></a>'
           '<details><summary class="sidebar__group">Picks</summary><a class="nav-link" href="#">' + icon("home") + 'Today</a></details></nav></aside>')

sidebar = {
    "slug": "sidebar-navigation", "name": "Sidebar navigation", "group": "Navigation",
    "lead": "The left rail from 768px: wordmark, four destinations and whose household this is.",
    "native": "Native <code>&lt;nav&gt;</code> and links",
    "overview": "<p><b>The family app no longer uses it:</b> the Today design replaces the sidebar with the <a href=\"top-navigation.html\">top navigation</a>. Only the Oggio Admin shell keeps the rail, from 768px, in place of its <a href=\"bottom-navigation.html\">bottom bar</a>. The mocks use <code>.side-nav</code> inside "
                "<code>.app__side</code>. <code>.sidebar</code> with <code>.nav-link</code> is the core-set version for grouped lists.</p>",
    "anatomy": {
        "figure": contain(rail(), "22rem"),
        "callouts": [(20, 10), (20, 34), (30, 90)],
        "parts": [("Brand", "The large wordmark, linking to Today."), ("Destinations", "Icon and label; the current one sits on a raised, outlined pill and its icon stroke thickens."),
                  ("Household line", "Pushed to the bottom in small muted text.")],
    },
    "variants": [
        {"title": "App rail", "html": contain(rail("Plans"), "22rem"), "caption": "The product rail."},
        {"title": "Grouped, with a badge and a collapsible group", "html": contain(GROUPED, "20rem"),
         "caption": "<code>&lt;details&gt;</code> collapses a group. There is no icon-only collapsed mode."},
    ],
    "sizes": {"na": "One size; the rail is 224px wide, 256px from 1200px."},
    "states": {"note": "Links cannot be disabled; leave out a destination instead. Active has no style of its own.",
               "columns": LINK_STATES,
               "rows": [("Rail link", '<div class="side-nav" style="margin-top: 0"><a href="#" {s}>' + icon("repeat") + 'Plans</a></div>'),
                        ("Nav link", '<a class="nav-link" href="#" {s}>' + icon("repeat") + 'Plans</a>')],
               "extra": "<p><b>Expanded</b> applies to a group: <code>&lt;details open&gt;</code>.</p>"},
    "responsive": ["<code>.app__side</code> is hidden below 768px and sticky at full height above.", "<code>.sidebar</code> is hidden below 992px unless <code>data-open=\"true\"</code>; a script must toggle it."],
    "theming": "The rail has its own surface, <code>--color-bg-rail</code>, and hover colour, <code>--color-bg-rail-hover</code>.",
    "a11y": {
        "role": "<code>&lt;nav aria-label=\"Primary\"&gt;</code> with links; <code>aria-current=\"page\"</code> on one.",
        "keys": TAB_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd>", "On a group summary, opens or closes it.")],
        "focus": FOCUS_TEXT, "labelling": "Labels are visible; icons are <code>aria-hidden</code>. Give a count badge an <code>aria-label</code> that says what it counts.",
        "contrast": [("Link on rail", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Current link", "--color-fg-default", "--color-bg-surface", 4.5),
                     ("Current nav link", "--color-fg-accent", "--color-accent-subtle", 4.5)],
        "motion": "Background and colour fade over <code>--duration-fast</code>. " + REDUCED,
        "touch": "Every link is at least 44px tall.",
    },
    "content": ["One word per destination, matching the bottom bar.", "Household line: name, then city."],
    "dos": [
        ('<div class="side-nav" style="margin-top: 0"><a href="#" aria-current="page">' + icon("home") + 'Today</a><a href="#">' + icon("calendar") + 'Ahead</a></div>',
         "Exactly one current destination.",
         '<div class="side-nav" style="margin-top: 0"><a href="#" aria-current="page">' + icon("home") + 'Today</a><a href="#" aria-current="page">' + icon("calendar") + 'Ahead</a></div>',
         "Two current pills leave the person unsure where they are."),
        ('<a class="nav-link" href="#">' + icon("users") + 'Household</a>', "Pair the icon with its word.",
         '<a class="nav-link" href="#" aria-label="Household">' + icon("users") + '</a>', "An icon alone is a guess."),
    ],
    "code": '<aside class="app__side">\n  <div class="app__brand">…wordmark…</div>\n  <nav class="side-nav" aria-label="Primary">\n    <a href="#" aria-current="page"><svg class="icon" aria-hidden="true">…</svg>Today</a>\n  </nav>\n  <p class="app__household">Maya’s household · Ottawa</p>\n</aside>',
    "classes": [(".app__side / .app__brand / .app__household", "Product rail."), (".side-nav", "Rail links."), (".sidebar", "Core-set rail; <code>data-open</code> shows it on small screens."),
                (".sidebar__group", "Group heading."), (".nav-link", "Link with hover and current styles."), ('aria-current="page"', "Current.")],
    "tokens": ["--color-bg-rail", "--layout-sidebar-width", "--layout-sidebar-width-xl"],
    "sources": ["pages/today/default", "pages/plans/default", "pages/household/default"],
}


# --------------------------------------------------------------- bottom nav ----
def bottom(current="Today", label="Primary {n}"):
    items = [("home", "Today"), ("calendar", "Ahead"), ("repeat", "Plans"), ("users", "Household")]
    lis = "".join(f'<li><a href="#"{" aria-current=" + chr(34) + "page" + chr(34) if n == current else ""}>{icon(i)}{n}</a></li>' for i, n in items)
    return f'<nav class="bottom-nav" aria-label="{label}"><ul>{lis}</ul></nav>'


bottom_nav = {
    "slug": "bottom-navigation", "name": "Bottom navigation", "group": "Navigation",
    "lead": "Four tabs fixed to the foot of the phone screen: Today, Ahead, Plans, Household.",
    "native": "Native <code>&lt;nav&gt;</code> and links",
    "overview": "<p>The phone’s primary navigation, below 768px; from 768px the <a href=\"top-navigation.html\">top navigation</a> carries the same four tabs. These are links between pages, not <a href=\"tabs.html\">ARIA tabs</a>. The bar always has four items: a signed-in family reaches My Account from the <a href=\"top-navigation.html\">avatar in the header</a>, not from a fifth tab. Labels are 13px.</p>",
    "anatomy": {
        "figure": contain(bottom(), "6rem"),
        "callouts": [(5, 30), (24, 30), (24, 75)],
        "parts": [("Bar", "Translucent <code>--color-bg-bar</code> with a blur and a hairline on top; pads for the safe area."),
                  ("Icon", "<code>--icon-size-nav</code>; thicker stroke when current."), ("Label", "11px semibold, always shown.")],
    },
    "variants": [{"note": "One arrangement; the current item changes.", "html": contain(bottom("Plans"), "6rem"),
                  "caption": "Current in full-strength ink, others subtle.", "code": bottom(label="Primary")}],
    "sizes": {"na": "One size; items are at least <code>--layout-nav-item</code> wide and 44px tall."},
    "states": {"note": "Links cannot be disabled. Active has no style of its own.", "columns": LINK_STATES,
               "rows": [("Item", contain('<div class="bottom-nav"><ul><li><a href="#" {s}>' + icon("calendar") + 'Ahead</a></li></ul></div>', "5rem"))]},
    "responsive": ["Hidden from 768px, where the side rail takes over.", "The list is centred and capped at <code>--layout-nav-max</code>.",
                   "<code>.app__main</code> reserves bottom padding so content is not hidden behind the bar."],
    "theming": "The bar colour has a light and a dark translucent value.",
    "a11y": {
        "role": "<code>&lt;nav aria-label=\"Primary\"&gt;</code> with a list of links and <code>aria-current=\"page\"</code>.",
        "keys": TAB_KEYS, "focus": FOCUS_TEXT, "labelling": "The visible word is the name; icons are <code>aria-hidden</code>.",
        "contrast": [("Item label", "--color-fg-subtle", "--color-bg-canvas", 4.5), ("Current label", "--color-fg-default", "--color-bg-canvas", 4.5)],
        "motion": "Colour fades over <code>--duration-fast</code>. " + REDUCED,
        "touch": "Each item is at least 44px tall.",
    },
    "content": ["One word per item.", "Keep the four items in the same order as the rail."],
    "dos": [
        (contain(bottom("Ahead"), "6rem"), "Four destinations, each named.",
         contain('<nav class="bottom-nav" aria-label="Icons {n}"><ul><li><a href="#" aria-label="Today">' + icon("home") + '</a></li><li><a href="#" aria-label="Ahead">' + icon("calendar") + '</a></li></ul></nav>', "6rem"),
         "Do not drop the labels."),
        (contain(bottom("Today"), "6rem"), "Use it only for places.",
         contain('<nav class="bottom-nav" aria-label="Mixed {n}"><ul><li><a href="#">' + icon("home") + 'Today</a></li><li><a href="#">' + TRASH + 'Delete</a></li></ul></nav>', "6rem"),
         "Actions, destructive ones above all, do not belong in navigation."),
    ],
    "code": bottom(label="Primary"),
    "classes": [(".bottom-nav", "Fixed bar."), ('aria-current="page"', "Current item.")],
    "sources": ["pages/today/default", "pages/plans/default", "pages/household/default"],
}

# --------------------------------------------------------------------- tabs ----
def tab(label, sel="false", extra=""):
    return f'<button class="tab" type="button" role="tab" aria-selected="{sel}" tabindex="{0 if sel == "true" else -1}"{extra}>{label}</button>'


TABS = ('<div class="ds-block"><div class="tabs" role="tablist" aria-label="Range {n}">'
        '<button class="tab" type="button" role="tab" id="t1-{n}" aria-controls="p-{n}" aria-selected="true">Next 7 days</button>'
        + tab("Next 30 days") + '</div><div id="p-{n}" role="tabpanel" aria-labelledby="t1-{n}" tabindex="0"><p>Picks for the week.</p></div></div>')


def tablist(inner):
    return block(f'<div class="tabs" role="tablist" aria-label="Picks {{n}}">{inner}</div>')


tabs = {
    "slug": "tabs", "name": "Tabs", "group": "Navigation",
    "lead": "Underlined tabs that switch panels on one page.",
    "native": "ARIA tabs pattern on <code>&lt;button&gt;</code>",
    "overview": "<p>Use tabs to swap panels without leaving the page. Core set: no mock uses them; the Ahead range switch is a "
                "<a href=\"segmented-control.html\">segmented control</a> of links. There is only the underline style, in one size.</p>",
    "anatomy": {
        "figure": TABS, "callouts": [(8, 20), (8, 44), (45, 44), (8, 75)],
        "parts": [("Tab", "At least 44px tall; muted until selected."), ("Indicator", "<code>--border-width-thick</code> accent bar under the selected tab."),
                  ("Rule", "Hairline along the whole list."), ("Panel", "The content the tab controls.")],
    },
    "variants": [
        {"title": "Underline", "html": TABS, "caption": "The only visual style.", "code": TABS.replace("{n}", "1")},
        {"title": "With counts", "html": tablist(tab('Plans <span class="badge badge--count" aria-label="3 plans">3</span>', "true") + tab("Picks"))},
        {"title": "Scrollable", "html": tablist("".join(tab(d, "true" if d == "Monday" else "false") for d in
                                                        ("Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"))),
         "caption": "Overflow scrolls sideways; the scrollbar is hidden and there is no fade."},
    ],
    "sizes": {"na": "One size, at least 44px tall; there is no small class."},
    "states": {"note": "Active has no style of its own.",
               "columns": [("Default", 'aria-selected="false"'), ("Hover", 'aria-selected="false" data-state="hover"'),
                           ("Focus", 'aria-selected="false" data-state="focus"'), ("Active", 'aria-selected="false" data-state="active"'),
                           ("Selected", 'aria-selected="true"'), ("Disabled", 'aria-selected="false" disabled')],
               "rows": [("Tab", '<div class="tabs" role="tablist" aria-label="State {n}"><button class="tab" type="button" role="tab" {s}>Next 7 days</button></div>')]},
    "responsive": ["Tabs never wrap; the list scrolls horizontally."],
    "theming": THEME,
    "a11y": {
        "role": "<code>role=\"tablist\"</code>, <code>tab</code> and <code>tabpanel</code>, with <code>aria-selected</code> and <code>aria-controls</code>. "
                "Use automatic activation. Roving <code>tabindex</code> and arrow keys need script.",
        "keys": [("<kbd>Tab</kbd>", "Enters the list on the selected tab, then moves to the panel."), ("<kbd>←</kbd> <kbd>→</kbd>", "Moves to and selects the neighbouring tab."),
                 ("<kbd>Home</kbd> / <kbd>End</kbd>", "First or last tab.")],
        "focus": FOCUS_TEXT + " The scrolling list can clip the offset ring.",
        "labelling": "Name the tab list; each panel is labelled by its tab.",
        "contrast": [("Tab", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Selected tab", "--color-fg-default", "--color-bg-canvas", 4.5),
                     ("Indicator", "--color-accent", "--color-bg-canvas", 3)],
        "motion": "The indicator fades over <code>--duration-fast</code>. " + REDUCED,
        "touch": "At least 44px tall.",
    },
    "content": ["Short, parallel labels: “Next 7 days”, “Next 30 days”.", "Sentence case, no punctuation."],
    "dos": [
        (tablist(tab("Next 7 days", "true") + tab("Next 30 days")), "A few parallel views of one thing.",
         tablist(tab("Today", "true") + tab("Delete everything")), "A tab never runs an action."),
        (tablist(tab("Plans", "true") + tab("Picks")), "Keep labels short.",
         tablist(tab("All of your regular weekly plans", "true") + tab("Every pick we have made")), "Long labels force scrolling on phones."),
    ],
    "code": TABS.replace("{n}", "1"),
    "classes": [(".tabs", "Scrollable list."), (".tab", "Tab button."), ('aria-selected="true"', "Selected."), ("disabled", "Unavailable tab.")],
    "sources": [],
}

# --------------------------------------------------------------- breadcrumb ----
def crumbs(inner):
    return f'<nav aria-label="Breadcrumb {{n}}"><ol class="breadcrumb">{inner}</ol></nav>'


CRUMBS = crumbs('<li><a href="#">Household</a></li><li><a href="#">Children</a></li><li><span aria-current="page">Leo</span></li>')

breadcrumb = {
    "slug": "breadcrumb", "name": "Breadcrumb", "group": "Navigation",
    "lead": "A trail back up from a nested page.",
    "native": "Native <code>&lt;nav&gt;</code> and <code>&lt;ol&gt;</code>",
    "overview": "<p>Core set. Oggio is shallow: Household rows open a setup question and onboarding has a Back link, so no mock needs a trail yet. "
                "Use it only for pages three or more levels deep.</p>",
    "anatomy": {"figure": CRUMBS, "callouts": [(10, 50), (30, 50), (75, 50)],
                "parts": [("Ancestor link", "Muted; underlined on hover."), ("Separator", "A slash drawn by CSS."), ("Current page", "Plain text in medium weight.")]},
    "variants": [
        {"title": "Full", "html": CRUMBS, "code": CRUMBS.replace(" {n}", "")},
        {"title": "Collapsed", "html": crumbs('<li><a href="#">Household</a></li><li><button class="btn btn--ghost btn--sm" type="button" aria-label="Show hidden levels" aria-expanded="false">…</button></li>'
                                              '<li><span aria-current="page">Interests</span></li>'),
         "caption": "Built by hand; the CSS does not collapse the trail itself."},
    ],
    "sizes": {"na": "One size, set in <code>--text-body-sm</code>."},
    "states": {"note": "Links cannot be disabled; active has no style of its own.", "columns": LINK_STATES,
               "rows": [("Crumb", crumbs('<li><a href="#" {s}>Household</a></li>'))]},
    "responsive": ["The trail wraps onto more lines. It does not reduce to the parent on phones."],
    "theming": THEME,
    "a11y": {"role": "<code>&lt;nav aria-label=\"Breadcrumb\"&gt;</code> around an ordered list; <code>aria-current=\"page\"</code> on the last item.",
             "keys": TAB_KEYS, "focus": FOCUS_TEXT, "labelling": "The link text is the name. Separators are CSS content and may be read by some screen readers.",
             "contrast": [("Link", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Current", "--color-fg-default", "--color-bg-canvas", 4.5)],
             "motion": "None.", "touch": "Links are text height; the inline spacing exception of WCAG 2.5.8 applies only while targets stay apart."},
    "content": ["Use page titles, in sentence case.", "Use people’s names as entered."],
    "dos": [
        (CRUMBS, "End on the current page, not linked.",
         crumbs('<li><a href="#">Household</a></li><li><a href="#">Leo</a></li>'), "A linked current page goes nowhere."),
        (crumbs('<li><a href="#">Household</a></li><li><span aria-current="page">Children</span></li>'), "Mirror the page hierarchy.",
         crumbs('<li><a href="#">Name</a></li><li><a href="#">Partner</a></li><li><span aria-current="page">Faith</span></li>'),
         "Onboarding steps are progress, not hierarchy; use the stepper."),
    ],
    "code": CRUMBS.replace(" {n}", ""),
    "classes": [(".breadcrumb", "Wrapping list with slash separators."), ('aria-current="page"', "Current page.")],
    "sources": [],
}

# --------------------------------------------------------------- pagination ----
def pages(inner):
    return f'<nav aria-label="Pagination {{n}}"><ul class="pagination">{inner}</ul></nav>'


PAGES = pages('<li><a href="#" aria-disabled="true">Previous</a></li><li><a href="#" aria-current="page" aria-label="Page 1">1</a></li>'
              '<li><a href="#" aria-label="Page 2">2</a></li><li><a href="#" aria-label="Page 3">3</a></li><li><a href="#">Next</a></li>')

pagination = {
    "slug": "pagination", "name": "Pagination", "group": "Navigation",
    "lead": "Moves between pages of a long list.",
    "native": "Native <code>&lt;nav&gt;</code> with links or buttons",
    "overview": "<p>Core set. Today shows one or two picks and Ahead is bounded to 30 days, so no mock paginates. "
                "Long search results use the virtually scrolled <a href=\"outing-list.html\">outing list</a> instead of pages or a Show more button.</p>",
    "anatomy": {"figure": PAGES, "callouts": [(10, 50), (38, 50), (90, 50)],
                "parts": [("Previous", "Disabled on the first page."), ("Page number", "At least 44px square; current is tinted and outlined."), ("Next", "Disabled on the last page.")]},
    "variants": [
        {"title": "Numbered", "html": PAGES, "code": PAGES.replace(" {n}", "")},
        {"title": "Previous and next", "html": pages('<li><a href="#">Previous</a></li><li>Page 2 of 4</li><li><a href="#">Next</a></li>')},
        {"title": "With page size", "html": PAGES + '<div class="field"><label class="field__label" for="size-{n}">Plans per page</label><select class="select" id="size-{n}"><option>10</option><option>20</option></select></div>'},
    ],
    "sizes": {"na": "One size, <code>--control-height-sm</code> (44px)."},
    "states": {"note": "Active has no style of its own. A disabled item needs <code>aria-disabled=\"true\"</code>; the <code>disabled</code> attribute alone is not styled.",
               "columns": [DEFAULT, HOVER, FOCUS, ACTIVE, CURRENT, ("Disabled", 'aria-disabled="true" tabindex="-1"')],
               "rows": [("Link", pages('<li><a href="#" aria-label="Page 2" {s}>2</a></li>')),
                        ("Button", pages('<li><button type="button" aria-label="Page 2" {s}>2</button></li>'))]},
    "responsive": ["The row does not wrap; on phones use the previous and next form."],
    "theming": THEME,
    "a11y": {"role": "<code>&lt;nav aria-label=\"Pagination\"&gt;</code>; <code>aria-current=\"page\"</code> on the current item.",
             "keys": TAB_KEYS, "focus": FOCUS_TEXT,
             "labelling": "Label numbers “Page 2”. A disabled link also needs <code>tabindex=\"-1\"</code>: the CSS only blocks the pointer.",
             "contrast": [("Number", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Current", "--color-fg-accent", "--color-accent-subtle", 4.5),
                          ("Current outline", "--color-accent", "--color-bg-canvas", 3)],
             "motion": "None.", "touch": "At least 44px square."},
    "content": ["Write “Previous” and “Next” as words.", "State the position: “Page 2 of 4”."],
    "dos": [
        (pages('<li><a href="#">Previous</a></li><li><a href="#" aria-current="page" aria-label="Page 2">2</a></li><li><a href="#">Next</a></li>'), "Words for direction.",
         pages('<li><a href="#" aria-label="Previous">‹</a></li><li><a href="#" aria-label="Next">›</a></li>'), "Bare chevrons with no position are easy to miss."),
        (PAGES, "Keep the disabled end in place so nothing jumps.",
         pages('<li><a href="#" aria-label="Page 1">1</a></li>'), "Do not show pagination for a single page."),
    ],
    "code": PAGES.replace(" {n}", ""),
    "classes": [(".pagination", "Row of pages."), ('aria-current="page"', "Current page."), ('aria-disabled="true"', "Unavailable.")],
    "sources": [],
}

# ---------------------------------------------------------------- skip link ----
SKIP = '<a class="skip-link" href="#" data-state="focus">Skip to content</a>'

skip_link = {
    "slug": "skip-link", "name": "Skip link", "group": "Navigation",
    "lead": "The first thing Tab reaches: jump past navigation to the content.",
    "native": "Native <code>&lt;a&gt;</code>",
    "overview": "<p>Put it first in <code>&lt;body&gt;</code> on every page, pointing at <code>#main</code>. It stays above the screen until it has keyboard focus.</p>",
    "anatomy": {"figure": contain(SKIP, "6rem"), "callouts": [(30, 40)],
                "parts": [("Link", "Raised surface with shadow, above everything at <code>--z-tooltip</code>.")]},
    "variants": [{"note": "One form, shown focused.", "html": contain(SKIP, "6rem"), "code": '<a class="skip-link" href="#main">Skip to content</a>'}],
    "sizes": {"na": "One size."},
    "states": {"note": "Default is off screen, so its cell looks empty. There is no hover or active style, and a link cannot be disabled.",
               "columns": [DEFAULT, HOVER, FOCUS, ACTIVE],
               "rows": [("Skip link", contain('<a class="skip-link" href="#" {s}>Skip to content</a>', "5rem"))]},
    "responsive": ["Same at every width: top left, <code>--space-4</code> in."],
    "theming": THEME,
    "a11y": {"role": "A link to <code>#main</code>; satisfies WCAG 2.4.1.",
             "keys": [("<kbd>Tab</kbd>", "First press on a page shows it."), ("<kbd>Enter</kbd>", "Moves to the main content.")],
             "focus": FOCUS_TEXT + " It slides into view only on focus.", "labelling": "The text is the name.",
             "contrast": [("Text", "--color-fg-default", "--color-bg-surface-raised", 4.5)],
             "motion": "Slides down over <code>--duration-fast</code>. " + REDUCED, "touch": "Keyboard only; it is never a pointer target while hidden."},
    "content": ["Always “Skip to content”."],
    "dos": [
        (contain(SKIP, "6rem"), "Say where it goes.",
         contain('<a class="skip-link" href="#" data-state="focus">Skip</a>', "6rem"), "“Skip” alone could mean skipping a question."),
        (contain(SKIP, "6rem"), "Keep it visible when focused.",
         '<a class="visually-hidden" href="#">Skip to content</a><p>Nothing appears on focus.</p>', "A permanently hidden link leaves sighted keyboard users lost."),
    ],
    "code": '<a class="skip-link" href="#main">Skip to content</a>\n…\n<main id="main">…</main>',
    "classes": [(".skip-link", "Off screen until <code>:focus-visible</code>.")],
    "sources": ["pages/today/default", "pages/setup-about/default"],
}


# ------------------------------------------------------------------ stepper ----
def vsteps():
    return ('<ol class="onboard__steps" aria-label="Setup steps {n}"><li data-done><span class="onboard__num">' + CHECK + '</span>About you<span class="visually-hidden"> (done)</span></li>'
            '<li aria-current="step"><span class="onboard__num">2</span>Your partner</li><li><span class="onboard__num">3</span>Children</li></ol>')


HSTEPS = ('<div class="ds-block"><ol class="stepper" aria-label="Setup steps {n}"><li data-complete><span>About you<span class="visually-hidden"> (done)</span></span></li>'
          '<li aria-current="step"><span>Your partner</span></li><li><span>Children</span></li></ol></div>')

stepper = {
    "slug": "stepper", "name": "Stepper", "group": "Navigation",
    "lead": "Where you are in setting up the household.",
    "native": "Native <code>&lt;ol&gt;</code>",
    "overview": "<p>Shows progress through ordered steps; it is not clickable. Onboarding lists seven groups vertically in the side column from 992px, "
                "and uses a progress bar with “1/7” below that.</p>",
    "anatomy": {"figure": vsteps(), "callouts": [(34, 35), (34, 55), (66, 55)],
                "parts": [("Done step", "Ink marker with a check."), ("Current marker", "Violet, with its number."), ("Label", "Semibold on the current step.")]},
    "variants": [
        {"title": "Vertical (onboarding)", "html": vsteps(), "caption": "Used on every setup page."},
        {"title": "Horizontal", "html": HSTEPS, "caption": "Core set. Below 768px only the current label shows."},
    ],
    "sizes": {"na": "One size per orientation."},
    "states": {"note": "Steps are not interactive, so there are no hover, focus, active or disabled states.",
               "columns": [("Upcoming", ""), ("Current", 'aria-current="step"'), ("Complete", "data-complete data-done")],
               "rows": [("Vertical", '<ol class="onboard__steps" style="margin-top: 0"><li {s}><span class="onboard__num">2</span>Your partner</li></ol>'),
                        ("Horizontal", '<ol class="stepper"><li {s}><span>Your partner</span></li></ol>')],
               "extra": "<p>A complete vertical step should also swap its number for the check icon, as above. There is no error style; "
                        "a problem is reported on the step’s own page.</p>"},
    "responsive": ["The onboarding list appears from 992px.", "The horizontal stepper hides inactive labels visually below 768px but keeps them for screen readers."],
    "theming": THEME,
    "a11y": {"role": "An ordered list; <code>aria-current=\"step\"</code> on the current item.", "keys": [],
             "focus": "Nothing to focus.", "labelling": "Name the list. Add visually hidden “(done)” to complete steps; the check is decorative or CSS content.",
             "contrast": [("Upcoming label", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Current label", "--color-fg-default", "--color-bg-subtle", 4.5),
                          ("Current number", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5), ("Done marker", "--color-fg-on-accent", "--color-accent", 3)],
             "motion": "None.", "touch": "Not a target."},
    "content": ["Name steps by topic: “About you”, “Where you live”.", "Keep to seven or fewer."],
    "dos": [
        (vsteps(), "Show what is done, current and ahead.",
         '<ol class="onboard__steps"><li><span class="onboard__num">1</span>About you</li><li><span class="onboard__num">2</span>Your partner</li></ol>',
         "Without a current step it is just a list."),
        ('<ol class="onboard__steps"><li aria-current="step"><span class="onboard__num">1</span>About you</li></ol>', "Label steps in plain words.",
         '<ol class="onboard__steps"><li aria-current="step"><span class="onboard__num">1</span>Step 1</li></ol>', "“Step 1” says nothing about what is asked."),
    ],
    "code": '<ol class="onboard__steps">\n  <li data-done><span class="onboard__num">…check…</span>About you<span class="visually-hidden"> (done)</span></li>\n  <li aria-current="step"><span class="onboard__num">2</span>Your partner</li>\n  <li><span class="onboard__num">3</span>Children</li>\n</ol>',
    "classes": [(".onboard__steps / .onboard__num", "Vertical list."), ("data-done", "Complete (vertical)."), (".stepper", "Horizontal list; wrap each label in a span."),
                ("data-complete", "Complete (horizontal)."), ('aria-current="step"', "Current."), (".onboard__progress / .onboard__count", "Compact phone progress.")],
    "sources": ["pages/setup-about/default", "pages/setup-children/default"],
}

# ------------------------------------------------------------------- footer ----
HINT = '<p class="onboard__live" role="status">3 interests picked for Luca</p>'


def bar(buttons):
    return f'<footer class="onboard__footer"><div class="onboard__bar">{HINT}{buttons}</div></footer>'


CONTINUE = '<button class="btn btn--primary btn--lg" type="button">Continue</button>'
SKIPQ = '<button class="btn btn--ghost btn--lg" type="button">Skip this question</button>'


def fit(html):
    return f'<div class="ds-block"><div class="ds-contain ds-contain--auto ds-force">{html}</div></div>'


footer = {
    "slug": "footer", "name": "Footer", "group": "Navigation",
    "lead": "The action bar under each setup question, and a plain page footer.",
    "native": "Native <code>&lt;footer&gt;</code>",
    "overview": "<p>Onboarding keeps its one next step and a live count in <code>.onboard__footer</code>. Only the answers above it scroll. "
                "<code>.footer</code> is the core-set page footer; no mock uses it.</p>",
    "anatomy": {"figure": fit(bar(SKIPQ + CONTINUE)), "callouts": [(96, 10), (90, 45), (10, 45)],
                "parts": [("Bar", "Canvas colour with a hairline above; content lines up with the question."),
                          ("Actions", "Skip, then the primary action."), ("Live count", "What has been picked or saved.")]},
    "variants": [
        {"title": "Onboarding, one action", "html": fit(bar(CONTINUE)), "code": bar(CONTINUE)},
        {"title": "Onboarding, optional question", "html": fit(bar(SKIPQ + CONTINUE))},
        {"title": "Onboarding, saving", "html": fit(bar('<button class="btn btn--primary btn--lg" type="button" aria-busy="true" disabled>Saving…</button>'))},
        {"title": "Simple page footer", "html": block('<footer class="footer"><span>Oggio · one good thing to do today</span><a href="#">How sure are we?</a></footer>')},
        {"title": "Multi-column", "html": block('<footer class="footer"><div class="stack stack--sm"><b>Oggio</b><a href="#">Today</a><a href="#">Ahead</a></div>'
                                                '<div class="stack stack--sm"><b>Household</b><a href="#">Your data</a><a href="#">Weekly plans</a></div></footer>')},
    ],
    "sizes": {"na": "Height follows its content."},
    "states": {"note": "The footer has no state; these are its controls.", "columns": BTN_STATES,
               "rows": [("Primary", '<button class="btn btn--primary" type="button" {s}>Continue</button>'),
                        ("Skip", '<button class="btn btn--ghost" type="button" {s}>Skip this question</button>')],
               "extra": '<p>Page footer links have default, hover and focus states:</p><div class="footer"><a href="#">Default</a><a href="#" data-state="hover">Hover</a><a href="#" data-state="focus">Focus</a></div>'},
    "responsive": ["Below 768px the count, the primary action and Skip stack in that order, each full width.",
                   "From 768px they share a row: the count on the left, then Skip and the primary action on the right, each at least <code>--layout-action-min</code> wide.",
                   "The sides follow the page margin at every width.", "<code>.footer</code> wraps its groups and spreads them apart."],
    "theming": THEME,
    "a11y": {"role": "<code>&lt;footer&gt;</code>. A submit button outside the form uses the <code>form</code> attribute.",
             "keys": [("<kbd>Tab</kbd>", "Skip first, then the primary action."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")],
             "focus": FOCUS_TEXT + " The bar never covers a focused field, because the answers scroll above it (WCAG 2.4.11).",
             "labelling": "Button text is the name.",
             "contrast": [("Live count", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Primary label", "--color-fg-on-accent", "--color-accent", 4.5)],
             "motion": "Buttons only.", "touch": "Buttons are 48px tall."},
    "content": ["“Continue” advances. Only optional groups offer “Skip this question”.", "During a group save, show “Saving…” in the button and announce it once. The final “Finish” action shows “Finishing…”. Disable Back, Skip and the group’s fields until the request returns.", "The live note shows only when it has something to say, as a short count: “3 interests picked for Luca”, “3 plans saved”. It never promises “No sign-in”: an account is optional."],
    "dos": [
        (fit(bar(CONTINUE)), "One primary action per group.",
         fit(bar('<button class="btn btn--primary btn--lg" type="button">Skip this question</button>' + CONTINUE)), "Two primaries compete."),
        (fit(bar(SKIPQ + CONTINUE)), "Offer Skip as a ghost button.",
         fit('<footer class="onboard__footer"><div class="onboard__bar">' + CONTINUE + '</div></footer>'), "Do not leave the count out when there is one."),
    ],
    "code": '<footer class="onboard__footer">\n  <div class="onboard__bar">\n    <p class="onboard__live" role="status">3 interests picked for Luca</p>\n    <button class="btn btn--primary btn--lg" type="submit" form="step">Continue</button>\n  </div>\n</footer>',
    "classes": [(".onboard__footer / .onboard__bar", "Action bar."), (".onboard__live", "Live count beside the actions."), (".footer", "Page footer.")],
    "sources": ["pages/setup-about/default", "pages/setup-faith/default", "pages/setup-location/submitting"],
}

# -------------------------------------------------------- segmented control ----
SEG = ('<nav class="seg" aria-label="Range {n}"><a class="seg__item" href="#" aria-current="page">Next 7 days</a>'
       '<a class="seg__item" href="#">Next 30 days</a></nav>')

segmented = {
    "slug": "segmented-control", "name": "Segmented control", "group": "Navigation",
    "lead": "A pill track for switching between two or three views of the same thing.",
    "native": "Links in <code>&lt;nav&gt;</code>",
    "overview": "<p>Ahead uses it to switch between 7 and 30 days; each segment is a link to its own page. For panels on one page use the same "
                "look with the <a href=\"tabs.html\">tabs</a> pattern.</p>",
    "anatomy": {"figure": SEG, "callouts": [(4, 15), (28, 50), (75, 50)],
                "parts": [("Track", "Fully rounded, subtle background."), ("Current segment", "Raised surface with a small shadow."), ("Other segment", "Muted label.")]},
    "variants": [
        {"title": "Links", "html": SEG, "code": SEG.replace(" {n}", "")},
        {"title": "Tabs", "html": '<div class="seg" role="tablist" aria-label="View {n}"><button class="seg__item" type="button" role="tab" aria-selected="true">Week</button>'
                                  '<button class="seg__item" type="button" role="tab" aria-selected="false" tabindex="-1">Month</button></div>'},
    ],
    "sizes": {"na": "One size; segments are <code>--control-height-sm</code> (44px) tall."},
    "states": {"note": "Active has no style of its own. There is no disabled style, so do not disable a segment.",
               "columns": LINK_STATES,
               "rows": [("Segment", '<div class="seg"><a class="seg__item" href="#" {s}>Next 7 days</a></div>')],
               "extra": '<p>A selected tab segment uses <code>aria-selected="true"</code> and looks the same as current.</p>'},
    "responsive": ["The control is as wide as its labels and does not wrap; keep two or three short segments."],
    "theming": THEME,
    "a11y": {"role": "Links: <code>&lt;nav aria-label=\"Range\"&gt;</code> with <code>aria-current=\"page\"</code>. In-page: tab roles with <code>aria-selected</code> and arrow keys from script.",
             "keys": TAB_KEYS + [("<kbd>←</kbd> <kbd>→</kbd>", "Tab variant only, with script.")],
             "focus": FOCUS_TEXT, "labelling": "Name the group; the segment text names each choice.",
             "contrast": [("Segment", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Current", "--color-fg-default", "--color-bg-surface", 4.5)],
             "motion": "Background and colour fade over <code>--duration-fast</code>. " + REDUCED, "touch": "44px tall."},
    "content": ["Parallel labels: “Next 7 days”, “Next 30 days”."],
    "dos": [
        (SEG, "Two views of the same list.",
         '<nav class="seg" aria-label="Sections {n}"><a class="seg__item" href="#">Today</a><a class="seg__item" href="#">Ahead</a><a class="seg__item" href="#">Plans</a><a class="seg__item" href="#">Household</a></nav>',
         "It is not a replacement for primary navigation."),
        (SEG, "Always show which view is on.",
         '<nav class="seg" aria-label="Unmarked {n}"><a class="seg__item" href="#">Next 7 days</a><a class="seg__item" href="#">Next 30 days</a></nav>', "No current segment leaves the view unexplained."),
    ],
    "code": SEG.replace(" {n}", ""),
    "classes": [(".seg", "Track."), (".seg__item", "Segment."), ('aria-current="page" / aria-selected="true"', "Chosen.")],
    "sources": ["pages/ahead/default", "pages/ahead/month"],
}

# --------------------------------------------------------------------- card ----
PLAN_BODY = '<p class="text-muted">Tue 16:00 – 17:00 · Plant Recreation Centre</p>'
CARD = ('<article class="card"><div class="card__header"><h3 class="card__title">Swimming</h3></div>' + PLAN_BODY +
        '<div class="card__footer"><button class="btn btn--sm" type="button">Change<span class="visually-hidden"> Swimming</span></button></div></article>')


def icard(cls="", s=""):
    return f'<article class="card card--interactive{cls}" {s}><h3 class="card__title"><a href="#">Animal tales storytime</a></h3><p class="text-muted">Rockcliffe Park branch</p></article>'


card = {
    "slug": "card", "name": "Card", "group": "Containers",
    "lead": "A bordered surface that groups one thing and its actions.",
    "native": "Native <code>&lt;article&gt;</code> or <code>&lt;div&gt;</code>",
    "overview": "<p>Core set. The mocks lean on rows and the borderless pick layout instead, so reach for a card only when items need a clear boundary.</p>",
    "anatomy": {"figure": CARD, "callouts": [(5, 5), (25, 20), (40, 48), (80, 80)],
                "parts": [("Surface", "Hairline, large radius, <code>--shadow-1</code>, <code>--space-6</code> padding."), ("Header", "Title, optional trailing control."),
                          ("Body", "Free content."), ("Footer", "Actions, right aligned above a hairline.")]},
    "variants": [
        {"title": "Default, with header and footer", "html": CARD, "code": CARD},
        {"title": "Interactive", "html": icard(), "caption": "The title link is the control. To make the whole card clickable, a script or stretched link is needed; the class only adds the hover lift."},
        {"title": "Selected", "html": '<article class="card card--selected"><h3 class="card__title">Swimming</h3><p>Selected</p></article>'},
        {"title": "Flush, well and stat", "html": block('<div class="card card--flush"><div class="well">Picks always leave room for your plans.</div></div>')
         + '<div class="card stat"><span class="stat__label">Weekly plans</span><span class="stat__value">3</span><span class="stat__delta stat__delta--up">▲ +1 this week</span></div>'},
    ],
    "sizes": {"na": "Cards take their container’s width."},
    "states": {"note": "A card is not itself a control. Hover lifts the interactive card; focus belongs to the link inside.",
               "columns": [("Default", ""), ("Hover", 'data-state="hover"')],
               "rows": [("Interactive", icard("", "{s}")), ("Selected", icard(" card--selected", "{s}"))],
               "extra": '<p>Focus and active are the link’s:</p>' + '<div class="card"><a href="#" data-state="focus">Focused title link</a></div>'},
    "responsive": ["Fills its column; use <code>.grid--auto</code> for several."],
    "theming": "Uses <code>--color-bg-surface</code> and <code>--shadow-1</code>, both themed. In forced colours the border uses <code>CanvasText</code>.",
    "a11y": {"role": "<code>&lt;article&gt;</code> with a heading, or a plain <code>div</code>. Do not give the card a button role.",
             "keys": [("<kbd>Tab</kbd>", "Reaches the links and buttons inside."), ("<kbd>Enter</kbd>", "Follows a focused link.")],
             "focus": FOCUS_TEXT, "labelling": "Repeated buttons name their card with hidden text: “Change Swimming”. Show selection in text too.",
             "contrast": [("Body text", "--color-fg-muted", "--color-bg-surface", 4.5), ("Selected outline", "--color-accent", "--color-bg-canvas", 3)],
             "motion": "Hover lifts 1px over <code>--duration-fast</code>. " + REDUCED, "touch": "Targets inside are at least 44px where they are buttons."},
    "content": ["One subject per card; title first."],
    "dos": [
        (icard(), "One real link per clickable card.",
         '<div class="card card--interactive"><h3 class="card__title">Animal tales storytime</h3><p>Click anywhere</p></div>', "A clickable div has no keyboard access."),
        (CARD, "Keep actions in the footer.",
         '<div class="card"><div class="card">A card inside a card</div></div>', "Do not nest cards."),
    ],
    "code": CARD,
    "classes": [(".card", "Surface."), (".card--flush / --interactive / --selected", "Variants."), (".card__header / __title / __footer", "Parts."), (".well", "Sunken note."), (".stat", "Figure with label.")],
    "sources": [],
}


# -------------------------------------------------------------------- panel ----
KEY = ('<section class="panel" aria-labelledby="sure-title"><h2 class="sure__title" id="sure-title">How sure?</h2>'
        '<p class="sure__lead">Picks firm up as the day gets closer. Today’s are always checked that morning.</p></section>')
KEY_CODE = ('<section ogPanel aria-labelledby="sure-title">\n  <h2 id="sure-title">How sure?</h2>\n'
             '  <p>Picks firm up as the day gets closer.</p>\n</section>')


def note(cls, text):
    return f'<div class="panel{cls}"><p>{text}</p></div>'


subtle_panel = {
    "slug": "panel", "name": "Panel", "group": "Containers",
    "lead": "A subtle rounded fill behind a landmark, with no border or shadow.",
    "native": "Native landmark, such as <code>&lt;aside&gt;</code>",
    "overview": "<p>Use a panel to set a supporting region apart from the page: the outing search, the confidence key beside the days, "
                "“Your data” on Household and “Other answers” beside a setup question. The panel is drawn on the landmark itself, "
                "so the element keeps its role, its accessible name and its heading. In the app it is the <code>ogPanel</code> attribute. "
                "Use a <a href=\"card.html\">card</a> when an item needs a border and its own actions.</p>",
    "anatomy": {"figure": KEY, "callouts": [(3, 8), (52, 32), (22, 70)],
                "parts": [("Surface", "<code>--color-bg-subtle</code>, <code>--radius-xl</code>, no border or shadow."),
                          ("Heading", "The page’s own heading; it names the landmark."), ("Body", "Free content.")]},
    "variants": [
        {"title": "Default", "html": KEY, "caption": "The confidence key on Ahead: under the days from MD and beside them from LG.", "code": KEY_CODE},
        {"title": "From LG", "html": '<section class="panel panel--from-lg" aria-labelledby="data-title"><h2 class="sure__title" id="data-title">Your data</h2>'
                                     '<p class="sure__lead">There’s no account. Your answers are tied to this browser.</p></section>',
         "caption": "<code>from=\"lg\"</code>: plain page content below LG (62rem), a panel from LG. Narrow the window to see the fill go.",
         "code": '<section ogPanel from="lg" aria-labelledby="data">\n  <h2 id="data">Your data</h2>\n  …\n</section>'},
    ],
    "sizes": {"note": "Three paddings: <code>sm</code> (<code>--space-4</code>) for a compact toolbar such as the search, <code>md</code> "
                      "(<code>--space-5</code>, the default) and <code>lg</code> (<code>--space-6</code>) for a side column with room to spare.",
              "html": block(note(" panel--sm", "Small") + "<br>" + note("", "Medium") + "<br>" + note(" panel--lg", "Large"))},
    "states": {"na": "A panel is not interactive."},
    "responsive": ["Fills its column. The page sets its <code>display</code>, grid column and margins.",
                   "With <code>from=\"lg\"</code> the fill, radius and padding apply only from LG (62rem); below that the page pads the content.",
                   "The confidence key is hidden below XL by its page, not by the panel."],
    "theming": THEME,
    "a11y": {"role": "The role is the host element’s: <code>search</code>, <code>complementary</code>, <code>navigation</code> or <code>region</code>. The panel adds none.",
             "keys": [("<kbd>Tab</kbd>", "Reaches the links and controls inside.")],
             "focus": "Not focusable itself.",
             "labelling": "Name the landmark with <code>aria-labelledby</code> pointing at its heading, or <code>aria-label</code> when it has none, as the search does.",
             "contrast": [("Text", "--color-fg-default", "--color-bg-subtle", 4.5), ("Muted text", "--color-fg-muted", "--color-bg-subtle", 4.5),
                          ("Link", "--color-fg-link", "--color-bg-subtle", 4.5)],
             "motion": "None.", "touch": "Targets inside keep their own sizes."},
    "content": ["One region per panel, with a short heading where the page shows one."],
    "dos": [
        (KEY, "Put the panel on the landmark, so it keeps its name.",
         '<div class="panel"><p class="sure__lead">Picks firm up as the day gets closer.</p></div>', "A bare <code>div</code> loses the landmark."),
        (note("", "Picks always leave room for your plans."), "One fill, flat on the page.",
         '<div class="panel"><div class="panel"><p>A panel inside a panel</p></div></div>', "Do not nest panels or put a card’s border on one."),
    ],
    "code": KEY_CODE,
    "classes": [("ogPanel / .panel", "Subtle fill on the host element."), ("padding=\"sm\" / .panel--sm", "<code>--space-4</code> padding."),
                ("padding=\"lg\" / .panel--lg", "<code>--space-6</code> padding."), ("from=\"lg\" / .panel--from-lg", "A panel only from LG.")],
    "sources": ["pages/ahead/default", "pages/household/default", "pages/household-edit/default"],
}


# ------------------------------------------------------------------- dialog ----
def panel(title, body, foot, size="", foot_cls="", n="{n}", close=""):
    return (f'<div class="ds-block"><div class="dialog__panel{size}"><div class="dialog__header"><h2 class="dialog__title" id="dlg-{n}">{title}</h2>'
            f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close"{close}>{X}</button></div>'
            f'<div class="dialog__body">{body}</div><div class="dialog__footer{foot_cls}">{foot}</div></div></div>')


DESC = '<p class="dialog__desc">Leo\'s Tue 16:00 slot will be free for picks again.</p>'
KEEP = '<button class="btn" type="button">Keep it</button>'
REMOVE = '<button class="btn btn--danger" type="button">Remove plan</button>'
CONFIRM = panel("Remove Swimming?", DESC, KEEP + REMOVE, " dialog__panel--sm")
SURE = panel("How sure are we?", '<p class="dialog__desc">Picks firm up as the day gets closer. Today’s are always checked that morning.</p>',
             '<button class="btn btn--primary btn--lg" type="button">Got it</button>', "", " dialog__footer--stack")
FORM_BODY = part("dialogs/plan-editor/default", "plan-fields").replace(" autofocus", "")
FORM = panel("Add a regular plan", FORM_BODY, '<button class="btn btn--primary btn--lg" type="button" disabled>Add plan</button>', "", " dialog__footer--stack")
DANGER_ICON = panel("Delete your household?",
                    '<span class="dialog__icon dialog__icon--danger">' + icon("alert-triangle") + '</span><p class="dialog__desc">This erases Maya, Luca, Leo and Ada, your weekly plans, your location and every pick we’ve made. You can’t undo it.</p>',
                    '<button class="btn" type="button">Cancel</button><button class="btn btn--danger" type="button">Delete everything</button>', " dialog__panel--sm")

DIALOG_EXTRA = (
    "<h3>Busy</h3>" + panel("Delete your household?", '<p class="dialog__desc">This can’t be undone.</p>',
                            '<button class="btn" type="button" disabled>Cancel</button><button class="btn btn--danger" type="button" aria-busy="true" disabled>Deleting…</button>',
                            " dialog__panel--sm", n="x-busy", close=" disabled")
    + "<h3>Invalid</h3>" + panel("Add a regular plan", '<div class="field"><label class="field__label" for="inv-end">Until</label><input class="input" id="inv-end" type="time" value="09:00" aria-invalid="true" aria-describedby="inv-err"><p class="field__error" id="inv-err">End time must be after the start.</p></div>',
                                 '<button class="btn btn--primary btn--lg" type="button">Add plan</button>', "", " dialog__footer--stack", n="x-inv")
    + "<h3>Failed</h3>" + panel("Delete your household?", '<div class="alert alert--danger" role="status">' + icon("alert-circle") + '<div class="alert__body"><p class="alert__title">Couldn’t delete. Please try again.</p><p>Nothing was erased.</p></div></div>',
                                '<button class="btn" type="button">Cancel</button><button class="btn btn--danger" type="button">Delete everything</button>', " dialog__panel--sm", n="x-fail"))

DLG_CODE = ('<div class="backdrop"></div>\n<div class="dialog" role="alertdialog" aria-modal="true" aria-labelledby="dlg-title" aria-describedby="dlg-desc">\n'
            '  <div class="dialog__panel dialog__panel--sm">\n    <div class="dialog__header">\n      <h2 class="dialog__title" id="dlg-title">Remove Swimming?</h2>\n'
            '      <button class="btn btn--ghost btn--icon" type="button" aria-label="Close">…</button>\n    </div>\n'
            '    <div class="dialog__body"><p class="dialog__desc" id="dlg-desc">Leo\'s Tue 16:00 slot will be free for picks again.</p></div>\n'
            '    <div class="dialog__footer"><button class="btn" type="button" autofocus>Keep it</button><button class="btn btn--danger" type="button">Remove plan</button></div>\n  </div>\n</div>')

dialog = {
    "slug": "dialog", "name": "Dialog", "group": "Containers",
    "lead": "A modal for one short task or one decision: a sheet on phones, centred on larger screens. A yes or no question is a small card in the middle of any screen.",
    "native": "ARIA dialog on <code>&lt;div&gt;</code>",
    "overview": "<p>Use a dialog to add or change a plan, confirm a removal, or explain a term without losing the page.</p>"
                "<ul><li><b>Default</b>: information with one button.</li><li><b>Form</b>: add or change a plan.</li><li><b>Destructive</b>: <code>alertdialog</code> with a red confirm.</li></ul>",
    "anatomy": {"figure": CONFIRM, "callouts": [(30, 14), (92, 14), (40, 48), (90, 85)],
                "parts": [("Title", "A question for decisions, a task name for forms."), ("Close", "Icon button labelled “Close”."),
                          ("Body", "Scrolls when tall."), ("Footer", "Sticky actions, above a hairline except in a question.")]},
    "variants": [
        {"title": "Default", "html": SURE},
        {"title": "Destructive", "html": CONFIRM, "code": DLG_CODE},
        {"title": "Destructive with icon", "html": DANGER_ICON, "caption": "<code>.dialog__icon</code> is available; the mocks leave it out."},
        {"title": "Form and scrollable", "html": FORM, "caption": "The panel stops at 92dvh. The plan actions stack below 576px and share a row from 576px."},
        {"title": "Drawer", "html": contain('<div class="backdrop"></div><div class="dialog dialog--drawer" role="dialog" aria-modal="true" aria-label="Park Museum"><div class="dialog__panel"><div class="dialog__header"><h2 class="dialog__title">Park Museum</h2><button class="btn btn--ghost btn--icon" type="button" aria-label="Close">' + X + '</button></div><div class="dialog__body"><p>One source of Oggio Admin.</p></div><div class="dialog__footer"><button class="btn btn--ghost" type="button">Pause</button><button class="btn btn--primary" type="button">Run now</button></div></div></div>'),
         "caption": "<code>.dialog--drawer</code> shows one item beside its list. It fills a phone, and is 520px wide at the right edge from 768px. Its quiet actions stay left and the main one right. <code>.dialog--full</code> fills the window for work that needs a page of its own, such as the <a href=\"event-pick-list.html\">shared event picker</a>. Close comes first and the body is laid out by what it holds."},
    ],
    "sizes": {"note": "From 768px: small is <code>--layout-narrow</code>, default <code>--layout-welcome-max</code> (512px), large <code>--layout-dialog-lg</code>. Below 768px large is also 512px. An <code>alertdialog</code> is always small. A drawer is <code>--layout-drawer</code>.",
              "html": panel("Small", "<p>Confirmations.</p>", KEEP, " dialog__panel--sm") + panel("Large", "<p>Longer forms.</p>", KEEP, " dialog__panel--lg")},
    "states": {"note": "The matrix shows the footer and close controls; full busy, invalid and failed panels follow.", "columns": BTN_STATES,
               "rows": [("Confirm", '<button class="btn btn--danger" type="button" {s}>Remove plan</button>'),
                        ("Cancel", '<button class="btn" type="button" {s}>Keep it</button>'),
                        ("Close", '<button class="btn btn--ghost btn--icon" type="button" aria-label="Close" {s}>' + X + '</button>')],
               "extra": DIALOG_EXTRA},
    "responsive": ["Below 768px the panel sits at the bottom with rounded top corners, slides up, and buttons are full width with the confirm on top.",
                   "An <code>alertdialog</code> is centred at every width, with 20px of page around it and no hairline above its buttons.",
                   "From 768px it is centred, scales in, and buttons sit in a right-aligned row, unless <code>.dialog__footer--stack</code>.",
                   "The footer pads for the safe area."],
    "theming": "Panel on <code>--color-bg-surface-raised</code> over <code>--color-bg-backdrop</code>, both themed.",
    "a11y": {"role": "<code>role=\"dialog\"</code> (or <code>alertdialog</code> to confirm) with <code>aria-modal=\"true\"</code>. The CSS only draws it: script must trap focus, make the page <code>inert</code>, close on Escape and return focus.",
             "keys": [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Cycles inside the dialog."), ("<kbd>Esc</kbd>", "Closes, except while busy."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates the focused button."), ("Arrow keys, <kbd>Page Down</kbd>, <kbd>End</kbd>", "Scroll the body when it holds only text and does not fit. It is then a Tab stop, with the ring inside.")],
             "focus": "Start on the first field of a form, or on the safe choice (“Keep it”, “Cancel”) in a confirmation.",
             "labelling": "<code>aria-labelledby</code> the title; <code>aria-describedby</code> the description. Failures use <code>role=\"alert\"</code> in the product (the specimen here is silenced).",
             "contrast": [("Title", "--color-fg-default", "--color-bg-surface-raised", 4.5), ("Description", "--color-fg-muted", "--color-bg-surface-raised", 4.5),
                          ("Confirm label", "--color-fg-on-danger", "--color-danger-solid", 4.5)],
             "motion": "Backdrop fades; panel slides or scales in. " + REDUCED, "touch": "All buttons are at least 44px."},
    "content": ["Title decisions as questions naming the thing: “Remove Swimming?”.", "Say the consequence in the body.",
                "Buttons repeat the verb: “Remove plan”, “Delete everything”; the safe choice is “Keep it” or “Cancel”.", "On failure, say what did not happen: “Nothing was erased.”"],
    "dos": [
        (CONFIRM, "Name the thing and the action.",
         panel("Are you sure?", "<p>This will happen.</p>", '<button class="btn" type="button">No</button><button class="btn btn--primary" type="button">Yes</button>', " dialog__panel--sm"),
         "Yes and No force a re-read."),
        (SURE, "One button when there is nothing to decide.",
         panel("How sure are we?", "<p>Picks firm up.</p>", '<button class="btn" type="button">Cancel</button><button class="btn btn--primary" type="button">OK</button>'),
         "Cancel on an explanation cancels nothing."),
    ],
    "code": DLG_CODE,
    "classes": [(".backdrop", "Dimmed page."), (".dialog / .dialog__panel", "Positioning and surface."), (".dialog__panel--sm / --lg", "Size."),
                (".dialog__header / __title / __body / __desc / __footer", "Parts."), (".dialog__footer--stack", "Keep actions stacked."),
                (".dialog__icon--danger / --info", "Optional icon."), (".drawer / .drawer--left", "Side sheet.")],
    "tokens": ["--layout-welcome-max", "--layout-narrow", "--layout-dialog-lg", "--layout-drawer"],
    "sources": ["dialogs/plan-editor/default", "dialogs/plan-editor/invalid", "dialogs/remove-plan/default", "dialogs/delete-household/failed", "dialogs/how-sure/default"],
}

# ------------------------------------------------------------------ tooltip ----
def tip(s="", text="Change Swimming"):
    return (f'<span class="has-tooltip" style="display: inline-block; margin-top: var(--space-10); margin-inline: var(--space-16)" {s}>'
            f'<button class="btn btn--ghost btn--icon" type="button" aria-label="{text}">{icon("pencil")}</button>'
            f'<span class="tooltip" role="tooltip">{text}</span></span>')


def tip_desc(s=""):
    return (f'<span class="has-tooltip" style="display: inline-block; margin-top: var(--space-10); margin-inline: var(--space-16)" {s}>'
            '<button class="btn btn--sm" type="button" aria-describedby="tip-{n}">Verified</button>'
            '<span class="tooltip" role="tooltip" id="tip-{n}">Checked again today</span></span>')


tooltip = {
    "slug": "tooltip", "name": "Tooltip", "group": "Containers",
    "lead": "A few words that name or explain a control on hover or focus.",
    "native": "ARIA <code>role=\"tooltip\"</code>",
    "overview": "<p>Core set; the mocks explain things in the “How sure are we?” dialog, which also works by touch. Never put essential or interactive content in a tooltip.</p>",
    "anatomy": {"figure": tip('data-state="hover"'), "callouts": [(50, 15), (50, 45), (50, 75)],
                "parts": [("Bubble", "Inverse colours, one line."), ("Arrow", "Points down at the trigger."), ("Trigger", "A focusable control with its own name.")]},
    "variants": [
        {"title": "Text", "html": tip('data-state="hover"'), "code": '<span class="has-tooltip">\n  <button class="btn btn--ghost btn--icon" type="button" aria-label="Change Swimming">…</button>\n  <span class="tooltip" role="tooltip">Change Swimming</span>\n</span>'},
        {"title": "With shortcut", "html": tip('data-state="hover"', "Close (Esc)")},
        {"title": "Popover", "html": contain('<div class="popover" style="top: var(--space-4); left: var(--space-4)"><p><b>Verified</b></p><p>The organiser’s listing was checked again today.</p></div>', "10rem"),
         "caption": "For longer or interactive content use <code>.popover</code>, opened by a button with <code>aria-expanded</code>. Positioning and opening need script."},
    ],
    "sizes": {"na": "One size."},
    "states": {"note": "Visible on hover or when anything inside has focus. There is no delay, and no active or disabled style.",
               "columns": [("Hidden", ""), ("Visible", 'data-state="hover"')],
               "rows": [("Names an icon button", tip("{s}")), ("Describes a button", tip_desc("{s}"))]},
    "responsive": ["Text never wraps, and the bubble is centred without collision handling; keep it short and away from screen edges. Touch has no hover."],
    "theming": "Uses <code>--color-bg-inverse</code> and <code>--color-fg-inverse</code>, so it flips with the theme.",
    "a11y": {"role": "<code>role=\"tooltip\"</code>, linked with <code>aria-describedby</code> when it adds to the name.",
             "keys": [("<kbd>Tab</kbd>", "Focusing the trigger shows it; leaving hides it."), ("<kbd>Esc</kbd>", "Should dismiss it (needs script).")],
             "focus": FOCUS_TEXT + " The ring is on the trigger.",
             "labelling": "An icon button keeps its own <code>aria-label</code>. The bubble ignores the pointer, so it cannot be hovered (WCAG 1.4.13).",
             "contrast": [("Text", "--color-fg-inverse", "--color-bg-inverse", 4.5)],
             "motion": "Fades over <code>--duration-fast</code>. " + REDUCED, "touch": "The trigger is at least 44px; the tooltip is not a target."},
    "content": ["Under five words, sentence case, no full stop."],
    "dos": [
        (tip('data-state="hover"'), "Name the action and its object.",
         tip('data-state="hover"', "Click here to change this weekly plan"), "A sentence will not fit on one line."),
        ('<button class="btn btn--sm" type="button">How sure?</button>', "Explain important ideas in a dialog that touch users can open.",
         tip_desc('data-state="hover"'), "Touch users never see a hover explanation."),
    ],
    "code": '<span class="has-tooltip">\n  <button type="button" class="btn" aria-describedby="tip">Verified</button>\n  <span class="tooltip" role="tooltip" id="tip">Checked again today</span>\n</span>',
    "classes": [(".has-tooltip", "Wrapper that reveals on hover and focus."), (".tooltip", "Bubble."), (".popover", "Larger floating panel.")],
    "sources": [],
}

# ------------------------------------------------------------------ divider ----
OR = block('<div class="or">or</div>')
HR = block('<p>Where do you live?</p><hr><p>Getting about</p>')

divider = {
    "slug": "divider", "name": "Divider", "group": "Containers",
    "lead": "A hairline between groups, optionally labelled “or”.",
    "native": "Native <code>&lt;hr&gt;</code>",
    "overview": "<p>Use space first; add a rule when two groups or two alternatives need telling apart. Location setup puts “or” between typing and “Use my location”.</p>",
    "anatomy": {"figure": OR, "callouts": [(20, 50), (50, 50)], "parts": [("Rule", "1px <code>--color-border-default</code>."), ("Label (optional)", "Small subtle text, centred between two rules.")]},
    "variants": [
        {"title": "With label", "html": OR, "code": '<div class="or">or</div>'},
        {"title": "Between a field and a button", "html": part("pages/setup-location/default", "place-pick"),
         "caption": "<code>.or--split</code>: two rules while they are stacked, and the word alone once they stand side by side from MD.", "code": '<div class="or or--split">or</div>'},
        {"title": "Horizontal", "html": HR, "caption": "<code>&lt;hr&gt;</code> or <code>.divider</code>. There is no vertical divider.", "code": "<hr>"},
    ],
    "sizes": {"na": "One weight, with <code>--space-6</code> above and below."},
    "states": {"na": "Dividers are not interactive."},
    "responsive": ["Spans its container. <code>.or--split</code> drops its rules from MD."],
    "theming": THEME,
    "a11y": {"role": "<code>&lt;hr&gt;</code> is a separator. <code>.or</code> is plain text, read as “or”.", "keys": [],
             "focus": "Not focusable.", "labelling": "None needed.",
             "contrast": [("“or” label", "--color-fg-subtle", "--color-bg-canvas", 4.5)],
             "motion": "None.", "touch": "Not a target."},
    "content": ["The only label is “or”, lower case."],
    "dos": [
        (block('<button class="btn btn--block" type="button">Save postal code</button><div class="or">or</div><button class="btn btn--block" type="button">Use my location</button>'),
         "“or” between two real alternatives.", block('<div class="or">or</div><button class="btn btn--block" type="button">Use my location</button>'), "“or” with nothing before it."),
        (HR, "One rule between groups.", block("<p>Leo</p><hr><hr><p>Ada</p>"), "Stacked rules add noise."),
    ],
    "code": '<hr>\n<div class="or">or</div>',
    "classes": [("hr, .divider", "Hairline."), (".or", "Labelled divider."), (".or--split", "The word alone from MD."), (".place-pick", "A field, “or” and a button in two equal columns from MD.")],
    "sources": ["pages/setup-location/default", "pages/setup-location/invalid"],
}


# --------------------------------------------------- container, grid, stack ----
def box(t):
    return f'<div class="well">{t}</div>'


GRID = block('<div class="grid">' + "".join(f'<div class="well span-full">{t}</div>' if t == "span-full" else box(t) for t in ("1", "2", "3", "4", "span-full")) + "</div>")
STACK = block('<div class="stack">' + box("Swimming") + box("Ballet") + box("Mass") + "</div>")

layout = {
    "slug": "container-grid-stack", "name": "Container, grid and stack", "group": "Containers",
    "lead": "Layout primitives: centre, stack, wrap and grid.",
    "native": "Plain <code>&lt;div&gt;</code>",
    "overview": "<p>Compose pages from these rather than one-off margins. The app screens use their own <code>.app</code> and <code>.page</code> shell; "
                "forms in dialogs use <code>.stack</code>.</p>",
    "anatomy": {"figure": GRID, "callouts": [(3, 10), (26, 20), (50, 85)],
                "parts": [("Columns", "<code>--layout-columns</code>: 4, then 8, then 12."), ("Gutter", "<code>--layout-gutter</code>."), ("Full span", "<code>.span-full</code>.")]},
    "variants": [
        {"title": "Container", "html": block('<div class="container">' + box("Up to --layout-container-max") + '</div><div class="container container--narrow">' + box("Narrow: --layout-content-max") + "</div>")},
        {"title": "Stack", "html": STACK, "caption": "<code>.stack--sm</code> and <code>.stack--lg</code> change the gap."},
        {"title": "Cluster", "html": block('<div class="cluster cluster--between">' + box("Every week") + '<button class="btn btn--primary" type="button">' + PLUS + 'Add<span class="visually-hidden"> a weekly plan</span></button></div>'),
         "caption": "Wrapping row; <code>--between</code> or <code>--end</code>."},
        {"title": "Grid", "html": GRID},
        {"title": "Auto grid", "html": block('<div class="grid grid--auto">' + box("Animal tales storytime") + box("Junior science club") + "</div>"), "caption": "Columns at least 18rem."},
        {"title": "Page header and sidebar layout", "html": contain('<div class="sidebar-layout"><div class="well">Sidebar column from 992px</div><div class="section container"><div class="page-header"><div><h2>Every week</h2><p class="subtitle">Picks always leave room for these.</p></div></div></div></div>')},
    ],
    "sizes": {"na": "Gaps are chosen with the stack modifiers; widths with the container modifier."},
    "states": {"na": "Layout has no interaction states."},
    "responsive": ["Grid: 4 columns, 8 from 768px, 12 from 992px; gutters and margins grow with them.", "<code>.sidebar-layout</code> gains its sidebar column from 992px.",
                   "<code>.cluster</code> and <code>.page-header</code> wrap."],
    "theming": "No colour of their own.",
    "a11y": {"role": "No semantics; put landmarks and lists on the elements themselves.", "keys": [],
             "focus": "Keep DOM order equal to visual order.", "labelling": "None.",
             "contrast": [("Content on canvas", "--color-fg-default", "--color-bg-canvas", 4.5)],
             "motion": "None.", "touch": "Keep at least <code>--space-2</code> between targets."},
    "content": ["One page title per screen, with a one-line subtitle if it helps."],
    "dos": [
        (STACK, "Let the stack own the spacing.",
         block(box("Swimming") + box("Ballet")), "Without a gap the items merge."),
        (block('<div class="cluster">' + box("Mo") + box("Tu") + box("We") + "</div>"), "Use a cluster for items that may wrap.",
         block('<div class="grid">' + box("Swimming at Plant Recreation Centre") + box("Ballet at Studio Mouvement") + "</div>"),
         "Long text in single grid columns gets crushed on phones."),
    ],
    "code": '<div class="container container--narrow">\n  <div class="page-header">…</div>\n  <div class="stack stack--lg">…</div>\n</div>',
    "classes": [(".container / --narrow", "Centred width."), (".stack / --sm / --lg", "Vertical flow."), (".cluster / --between / --end", "Wrapping row."),
                (".grid / --auto, .span-full", "Columns."), (".sidebar-layout", "Two-column shell."), (".page-header / .section", "Page rhythm.")],
    "tokens": ["--layout-columns", "--layout-gutter", "--layout-margin", "--layout-container-max", "--layout-content-max", "--layout-sidebar-width"],
    "sources": ["dialogs/plan-editor/default"],
}


# ---------------------------------------------------------------- accordion ----
def details(title, body, attrs="", s=""):
    return f'<details{attrs}><summary {s}>{title}</summary><div class="accordion__body">{body}</div></details>'


Q1 = ("What does Verified mean?", "The organiser’s listing was checked again today and it fits everyone’s plans.")
Q2 = ("What does Likely mean?", "Listed recently and a good fit, but not yet checked again for that day.")
Q3 = ("What is an early look?", "An early look from listings further out. Expect it to change.")


def acc(*items, group=""):
    name = f' name="{group}"' if group else ""
    return block('<div class="accordion">' + "".join(details(t, b, name + (" open" if i == 0 else "")) for i, (t, b) in enumerate(items)) + "</div>")


PERSON = block('<details class="person-card" open><summary><span class="person-card__initial" aria-hidden="true">L</span><span class="person-card__text"><span class="person-card__name">Leo</span>'
               '<span class="person-card__meta">8 · Science, Swimming, Space</span></span>' + DOWN + '</summary><div class="person-card__body"><div class="field"><label class="field__label" for="age-{n}">Leo’s age</label><input class="input" id="age-{n}" type="number" value="8"></div></div></details>')

accordion = {
    "slug": "accordion", "name": "Accordion", "group": "Containers",
    "lead": "Headings that open to show their detail.",
    "native": "Native <code>&lt;details&gt;</code> and <code>&lt;summary&gt;</code>",
    "overview": "<p>Core set, plus a person card for folding one family member’s answers. No mock uses either. Do not hide anything needed to finish the task.</p>",
    "anatomy": {"figure": acc(Q1, Q2), "callouts": [(20, 15), (94, 15), (30, 50)],
                "parts": [("Summary", "The control, at least 44px tall."), ("Marker", "A plus that rotates to a cross when open."), ("Body", "Muted detail text.")]},
    "variants": [
        {"title": "Multi-open", "html": acc(Q1, Q2, Q3), "code": '<div class="accordion">\n  <details>\n    <summary>What does Verified mean?</summary>\n    <div class="accordion__body">…</div>\n  </details>\n</div>'},
        {"title": "Single-open", "html": acc(Q1, Q2, Q3, group="sure"), "caption": "Give the <code>details</code> a shared <code>name</code>."},
        {"title": "Person card, with initial", "html": PERSON, "caption": "A chevron flips when open; <code>data-invalid</code> turns the border red."},
    ],
    "sizes": {"na": "One size."},
    "states": {"note": "Only real pointer hover tints the summary; there is no <code>data-state</code> hook, so the Hover column looks like Default. Active and disabled are not styled.",
               "columns": [DEFAULT, HOVER, FOCUS, ACTIVE],
               "rows": [("Closed", block('<div class="accordion">' + details(*Q1, s="{s}") + "</div>")),
                        ("Expanded", block('<div class="accordion">' + details(*Q1, attrs=" open", s="{s}") + "</div>"))]},
    "responsive": ["Full width; titles wrap beside the marker."],
    "theming": THEME,
    "a11y": {"role": "Native disclosure; the browser exposes expanded or collapsed.",
             "keys": [("<kbd>Tab</kbd>", "Moves between summaries."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Opens or closes.")],
             "focus": FOCUS_TEXT, "labelling": "The summary text is the name. The CSS plus sign may be read aloud by some screen readers. For an invalid person card, say what is wrong in text.",
             "contrast": [("Summary", "--color-fg-default", "--color-bg-surface", 4.5), ("Body", "--color-fg-muted", "--color-bg-surface", 4.5)],
             "motion": "The marker rotates over <code>--duration-base</code>; content appears at once. " + REDUCED, "touch": "Summaries are at least 44px."},
    "content": ["Write titles as the question someone would ask.", "Keep bodies to a few sentences."],
    "dos": [
        (acc(Q1, Q2), "Titles that say what is inside.", acc(("More", Q1[1]), ("Info", Q2[1])), "“More” and “Info” cannot be told apart."),
        (acc(Q3), "Fold away optional explanation.",
         block('<div class="accordion">' + details("Where do you live?", '<p>Required to finish setup.</p>') + "</div>"), "Do not hide a required question."),
    ],
    "code": '<div class="accordion">\n  <details name="sure">\n    <summary>What does Verified mean?</summary>\n    <div class="accordion__body">The organiser’s listing was checked again today.</div>\n  </details>\n</div>',
    "classes": [(".accordion", "Bordered group of <code>details</code>."), (".accordion__body", "Detail."), (".person-card", "Family member disclosure."),
                (".person-card__initial / __text / __name / __meta / __chev / __body", "Parts."), ("open", "Expanded."), ("data-invalid", "Person card with an error.")],
    "sources": [],
}

COMPONENTS = [top_bar, sidebar, bottom_nav, tabs, breadcrumb, pagination, skip_link, stepper, footer, segmented,
              card, subtle_panel, dialog, tooltip, divider, layout, accordion]
