"""Components extracted from the Collections mocks (L1-037, L2-325 to L2-343): the public collection page with its signup
and emails, and the Oggio Admin pieces that build a collection and let a carousel take its events from one.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
import re

from mockparts import part

DEF = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')
RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")]
TEXT = ("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5)
MUTED = ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5)
ON_SURFACE = ("Text on surface", "--color-fg-default", "--color-bg-surface", 4.5)
MUTED_SURFACE = ("Muted text on surface", "--color-fg-muted", "--color-bg-surface", 4.5)
MUTED_SUBTLE = ("Muted text on subtle", "--color-fg-muted", "--color-bg-subtle", 4.5)
ACCENT = ("Accent line on page", "--color-fg-accent", "--color-bg-canvas", 4.5)
INK = ("Text on the ink band", "--color-fg-inverse", "--color-bg-inverse", 4.5)
RING_PAGE = ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)
RING_SURFACE = ("Focus ring on surface", "--color-focus-ring", "--color-bg-surface", 3)
STATIC = "Static. Nothing in it takes focus or responds to the pointer; controls placed beside it keep their own states."


def a11y(role, labelling, contrast, keys=(), focus="Nothing here takes focus; controls placed inside keep their own focus ring.",
         motion="No motion of its own.", touch="Not a target of its own; controls placed inside keep their own target size."):
    return {"role": role, "keys": list(keys), "focus": focus, "labelling": labelling, "contrast": contrast, "motion": motion, "touch": touch}


def safe(markup):
    """Make lifted markup quiet on a documentation page: no form actions, no in-page jumps, and every id a list refers to made unique."""
    out = re.sub(r'\saction="[^"]*"', "", markup)
    out = re.sub(r'href="#[^"]+"', 'href="#"', out)
    ids = set(re.findall(r'\sid="([^"]+)-\{n\}"', out))

    def fix(m):
        return m.group(1) + " ".join(f"{t}-{{n}}" if t in ids else t for t in m.group(2).split()) + '"'
    return re.sub(r'(\saria-(?:describedby|labelledby)=")([^"]+ [^"]+)"', fix, out)


def lift(source, cls, nth=0):
    return safe(part(source, cls, nth))


def swap(markup, old, new):
    """Change a specimen for a do/don't, and fail loudly if the mock no longer holds what is being changed."""
    if old not in markup:
        raise SystemExit(f"c_collections: {old!r} is not in the specimen")
    return markup.replace(old, new, 1)


def block(markup):
    return f'<div class="ds-block ds-force">{markup}</div>'


def adm(markup):
    """Admin rules are scoped to .adm. On a page that class is the app grid, so a specimen switches the grid off."""
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def narrow(markup, width="24rem"):
    return f'<div style="width: min(100%, {width})">{markup}</div>'


def contain(markup, height="18rem"):
    return f'<div class="ds-block"><div class="ds-contain ds-force adm" style="display: block; height: {height}">{markup}</div></div>'


# ---------------------------------------------------------------- more tab ----
NAV_CLOSED = lift("pages/admin-collections/default", "bottom-nav")
NAV_OPEN = lift("pages/admin-collections/more", "bottom-nav")
NAV_SOURCES = lift("pages/admin-sources/default", "bottom-nav")
MORE_STATE = swap(lift("pages/admin-collections/default", "adm-navmore"), "<summary>", "<summary {s}>")
MORE_CODE = """<nav class="bottom-nav" aria-label="Admin"><ul>
  <li><a href="/events">…Events</a></li>
  <li><a href="/carousels">…Carousels</a></li>
  <li><a href="/collections" aria-current="page">…Collections</a></li>
  <li><a href="/home-page">…Home page</a></li>
  <li><details class="adm-navmore">
    <summary><svg class="icon" aria-hidden="true">…</svg>More</summary>
    <div class="adm-menu"><a href="/sources">…Sources</a><a href="/admins">…Admins</a></div>
  </details></li>
</ul></nav>"""

more_tab = {
    "slug": "more-tab",
    "name": "More tab",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The fifth place in Oggio Admin’s phone bar. It holds Sources and Admins in a small menu, so Collections fits beside Events, Carousels and Home page.",
    "native": "<code>&lt;details&gt;</code> and <code>&lt;summary&gt;</code> in the bar’s list, holding links",
    "overview": '<p>Use only in the Oggio Admin <a href="bottom-navigation.html">bottom bar</a>, below 768px. The bar keeps the four places an admin '
                "visits every day and puts the two they visit rarely under More. The menu opens upward from the tab. From 768px the side rail lists "
                "all six places and the More tab is not drawn (L2-325, changing L2-114).</p>",
    "anatomy": {
        "figure": contain(NAV_OPEN),
        "parts": [("Bar", "Five columns: Events, Carousels, Collections, Home page, More. They share the width equally, each at least as wide as its label."),
                  ("More", "An icon over its label, like the other tabs. It reads as current on the Sources and Admins pages."),
                  ("Menu", "Opens above the bar at the right edge, as wide as the rail but no more than 70% of the screen."),
                  ("Links", "Sources and Admins, each with its icon. The current one is tinted.")],
    },
    "variants": [
        {"title": "Closed", "html": contain(NAV_CLOSED, "7rem"), "caption": "On the Collections page: Collections is current and More is closed.", "code": MORE_CODE},
        {"title": "Open", "html": contain(NAV_OPEN), "caption": "More opened: Sources and Admins sit above the bar."},
        {"title": "Current", "html": contain(NAV_SOURCES, "7rem"),
         "caption": "On Sources, More is drawn as current, so the bar always shows where the admin is."},
    ],
    "sizes": {"na": "One size. The tabs share the bar’s width; each is at least 44px tall."},
    "states": {"note": "Forced with <code>data-state</code> on the summary. Open has the same look as hover.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("More", contain(MORE_STATE, "6rem"))]},
    "responsive": ["Below 768px only. From 768px the side rail lists Events, Sources, Carousels, Collections, Home page and Admins, and the bar is hidden.",
                   "Labels never wrap or break. The five columns share the width but none gets narrower than its word, with 8px between them; at 320px every tab is at least 50px wide.",
                   "The menu opens upward, so it never runs under the bottom edge or the safe area."],
    "theming": "The bar uses <code>--color-bg-bar</code> in both themes. The menu is the admin menu surface; the current link takes <code>--color-bg-subtle</code>.",
    "tokens": ["--color-bg-bar", "--layout-sidebar-width"],
    "a11y": a11y("A disclosure inside the bar’s list. The summary is the button; the menu holds two links, and the current one has <code>aria-current=\"page\"</code>.",
                 "The visible word “More” is the summary’s name. Its icon is decorative.",
                 [("Tab label on the bar", "--color-fg-subtle", "--color-bg-bar", 4.5), ("Current label on the bar", "--color-fg-default", "--color-bg-bar", 4.5),
                  ("Menu link on surface", "--color-fg-default", "--color-bg-surface", 4.5), RING_PAGE],
                 keys=[("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves through the tabs, then into an open menu."),
                       ("<kbd>Enter</kbd>, <kbd>Space</kbd> on More", "Opens or closes the menu."),
                       ("<kbd>Esc</kbd>", "Closes the menu and returns focus to More.")],
                 focus="The ring is drawn inside the tab, so the bar’s edge never clips it.",
                 motion="None. The menu appears without animation.",
                 touch="Each tab is at least 44px tall and 50px wide. Menu links are 44px tall."),
    "content": ["The label is “More”, never “…” alone.", "Only Sources and Admins go under More. A place an admin uses every day belongs in the bar.",
                "Keep the order of the rail: Sources comes before Admins."],
    "dos": [
        (contain(NAV_SOURCES, "7rem"), "Mark More as current when its menu holds the current page.",
         contain(swap(NAV_SOURCES, "<summary data-current>", "<summary>"), "7rem"), "With no current tab the admin cannot tell where they are."),
        (contain(NAV_CLOSED, "7rem"), "Keep five tabs, each with a word.",
         contain(swap(NAV_CLOSED, '<details class="adm-navmore">', '<details class="adm-navmore" hidden>'), "7rem"),
         "Dropping More hides Sources and Admins from phones altogether."),
    ],
    "code": MORE_CODE,
    "classes": [(".adm .bottom-nav ul", "Five columns in Oggio Admin, each at least as wide as its label."), (".adm-navmore", "The More tab: a <code>&lt;details&gt;</code>."),
                (".adm-navmore summary[data-current]", "More while Sources or Admins is open."), (".adm-navmore .adm-menu", "The menu, opening upward.")],
    "sources": ["pages/admin-collections/default", "pages/admin-collections/more", "pages/admin-sources/default"],
    "drift": "with Collections the bar would need six tabs, so Sources and Admins moved under More. Equal columns broke “Collections” at 320px; columns now never get narrower than their word, which replaces the five-item rule added with Sources.",
}

# ---------------------------------------------------------- collection row ----
LIST = "pages/admin-collections/default"
ROW_LIVE, ROW_SOON, ROW_DRAFT = lift(LIST, "adm-coll", 0), lift(LIST, "adm-coll", 1), lift(LIST, "adm-coll", 4)
TOOLS = lift(LIST, "adm-colltools")


def colls(*rows):
    return adm(f'<ul class="adm-colls">{"".join(rows)}</ul>')


ROW_STATE = swap(ROW_LIVE, '<h2 class="adm-coll__name"><a href="#">', '<h2 class="adm-coll__name"><a href="#" {s}>')
ROW_CODE = """<ul class="adm-colls">
  <li class="adm-coll">
    <a class="adm-coll__art" href="/collections/…" tabindex="-1" aria-label="Edit Summer by the Water"><img src="…" alt="" data-focus="bottom"></a>
    <div class="adm-coll__body">
      <h2 class="adm-coll__name"><a href="/collections/…">Summer by the Water</a><span class="adm-flag adm-success">Published</span></h2>
      <p class="adm-coll__tagline">Beaches, splash pads and paddling around Ottawa</p>
      <p class="adm-coll__meta"><span><b>18</b> events · updates itself</span><span>…1,284 subscribers</span><span>Edited 30 minutes ago by Priya Shah</span></p>
    </div>
    <div class="adm-coll__tools">
      <button type="button" class="btn btn--sm">…Copy link<span class="sr-only"> to Summer by the Water</span></button>
      <a class="btn btn--sm" href="https://oggio.ca/c/summer-by-the-water" target="_blank" rel="noopener">…View page<span class="sr-only"> of Summer by the Water (opens in a new tab)</span></a>
      <a class="btn btn--sm btn--primary" href="/collections/…">Edit<span class="sr-only"> Summer by the Water</span></a>
    </div>
  </li>
</ul>"""

collection_row = {
    "slug": "collection-row",
    "name": "Collection row",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One collection on the Collections page: its hero, name and status, the tagline, its counts and the last edit, with Copy link, View page and Edit.",
    "native": "<code>&lt;li&gt;</code> holding a heading link, a picture link out of the tab order, and buttons",
    "overview": "<p>Use on the Collections page of Oggio Admin, one row per collection, the most recently edited first. The filters All, Published, "
                "Scheduled and Draft and the search sit above the list. The name and the picture both open the editor; the picture is taken out of "
                'the tab order so the keyboard meets one link per row. “View page” shows only on a published collection. A row never shows who '
                "subscribed: only how many (L2-325).</p>",
    "anatomy": {
        "figure": colls(ROW_LIVE),
        "parts": [("Picture", "The hero, cropped to keep the edge the team chose in view."), ("Name and status", "The name links to the editor. The flag says Published, Goes live {when} or Draft."),
                  ("Tagline", "One line under the name, as on the page."),
                  ("Counts", "Events and how they are chosen, subscribers or “Emails off”, then who edited last and when."),
                  ("Tools", "Copy link and Edit always; View page once it is published.")],
    },
    "variants": [
        {"title": "Published", "html": colls(ROW_LIVE), "caption": "Live at its link, with subscribers.", "code": ROW_CODE},
        {"title": "Scheduled", "html": colls(ROW_SOON), "caption": "The flag gives the time it goes live, in Toronto time. There is no page to view yet."},
        {"title": "Draft", "html": colls(ROW_DRAFT), "caption": "A draft with email updates off."},
        {"title": "Filters and search", "html": adm(TOOLS),
         "caption": "Above the list. Each filter carries its count; the search matches the name."},
    ],
    "sizes": {"na": "One size. The row grows with its text."},
    "states": {"note": "Forced with <code>data-state</code> on the name. The buttons are the standard small <a href=\"button.html\">button</a>.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Name", colls(ROW_STATE))]},
    "responsive": ["Below 576px the picture is a 96px column beside the text, at 4:3, and the buttons sit under both.",
                   "From 576px the picture is a 160px column at 16:10, and the search sits to the right of the filters.",
                   "From 992px the picture is 180px and the buttons move into a third column on the right, in one line.",
                   "The name and the status flag wrap together; the counts wrap item by item."],
    "theming": "Rows are <code>--color-bg-surface</code> cards with the admin hairline, and the picture is inset with its own corners. The chosen filter is a filled pill in <code>--color-bg-inverse</code>. Published takes the success colours, Goes live the accent and Draft the muted flag, in both themes.",
    "themes": colls(ROW_LIVE, ROW_SOON),
    "a11y": a11y("A list of collections. Each item holds a heading with the name link, a picture link the keyboard skips, and its buttons.",
                 "The picture link is named “Edit {name}”. Each button carries hidden text that names the collection: “Copy link to {name}”, "
                 "“View page of {name} (opens in a new tab)”, “Edit {name}”. After Copy link, “Link copied · oggio.ca/c/{slug}” is announced.",
                 [ON_SURFACE, MUTED_SURFACE, ("Published flag", "--color-success-fg", "--color-success-bg", 4.5),
                  ("Goes live flag", "--color-fg-accent", "--color-accent-subtle", 4.5), MUTED_SUBTLE, RING_SURFACE],
                 keys=LINK_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd> on Copy link", "Copies the link.")],
                 focus=RING, motion="None.",
                 touch="The small buttons are at least 44px tall with 8px between them; on a phone they wrap under the picture and text."),
    "content": ["Status: “Published”, “Goes live Mon 15 Jun, 07:00” or “Draft”.",
                "Counts: “18 events · updates itself” or “6 events · hand-picked”, then “1,284 subscribers” or “Emails off”, then “Edited 30 minutes ago by Priya Shah”.",
                "Never show a subscriber’s address or name, here or anywhere in Admin.",
                "An empty search reads “No collections match.” with the way back to All."],
    "dos": [
        (colls(ROW_SOON), "Say when a scheduled collection goes live.",
         colls(swap(ROW_SOON, "Goes live Mon 15 Jun, 07:00", "Scheduled")), "“Scheduled” alone makes the admin open it to find out when."),
        (colls(ROW_LIVE), "Name the collection in every button’s accessible name.",
         colls(re.sub(r'<span class="sr-only">[^<]*</span>', "", ROW_LIVE)), "Five rows of “Edit, Edit, Edit” tell a screen-reader user nothing."),
    ],
    "code": ROW_CODE,
    "classes": [(".adm-newcoll", "New collection, the page’s one accent button."), (".adm-colltools", "Filters and search above the list."), (".adm-colls", "The list."), (".adm-coll", "One collection."),
                (".adm-coll__art", "The picture link, out of the tab order."), (".adm-coll__body / __name / __tagline / __meta", "Text."),
                (".adm-coll__tools", "Copy link, View page and Edit."), (".adm-flag.adm-accent", "The Goes live flag.")],
    "sources": ["pages/admin-collections/default", "pages/admin-collections/scheduled", "pages/admin-collections/drafts",
                "pages/admin-collections/no-match", "pages/admin-collections/copied"],
}

