"""Components extracted from the carousel mocks: the event card on Today, and the Oggio Admin pieces that curate carousels.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
import re

from mockparts import part

DEF = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')
DISABLED = ("Disabled", "disabled")
RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")]
TEXT = ("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5)
MUTED = ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5)
ON_SURFACE = ("Text on surface", "--color-fg-default", "--color-bg-surface", 4.5)
MUTED_SURFACE = ("Muted text on surface", "--color-fg-muted", "--color-bg-surface", 4.5)
RING_PAGE = ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)
STATIC = "Static. The controls inside it are buttons and links with their own states."


def a11y(role, labelling, contrast, keys=(), focus="Nothing here takes focus; controls placed inside keep their own focus ring.",
         motion="No motion of its own.", touch="Not a target of its own; controls placed inside keep their own target size."):
    return {"role": role, "keys": list(keys), "focus": focus, "labelling": labelling, "contrast": contrast, "motion": motion, "touch": touch}


def block(markup):
    return f'<div class="ds-block ds-force">{markup}</div>'


def adm(markup):
    """Admin rules are scoped to .adm. On a page that class is the app grid, so a specimen switches the grid off."""
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def one(markup, wide=False):
    """One card at its carousel width. A wide card takes its ratio and type size from .carousel--wide."""
    if wide:
        return ('<div class="carousel carousel--wide" style="width: var(--carousel-card-wide-sm)"><ul class="carousel__track" '
                f'style="margin: 0; padding: 0; overflow: visible"><li>{markup}</li></ul></div>')
    return f'<div style="width: var(--carousel-card-sm)">{markup}</div>'


# ------------------------------------------------------------ event card ----
ALL = "pages/today-carousel/default"
FREE = part(ALL, "event-card", 0)                       # free, with a score
PAID = next(c for c in (part(ALL, "event-card", i) for i in range(34)) if "event-card__free" not in c)
WIDE = part("pages/today/default", "event-card", 0)     # first card of the wide carousel that leads Today
WEEKEND_ROW = part("pages/today/default", "carousel", 13)  # "Coming up this weekend": the wide row that closes Today
WEEKEND_CARD = re.search(r"<li>(<a class=\"event-card\".*?</a>)<span class=\"event-card__tools\">", WEEKEND_ROW, re.S).group(1)
STATIC_CARD = part("pages/admin-carousel/default", "event-card", 0)  # the admin preview: not a link
GRID = '<ul class="event-grid">' + "".join(f"<li>{part(ALL, 'event-card', i)}</li>" for i in range(5)) + "</ul>"
GRID_LOADING = part("pages/today-carousel/loading", "event-grid")
SKELETON = re.search(r"<li>(.*?)</li>", GRID_LOADING, re.S).group(1)
SHARED = re.search(r"<li>(<a class=\"event-card\".*?)</li>", part(ALL, "event-grid"), re.S).group(1)  # with Share beside the link
LINKED = FREE.replace('<a class="event-card"', '<a class="event-card" {s}', 1)
CARD_CODE = """<a class="event-card" href="/e/storytelling-picnic-rideau-hall-grounds-…"
   aria-label="Storytelling picnic, 12:00 PM, 4-minute drive, Free, Rideau Hall grounds, Oggio score 92, Family favourite">
  <span class="event-card__art">
    <img src="…" alt="" loading="lazy">
    <span class="event-card__free">Free</span>
    <span class="event-card__score"><span class="score-badge score-badge--sm">…92</span></span>
  </span>
  <span class="event-card__meta">12:00 PM · 4 min</span>
  <span class="event-card__title">Storytelling picnic</span>
  <span class="event-card__where">Rideau Hall grounds</span>
</a>"""

event_card = {
    "slug": "event-card",
    "name": "Event card",
    "group": "Oggio",
    "lead": "One event to browse: a photo, when and how far, the title and the venue, all one link to the event’s page.",
    "native": "<code>&lt;a&gt;</code> to the event page, in the same tab",
    "overview": '<p>Use for every event in an <a href="event-carousel.html">event carousel</a> and in its See all grid. It carries the '
                'facts a family needs to choose and nothing else: no reason and no confidence. The card opens the <a href="photo-gallery.html">event page</a> (L2-300). The organiser’s listing and Share sit over the photo, beside the link and never inside it. A considered recommendation belongs in a '
                '<a href="pick-card.html">pick card</a>. Use a static card for the admin preview and for a published event without a feed listing. When there is no listing, omit travel time, the event link and sharing controls.</p>',
    "anatomy": {
        "figure": one(FREE),
        "callouts": [(31, 21), (65, 21), (31, 65), (31, 75), (31, 85)],
        "parts": [("Free label", "Top left of the photo, only when the event is free."),
                  ("Score", 'Top right. The small <a href="oggio-score.html">Oggio score</a>, or “New”.'),
                  ("When, travel, price", "One line. The price is left out when the event is free."),
                  ("Title", "Two lines at most, then an ellipsis."), ("Venue", "One line.")],
    },
    "variants": [
        {"html": one(FREE), "caption": "Free: the label replaces the price.", "code": CARD_CODE},
        {"title": "With a price", "html": one(PAID), "caption": "The price ends the line. An unknown price reads “Check price”."},
        {"title": "Wide", "html": one(WIDE, wide=True), "caption": "In a wide carousel: a 16:10 photo and a larger title."},
        {"title": "Another day", "html": one(WEEKEND_CARD, wide=True),
         "caption": "An event that does not start today leads with its weekday: “Sun 12:30 PM · 15 min · $13”. Only “Coming up this weekend” holds such events."},
        {"title": "Preview", "html": one(STATIC_CARD),
         "caption": "In the Oggio Admin preview the card is a <code>&lt;span&gt;</code>: it shows the day as well as the time and opens nothing."},
        {"title": "With the listing and Share", "html": f'<ul class="event-grid" style="display: block; width: var(--carousel-card-sm)"><li>{SHARED}</li></ul>',
         "caption": "The list item holds the card, the link to the organiser’s site and Share (L2-285, L2-300), each its own stop for the keyboard. An event with no listing has no arrow."},
        {"title": "In a grid", "html": GRID, "caption": "See all: the same card in 2, 3, 4 or 5 columns."},
        {"title": "Loading", "html": one(SKELETON), "caption": "A placeholder with the photo's ratio, so nothing moves when the card arrives."},
    ],
    "sizes": {"note": "The card has no size of its own. It fills the list item: 148px or 172px in a standard carousel, 248px or 280px in a wide one, "
                      "and a grid column on See all.",
              "html": f'<div class="cluster" style="align-items: flex-start">{one(FREE)}{one(WIDE, wide=True)}</div>'},
    "states": {"note": "Forced with <code>data-state</code>. Hover zooms the photo slightly; nothing else changes.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Event card", one(LINKED))]},
    "responsive": ["The card follows the width of its list item; it never sets one.",
                   "Below 576px a standard card is 148px wide, so the line keeps to time, travel and price.",
                   "The title wraps to two lines at every width and the venue never wraps.",
                   "The photo keeps its ratio: 4:3, or 16:10 in a wide carousel."],
    "theming": "The card has no surface: it sits on the page. The Free label and the score sit on <code>--color-bg-surface</code> over the photo in both themes.",
    "themes": f'<div class="cluster" style="align-items: flex-start">{one(FREE)}{one(PAID)}</div>',
    "tokens": ["--carousel-ratio", "--art-ratio", "--carousel-card", "--carousel-card-sm", "--carousel-card-wide", "--carousel-card-wide-sm"],
    "a11y": a11y("A link. The whole card is one target, so a screen reader hears one item per event.",
                 "The <code>aria-label</code> gives “{title}, {start}, {n}-minute drive, {price}, {venue}” and the score in words. "
                 "The arrow beside it is named “{title} on the organiser’s site (opens in a new tab)”. A walking household hears “walk”. The photo is decorative: <code>alt=\"\"</code>. Text cut by an "
                 "ellipsis is whole in the label.",
                 [TEXT, MUTED, ("Free label and score on their pill", "--color-fg-default", "--color-bg-surface", 4.5), RING_PAGE],
                 keys=LINK_KEYS, focus=RING + " In a carousel, a card that takes focus scrolls fully into view.",
                 motion="The photo scales by 3% on hover over <code>--duration-base</code>. Reduced motion removes the transition.",
                 touch="The card is far larger than 44 by 44px. Share and the listing link are 44 by 44px each. Cards in a carousel are 12px apart."),
    "content": ["Line: <code>1:30 PM · 12 min</code>, <code>4:00 PM · 9 min · $6</code>, <code>10:30 AM · 18 min · Check price</code>.",
                "An event on another day leads with the short weekday: <code>Sat 9:00 AM · 17 min · $35</code>. The accessible name says “Saturday”.",
                "Keep the card itself a single link to the event page and put the listing and Share beside it. Save event belongs on a Today pick (L2-247).",
                "Travel is the household's own: driving minutes, or walking minutes for a household on foot.",
                "Use the listing's title as it is. Do not shorten it by hand; the card cuts it at two lines.",
                "Nothing on the card says whether the event was hand-picked, automatic or suggested by AI."],
    "dos": [
        (one(FREE), "Say Free once, on the photo.",
         one(FREE.replace("12:00 PM · 4 min<", "12:00 PM · 4 min · Free<")), "Repeating the price in the line pushes the travel time out on a small card."),
        (one(PAID), "Keep to time, travel and price.",
         one(PAID.replace('<span class="event-card__where">', '<span class="event-card__where">Drop in any time, all ages, bring a hat · ')),
         "A description does not fit one line. It belongs on the listing."),
    ],
    "code": CARD_CODE,
    "classes": [(".event-card", "The card. An <code>&lt;a&gt;</code> for families, a <code>&lt;span&gt;</code> in a preview."),
                (".event-card__art", "The photo frame, with a fixed ratio."), (".event-card__free", "Free label."),
                (".event-card__score", "Holds the small score badge."), (".event-card__meta", "When, travel and price."),
                (".event-card__title", "Title, two lines."), (".event-card__where", "Venue, one line."),
                (".event-card__tools / __share", "Holds the listing link and Share over the photo. Siblings of the card, inside the list item."),
                (".event-grid", "The See all grid of cards."), (".back-link", "The way back above a See all page."),
                (".skeleton--card", "Placeholder for the photo.")],
    "sources": ["pages/today/default", "pages/today/edge", "pages/today-carousel/default", "pages/today-carousel/loading",
                "pages/today-carousel/weekend", "pages/admin-carousel/default"],
    "drift": "the preview card in Admin showed a 24-hour time while Today shows 12-hour; the component keeps each mock's own format, and the "
             "preview's day prefix is documented as the preview variant.",
}

# ---------------------------------------------------------- carousel row ----
LIST = "pages/admin-carousels/default"
LABELS = part(LIST, "adm-labels")


def rows(*items):
    return adm(f'{LABELS}<ol class="adm-list adm-ordered">{"".join(items)}</ol>')


ROW_AUTO, ROW_PERSONAL, ROW_HAND = part(LIST, "adm-crow", 0), part(LIST, "adm-crow", 1), part(LIST, "adm-crow", 4)
ROW_PAUSED, ROW_DRAFT = part(LIST, "adm-crow", 7), part(LIST, "adm-crow", 8)
ROW_MENU = part("pages/admin-carousels/menu-sunshine", "adm-crow", 4)
ROW_STATE = ROW_HAND.replace('class="adm-open"', 'class="adm-open" {s}', 1)
ROW_CODE = """<ol class="adm-list adm-ordered">
  <li class="adm-row adm-crow">
    <a class="adm-open" href="/carousels/…">
      <span class="adm-order"><span class="sr-only">Position </span>5</span>
      <span class="adm-summary">
        <span><b class="adm-crop">Out in the sunshine</b></span>
        <small class="adm-crop">No note · Standard</small>
        <span class="adm-compact"><span>Hand-picked</span><span><b>5</b> events</span><span>Live</span></span>
      </span>
    </a>
    <span class="adm-col">Hand-picked</span>
    <span class="adm-col"><b>5</b> events</span>
    <span class="adm-col"><span class="adm-status adm-published">Live</span></span>
    <details class="adm-actions"><summary aria-label="Actions for Out in the sunshine">…</summary>
      <div class="adm-menu"><button type="button" class="adm-option">Edit</button>…</div>
    </details>
  </li>