# ------------------------------------------------------- collection editor ----
ED = "pages/admin-collection/default"
HEAD = lift(ED, "adm-collhead")
TABS = lift(ED, "adm-tabs")
DETAILS = lift(ED, "adm-group", 0)
BAR_UNSAVED = lift("pages/admin-collection/unsaved", "adm-pending")
BAR_UNPUBLISHED = lift("pages/admin-collection/unpublished", "adm-pending")
BAR_DRAFT = lift("pages/admin-collection/new", "adm-pending")
STALE = lift("pages/admin-collection/stale", "adm-alert")
MEMBERS = lift("pages/admin-collection/hand-picked", "adm-members")
ADD_EVENT = lift("pages/admin-collection/hand-picked", "adm-addevent")
RULE_ERROR = lift("pages/admin-collection/rule-error", "field", 0)


def bar(markup):
    """The bar is fixed to the foot of the editor; on this page it sits in the flow."""
    return adm(swap(markup, '<footer class="adm-pending adm-pending--wrap"', '<footer class="adm-pending adm-pending--wrap" style="position: static"'))


EDITOR_CODE = """<div class="page-head adm-heading adm-collhead">
  <div><h1>Summer by the Water <span class="adm-flag adm-success">Published</span></h1>
    <p class="text-muted">18 events · 1,284 subscribers · edited 30 minutes ago by Priya Shah</p></div>
  <div class="adm-headtools">…Copy link, View page, More actions…</div>
</div>
<div class="tabs adm-tabs" role="tablist" aria-label="Summer by the Water">
  <button class="tab" type="button" role="tab" id="tab-page" aria-selected="true" aria-controls="panel">Page</button>
  <button class="tab" type="button" role="tab" id="tab-events" aria-selected="false" tabindex="-1">Events · 18</button>
  <button class="tab" type="button" role="tab" id="tab-email" aria-selected="false" tabindex="-1">Email updates</button>
</div>
<div class="adm-tabpanel" role="tabpanel" id="panel" aria-labelledby="tab-page">
  <form class="adm-form"><section class="adm-group" aria-labelledby="details-title">…</section>…</form>
</div>
<footer class="adm-pending adm-pending--wrap" aria-label="Unsaved changes">…Discard, Save draft, Publish changes…</footer>"""

collection_editor = {
    "slug": "collection-editor",
    "name": "Collection editor",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The frame of a collection’s editor: the heading and its actions, the Page, Events and Email updates tabs, the grouped form and the bar that saves or publishes.",
    "native": "ARIA tabs on <code>&lt;button&gt;</code>, a form in a tab panel, and a <code>&lt;footer&gt;</code> bar",
    "overview": "<p>Use for the one editor at <code>/collections/{id}</code>. The heading says what the collection is and what state it is in; its "
                "actions are Copy link, View page (Preview before it is published) and a More actions menu with Unpublish and Delete. The "
                "tabs split the work: Page for the words, hero and sections, Events for what the collection holds, Email updates for the list. "
                "Each tab is a form of titled groups. Nothing reaches families until Publish; the bar says so whenever something is unsaved "
                "(L2-326 to L2-330).</p>",
    "anatomy": {
        "figure": adm(HEAD + TABS + '<div class="adm-tabpanel"><form class="adm-form">' + DETAILS + "</form></div>"),
        "parts": [("Heading", "The name, its status flag, and the counts and last edit under it."),
                  ("Actions", "Copy link, View page or Preview, and More actions: Unpublish, Delete collection."),
                  ("Tabs", "Page, Events with its count, Email updates."),
                  ("Group", "A titled part of the form: Details, Hero image, Page sections."),
                  ("Bar", "What is unsaved and what Publish will do.")],
    },
    "variants": [
        {"title": "Heading and tabs", "html": adm(HEAD + TABS), "caption": "A published collection. Before publishing, View page reads Preview.", "code": EDITOR_CODE},
        {"title": "Details", "html": adm(f'<form class="adm-form" style="max-width: 40rem">{DETAILS}</form>'),
         "caption": "Name, Tagline, Introduction and Link, each with its limit. Changing the link keeps the old one as a redirect."},
        {"title": "Unsaved changes", "html": bar(BAR_UNSAVED), "caption": "On a published collection the live page does not change until Publish changes."},
        {"title": "Saved, not published", "html": bar(BAR_UNPUBLISHED), "caption": "A published collection whose saved changes families don’t see yet, with Publish changes only."},
        {"title": "Draft", "html": bar(BAR_DRAFT), "caption": "A draft with nothing unsaved keeps the bar, with Publish only."},
        {"title": "Changed by someone else", "html": adm(f'<div class="adm-form">{STALE}</div>'),
         "caption": "Saving over another admin’s newer version is refused; the alert says who and when, keeps the edits and offers Reload."},
        {"title": "Hand-picked events", "html": adm(f'<div style="max-width: 40rem">{ADD_EVENT}{MEMBERS}</div>'),
         "caption": "On Events, a search adds an event with one press. Each event is a card with Move up, Move down and Remove; the list keeps their order."},
        {"title": "Rule with a mistake", "html": adm(f'<div style="max-width: 40rem">{RULE_ERROR}</div>'),
         "caption": "On Events, a rule that cannot be read says where it went wrong and keeps the text."},
    ],
    "sizes": {"na": "One size. The form is one column; from 992px Page preview takes a side column."},
    "states": {"na": "The tabs, fields and buttons are the standard <a href=\"tabs.html\">tabs</a>, <a href=\"text-field.html\">text field</a> and "
                     "<a href=\"button.html\">button</a> with their own states."},
    "responsive": ["Below 768px the heading’s actions wrap under the name and share the width; from 768px they sit at the right.",
                   "The tabs scroll sideways if they do not fit; at 320px all three fit.",
                   "From 992px the form takes the wide column and <a href=\"page-preview.html\">Page preview</a> the narrow one.",
                   "The bar sticks to the foot of the screen, above the phone bar below 768px; there its buttons sit under the message."],
    "theming": "The editor sits on the page colour; groups are separated by the admin hairline. The bar is a raised surface in both themes.",
    "a11y": a11y("Tabs: a <code>tablist</code> named for the collection, three <code>tab</code> buttons and one <code>tabpanel</code> that holds the form. "
                 "Groups are <code>&lt;section&gt;</code>s named by their headings. The bar is a <code>&lt;footer&gt;</code> named “Unsaved changes”, “Unpublished changes” or “Draft”.",
                 "Every field has a visible label; counters and hints are tied with <code>aria-describedby</code>. The More actions button is named "
                 "“More actions”. Changing tabs never discards an edit.",
                 [TEXT, MUTED, ("Published flag", "--color-success-fg", "--color-success-bg", 4.5), RING_PAGE],
                 keys=[("<kbd>Tab</kbd>", "Moves into the selected tab, then into its panel."),
                       ("<kbd>←</kbd> / <kbd>→</kbd>", "Moves between tabs and selects."), ("<kbd>Home</kbd> / <kbd>End</kbd>", "First or last tab."),
                       ("<kbd>Esc</kbd> in More actions", "Closes the menu and returns focus to its button.")],
                 focus=RING + " When Publish is refused, focus moves to the summary “Fix {n} things before publishing”, which links to the first.",
                 motion="None. The bar appears without animation.",
                 touch="Tabs and buttons are at least 44px tall."),
    "content": ["Bar: “Unsaved changes · the live page won’t change until you publish” or “Unsaved changes · it stays a draft until you publish”, "
                "with Discard, Save draft and Publish (Publish changes once it is published).",
                "A clean draft: “Draft · it stays a draft until you publish” with Publish.",
                "Limits: Name 1 to 60, Tagline up to 100, Introduction up to 600. Link: 3 to 60 of <code>a-z</code>, <code>0-9</code> and <code>-</code>, starting and ending with a letter or digit; a link once used is never given to another collection.",
                "Never put a family’s data in the editor: it shows counts, not people."],
    "dos": [
        (bar(BAR_UNSAVED), "Say what Publish will change for families.", bar(swap(BAR_UNSAVED, " · the live page won’t change until you publish", "")),
         "“Unsaved changes” alone leaves the admin guessing whether families already see them."),
        (adm(TABS), "Count what a tab holds when the number helps.", adm(swap(TABS, "Events · 18", "Events (18 events)")),
         "Repeating the word makes the tab long and wraps it on a phone."),
    ],
    "code": EDITOR_CODE,
    "classes": [(".adm-collhead", "The heading, its flag and its actions."), (".adm-tabs", "The tablist."), (".adm-tabpanel", "The panel."),
                (".adm-form / .adm-group", "The form and a titled group."), (".adm-slug", "The link field with its fixed start."),
                (".adm-code", "Monospace text for rules and queries."), (".adm-listhead / .adm-members", "The line over a list of events, and the list."),
                (".adm-addevent / .adm-found", "The search for an event to add, and its results."),
                (".adm-pending / --wrap", "The bar; with --wrap, three buttons keep their labels and wrap on a small phone.")],
    "sources": ["pages/admin-collection/default", "pages/admin-collection/unsaved", "pages/admin-collection/unpublished", "pages/admin-collection/new", "pages/admin-collection/stale",
                "pages/admin-collection/rule-error", "pages/admin-collection/events", "pages/admin-collection/hand-picked", "pages/admin-collection/menu"],
    "drift": "the design’s bar for a clean draft was missing; the mock keeps the bar with Publish only, and L2-330 says so.",
}

# ------------------------------------------------------------- hero picker ----
HERO_GROUP = lift(ED, "adm-group", 1)
HERO_EMPTY = lift("pages/admin-collection/new", "adm-herobox")
SHEET = lift("dialogs/admin-collection-hero/default", "dialog__panel")
SHEET_UP = lift("dialogs/admin-collection-hero/uploaded", "dialog__panel")
SHEET_BAD = lift("dialogs/admin-collection-hero/invalid", "dialog__panel")
SHEET_GENERATE = lift("dialogs/admin-collection-hero/generate-results", "dialog__panel").replace(" autofocus", "")
SHEET_MADE = lift("dialogs/admin-collection-hero/generated", "dialog__panel").replace(" autofocus", "")
HERO_CODE = """<section class="adm-group" aria-labelledby="hero-title">
  <div class="adm-pair"><h2 id="hero-title">Hero image</h2><button type="button" class="adm-text">…Replace<span class="sr-only"> the hero image</span></button></div>
  <div class="adm-herobox"><img src="…" alt="Children with buckets running along the water’s edge at sunset, a pier behind them" data-focus="bottom"></div>
  <div class="adm-focus" role="group" aria-labelledby="focus-label"><span class="section-label" id="focus-label">Keep in view</span>
    <button type="button" aria-pressed="false">Top</button>
    <button type="button" aria-pressed="false">Middle</button>
    <button type="button" aria-pressed="true">Bottom</button>
  </div>
  <div class="field"><label class="section-label" for="alt">Alt text</label><input class="input" id="alt" type="text" maxlength="140" aria-describedby="alt-hint" value="…">
    <small id="alt-hint" class="text-caption">Read aloud by screen readers</small></div>
</section>"""

hero_picker = {
    "slug": "hero-picker",
    "name": "Hero picker",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "A collection’s hero in the editor: the picture at the page’s widest crop, the edge to keep in view, its alt text, and the sheet that replaces it.",
    "native": "An <code>&lt;img&gt;</code> in a frame, a group of toggle buttons, a text field, and a dialog to choose, upload or generate",
    "overview": "<p>Use in the Hero image group of the Page tab. The frame shows the 21:9 crop a wide screen gets; “Keep in view” says which edge "
                "every narrower crop keeps. Replace opens a sheet with Oggio’s image library and an upload; a new image needs alt text before it "
                "can be used. Changing the hero is an edit like any other: families see it after Publish (L2-327). With image generation set up, "
                "“Generate one” stands beside “Upload an image” and turns the sheet into the "
                "<a href=\"generate-image-panel.html\">generate image panel</a> at 21:9 (L2-365).</p>",
    "anatomy": {
        "figure": adm(f'<div style="max-width: 40rem">{HERO_GROUP}</div>'),
        "parts": [("Replace", "Opens the sheet."), ("Frame", "The hero at 21:9, cropped as the page crops it."),
                  ("Keep in view", "Top, Middle or Bottom: the edge every crop keeps."), ("Alt text", "Up to 140 characters, read aloud on the page.")],
    },
    "variants": [
        {"title": "Chosen", "html": adm(f'<div style="max-width: 40rem">{HERO_GROUP}</div>'), "caption": "Bottom keeps the children in view on a phone.", "code": HERO_CODE},
        {"title": "None yet", "html": adm(f'<div style="max-width: 40rem">{HERO_EMPTY}</div>'), "caption": "A new collection. It cannot be published until it has a hero and alt text."},
        {"title": "Sheet", "html": adm(narrow(SHEET, "36rem")), "caption": "The library and the upload. The current hero is marked."},
        {"title": "Uploaded", "html": adm(narrow(SHEET_UP, "36rem")), "caption": "A new image joins the library at the front, chosen. Its alt text is written in the editor."},
        {"title": "Can’t be used", "html": adm(narrow(SHEET_BAD, "36rem")), "caption": "Too small: the sheet gives the image’s size and the size it needs, and keeps the current hero."},
        {"title": "Generating", "html": adm(narrow(SHEET_GENERATE, "36rem")),
         "caption": "“Generate one” retitles the sheet “Generate a hero image”. “Image library” leads back, and the sheet’s own Cancel and Use this image are gone: the panel has its own buttons."},
        {"title": "Generated", "html": adm(narrow(SHEET_MADE, "36rem")),
         "caption": "“Use as hero” returns to the library with the new picture first, chosen, with a “Generated” chip. Use this image makes it the hero of the draft."},
    ],
    "sizes": {"na": "The frame fills the column at 21:9."},
    "states": {"na": "The pressed toggle is a filled pill in <code>--color-bg-inverse</code>. The field and dialog are the standard "
                     "<a href=\"text-field.html\">text field</a> and <a href=\"dialog.html\">dialog</a> with their own states."},
    "responsive": ["The frame keeps 21:9 at every width; the page itself crops 4:3, 16:9 and 21:8.",
                   "The library shows two columns at every width. “Upload an image” and “Generate one” share one row at every width.",
                   "Below 768px the sheet rises from the bottom; from 768px it is a centred dialog."],
    "theming": "The frame’s empty state uses <code>--color-bg-subtle</code> with the admin dashed border; the picture itself does not change with the theme.",
    "a11y": a11y("A titled group. Keep in view is a <code>group</code> of three toggle buttons named by its label, with exactly one pressed.",
                 "The frame’s image carries the alt text the admin wrote, so what they hear is what families will hear. Replace is named "
                 "“Replace the hero image”. In the sheet each image is a toggle button named by its description, and the current one is pressed. "
                 "A generated image is named by the sentence the model wrote, and its chip reads “Generated”.",
                 [ON_SURFACE, MUTED, ("Pressed toggle", "--color-fg-inverse", "--color-bg-inverse", 4.5), RING_PAGE,
                  ("“Generate one” in the sheet", "--color-fg-accent", "--color-bg-surface-raised", 4.5),
                  ("“Generated” on a picture", "--color-fg-accent", "--color-bg-surface", 4.5)],
                 keys=BUTTON_KEYS + [("<kbd>Esc</kbd> in the sheet", "Closes it, keeps the current hero and returns focus to Replace.")],
                 focus=RING + " When the sheet closes, focus returns to Replace.",
                 motion="As the standard <a href=\"dialog.html\">dialog</a>.",
                 touch="Toggle buttons and library images are at least 44px tall."),
    "content": ["Alt text describes what is in the picture, not why it was chosen: “Children with buckets running along the water’s edge at sunset, a pier behind them”.",
                "The sheet asks for “At least 2400 × 1000 px” and says the reason a file was refused.",
                "Keep faces away from the edges, as the sheet says, so every crop keeps them whole.",
                "The two ways in read “Upload an image” and “Generate one”. The generating sheet is titled “Generate a hero image” and its way back reads “Image library”.",
                "A generated hero arrives with the model’s sentence as alt text and “Middle” kept in view. Families see it with the "
                "<a href=\"illustration-label.html\">illustration label</a>."],
    "dos": [
        (adm(f'<div style="max-width: 40rem">{HERO_GROUP}</div>'), "Write alt text that says what is in the picture.",
         adm(f'<div style="max-width: 40rem">{swap(HERO_GROUP, "Children with buckets running along the water’s edge at sunset, a pier behind them", "summer-hero-final.jpg")}</div>'),
         "A file name is read aloud as nonsense."),
        (adm(f'<div style="max-width: 40rem">{HERO_GROUP}</div>'), "Choose the edge that keeps the subject in view on a phone.",
         adm(f'<div style="max-width: 40rem">{swap(swap(HERO_GROUP, "aria-pressed=\"true\">Bottom", "aria-pressed=\"false\">Bottom"), "aria-pressed=\"false\">Top", "aria-pressed=\"true\">Top")}</div>'),
         "Top keeps the sky; on a 4:3 phone crop the children are cut off."),
    ],
    "code": HERO_CODE,
    "classes": [(".adm-herobox", "The 21:9 frame."), (".adm-herobox--empty", "No hero yet."), (".adm-focus", "Keep in view and its three toggles."), (".adm-library", "The image library in the sheet."),
                (".adm-upload", "The upload button in the sheet."), (".adm-ways / --two", "The row that holds Upload an image and Generate one."),
                (".adm-upload--generate", "Generate one, in the accent colour."), (".adm-flag.adm-made", "The “Generated” chip on a library picture."),
                ("button.adm-back", "“Image library”, the way back from generating."),
                ('img[data-focus="top|middle|bottom"]', "The edge every crop keeps.")],
    "sources": ["pages/admin-collection/default", "pages/admin-collection/new", "dialogs/admin-collection-hero/default",
                "dialogs/admin-collection-hero/uploaded", "dialogs/admin-collection-hero/busy", "dialogs/admin-collection-hero/invalid",
                "dialogs/admin-collection-hero/generate", "dialogs/admin-collection-hero/generate-results", "dialogs/admin-collection-hero/generated"],
    "drift": "the design’s middle option was “center”; the mock says “Middle” to match Top and Bottom.",
}