</ol>"""

carousel_row = {
    "slug": "carousel-row",
    "name": "Carousel row",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One carousel in the ordered list on the Carousels page: its place, title, kind, how it is filled and its status.",
    "native": "<code>&lt;li&gt;</code> in an <code>&lt;ol&gt;</code>, holding a link and a <code>&lt;details&gt;</code> menu",
    "overview": "<p>Use on the Carousels page of Oggio Admin, one row per carousel, in the order families see them. The row opens the carousel; "
                "its menu holds Edit, Move up, Move down, Publish or Pause, and Delete. It follows the event row of the Events page so the two "
                'lists read alike. Composition is in <a href="../patterns/tables.html">Data tables and lists</a>.</p>',
    "anatomy": {
        "figure": f'<div style="width: 100%; overflow-x: auto"><div style="min-width: 52rem">{rows(ROW_HAND)}</div></div>',
        "parts": [("Position", "Left to right. The place on Today, read as “Position 5”."), ("Title", "As families see it. A personal carousel shows its template."),
                  ("Note and size", "“No note” when there is none."), ("Kind", "Hand-picked, Automatic or Personal."),
                  ("Filled by", "A number of events, a rule or a signal. A flag sits under it when something needs attention."),
                  ("Status", "Live, Draft or Paused."), ("Actions", "A menu named for the carousel.")],
    },
    "variants": [
        {"html": rows(ROW_AUTO, ROW_PERSONAL, ROW_HAND), "caption": "Automatic, personal and hand-picked. “1 to review” marks AI top-ups that wait.",
         "code": ROW_CODE},
        {"title": "Paused and draft", "html": rows(ROW_PAUSED, ROW_DRAFT),
         "caption": "A draft with fewer than three events says so: families would not see it yet."},
        {"title": "Actions open", "html": f'<div style="width: 100%; min-height: 20rem">{rows(ROW_MENU)}</div>',
         "caption": "The first row has no Move up and the last has no Move down. A live carousel offers Pause; a draft offers Publish."},
    ],
    "sizes": {"na": "One size. The row grows with its text."},
    "states": {"note": "Forced with <code>data-state</code> on the link. The whole row tints on hover.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Row", rows(ROW_STATE))]},
    "responsive": ["Below 992px kind, fill and status sit in one line under the title, so nothing is hidden at 320px.",
                   "From 992px they move into columns under the labels Carousel, Kind, Filled by and Status.",
                   "The actions button keeps a 48px column at every width.",
                   "Long titles are cut with an ellipsis; the full title is in <code>title</code> and in the menu's name."],
    "theming": "Rows sit on the page between hairlines. The position disc uses <code>--color-bg-subtle</code>; Live takes the success colour in both themes.",
    "themes": rows(ROW_AUTO, ROW_HAND),
    "a11y": a11y("An ordered list: the order is the content. Each item holds one link and one disclosure menu.",
                 "The link reads position, title, note, size, kind, fill and status. The menu button is named “Actions for {title}”. "
                 "After a move the new place is announced: “Out in the sunshine, now 4 of 9”.",
                 [TEXT, MUTED, ("Live status on page", "--color-success-fg", "--color-bg-canvas", 4.5),
                  ("Needs 3 events on page", "--color-danger-fg", "--color-bg-canvas", 4.5),
                  ("To review on page", "--color-fg-accent", "--color-bg-canvas", 4.5), RING_PAGE],
                 keys=LINK_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd> on Actions", "Opens the menu."), ("<kbd>Esc</kbd>", "Closes the menu and returns focus to Actions.")],
                 focus=RING + " After Move up or Move down, focus stays on the moved row.",
                 motion="None. A moved row changes place without animation.",
                 touch="The link fills the row and the actions button is 48 by 48px."),
    "content": ["Kind labels: Hand-picked, Automatic, Personal. Never “Editorial” on screen.",
                "Filled by: “5 events”, “Rule: Free”, “Signal: A person’s interest”.",
                "From tags fills as “Tags: Date Night, New and exciting”, naming two and then “+{n}”; From a query fills as “Query”. The query shows in the editor only (L2-412, L2-413).",
                "Flags are short and say what to do or what waits: “Needs 3 events”, “Needs a tag”, “1 to review”, “Starts 21 Jun”.",
                "Never show how many families see a carousel, or who."],
    "dos": [
        (rows(ROW_DRAFT), "Say why a carousel is not showing.",
         rows(ROW_DRAFT.replace("Needs 3 events", "Invalid")), "“Invalid” gives the admin nothing to act on."),
        (rows(ROW_PERSONAL), "Show a personal carousel as its template.",
         rows(ROW_PERSONAL.replace("Because {name} loves {interest}", "Because Leo loves swimming")),
         "A filled title is one family's data. Admin never shows it."),
    ],
    "code": ROW_CODE,
    "classes": [(".adm-list.adm-ordered", "The ordered list."), (".adm-row.adm-crow", "One carousel row."), (".adm-labels", "Column labels, from 992px."),
                (".adm-open", "The link that fills the row."), (".adm-order", "Position disc."), (".adm-summary", "Title, note and the compact line."),
                (".adm-compact", "Kind, fill and status below 992px."), (".adm-col", "A column from 992px."),
                (".adm-status / .adm-published", "Status with its dot; Live is green."), (".adm-issue", "A flag that blocks: Needs 3 events."),
                (".adm-set", "A flag that waits: 1 to review."), (".adm-actions / .adm-menu / .adm-option", "The row menu.")],
    "sources": ["pages/admin-carousels/default", "pages/admin-carousels/live", "pages/admin-carousels/drafts",
                "pages/admin-carousels/menu-sunshine", "pages/admin-carousels/loading"],
    "drift": "the row had no hook for a forced hover state; <code>.adm-row:has(.adm-open[data-state=\"hover\"])</code> was added for this page.",
}

# ---------------------------------------------------------- admin banner ----
BANNER = part(LIST, "adm-banner")
BANNER_STATUS = part("pages/admin-carousels/ai-unavailable", "adm-banner")
BANNER_WARN = part("pages/admin-carousel/thin", "adm-banner")
BANNER_CODE = """<p class="adm-banner">
  <svg class="icon" aria-hidden="true">…</svg>
  <span><b>2 suggestions</b> from AI are waiting.</span>
  <a href="/carousels?filter=suggested">Review</a>