# ------------------------------------------------------------ section list ----
SECTIONS = lift(ED, "adm-sections")
OPENED = lift("pages/admin-collection/sections", "adm-section--open")
NOTE = lift("pages/admin-collection/dinosaurs", "adm-section", 2)
OPEN_TEXT = lift("pages/admin-collection/text-section", "adm-section--open")
OPEN_FEATURED = lift(ED, "adm-section--open")
OPEN_ENDED = lift("pages/admin-collection/featured-ended", "adm-section--open")
OPEN_SIGNUP = lift("pages/admin-collection/signup-section", "adm-section--open")
KINDS = lift("pages/admin-collection/sections", "adm-kinds")
ADD = lift(ED, "adm-addsection")
FIRST = lift("pages/admin-collection/sections", "adm-section", 0)
SECTION_STATE = swap(FIRST, '<button class="adm-section__open" type="button"', '<button class="adm-section__open" type="button" {s}')
SECTION_CODE = """<ol class="adm-sections">
  <li class="adm-section">
    <div class="adm-section__head">
      <span class="adm-section__icon"><svg class="icon" aria-hidden="true">…</svg></span>
      <button class="adm-section__open" type="button" aria-expanded="false">
        <span class="adm-section__words"><span class="adm-section__kind">Featured event</span><span class="adm-section__summary">Paddle a canoe: first try</span></span><svg …chevron…></svg></button>
      <span class="adm-tools">
        <button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Move up: Paddle a canoe: first try" disabled>…</button>
        <button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Move down: Paddle a canoe: first try">…</button>
        <button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Remove: Paddle a canoe: first try">…</button>
      </span>
    </div>
  </li>
  …
</ol>"""


def sections(*items):
    return adm(f'<ol class="adm-sections" style="max-width: 40rem">{"".join(items)}</ol>')


section_list = {
    "slug": "section-list",
    "name": "Section list",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The sections of a collection page in the order families see them, each opening in place to edit, and the four kinds that can be added.",
    "native": "<code>&lt;ol&gt;</code> of items, each with a disclosure button and Move up, Move down and Remove buttons",
    "overview": "<p>Use in the Page sections group of the Page tab. Under the hero the page shows these sections in this order: a carousel "
                "(this collection, another one or a query), a text, a featured event, and at most one email signup. A section opens in place "
                "to edit it; the first starts open and only one is open at a time. Add section lists the four kinds and says why one cannot be added (L2-329).</p>",
    "anatomy": {
        "figure": sections(FIRST, OPENED),
        "parts": [("Icon and kind", "Carousel, Text, Featured event or Email signup."), ("Summary", "The title, and for a carousel where its events come from."),
                  ("Open", "The kind and summary are one button with a chevron."), ("Tools", "Move up, Move down and Remove, each naming the section."),
                  ("Body", "The section’s own fields, in place.")],
    },
    "variants": [
        {"title": "In order", "html": adm(f'<div style="max-width: 40rem">{SECTIONS}</div>'), "caption": "Summer by the Water’s six sections.", "code": SECTION_CODE},
        {"title": "Open", "html": sections(OPENED), "caption": "A carousel open: its title, what it shows, the query and how many events at most."},
        {"title": "Text", "html": sections(OPEN_TEXT), "caption": "A heading and plain text. A blank line starts a paragraph."},
        {"title": "Featured event", "html": sections(OPEN_FEATURED),
         "caption": "The chosen event over a search for another, and why it was picked."},
        {"title": "Featured event, ended", "html": sections(OPEN_ENDED), "caption": "The page leaves the section out until another event is chosen."},
        {"title": "Email signup", "html": sections(OPEN_SIGNUP), "caption": "The words of the signup box."},
        {"title": "Emails off", "html": sections(NOTE), "caption": "A signup section while email updates are off: the page will not show it until they are on."},
        {"title": "Add section", "html": adm(f'<div style="max-width: 40rem">{KINDS}</div>'),
         "caption": "The four kinds. Email signup is unavailable here because the page already has one."},
        {"title": "Add section, closed", "html": adm(ADD), "caption": "Under the list until it is chosen."},
    ],
    "sizes": {"na": "One size. Rows fill the column."},
    "states": {"note": "Forced with <code>data-state</code> on the open button. The tools are the standard ghost icon <a href=\"button.html\">button</a>.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Section", sections(SECTION_STATE))]},
    "responsive": ["The kind sits over the summary. The summary is cut with an ellipsis on one line; the open section’s title field shows it whole.",
                   "When the row is too narrow, the tools wrap under the summary at the right.",
                   "The kinds sit two across, and four across from 640px."],
    "theming": "Rows are <code>--color-bg-surface</code> cards; the open one takes the admin ring. The emails-off note uses the warning text colour in both themes.",
    "a11y": a11y("An ordered list: the order is the content. Each item holds a disclosure button with <code>aria-expanded</code> and "
                 "<code>aria-controls</code>, then three buttons.",
                 "The open button reads the kind and the summary. The tools are named “Move up: {title}”, “Move down: {title}” and “Remove: {title}”. "
                 "The first section cannot move up and the last cannot move down. After a move, focus stays on the button that was used.",
                 [ON_SURFACE, MUTED_SURFACE, ("Emails-off note", "--color-warning-fg", "--color-bg-surface", 4.5), RING_SURFACE],
                 keys=BUTTON_KEYS, focus=RING, motion="The chevron turns over <code>--duration-fast</code>. Reduced motion removes the turn.",
                 touch="The open button and the tools are at least 44px tall."),
    "content": ["Summaries: “This weekend · from a query”, “Free this summer · from Free This Summer”, “Before you go”.",
                "Add section explains a missing kind in place: “This page already has one”.",
                "Remove asks nothing: the bar shows the change as unsaved, and Discard brings the section back."],
    "dos": [
        (sections(FIRST), "Name every tool for its section.",
         sections(re.sub(r'aria-label="(Move up|Move down|Remove): [^"]*"', r'aria-label="\1"', FIRST)),
         "“Move up, Move down, Remove” repeated six times tells a screen-reader user nothing."),
        (adm(f'<div style="max-width: 40rem">{KINDS}</div>'), "Say why a kind cannot be added.",
         adm(f'<div style="max-width: 40rem">{swap(KINDS, "<small>This page already has one</small>", "")}</div>'),
         "A disabled button that looks like the others, with no reason, looks broken."),
    ],
    "code": SECTION_CODE,
    "classes": [(".adm-sections", "The list."), (".adm-section / --open", "One section, and the open one."), (".adm-section__head", "Icon, open button and tools."),
                (".adm-section__open / __kind / __summary", "The disclosure button and its text."), (".adm-section__body", "The fields of the open section."),
                (".adm-section__note", "Email updates are off."), (".adm-kinds / __item", "Add section."), (".adm-addsection", "The Add section button.")],
    "sources": ["pages/admin-collection/default", "pages/admin-collection/sections", "pages/admin-collection/dinosaurs"],
}

# ------------------------------------------------------------ page preview ----
MINI = lift(ED, "adm-mini")
MINI_NEW = lift("pages/admin-collection/new", "adm-mini")
MINI_OFF = lift("pages/admin-collection/emails-off", "adm-mini")


def side(markup):
    return adm(f'<div style="width: min(100%, 22rem)">{markup}</div>')


MINI_CODE = """<section class="adm-previewbox" aria-labelledby="preview-title">
  <h2 id="preview-title">Page preview</h2>
  <div class="adm-mini">
    <p class="adm-mini__url">oggio.ca/c/summer-by-the-water</p>
    <div class="adm-mini__hero"><img src="…" alt="" data-focus="bottom">
      <div class="adm-mini__band"><b>Summer by the Water</b><span>Beaches, splash pads and paddling around Ottawa</span></div></div>
    <ul class="adm-mini__sections">
      <li class="adm-mini__pick">…</li>
      <li><p><b>This weekend</b> · 4</p><span class="adm-mini__thumbs">…up to five pictures…</span></li>
      <li class="adm-mini__text"><b>Before you go</b><small>…</small></li>
      <li class="adm-mini__signup"><b>New dates every week</b><span class="adm-mini__field"></span></li>
    </ul>
  </div>
</section>"""

page_preview = {
    "slug": "page-preview",
    "name": "Page preview",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The collection page in miniature beside the editor: its address, the hero and band, and each section, following every edit before it is saved.",
    "native": "<code>&lt;section&gt;</code> with a heading; the miniature is plain text and pictures",
    "overview": "<p>Use beside every tab of the editor from 992px. It answers “where does this edit land?” without leaving the editor: the address shows a "
                "changed link, the band shows the name and tagline as typed, and each section appears in order as a few words or up to five pictures. "
                "It is not the page: Preview and View page open the real one (L2-329 criterion 11).</p>",
    "anatomy": {
        "figure": side(MINI),
        "parts": [("Address", "<code>oggio.ca/c/{slug}</code>, with the link as typed."), ("Hero", "The picture and the band, as on the page."),
                  ("Sections", "A featured event as a card with its picture and title; a carousel as its title, how many events it shows and up to five pictures; a text as its heading and two lines."),
                  ("Signup", "An ink box with its heading and an empty field, while email updates are on.")],
    },
    "variants": [
        {"title": "Published", "html": side(MINI), "caption": "Summer by the Water.", "code": MINI_CODE},
        {"title": "New draft", "html": side(MINI_NEW), "caption": "No hero and no events yet: the band still shows the name."},
        {"title": "Emails off", "html": side(MINI_OFF), "caption": "The signup goes, as the box goes from the page."},
    ],
    "sizes": {"na": "As wide as the side column; at most 352px here."},
    "states": {"na": STATIC},
    "responsive": ["From 992px it sits beside the form and stays in view while the form scrolls.",
                   "Below 992px it follows the form, before History.",
                   "Pictures keep their size: 16:9 for the hero, 64 × 48px for events. A row that is too long is cut at the edge and never scrolls."],
    "theming": "The band is ink over the picture in both themes, as on the page. The signup uses <code>--color-bg-inverse</code> and <code>--color-fg-inverse</code>, so it flips with the theme.",
    "a11y": a11y("A labelled <code>&lt;section&gt;</code>. A screen reader can read the miniature as text; its pictures are decorative.",
                 "The heading “Page preview” names it. Pictures have <code>alt=\"\"</code>: the editor already describes the hero.",
                 [("Signup text", "--color-fg-inverse", "--color-bg-inverse", 4.5), ("Address", "--color-fg-muted", "--color-bg-subtle", 4.5),
                  ("Section text", "--color-fg-default", "--color-bg-canvas", 4.5)]),
    "content": ["Show the team’s words as they type them; never fill gaps with sample text.",
                "A carousel shows its first five events, in the order families will see them, and says “No events” when it has none."],
    "dos": [
        (side(MINI), "Follow the edit before it is saved.", side(swap(MINI, "Beaches, splash pads and paddling around Ottawa", "Tagline")),
         "Placeholder text in the preview hides what families will read."),
        (side(MINI_OFF), "Leave out what families will not see.", side(MINI),
         "Showing the signup while emails are off promises a box the page will not have."),
    ],
    "code": MINI_CODE,
    "classes": [(".adm-mini", "The miniature."), (".adm-mini__url", "The address."), (".adm-mini__hero / __band", "Hero and band."),
                (".adm-mini__sections", "Sections in order."), (".adm-mini__pick / __thumbs / __text / __signup", "Each kind of section.")],
    "sources": ["pages/admin-collection/default", "pages/admin-collection/new", "pages/admin-collection/emails-off", "pages/admin-collection/unsaved"],
}

# ------------------------------------------------------------ source panel ----
CAR = "pages/admin-carousel/collections"
SOURCE = lift(CAR, "adm-source")
COMBINE = next(f for f in (lift(CAR, "adm-roles", i) for i in range(4)) if "<legend>Combine</legend>" in f)
SHOW = lift(CAR, "range-field")
ORDER = lift(CAR, "adm-order-list")
SOURCE_CODE = """<section class="adm-source" aria-labelledby="source-title">
  <h2 id="source-title">Source</h2>
  <p class="text-caption">Choose 1 to 5 published or scheduled collections. Chosen ones come first, in order.</p>
  <ul class="adm-source__list">
    <li class="adm-source__row">
      <label class="adm-source__pick"><input type="checkbox" aria-label="Use Summer by the Water" aria-describedby="src-summer" checked></label>
      <span class="adm-thumb"><img src="…" alt=""></span>
      <span class="adm-summary"><a href="/collections/…">Summer by the Water</a><small id="src-summer">18 events · updates itself</small></span>
      <span class="adm-tools">…Move up, Move down…</span>
    </li>
    <li class="adm-source__row adm-source__row--off">…<input type="checkbox" … disabled>…<small>4 events · draft — publish it to use here</small></li>
  </ul>
</section>"""


def panel(*parts):
    return adm(f'<div style="max-width: 40rem; display: grid; gap: var(--space-5)">{"".join(parts)}</div>')


source_panel = {
    "slug": "source-panel",
    "name": "Collection source",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "How a Today carousel takes its events from collections: which ones, how they combine, how many, and the order families will see.",
    "native": "A list of checkboxes, a radio group, a range input and an ordered list",
    "overview": "<p>Use in the carousel editor when the kind is “From collections”. The admin chooses one to five published or scheduled "
                "collections and puts them in order, then says whether to mix them, one event from each in turn, or show one after another. "
                "The Order list shows the result for the sample household: only events that are on and eligible today, with repeats skipped. "
                "A collection’s own page is untouched (L2-331).</p>",
    "anatomy": {
        "figure": panel(SOURCE),
        "parts": [("Choice", "A checkbox per collection, with a 44px target."), ("Collection", "Its hero, its name linking to its editor, and its events."),
                  ("Order tools", "Move up and Move down, on chosen collections only."), ("Unavailable", "A draft cannot be chosen; the line says why.")],
    },
    "variants": [
        {"title": "Source", "html": panel(SOURCE), "caption": "Summer by the Water and Free This Summer chosen, in that order.", "code": SOURCE_CODE},
        {"title": "Combine and how many", "html": panel(COMBINE, SHOW), "caption": "Mix them, or one after another; from 6 to 30 events."},
        {"title": "Order", "html": panel(ORDER), "caption": "What the sample household would see, each event marked with the collection it came from."},
    ],
    "sizes": {"na": "One size. Rows fill the column."},
    "states": {"na": "Checkboxes, radios and the range are the standard <a href=\"checkbox.html\">checkbox</a>, <a href=\"radio-group.html\">radio group</a> and "
                     "<a href=\"slider.html\">slider</a>."},
    "responsive": ["Rows keep the checkbox, picture and tools on one line; the name and its line wrap beside the picture.", "The two Combine options sit side by side when each has 224px, else stacked."],
    "theming": "A row’s picture fades to half strength when it cannot be chosen; the text keeps full contrast in both themes.",
    "a11y": a11y("A list of rows, each with a checkbox; a fieldset of two radios; a range with a text value; an ordered list.",
                 "Each checkbox is named “Use {name}” and described by its line, so a draft reads “draft — publish it to use here”. "
                 "The range reads “20 events”. Move buttons name the collection.",
                 [ON_SURFACE, MUTED, RING_PAGE],
                 keys=[("<kbd>Space</kbd> on a checkbox", "Chooses or drops the collection."), ("<kbd>↑</kbd> / <kbd>↓</kbd> in Combine", "Moves between the radios."),
                       ("<kbd>←</kbd> / <kbd>→</kbd> on the range", "Changes the number by one.")],
                 focus=RING, motion="None.", touch="Each checkbox has a 44 by 44px target; the move buttons are 44px tall."),
    "content": ["Lines: “18 events · updates itself”, “6 events · live from Mon 15 Jun, 07:00”, “4 events · draft — publish it to use here”.",
                "Combine: “Mix them · One from each in turn” and “One after another · All of the first, then the next”.",
                "The range hint: “Repeats are skipped, and events that aren’t eligible never show.”"],
    "dos": [
        (panel(SOURCE), "Say why a collection cannot be chosen.", panel(swap(SOURCE, "4 events · draft — publish it to use here", "4 events")),
         "A greyed row with no reason looks like a fault."),
        (panel(ORDER), "Show where each event comes from.", panel(re.sub(r"<small>From [^<]*</small>", "", ORDER)),
         "Without it the admin cannot tell whether the mix is fair."),
    ],
    "code": SOURCE_CODE,
    "classes": [(".adm-source / __list / __row", "The panel, its list and a row."), (".adm-source__pick", "The 44px checkbox target."),
                (".adm-source__row--off", "A collection that cannot be chosen."), (".adm-order-list", "The Order list, numbered.")],
    "sources": ["pages/admin-carousel/collections", "pages/admin-carousels/drafts"],
}

# ---------------------------------------------------------- email settings ----
EM = "pages/admin-collection/email"
SWITCH = lift(EM, "adm-switchrow")
STATS = lift(EM, "adm-stats")
NEXT = lift(EM, "adm-nextmail")
OFF_SWITCH = lift("pages/admin-collection/emails-off", "adm-switchrow")
OFF_KEEPS = lift("pages/admin-collection/emails-off", "adm-keeps")
UNSET_BANNER = lift("pages/admin-collection/email-unavailable", "adm-banner")
UNSET_SWITCH = lift("pages/admin-collection/email-unavailable", "adm-switchrow")
EMAIL_CODE = """<div class="adm-switchrow">
  <label class="switch"><input type="checkbox" role="switch" aria-describedby="emails-hint" checked><span>Let families sign up for updates</span></label>
  <small id="emails-hint">Shows a signup box on the page and sends an HTML email to everyone on the list.</small>
</div>
<dl class="adm-stats">
  <div><dt>Subscribers</dt><dd><b>1,284</b><small>+46 this week</small></dd></div>
  <div><dt>Last sent</dt><dd><b>Thu 11 Jun</b></dd></div>
  <div><dt>Next</dt><dd><b>Thu 18 Jun, 17:00</b></dd></div>
</dl>
<section class="adm-nextmail" aria-labelledby="next-title">…subject, events, Headline, Intro, Send me a test…</section>"""


def tab(*parts):
    return adm(f'<div style="max-width: 40rem; display: grid; gap: var(--space-4)">{"".join(parts)}</div>')


email_settings = {
    "slug": "email-settings",
    "name": "Email settings",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The Email updates tab: the switch that lets families sign up, the counts, how often, and what the next email will hold.",
    "native": "A switch, a description list and a titled section",
    "overview": "<p>Use as the Email updates tab of the collection editor. The switch decides whether the page has a signup box. The counts "
                "are subscribers, this week’s change, the last send and the next. The next email lists the events it will carry and takes "
                "an optional headline and intro; Send me a test sends it to the admin only. Oggio’s emails carry no tracking, so there "
                "is no open rate (L2-339).</p>",
    "anatomy": {
        "figure": tab(SWITCH, STATS),
        "parts": [("Switch", "“Let families sign up for updates”, with what it does."), ("Counts", "Subscribers with this week’s change, Last sent, Next."),
                  ("Next email", "Subject, events, Headline and Intro, and Send me a test.")],
    },
    "variants": [
        {"title": "On", "html": tab(SWITCH, STATS), "caption": "Weekly, on Thursdays at 17:00 Toronto time.", "code": EMAIL_CODE},
        {"title": "Next email", "html": tab(NEXT), "caption": "Three new events since the last send. Without a headline the subject is “{n} new in {name}”."},
        {"title": "Off", "html": tab(OFF_SWITCH, OFF_KEEPS), "caption": "Subscribers stay on the list; nothing is sent and the page loses its box once published."},
        {"title": "Can’t send yet", "html": tab(UNSET_BANNER, UNSET_SWITCH),
         "caption": "Email delivery, the sender or the postal address is not set up on the server: the switch is unavailable and says why."},
    ],
    "sizes": {"na": "One size. The counts sit in three columns from 576px."},
    "states": {"na": "The switch, fields and buttons are the standard <a href=\"switch.html\">switch</a>, <a href=\"text-field.html\">text field</a> and "
                     "<a href=\"button.html\">button</a>."},
    "responsive": ["The counts stack below 576px and sit in three columns from 576px.", "In the next email each event keeps one line; long titles are cut with an ellipsis."],
    "theming": "The counts sit on <code>--color-bg-subtle</code> tiles; the switch row and the next email are bordered surfaces in both themes.",
    "a11y": a11y("A switch (<code>role=\"switch\"</code>) with its label and hint; a description list of counts; a section named “Next email”.",
                 "The switch is named by its label and described by its hint. A switch that cannot be used is disabled and the banner above it "
                 "says why, in words. Counts are text, not a chart.",
                 [ON_SURFACE, MUTED_SUBTLE, ("Count on its tile", "--color-fg-default", "--color-bg-subtle", 4.5), RING_PAGE],
                 keys=[("<kbd>Space</kbd> on the switch", "Turns updates on or off."), ("<kbd>Enter</kbd>, <kbd>Space</kbd> on Send me a test", "Sends the test.")],
                 focus=RING, motion="The switch’s knob slides over <code>--duration-base</code>, as the standard switch.",
                 touch="The switch row and buttons are at least 44px tall."),
    "content": ["Counts: “1,284” with “+46 this week”, “Thu 11 Jun”, “Thu 18 Jun, 17:00”. Never an open or click rate.",
                "Off: “The 1,284 subscribers stay on the list. Once you publish, the page loses its signup box and nothing is sent until you turn updates back on.”",
                "A test goes to the signed-in admin only: “Test email sent to {admin email}”."],
    "dos": [
        (tab(OFF_SWITCH, OFF_KEEPS), "Say what happens to the people on the list.", tab(OFF_SWITCH),
         "An admin who fears losing 1,284 subscribers will not turn updates off, even for a week."),
        (tab(STATS), "Show counts the team can act on.",
         tab(swap(STATS, "<dt>Last sent</dt><dd><b>Thu 11 Jun</b></dd>", "<dt>Open rate</dt><dd><b>48%</b></dd>")),
         "An open rate needs tracking, and Oggio’s emails carry none."),
    ],
    "code": EMAIL_CODE,
    "classes": [(".adm-switchrow", "The switch with its hint."), (".adm-stats", "The counts."), (".adm-nextmail / __subject", "The next email.")],
    "sources": ["pages/admin-collection/email", "pages/admin-collection/emails-off", "pages/admin-collection/email-unavailable"],
    "drift": "the design showed “Open rate · Last 4 sends”; it is not built because Oggio’s emails carry no tracking.",
}