</p>"""

admin_banner = {
    "slug": "admin-banner",
    "name": "Admin banner",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "A quiet notice above a list or a form in Oggio Admin: something waits, something is unavailable, or something is missing.",
    "native": "<code>&lt;p&gt;</code>, with <code>role=\"status\"</code> when it appears after load",
    "overview": '<p>Use for a condition that lasts while the admin works: AI suggestions waiting for review, AI being unavailable, or a carousel '
                'with too few events. It holds one sentence and at most one action. The result of an action is a <a href="toast.html">toast</a>; '
                'a failure that blocks the task is an <a href="alert.html">alert</a>.</p>',
    "anatomy": {
        "figure": adm(BANNER),
        "callouts": [(4, 18), (14, 18), (88, 18)],
        "parts": [("Icon", "Sparkles for AI, a warning triangle for something missing."), ("Message", "One sentence. The number is bold."),
                  ("Action", "Optional. A link, or a text button.")],
    },
    "variants": [
        {"html": adm(BANNER), "caption": "Something waits, with the way to it.", "code": BANNER_CODE},
        {"title": "Status only", "html": adm(BANNER_STATUS), "caption": "AI is unavailable. Nothing to do, and nothing else is blocked."},
        {"title": "Warning", "html": adm(BANNER_WARN), "caption": "Too few events to show to families, with a way to fix it."},
    ],
    "sizes": {"na": "One size. It spans the column it sits in."},
    "states": {"na": STATIC},
    "responsive": ["It spans the content column at every width.", "When the action does not fit beside the message it wraps below it.",
                   "The message keeps at least 12rem before it wraps."],
    "theming": "The neutral banner uses <code>--color-accent-subtle</code>; the warning uses the warning pair. Both pass in light and dark.",
    "themes": adm(BANNER + BANNER_WARN),
    "a11y": a11y("A paragraph. When it appears in response to something, such as a failed request for suggestions, it is "
                 "<code>role=\"status\"</code> so it is announced without moving focus.",
                 "The icon is decorative. The sentence carries the meaning; the colour only supports it.",
                 [("Message on the neutral banner", "--color-fg-default", "--color-accent-subtle", 4.5),
                  ("Icon on the neutral banner", "--color-fg-accent", "--color-accent-subtle", 3),
                  ("Message on the warning banner", "--color-warning-fg", "--color-warning-bg", 4.5)],
                 keys=BUTTON_KEYS, focus=RING + " Only the action takes focus.",
                 touch="The action is at least 44px tall."),
    "content": ["Say what is true and, when there is one, what to do: “2 suggestions from AI are waiting.”",
                "When AI is unavailable say that the rest works: “Suggestions aren’t available right now. Everything else works.”",
                "Give the number: “Add 2 more.”", "One action, named for what it does: Review, Fill with suggestions."],
    "dos": [
        (adm(BANNER_STATUS), "Say that everything else still works.",
         adm(BANNER_STATUS.replace("Suggestions aren’t available right now. Everything else works.", "Error: the AI service failed (503).")),
         "A status code tells an admin nothing and suggests the page is broken."),
        (adm(BANNER_WARN), "Use the warning for something the admin can fix here.",
         adm(BANNER_WARN.replace("Families see a carousel from 3 events. Add 2 more.", "Warning! This carousel is incomplete!")),
         "Alarm without a number or a reason."),
    ],
    "code": BANNER_CODE,
    "classes": [(".adm-banner", "Neutral banner."), (".adm-banner--warn", "Warning banner."), (".adm-banner a / .adm-text", "The action.")],
    "sources": ["pages/admin-carousels/default", "pages/admin-carousels/ai-unavailable", "pages/admin-carousel/thin",
                "dialogs/admin-carousel-events/ai-failed"],
}

# ------------------------------------------------------- suggestion card ----
SUG = "pages/admin-carousels/suggested"
SUG_A, SUG_B = part(SUG, "adm-suggest", 0), part(SUG, "adm-suggest", 1)
FOOTNOTE = part(SUG, "adm-footnote")


def suggestions(*cards, note=""):
    return adm(f'<ul class="adm-suggestions" style="margin-top: 0">{"".join(cards)}</ul>{note}')


SUG_CODE = """<ul class="adm-suggestions">
  <li class="adm-suggest">
    <div>
      <span class="adm-flag">Suggested by AI</span>
      <h2>By the sea</h2>
      <p class="text-muted">3 events · Wide · “Sand, shingle and salt air”</p>
      <p class="adm-ai"><span>Three seafront events fall on the next two weekends.</span></p>
    </div>
    <div class="adm-suggest__thumbs" aria-hidden="true">…</div>
    <div class="adm-tools">
      <button type="button" class="btn btn--sm btn--primary" aria-label="Review By the sea">Review</button>
      <button type="button" class="btn btn--sm btn--ghost" aria-label="Dismiss By the sea">Dismiss</button>
    </div>
  </li>