# ---------------------------------------------------------- collection hero ----
PG = "pages/collection/default"
HERO = lift(PG, "collection-hero")
HERO_WAIT = lift("pages/collection/loading", "collection-hero")
HERO_MADE = lift("pages/collection/illustration", "collection-hero")
HERO_CODE_PAGE = """<div class="collection-hero">
  <img class="collection-hero__img" src="…" alt="Children with buckets running along the water’s edge at sunset, a pier behind them" data-focus="bottom">
  <!-- a generated hero: <div class="collection-hero__label"><span class="illustration-label"><span class="visually-hidden">, </span>Illustration</span></div> -->
  <div class="collection-hero__band">
    <p class="collection-hero__count">Collection · 18 events</p>
    <h1 class="collection-hero__title">Summer by the Water</h1>
    <p class="collection-hero__tagline">Beaches, splash pads and paddling around Ottawa</p>
  </div>
</div>"""

collection_hero = {
    "slug": "collection-hero",
    "name": "Collection hero",
    "group": "Oggio",
    "lead": "A collection’s picture with its count, name and tagline on a dark band across it: the first thing anyone with the link sees.",
    "native": "<code>&lt;div&gt;</code> holding an <code>&lt;img&gt;</code> and the page’s <code>&lt;h1&gt;</code>",
    "overview": "<p>Use once, at the top of a collection page. The picture is cropped to keep the edge the team chose in view. The band "
                "carries the name, which is the page’s only <code>&lt;h1&gt;</code>. It lies across the bottom of the picture from edge to edge, at 75% "
                "ink in both themes, which keeps the text above 4.5:1 even over a white photo (L2-332, L2-343). A hero that was generated carries the "
                "<a href=\"illustration-label.html\">illustration label</a> at its top left (L2-367).</p>",
    "anatomy": {
        "figure": block(HERO),
        "parts": [("Picture", "4:3, 16:9 from 576px, 21:8 from 992px, keeping the chosen edge."), ("Count", "“Collection · {n} events”."),
                  ("Name", "The page’s heading."), ("Tagline", "One line, as written in Admin."),
                  ("Illustration label", "Only on a generated hero: top left, in line with the content, clear of the band.")],
    },
    "variants": [
        {"title": "Default", "html": block(HERO), "caption": "Summer by the Water, keeping the bottom edge in view.", "code": HERO_CODE_PAGE},
        {"title": "Loading", "html": block(HERO_WAIT), "caption": "A placeholder with the picture’s ratio, so nothing moves."},
        {"title": "A generated hero", "html": block(HERO_MADE), "caption": "“Illustration” sits at the top left, 16px down, on the same line as the band’s text."},
    ],
    "sizes": {"na": "Full width. The band’s text lines up with the page’s content."},
    "states": {"na": STATIC},
    "responsive": ["The picture is 4:3, 16:9 from 576px and 21:8 from 992px. The band covers its lower edge at every width.",
                   "The name is 32px, 48px from 768px and 56px from 1200px.",
                   "A long name makes the picture taller, so the band never spills out of it."],
    "theming": "The band is ink with cream text in both themes, because it sits on a photo and not on the page.",
    "themes": block(HERO),
    "tokens": ["--palette-ink", "--palette-cream", "--layout-margin", "--layout-content-wide"],
    "a11y": a11y("A picture and the page’s heading. The name is the only <code>&lt;h1&gt;</code>.",
                 "The picture’s alt text is the one the team wrote in Admin. The count and tagline are plain text after the heading. "
                 "On a generated hero the label is read once, after the alt text and before the count.",
                 [INK, ("Illustration label", "--color-fg-default", "--color-bg-surface", 4.5)]),
    "content": ["Count: “Collection · 18 events”, counting events that are on and eligible today.",
                "Name: up to 60 characters. Tagline: up to 100, one line."],
    "dos": [
        (block(HERO), "Keep the band behind the text.", block(swap(HERO, 'class="collection-hero__band"', 'class="collection-hero__band" style="background: none"')),
         "Text straight on a photo can fall below 4.5:1 wherever the picture is light."),
        (block(HERO), "Keep the tagline to one line.",
         block(swap(HERO, "Beaches, splash pads and paddling around Ottawa",
                    "Beaches, splash pads and paddling around Ottawa, chosen by our team each week so you always know where to cool off with the kids")),
         "A paragraph in the band pushes the name off the picture. The introduction is the place for it."),
    ],
    "code": HERO_CODE_PAGE,
    "classes": [(".collection-hero", "Picture and band."), (".collection-hero__img", "The picture."), (".collection-hero__band", "The band."),
                (".collection-hero__count / __title / __tagline", "Its text."), (".collection-hero--waiting", "Loading."),
                (".collection-hero__label", "Holds the illustration label at the top left, in line with the content."),
                ('img[data-focus="top|middle|bottom"]', "The edge every crop keeps.")],
    "sources": ["pages/collection/default", "pages/collection/loading", "pages/collection/member", "pages/collection/preview", "pages/collection/illustration"],
    "drift": "the design set the count in violet, which is hard to read on ink; it is cream like the rest of the text.",
}

# ---------------------------------------------------------- collection page ----
TOP = lift(PG, "collection-top")
TOP_MEMBER = lift("pages/collection/member", "collection-top")
INTRO = lift(PG, "collection-intro")
TEXT_SECTION = lift(PG, "collection-text")
FOOT = lift(PG, "collection-foot")
NONE = lift("pages/collection/empty", "collection-none")
BANNER = lift("pages/collection/preview", "preview-banner")
GONE = re.sub(r'<main\b[^>]*class="collection collection--gone"[^>]*>',
              '<div class="collection collection--gone" style="min-height: 0; padding-block: var(--space-10)">',
              lift("pages/collection/unavailable", "collection--gone"), count=1).replace("</main>", "</div>")
PAGE_CODE = """<div class="collection-page">
  <header class="collection-top"><div class="collection-top__inner">…wordmark…<a class="btn btn--sm btn--primary" href="/">Get your picks</a></div></header>
  <main id="main" class="collection">
    <div class="collection-hero">…</div>
    <div class="collection-body">
      <div class="collection-intro"><p>…</p><div class="cluster"><button class="btn btn--sm" type="button">…Share</button><a class="btn btn--sm btn--accent" href="#signup-email">…Get updates</a></div></div>
      <div class="collection-sections">…featured event, carousels, text, signup…</div>
      <footer class="collection-foot"><p><code>oggio.ca/c/summer-by-the-water</code></p><p>Chosen by the Oggio team. Updated 13 June.</p></footer>
    </div>
  </main>
</div>"""


def body(*parts):
    return block(f'<div class="collection-body" style="padding: 0; width: 100%">{"".join(parts)}</div>')


collection_page = {
    "slug": "collection-page",
    "name": "Collection page",
    "group": "Oggio",
    "lead": "The public page of a collection: a slim header, the hero, an introduction with Share and Get updates, the team’s sections in order, and a footer with the link.",
    "native": "<code>&lt;header&gt;</code>, <code>&lt;main&gt;</code> and <code>&lt;footer&gt;</code>, one <code>&lt;section&gt;</code> per section",
    "overview": "<p>Use for <code>/c/{slug}</code>. Anyone with the link can open it with no account, household or cookie. A visitor’s "
                "header offers “Get your picks”; a signed-in family’s header leads back to Today. The page’s sections come from Admin in "
                "order and only show events that are on and eligible. An unpublished, deleted or unknown link gets one quiet page, and an "
                "admin’s preview carries a banner that says only admins can see it (L2-332, L2-333, L2-342).</p>",
    "anatomy": {
        "figure": block(TOP + f'<div class="collection-body" style="padding-inline: var(--space-4)">{INTRO}{FOOT}</div>'),
        "parts": [("Header", "The wordmark and “Get your picks”, or “Today” for a signed-in family. It stays at the top."),
                  ("Introduction", "The team’s words, then Share and Get updates."),
                  ("Sections", "Featured event, carousels, text and the signup box, in the team’s order."),
                  ("Footer", "The address and “Chosen by the Oggio team. Updated {date}.”")],
    },
    "variants": [
        {"title": "Visitor’s header", "html": block(TOP), "caption": "The wordmark opens Welcome.", "code": PAGE_CODE},
        {"title": "Family’s header", "html": block(TOP_MEMBER), "caption": "Signed in: the way back to Today comes first."},
        {"title": "Introduction", "html": body(INTRO), "caption": "Get updates jumps to the signup box’s email field. It is left out while email updates are off."},
        {"title": "Text section", "html": body(TEXT_SECTION), "caption": "A heading and a few paragraphs from the team."},
        {"title": "Nothing on", "html": body(NONE), "caption": "Every carousel came up empty today: one message instead of empty rows."},
        {"title": "Admin preview", "html": block(BANNER), "caption": "Over a draft or unsaved changes, for admins only. It is never cached, never indexed and never served on the public host."},
        {"title": "Not available", "html": block(GONE), "caption": "Unpublished, deleted or never there: the same page, so a link reveals nothing."},
        {"title": "Footer", "html": body(FOOT), "caption": "The address in full, so it can be read out or copied by hand."},
    ],
    "sizes": {"na": "Content is capped at <code>--layout-content-wide</code>; reading text at 36rem."},
    "states": {"na": "The page’s controls are the standard <a href=\"button.html\">button</a> and links with their own states."},
    "responsive": ["One column at every width, inside <code>--layout-margin</code>.", "The header sticks to the top; the page has no bottom bar.",
                   "Share and Get updates sit under the introduction on a phone and at the far edge beside it from 576px.",
                   "Sections are 48px apart, and 64px from 768px.", "Carousels scroll sideways; text keeps a reading width of 36rem."],
    "theming": "The page uses the family app’s canvas and surfaces. The preview banner uses the warning colours in both themes.",
    "tokens": ["--layout-content-wide", "--layout-content-max", "--layout-margin", "--z-sticky"],
    "a11y": a11y("Landmarks: <code>&lt;header&gt;</code>, <code>&lt;main&gt;</code> and <code>&lt;footer&gt;</code>. The hero’s name is the "
                 "<code>&lt;h1&gt;</code>; every section is named by its <code>&lt;h2&gt;</code>. The preview banner is an <code>&lt;aside&gt;</code> named “Preview”, before the header.",
                 "The visitor’s wordmark link is named “Oggio”. Get updates is a link to the email field, so focus lands where typing starts. "
                 "Each event card is one link whose name gives the title, day, time, place, price and ages.",
                 [TEXT, MUTED, ("Preview banner", "--color-warning-fg", "--color-warning-bg", 4.5), RING_PAGE],
                 keys=LINK_KEYS + [("<kbd>Enter</kbd> on Get updates", "Moves focus to the email field.")],
                 focus=RING, motion="None of its own; Get updates jumps without a smooth scroll when reduced motion is set.",
                 touch="Header buttons and Share are at least 44px tall."),
    "content": ["Footer: “Chosen by the Oggio team. Updated 13 June.” The date is the last publish, in Toronto time.",
                "Not available: “This collection isn’t available”, “It may not be published yet, or it’s been retired.” and “See what’s on”.",
                "Nothing on: “Nothing’s coming up in {name} right now.” and “New dates are added as they’re announced.”",
                "The page never shows a family’s data and needs none."],
    "dos": [
        (body(FOOT), "Give the address in full.", body(swap(FOOT, "<code>oggio.ca/c/summer-by-the-water</code>", "<code>Link</code>")),
         "A word in place of the address cannot be read out or typed."),
        (block(GONE), "Say the same thing for every missing page.",
         block(swap(GONE, "This collection isn’t available", "This collection was unpublished on 12 June")),
         "A different message for unpublished, deleted and unknown links tells a stranger which ones existed."),
    ],
    "code": PAGE_CODE,
    "classes": [(".collection-page", "The page."), (".collection-top / __inner", "The header."), (".collection", "Main."), (".collection-body", "Under the hero."),
                (".collection-intro", "Introduction and actions."), (".collection-sections", "The team’s sections."), (".collection-text", "A text section."),
                (".collection-none", "Nothing on today."), (".collection-foot", "Footer."), (".collection--gone", "Not available."), (".preview-banner", "Admin preview.")],
    "sources": ["pages/collection/default", "pages/collection/member", "pages/collection/emails-off", "pages/collection/empty",
                "pages/collection/preview", "pages/collection/unavailable", "pages/collection/unavailable-member", "pages/collection/error"],
}

# ------------------------------------------------------ collection carousel ----
ROW_A = lift(PG, "carousel--collection", 0)
ROW_B = lift(PG, "carousel--collection", 2)
CARD = re.search(r"<li>(<a class=\"event-card\".*?)</li>", ROW_A, re.S).group(1)
CAROUSEL_CODE = """<section class="carousel carousel--collection" aria-labelledby="c-2">
  <div class="carousel__head"><h2 class="carousel__title" id="c-2">This weekend</h2><p class="carousel__note">7<span> events</span></p>…scroll buttons…</div>
  <ul class="carousel__track">
    <li><a class="event-card" href="/e/splash-pad-opening-day-brewer-park-…" aria-label="Splash pad opening day, Saturday 13 June, 10:00 AM, Brewer Park, Free, all ages">
      <span class="event-card__art"><img src="…" alt=""></span>
      <span class="event-card__meta">Sat 13 Jun · 10:00 AM</span>
      <span class="event-card__title">Splash pad opening day</span>
      <span class="event-card__where">Brewer Park · Free · All ages</span>
    </a><span class="event-card__tools"><a class="event-card__share" href="…" target="_blank" rel="noopener noreferrer"
      aria-label="Splash pad opening day on the organiser’s site (opens in a new tab)">…arrow…</a></span></li>
    …
  </ul>
</section>"""

collection_carousel = {
    "slug": "collection-carousel",
    "name": "Collection carousel",
    "group": "Oggio",
    "lead": "A carousel section on a collection page: the team’s title, how many events, and wide cards that lead with the day.",
    "native": "<code>&lt;section&gt;</code> holding the <a href=\"event-carousel.html\">event carousel</a>",
    "overview": "<p>Use for each carousel section on a collection page. It is the <a href=\"event-carousel.html\">event carousel</a> with "
                "wider cards, a larger title and a meta line in the accent colour, because a collection’s events span days and the day "
                "comes first. It has no See all: the collection page is already the whole list (L2-332 criterion 5). As on every card, the card "
                "opens the event’s page and the organiser’s listing has its own link beside it (L2-300).</p>",
    "anatomy": {
        "figure": block(ROW_A),
        "parts": [("Title", "The section’s title from Admin, an <code>&lt;h2&gt;</code>."), ("Count", "Events on and eligible today."),
                  ("Cards", "Day and time, title, then place, price and ages. Each opens the event’s page."),
                  ("Listing", "Beside the card, never inside it: the organiser’s listing in a new tab, when there is one."), ("Scroll buttons", "As on Today.")],
    },
    "variants": [
        {"title": "Default", "html": block(ROW_A), "caption": "This weekend: seven events.", "code": CAROUSEL_CODE},
        {"title": "From another collection", "html": block(ROW_B), "caption": "Free this summer: the section takes its events from Free This Summer."},
        {"title": "One card", "html": narrow(f'<div class="carousel carousel--collection"><ul class="carousel__track" style="margin: 0; padding: 0; overflow: visible"><li>{CARD}</li></ul></div>', "18rem"),
         "caption": "Wider than a Today card, with the day in the meta line."},
    ],
    "sizes": {"note": "Cards are <code>--carousel-card-similar</code> (240px), and <code>--carousel-card-similar-sm</code> (260px) from 576px.",
              "html": block(ROW_A)},
    "states": {"na": "The cards and scroll buttons are the <a href=\"event-card.html\">event card</a> and <a href=\"event-carousel.html\">event carousel</a> with their own states."},
    "responsive": ["Cards are 240px wide, 260px from 576px.", "Below 576px the count is the number alone, so the title keeps its line. The word is still read aloud.", "The track scrolls sideways; the scroll buttons show from 768px."],
    "theming": "As the event carousel. The meta line uses <code>--color-fg-accent</code> in both themes.",
    "tokens": ["--carousel-card-similar", "--carousel-card-similar-sm"],
    "a11y": a11y("A <code>&lt;section&gt;</code> named by its title, holding a list of links.",
                 "Each card is one link to the event’s page, named “{title}, {weekday day month}, {time}, {place}, {price}, {ages}”. The organiser’s listing "
                 "is its own link beside it, named “{title} on the organiser’s site (opens in a new tab)”. The count follows the title as text.",
                 [TEXT, ACCENT, MUTED, RING_PAGE], keys=LINK_KEYS, focus=RING + " A card that takes focus scrolls fully into view.",
                 motion="As the event carousel.", touch="Cards are far larger than 44 by 44px."),
    "content": ["Meta: “Sat 13 Jun · 10:00 AM”. Where: “Brewer Park · Free · All ages”.", "Count: “7 events”, never “7 results”."],
    "dos": [
        (narrow(f'<div class="carousel carousel--collection"><ul class="carousel__track" style="margin: 0; padding: 0; overflow: visible"><li>{CARD}</li></ul></div>', "18rem"),
         "Lead with the day: a collection spans weeks.",
         narrow(f'<div class="carousel carousel--collection"><ul class="carousel__track" style="margin: 0; padding: 0; overflow: visible"><li>{swap(CARD, "Sat 13 Jun · ", "")}</li></ul></div>', "18rem"),
         "A time alone reads as today."),
        (block(ROW_A), "Count what the family can go to.", block(swap(ROW_A, "7<span> events</span>", "7<span> results</span>")),
         "“Results” sounds like a search the family never made."),
    ],
    "code": CAROUSEL_CODE,
    "classes": [(".carousel--collection", "The collection’s carousel."), (".carousel--collection .event-card__meta", "Day and time in the accent colour.")],
    "sources": ["pages/collection/default", "pages/collection/member"],
}

# ------------------------------------------------------------ featured pick ----
PICK = lift(PG, "collection-pick")
PICK_CODE = """<section class="collection-pick" aria-labelledby="pick-title">
  <div class="collection-pick__art"><img src="…" alt=""></div>
  <div class="collection-pick__body">
    <p class="collection-pick__eyebrow">Our pick</p>
    <h2 class="collection-pick__title" id="pick-title">Paddle a canoe: first try</h2>
    <p class="collection-pick__why">Our favourite way to start the summer: calm water, patient instructors and life jackets in every size.</p>
    <ul class="collection-pick__facts"><li>…Sat 13 Jun · 3:30 PM</li><li>…Mooney’s Bay Beach</li></ul>
    <a class="btn btn--primary" href="…">See the event<span class="visually-hidden">: Paddle a canoe: first try</span></a>
  </div>
</section>"""

featured_pick = {
    "slug": "featured-pick",
    "name": "Featured pick",
    "group": "Oggio",
    "lead": "One event the team chose for a collection, with why they chose it, when and where, and the way to it.",
    "native": "<code>&lt;section&gt;</code> named by its heading",
    "overview": "<p>Use for a Featured event section on a collection page. It is the team’s voice: one event and one or two sentences on why. It "
                "is not the family’s <a href=\"pick-card.html\">pick card</a>, which is about their own day and gives a reason from their "
                "household. If the event has ended, the section is left out, and Admin asks for another (L2-329, L2-332).</p>",
    "anatomy": {
        "figure": block(PICK),
        "parts": [("Picture", "The event’s photo."), ("Eyebrow", "“Our pick”."), ("Title", "An <code>&lt;h2&gt;</code>."),
                  ("Why", "“Why we picked it”: the team’s words, up to 280 characters."), ("Facts", "Day and time; place."), ("Button", "“See the event”.")],
    },
    "variants": [{"html": block(PICK), "caption": "Paddle a canoe: first try.", "code": PICK_CODE}],
    "sizes": {"na": "Fills the content width."},
    "states": {"na": "The button is the standard primary <a href=\"button.html\">button</a>."},
    "responsive": ["Below 768px the picture sits on top at 16:10.", "From 768px picture and text sit side by side, 7 to 5, with the text centred against the picture."],
    "theming": "It sits on the page’s canvas with no box of its own; the eyebrow uses <code>--color-fg-accent</code>.",
    "a11y": a11y("A <code>&lt;section&gt;</code> named by its title. The facts are a list; their icons are decorative.",
                 "The button’s name ends with the event: “See the event: Paddle a canoe: first try”. The picture has <code>alt=\"\"</code>: the title says what it is.",
                 [TEXT, MUTED, ACCENT, RING_PAGE],
                 keys=LINK_KEYS, focus=RING, motion="None.", touch="The button is 44px tall."),
    "content": ["Why: the team’s reason, in their words, in one or two sentences. No superlatives about the venue.",
                "Facts: “Sat 13 Jun · 3:30 PM” and the place."],
    "dos": [
        (block(PICK), "Say why the team chose it.", block(swap(PICK, "Our favourite way to start the summer: calm water, patient instructors and life jackets in every size.",
                                                              "The best canoe experience in Ottawa!")),
         "A slogan gives the family nothing to judge by."),
        (block(PICK), "Name the event in the button.", block(swap(PICK, '<span class="visually-hidden">: Paddle a canoe: first try</span>', "")),
         "“See the event” alone is ambiguous in a list of links."),
    ],
    "code": PICK_CODE,
    "classes": [(".collection-pick", "The section."), (".collection-pick__art / __body", "Picture and text."),
                (".collection-pick__eyebrow / __title / __why / __facts", "Its text.")],
    "sources": ["pages/collection/default"],
}

# --------------------------------------------------------------- signup box ----
SIGN = lift(PG, "signup-box")
SIGN_BUSY = lift("pages/collection/signup-sending", "signup-box")
SIGN_SENT = lift("pages/collection/signup-sent", "signup-box")
SIGN_BAD = lift("pages/collection/signup-invalid", "signup-box")
SIGN_FAIL = lift("pages/collection/signup-error", "signup-box")
SIGN_CODE = """<section class="signup-box" id="signup" aria-labelledby="signup-title">
  <div class="signup-box__copy">
    <h2 class="signup-box__title" id="signup-title">New dates every week</h2>
    <p>Get the latest summer events in your inbox each Thursday, in time to plan the weekend.</p>
    <p class="signup-box__when">…Every Thursday · unsubscribe any time</p>
  </div>
  <form class="signup-box__form" novalidate>
    <div class="field"><label class="field__label" for="signup-email">Email</label>
      <div class="signup-box__row">
        <input class="input" id="signup-email" type="email" autocomplete="email" inputmode="email" placeholder="you@example.com" aria-describedby="signup-small">
        <button class="btn btn--accent" type="submit">Sign up</button>
      </div></div>
    <p class="signup-box__small" id="signup-small">We’ll only email you about Summer by the Water. <a href="/privacy">See our privacy notice.</a></p>
  </form>
</section>"""