</ul>"""

suggestion_card = {
    "slug": "suggestion-card",
    "name": "Suggestion card",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "A carousel the AI proposed: its title, what it holds, why it was proposed, and the two things an admin can do with it.",
    "native": "<code>&lt;li&gt;</code> with a heading and two buttons",
    "overview": '<p>Use under the Suggested filter of the Carousels page. A suggestion is a draft: it is never on Today until an admin reviews '
                'and publishes it. The card shows the model\'s reason in full so the admin can judge it before opening it. Suggestions for single '
                'events use the reason line inside an <a href="event-pick-list.html">event pick list</a> instead.</p>',
    "anatomy": {
        "figure": suggestions(SUG_A),
        "callouts": [(3, 14), (3, 31), (3, 46), (3, 60), (74, 30), (3, 86)],
        "parts": [("Mark", "“Suggested by AI”, always."), ("Title", "The proposed title, editable after Review."),
                  ("Summary", "Number of events, size and the note in quotes."), ("Reason", "One sentence from the model, shown as text."),
                  ("Photos", "Up to three of its events. Decorative."), ("Actions", "Review opens it in the editor. Dismiss removes it, with Undo.")],
    },
    "variants": [
        {"html": suggestions(SUG_A, SUG_B, note=FOOTNOTE), "caption": "Two suggestions and the line that says what AI reads and when suggestions go.",
         "code": SUG_CODE},
        {"title": "Without a note", "html": suggestions(SUG_B), "caption": "The summary leaves the note out."},
    ],
    "sizes": {"na": "One size. Cards stack in one column."},
    "states": {"na": STATIC},
    "responsive": ["Below 768px the text, the photos and the buttons stack.", "From 768px the photos sit to the right of the text and the buttons span below.",
                   "The reason wraps; it is never cut."],
    "theming": "A surface card with a hairline border. The mark and the reason icon use the accent colour in both themes.",
    "themes": suggestions(SUG_A),
    "a11y": a11y("A list of suggestions. Each card has a heading, so headings navigation lands on each one.",
                 "Buttons are named with the title: “Review By the sea”, “Dismiss By the sea”. The photos are hidden from assistive technology. "
                 "The reason is plain text and is never treated as markup.",
                 [ON_SURFACE, MUTED_SURFACE, ("Focus ring on surface", "--color-focus-ring", "--color-bg-surface", 3)],
                 keys=BUTTON_KEYS, focus=RING + " After Dismiss, focus moves to the next card, or to the empty state.",
                 touch="Both buttons are at least 44px tall and 8px apart."),
    "content": ["The reason is the model's sentence, at most 160 characters. Do not rewrite it on the card.",
                "Summary order: events, size, note.", "Review and Dismiss, never Accept and Reject: nothing is live until Publish.",
                "The footnote says what AI reads, that a suggestion is a draft, and that unused ones clear after 7 days."],
    "dos": [
        (suggestions(SUG_B), "Show why it was proposed.",
         suggestions(re.sub(r'<p class="adm-ai">.*?</p>', "", SUG_B, flags=re.S)), "Without the reason the admin must open it to judge it."),
        (suggestions(SUG_A), "Offer Review, so a person decides.",
         suggestions(SUG_A.replace(">Review</button>", ">Publish now</button>")), "A suggestion never goes live from the card."),
    ],
    "code": SUG_CODE,
    "classes": [(".adm-suggestions", "The list."), (".adm-suggest", "One card."), (".adm-flag", "The “Suggested by AI” mark."),
                (".adm-ai", "The reason line with its icon."), (".adm-suggest__thumbs / .adm-thumb", "Event photos."),
                (".adm-tools", "Review and Dismiss."), (".adm-footnote", "The line under the list.")],
    "sources": ["pages/admin-carousels/suggested", "pages/admin-carousels/suggesting", "pages/admin-carousel/suggested",
                "notifications/admin-carousel-notice/dismissed"],
}

# ------------------------------------------------------- event pick list ----
ED = "pages/admin-carousel/default"
PICKS = part(ED, "adm-picks", 1)          # the ordered list; index 0 is the list inside the top-up
TOPUP = part(ED, "adm-topup")
PICKS_AI = part("pages/admin-carousel/suggested", "adm-picks")
PICKS_THIN = part("pages/admin-carousel/thin", "adm-picks")
MOVE = re.search(r'<button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Move down[^>]*>.*?</button>', PICKS, re.S).group(0)
MOVE_STATE = MOVE.replace('title="Move down"', 'title="Move down" {s}', 1)
PICKS_CODE = """<ol class="adm-picks" aria-labelledby="events-title">
  <li>
    <span class="adm-thumb"><img src="…" alt=""></span>
    <span class="adm-summary">
      <span><b class="adm-crop">Seashore safari with the Sea Life Trust</b></span>
      <small class="adm-crop">Sat 14 Jun · Hove Lagoon</small>
    </span>
    <span class="score-badge score-badge--sm">…93</span>
    <span class="adm-tools">
      <button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Move up: Seashore safari…" disabled>…</button>
      <button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Move down: Seashore safari…">…</button>
      <button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="Remove: Seashore safari…">…</button>
    </span>
  </li>
</ol>"""

event_pick_list = {
    "slug": "event-pick-list",
    "name": "Event pick list",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The events of a hand-picked carousel in the order families see them, each with Move up, Move down and Remove.",
    "native": "<code>&lt;ol&gt;</code> of rows with icon buttons",
    "overview": "<p>Use in the carousel editor for a hand-picked carousel. The order of the list is the order on Today. A top-up panel sits above "
                "it when the AI has found events that could fit: each waits with its reason until the admin adds or skips it. The shared picker "
                'uses a numbered checkbox and a persistent tray. For the home page it uses one radio choice and marks the live pick. Icon buttons follow <a href="button.html">Button</a>.</p>',
    "anatomy": {
        "figure": adm(PICKS_THIN),
        "callouts": [(5, 50), (17, 38), (17, 62), (74, 50), (90, 50)],
        "parts": [("Photo", "The event's cover. Decorative."), ("Title", "Cut with an ellipsis; whole in <code>title</code>."),
                  ("Day and venue", "The event's own day, because a carousel can hold events for several days."),
                  ("Score", 'The small <a href="oggio-score.html">Oggio score</a>.'), ("Move up, Move down, Remove", "Icon buttons named with the event.")],
    },
    "variants": [
        {"html": adm(PICKS), "caption": "Five events. The first cannot move up and the last cannot move down.", "code": PICKS_CODE},
        {"title": "Shared picker", "html": adm(part("dialogs/admin-carousel-events/selected", "pick-results")),
         "caption": "A table from 1200px and cards below. Announce the count and explain exclusions beside the event. The number in the box is the order chosen."},
        {"title": "Filters", "html": adm(part("dialogs/admin-carousel-events/default", "pick-rail")),
         "caption": "A rail from 992px. Below that it opens over the results and ends in Show n events. Every control writes the query."},
        {"title": "Query field", "html": adm(part("dialogs/admin-carousel-events/query", "pick-ways")),
         "caption": "Fields, values and joining words each have a colour. Sources uses the same field. Keep the last result until Apply validates the draft, including proposals from Ask."},
        {"title": "Query suggestions", "html": adm('<div style="min-height:10rem">' + part("dialogs/admin-carousel-events/next-word", "pick-ways") + "</div>"),
         "caption": "What fits at the caret. The arrows choose and Enter takes it. Escape closes the list."},
        {"title": "Query mistake", "html": adm(part("dialogs/admin-carousel-events/invalid", "pick-ways")),
         "caption": "Underline the wrong word, select it and give the reason under the field."},
        {"title": "Selection tray", "html": adm(part("dialogs/admin-carousel-events/selected", "dialog__footer")),
         "caption": "Keep thumbnails and the total in view. Clear resets pending events. Cancel returns focus to the opener. Home allows a single preview."},
        {"title": "Home readiness", "html": adm(part("dialogs/admin-home-events/default", "pick-rows")),
         "caption": "Mark the live pick. Unavailable choices explain the missing cover or description and link to Events."},
        {"title": "Top-up waiting", "html": adm(TOPUP), "caption": "Events the AI found overnight. Nothing reaches families until Add."},
        {"title": "Started from a suggestion", "html": adm(PICKS_AI),
         "caption": "Events the AI chose keep their mark until the carousel is saved."},
    ],
    "sizes": {"na": "One size. Rows are as tall as their two lines of text."},
    "states": {"note": "Forced with <code>data-state</code>. The buttons are ghost icon buttons.",
               "columns": [DEF, HOVER, FOCUS, DISABLED], "rows": [("Move down", adm(MOVE_STATE))]},
    "responsive": ["Below 576px the three buttons wrap under the text and keep to the right.", "From 576px a row is one line: photo, text, score, buttons.",
                   "The title never wraps; the row never scrolls sideways.", "The shared picker fills the window. From 992px its rail and its results scroll on their own."],
    "theming": "Rows sit on the page between hairlines. The top-up panel uses <code>--color-accent-subtle</code> in both themes.",
    "themes": adm(TOPUP + PICKS_THIN),
    "a11y": a11y("An ordered list labelled by the Events heading. The top-up is a <code>section</code> labelled by its own heading.",
                 "Each button names its action and its event: “Move down: Family beach clean”. After a move the new place is announced and "
                 "focus stays on the same button; when that button becomes disabled, focus moves to its neighbour.",
                 [TEXT, MUTED, ("Text on the top-up panel", "--color-fg-default", "--color-accent-subtle", 4.5),
                  ("Reason on the top-up panel", "--color-fg-muted", "--color-accent-subtle", 4.5), RING_PAGE],
                 keys=BUTTON_KEYS, focus=RING + " After Remove, focus moves to the next row's Remove, or to Add events.",
                 motion="None. A moved row changes place without animation.",
                 touch="Each icon button is 44 by 44px."),
    "content": ["Heading: “Events 5 of 30”. The limit is part of the label.", "Top-up heading: “1 new event could fit”, “3 new events could fit”.",
                "A reason is one line from the model: “An outdoor screening on the seafront lawns.”",
                "Add and Skip for one event, Add all for the panel. Never Approve and Reject."],
    "dos": [
        (adm(PICKS_THIN), "Name each button with its event.",
         adm(re.sub(r'aria-label="(Move up|Move down|Remove): [^"]*"', r'aria-label="\1"', PICKS_THIN)),
         "Three buttons called “Remove” in a row cannot be told apart by ear. (This one looks the same and sounds wrong.)"),
        (adm(TOPUP), "Keep AI finds apart until a person adds them.",
         adm(TOPUP.replace("1 new event could fit", "1 event added by AI").replace(">Add</button>", ">Keep</button>")),
         "Adding first and asking after puts unreviewed events in front of families."),
    ],
    "code": PICKS_CODE,
    "classes": [(".adm-picks", "The list. <code>&lt;ol&gt;</code> when order matters."), (".adm-thumb", "Photo."), (".adm-summary", "Title and day."),
                (".adm-tools", "The buttons."), (".adm-topup", "Panel of events that wait."), (".adm-ai", "A reason line."),
                (".adm-flag", "“Suggested by AI” on a row."), (".pick-rows", "Events to choose, in the shared picker."), (".pick-rail", "Filters, the query’s fields or examples to ask."), (".pick-pill", "One choice of a filter."), (".pick-tray", "What is chosen so far."), (".adm-query", "The query field. <code>__box</code> holds it, <code>__next</code> is the list of suggestions."), (".adm-query--wrong", "A mistake.")],
    "sources": ["pages/admin-carousel/default", "pages/admin-carousel/thin", "pages/admin-carousel/suggested",
                "dialogs/admin-carousel-events/default", "dialogs/admin-carousel-events/selected"],
}

# ------------------------------------------------------ carousel preview ----
PREVIEW = part(ED, "adm-previewbox")
PREVIEW_SAMPLE = part("pages/admin-carousel/personal", "adm-previewbox")
PREVIEW_WIDE = part("pages/admin-carousel/automatic", "adm-previewbox")
PREVIEW_NONE = part("pages/admin-carousel/new", "adm-previewbox")
PREVIEW_NOMATCH = part("pages/admin-carousel/faith", "adm-previewbox")


def side(markup):
    return adm(f'<div style="max-width: 30rem">{markup}</div>')


PREVIEW_CODE = """<section class="adm-previewbox" aria-labelledby="preview-title">
  <div class="adm-pair">
    <h2 id="preview-title">As families see it</h2>
    <span class="adm-flag adm-muted">Sample family</span>
  </div>
  <div class="carousel">
    <div class="carousel__head"><div><p class="carousel__title">Because Leo loves dinosaurs</p></div></div>
    <ul class="carousel__track" tabindex="0" aria-label="Preview of Because Leo loves dinosaurs">
      <li><span class="event-card">…</span></li>
    </ul>
  </div>
  <p class="text-caption">A made-up family. Real titles use each family's own names.</p>