signup_box = {
    "slug": "signup-box",
    "name": "Signup box",
    "group": "Oggio",
    "lead": "Email updates for one collection, in place on its page: what is sent and when, one email field, and what happens next.",
    "native": "<code>&lt;section&gt;</code> with a <code>&lt;form&gt;</code> and one email field",
    "overview": "<p>Use once on a collection page, where the team placed the Email signup section, and only while email updates are on. "
                "It asks for an email address and nothing else. Signing up sends a confirmation email; nothing else is sent until the link "
                "in it is opened (double opt-in). The box never says whether an address was already on the list (L2-335).</p>",
    "anatomy": {
        "figure": block(SIGN),
        "parts": [("Heading and text", "The team’s words from Admin."), ("When", "How often, and that unsubscribing is always open."),
                  ("Field and button", "Email, then Sign up."), ("Small print", "What the address is used for, and the privacy notice.")],
    },
    "variants": [
        {"title": "Default", "html": block(SIGN), "caption": "Weekly updates.", "code": SIGN_CODE},
        {"title": "Signing up", "html": block(SIGN_BUSY), "caption": "The field is read-only and the button busy, so nothing is sent twice."},
        {"title": "Check your inbox", "html": block(SIGN_SENT), "caption": "The box becomes the next step. Focus moves to its heading."},
        {"title": "Not an email address", "html": block(SIGN_BAD), "caption": "Checked in the browser before anything is sent; the address is kept."},
        {"title": "Failed", "html": block(SIGN_FAIL), "caption": "The server could not take it: the address is kept and Sign up tries again."},
    ],
    "sizes": {"na": "Fills the content width."},
    "states": {"na": "The field and button are the standard <a href=\"text-field.html\">text field</a> and <a href=\"button.html\">button</a>. "
                     "On the ink, focus rings take <code>--color-fg-inverse</code>, as in a <a href=\"toast.html\">toast</a>."},
    "responsive": ["Below 768px the text sits over the form and the button drops under the field when it no longer fits.",
                   "From 768px text and form sit side by side in two equal columns."],
    "theming": "<code>--color-bg-inverse</code> with <code>--color-fg-inverse</code>: ink in light, cream in dark. The error text uses "
               "<code>--color-toast-danger-icon</code>, made for the ink.",
    "tokens": ["--color-bg-inverse", "--color-fg-inverse", "--color-toast-danger-icon"],
    "a11y": a11y("A <code>&lt;section&gt;</code> named by its heading, with a form of one labelled field. The sent message is a <code>status</code>.",
                 "The field is labelled “Email”, has <code>autocomplete=\"email\"</code> and is described by the small print. An error is tied "
                 "to it with <code>aria-describedby</code>, sets <code>aria-invalid</code> and is announced.",
                 [INK, ("Error on the ink", "--color-toast-danger-icon", "--color-bg-inverse", 4.5), ("Focus ring on the ink", "--color-fg-inverse", "--color-bg-inverse", 3)],
                 keys=[("<kbd>Tab</kbd>", "Field, Sign up, then the privacy link."), ("<kbd>Enter</kbd> in the field", "Signs up.")],
                 focus="On the ink the ring takes <code>--color-fg-inverse</code>; <code>--color-focus-ring</code> would fall to 1.6:1. After signing up, focus moves to “Check your inbox”.",
                 motion="The busy button spins its icon; reduced motion stops the spin and keeps the label.",
                 touch="The field and button are 48px tall."),
    "content": ["When: “Every Thursday · unsubscribe any time”, “Once a month · unsubscribe any time” or “When new events are added · unsubscribe any time”.",
                "Sent: “Check your inbox” and “We’ve sent a link to {email}. Tap it to confirm and you’ll get {name} updates — every Thursday.”",
                "Invalid: “That email doesn’t look quite right.” Failed: “Couldn’t sign you up. Try again.”",
                "Never confirm or deny that an address is already subscribed."],
    "dos": [
        (block(SIGN), "Say how often, and that stopping is easy.", block(swap(SIGN, "Every Thursday · unsubscribe any time", "Join our mailing list")),
         "A family cannot judge an email they cannot picture."),
        (block(SIGN_SENT), "Tell them to confirm, and where.", block(swap(SIGN_SENT, "Check your inbox", "You’re subscribed!")),
         "Nothing arrives until they confirm; “subscribed” makes the silence look like a fault."),
    ],
    "code": SIGN_CODE,
    "classes": [(".signup-box", "The box."), (".signup-box__copy / __title / __when", "Its words."), (".signup-box__form / __row", "Form, field and button."),
                (".signup-box__error", "The error on the ink."), (".signup-box__small", "Small print."), (".signup-box__done", "Check your inbox.")],
    "sources": ["pages/collection/default", "pages/collection/signup-sending", "pages/collection/signup-sent", "pages/collection/signup-invalid",
                "pages/collection/signup-error", "pages/collection/emails-off"],
}

# -------------------------------------------------------- collection email ----
MAIL = lift("notifications/collection-email/default", "email")
MAIL_PLAIN = lift("notifications/collection-email/generated", "email")
MAIL_CONFIRM = lift("notifications/collection-email/confirm", "email")
MAIL_CODE = """<article class="email" aria-label="Collection email">
  <div class="email__inbox">…From Oggio &lt;collections@oggio.ca&gt;, To, the subject “3 new in Summer by the Water” and the line beside it…</div>
  <div class="email__card email__card--update">
    <div class="email__top"><a class="email__logo email__logo--collection" href="https://oggio.ca" aria-label="Oggio">…wordmark…</a>
      <a href="https://oggio.ca/c/summer-by-the-water">View in browser</a></div>
    <a class="email__hero" href="…"><img src="…" alt="…"></a>
    <p class="email__name">Summer by the Water</p>
    <h2 class="email__title">Three new ways to cool off</h2>
    <p class="email__lead">Petrie Island opens for the season, and there’s a sandcastle contest at Britannia.</p>
    <ul class="email__list email__list--events"><li><img class="email__photo" src="…" alt="…"><p class="email__when">SUN 14 JUN · 10:00 AM</p>
      <h3 class="email__event">Beach day at Petrie Island</h3><p class="email__where">Petrie Island Beach · Free</p>
      <a class="email__more" href="…">See the event</a></li>…</ul>
    <a class="btn btn--accent btn--block" href="…">See all 18 in Summer by the Water</a>
    <div class="email__about"><p>Want one good thing picked for your family every day?</p><a href="https://oggio.ca">Try Oggio, free</a></div>
  </div>
  <div class="email__foot"><p>You’re getting this because you signed up for Summer by the Water updates (every Thursday).</p>
    <p><a href="…/unsubscribe?t=…">Unsubscribe from Summer by the Water</a> · <a href="…">Stop all Oggio emails</a></p><p>Oggio · {postal address}</p></div>
</article>"""


def mail(markup):
    """An email on the colour of its own page. It stays light."""
    return ('<div class="ds-block" data-theme="light" style="display: grid; justify-items: center; padding: var(--space-6) var(--space-3); '
            f'background: var(--color-bg-subtle); color: var(--color-fg-default)">{markup}</div>')


collection_email = {
    "slug": "collection-email",
    "name": "Collection email",
    "group": "Oggio",
    "lead": "The update a collection sends and the email that confirms a signup: one column of at most 600px that stays light.",
    "native": "<code>&lt;article&gt;</code>; in a real email the same structure in tables, with a plain-text twin",
    "overview": "<p>Use for the HTML email of a collection. The update leads with the hero from edge to edge, the collection’s name and a "
                "headline, then each new event with its day, place and a link, and ends with a word about Oggio and the unsubscribe link. The "
                "confirmation is the same frame with one button. Both stay light whatever the mail app’s theme, carry no tracking pixel or tracked "
                "link, and load pictures only from Oggio’s own host. The frame is that of the <a href=\"email-preview.html\">other emails</a> "
                "(L2-335, L2-336, L2-337).</p>",
    "anatomy": {
        "figure": mail(MAIL),
        "parts": [("Header lines", "From, To, Subject and the preview text."), ("Top", "The wordmark and “View in browser”."),
                  ("Hero and headline", "The collection’s picture, its name and the headline."),
                  ("Events", "Each new event: picture, day and time, title, place and price, and a link."),
                  ("About Oggio", "One line and “Try Oggio, free”."), ("Footer", "Why they get it, Unsubscribe from {name}, Stop all Oggio emails, and the postal address.")],
    },
    "variants": [
        {"title": "Update with a headline", "html": mail(MAIL), "caption": "The team wrote a headline and intro for this week.", "code": MAIL_CODE},
        {"title": "No headline written", "html": mail(MAIL_PLAIN), "caption": "The subject “3 new in Summer by the Water” is the headline and the tagline is the intro."},
        {"title": "Confirmation", "html": mail(MAIL_CONFIRM), "caption": "Sent at signup; the link works for 7 days. Nothing else is sent until it is used."},
    ],
    "sizes": {"na": "One column, at most 600px wide; the width of the mail app below that."},
    "states": {"na": "A message has no interactive states of its own; its buttons are the standard <a href=\"button.html\">button</a>."},
    "responsive": ["One column at every width. The card keeps 24px at its sides, and 40px from SM (576px).", "The hero fills the card’s width; other pictures fill the column. Long words and links wrap anywhere."],
    "theming": "Always light: the frame sets the light theme so mail apps that force a dark mode still keep 4.5:1.",
    "a11y": {
        "role": "An <code>&lt;article&gt;</code> with a heading per event; the plain-text twin has the same order.",
        "keys": [], "focus": "Links and buttons use the mail app’s focus ring.",
        "labelling": "The hero carries the team’s alt text; each event’s picture has its own. "
                     "There is no tracking pixel and no tracked link.",
        "contrast": [("Body on the card", "--color-fg-default", "--color-bg-surface", 4.5), ("Day and time", "--color-fg-accent", "--color-bg-surface", 4.5),
                     ("Small print on the page", "--color-fg-muted", "--color-bg-subtle", 4.5)],
        "motion": "None.", "touch": "Buttons are 52px tall.",
    },
    "content": ["Subject: “{n} new in {name}” unless the team wrote a headline. Confirmation: “Confirm your {name} updates”.",
                "From: “Oggio &lt;collections@oggio.ca&gt;”. The footer says why they get it and how often, and offers “Unsubscribe from {name}” and “Stop all Oggio emails”; neither needs a sign-in.",
                "The day and time are written in capitals in the markup, because mail apps ignore <code>text-transform</code>.",
                "No email goes out when nothing is new."],
    "dos": [
        (mail(MAIL), "End with the reason and a way to stop.", mail(re.sub(r'<p><a href="#">Unsubscribe.*?</p>', "", MAIL, count=1, flags=re.S)),
         "Every email must offer a way to stop, in one step."),
        (mail(MAIL), "Lead each event with its day.", mail(swap(MAIL, "SUN 14 JUN · 10:00 AM", "10:00 AM")),
         "An update is read days later; a time alone reads as today."),
    ],
    "code": MAIL_CODE,
    "classes": [(".email__top / __hero / __name", "The head of an update: logo and link, hero, the collection’s name."),
                (".email__list--events / __when / __where / __more", "The new events."), (".email__photo--wide", "The confirmation’s picture."),
                (".email__rules--small", "The rules under the confirmation’s button."), (".email__card / __title / __about / __foot", "Shared with the other emails.")],
    "sources": ["notifications/collection-email/default", "notifications/collection-email/generated", "notifications/collection-email/confirm"],
}

COMPONENTS = [more_tab, collection_row, collection_editor, hero_picker, section_list, page_preview, source_panel, email_settings,
              collection_hero, collection_page, collection_carousel, featured_pick, signup_box, collection_email]