</section>"""

carousel_preview = {
    "slug": "carousel-preview",
    "name": "Carousel preview",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "“As families see it”: the carousel being edited, at its chosen size, with real cards and a line that says what it covers.",
    "native": "<code>&lt;section&gt;</code> holding a static event carousel",
    "overview": '<p>Use beside the carousel form. With visibility rules off, show all published matches and name the mode instead of showing household exclusions. It shows the <a href="event-carousel.html">event carousel</a> with '
                '<a href="event-card.html">event cards</a> that open nothing. A personal carousel is previewed with a made-up family and says so. '
                "The preview never shows a real household, a number of households or which family would match.</p>",
    "anatomy": {
        "figure": side(PREVIEW_SAMPLE),
        "callouts": [(1, 16), (58, 9), (1, 26), (1, 45), (1, 84)],
        "parts": [("Label", "“As families see it”."), ("Sample mark", "Only for a personal carousel."),
                  ("Carousel title", "The title as typed, with placeholders filled from the sample."),
                  ("Cards", "Real events. The track scrolls and can take focus."), ("Coverage line", "Says which events the preview shows.")],
    },
    "variants": [
        {"html": side(PREVIEW), "caption": "Hand-picked: every chosen event.", "code": PREVIEW_CODE},
        {"title": "Sample family", "html": side(PREVIEW_SAMPLE), "caption": "Personal: filled for a made-up family."},
        {"title": "Wide", "html": side(PREVIEW_WIDE), "caption": "The preview follows the Size choice."},
        {"title": "Nothing to show yet", "html": side(PREVIEW_NONE), "caption": "A new carousel with no events."},
        {"title": "No match", "html": side(PREVIEW_NOMATCH), "caption": "The sample family matches nothing. The preview says so and invents no events."},
    ],
    "sizes": {"na": "One size. It fills the side column."},
    "states": {"na": "Static. It redraws when the form changes; the cards are not links."},
    "responsive": ["From 992px it sits beside the form and stays in view while the form scrolls.", "Below 992px it follows the form at full width.",
                   "The track scrolls sideways inside the box at every width."],
    "theming": "The box uses <code>--color-bg-subtle</code>, so the carousel reads as a specimen and not as part of the form.",
    "themes": side(PREVIEW),
    "a11y": a11y("A section labelled “As families see it”. The cards are not links, so the track itself takes focus to be scrolled by keyboard.",
                 "The track is labelled “Preview of {title}”. The Sample family mark is text. A preview that changes after an edit is not "
                 "announced; the form field that changed has focus.",
                 [("Label on the box", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Card text on the box", "--color-fg-default", "--color-bg-subtle", 4.5),
                  ("Focus ring on the box", "--color-focus-ring", "--color-bg-subtle", 3)],
                 keys=[("<kbd>Tab</kbd>", "Moves focus to the track."), ("<kbd>←</kbd> / <kbd>→</kbd>", "Scroll the track.")],
                 focus=RING + " On the track.",
                 touch="The track scrolls by touch. Nothing in it is a target."),
    "content": ["Say what the preview covers: “All chosen events. Families see the ones on today that suit them, from 3 events.”",
                "Automatic: give the number that match over the next 7 days.", "Personal: “Sample family”, and say that real titles use each family's own names.",
                "When nothing matches, say so. Do not fill the preview with unrelated events."],
    "dos": [
        (side(PREVIEW_SAMPLE), "Mark a made-up family as a sample.",
         side(PREVIEW_SAMPLE.replace('<span class="adm-flag adm-muted">Sample family</span>', '<span class="adm-flag adm-muted">212 families</span>')),
         "Admin never counts or names the families who see a carousel."),
        (side(PREVIEW_NOMATCH), "Say when nothing matches.",
         side(PREVIEW_NONE.replace("Add events to see the carousel.", "")), "An empty box looks broken."),
    ],
    "code": PREVIEW_CODE,
    "classes": [(".adm-side", "The side column of the editor."), (".adm-previewbox", "The preview box."), (".adm-pair", "Label and mark on one line."),
                (".adm-flag.adm-muted", "The Sample family mark."), (".carousel / .carousel--wide", "The carousel inside."),
                (".adm-nomatch", "The line shown when there is nothing to preview.")],
    "sources": ["pages/admin-carousel/default", "pages/admin-carousel/personal", "pages/admin-carousel/automatic",
                "pages/admin-carousel/faith", "pages/admin-carousel/new"],
}

COMPONENTS = [event_card, carousel_row, admin_banner, suggestion_card, event_pick_list, carousel_preview]
