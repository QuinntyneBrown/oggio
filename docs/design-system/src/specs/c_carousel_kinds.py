"""The film and restaurant cards of a carousel filled from tags or a query (L2-412 to L2-414).

Built in Angular as og-carousel-film (CarouselFilm) and og-carousel-place (CarouselPlace) in
frontend/projects/components/src/lib/carousel-card/. Both are the event card's box: same sizes, ratio, focus ring and tokens.
Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
import re

from mockparts import part

DEF = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')
RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset, as on an event card (L2-137)."
LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]
TEXT = ("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5)
MUTED = ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5)
PILL = ("Pill text on its pill", "--color-fg-default", "--color-bg-surface", 4.5)
RING_PAGE = ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)
TOKENS = ["--carousel-ratio", "--art-ratio", "--carousel-card", "--carousel-card-sm", "--carousel-card-wide", "--carousel-card-wide-sm"]
TODAY, ALL, ADMIN = "pages/today/mixed", "pages/today-carousel/mixed", "pages/admin-carousel/tags"
SOURCES = [TODAY, ALL, ADMIN, "pages/admin-carousel/query"]


def a11y(labelling):
    return {"role": "A link. The whole card is one target, so a screen reader hears one item per film or restaurant.",
            "keys": LINK_KEYS, "focus": RING + " In a carousel, a card that takes focus scrolls fully into view.",
            "labelling": labelling, "contrast": [TEXT, MUTED, PILL, RING_PAGE],
            "motion": "The picture scales by 3% on hover over <code>--duration-base</code>. Reduced motion removes the transition.",
            "touch": "The card is far larger than 44 by 44px. Cards in a carousel are 12px apart. There is no smaller control on it."}


def one(markup, wide=False):
    """One card at its carousel width. A wide card takes its ratio and type size from .carousel--wide."""
    if wide:
        return ('<div class="carousel carousel--wide" style="width: var(--carousel-card-wide-sm)"><ul class="carousel__track" '
                f'style="margin: 0; padding: 0; overflow: visible"><li>{markup}</li></ul></div>')
    return f'<div style="width: var(--carousel-card-sm)">{markup}</div>'


def row(*cards):
    return '<div class="cluster" style="align-items: flex-start">' + "".join(cards) + "</div>"


def stateful(markup, cls):
    return markup.replace(f'<a class="event-card {cls}"', f'<a class="event-card {cls}" {{s}}', 1)


GRID = part(ALL, "event-grid")
EVENT = re.search(r'<li>(<a class="event-card" .*?</a>)<span class="event-card__tools">', GRID, re.S).group(1)

# ------------------------------------------------------------- film card ----
FILM = part(TODAY, "carousel-film", 0)          # The Lighthouse Fox, in theatres
FILM_OPENS = part(TODAY, "carousel-film", 1)    # Harbour Mice, opens on a Friday
FILM_STATIC = part(ADMIN, "carousel-film", 0)   # the Admin preview: a span, not a link
DRAWING = re.search(r'<span class="art art--leaf" aria-hidden="true">.*?</svg></span>', part(TODAY, "carousel-place", 2), re.S).group(0)
FILM_NO_POSTER = FILM.replace(re.search(r"<img [^>]*>", FILM).group(0), DRAWING, 1)
FILM_CODE = """<a class="event-card carousel-film" href="/today/films/1042"
   aria-label="The Lighthouse Fox, film, In theatres, PG, 1h 34m">
  <span class="event-card__art">
    <img src="…" alt="" loading="lazy">
    <span class="event-card__kind">Film</span>
  </span>
  <span class="event-card__meta">In theatres</span>
  <span class="event-card__title">The Lighthouse Fox</span>
  <span class="event-card__where">PG · 1h 34m</span>
</a>"""

carousel_film = {
    "slug": "carousel-film",
    "name": "Carousel film card",
    "group": "Oggio",
    "lead": "A film in a Today carousel: its poster, “Film”, when it opens, the title, the rating and the runtime, all one link to the film’s page.",
    "native": "<code>&lt;a&gt;</code> to <code>/today/films/{id}</code>, in the same tab",
    "overview": '<p>Use only in a carousel filled “From tags” or “From a query”, the two kinds that can hold films (L2-414). It takes the '
                '<a href="event-card.html">event card</a>’s box, so the three kinds sit in one <a href="event-carousel.html">event carousel</a> '
                'and in its See all grid without changing its rhythm: an event, a film and a <a href="carousel-place.html">restaurant</a> in turn. '
                'Built as <code>og-carousel-film</code> (<code>CarouselFilm</code>). In Oggio Admin’s preview the same card is a static '
                '<code>&lt;span&gt;</code>. It has no Share and no Not interested control: a household hides films in Personalisation (L2-306).</p>',
    "anatomy": {
        "figure": one(FILM),
        "callouts": [(14, 14), (20, 66), (20, 77), (20, 90)],
        "parts": [("Film pill", "Top left of the poster. The event card’s Free label, reading “Film”."),
                  ("When", "“Opens {Fri, Jul 3}” before it opens, then “In theatres”."),
                  ("Title", "Two lines at most, then an ellipsis."), ("Rating and runtime", "One line: the Canadian rating, then the runtime.")],
    },
    "variants": [
        {"html": one(FILM), "caption": "In theatres: the film opened no more than 20 days ago.", "code": FILM_CODE},
        {"title": "Opens soon", "html": one(FILM_OPENS), "caption": "A film yet to open leads with its opening day: “Opens Fri, Jul 3”."},
        {"title": "Wide", "html": one(FILM, wide=True), "caption": "In a wide carousel: the 16:10 frame and the larger title, as an event card."},
        {"title": "No poster", "html": one(FILM_NO_POSTER),
         "caption": "When the poster fails to load, the frame keeps its ratio and shows the landscape drawing, as an event card does."},
        {"title": "Preview", "html": one(FILM_STATIC), "caption": "In “As families see it” in Oggio Admin the card is a <code>&lt;span&gt;</code> and opens nothing."},
        {"title": "In turn with events and restaurants", "html": f'<div style="width: 100%">{GRID}</div>',
         "caption": "See all for “Date night”: events, films and restaurants in the carousel’s order, counted as “12 to browse”."},
    ],
    "sizes": {"note": "The card has no size of its own. It fills the list item: 148px or 172px in a standard carousel, 248px or 280px in a wide one, "
                      "and a grid column on See all. The poster is cropped to the frame from the top, so the title on the poster stays in view.",
              "html": row(one(FILM), one(FILM, wide=True))},
    "states": {"note": "Forced with <code>data-state</code>. Hover zooms the poster slightly; nothing else changes. The no-poster state is under Variants.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Film card", one(stateful(FILM, "carousel-film"))),
                                                        ("No poster", one(stateful(FILM_NO_POSTER, "carousel-film")))]},
    "responsive": ["The card follows the width of its list item; it never sets one, from 320px up.",
                   "The title wraps to two lines at every width; the when line and the rating line never wrap.",
                   "The poster keeps the carousel’s ratio: 4:3, or 16:10 in a wide carousel."],
    "theming": "The card has no surface: it sits on the page. The Film pill sits on <code>--color-bg-surface</code> over the poster in both themes.",
    "themes": row(one(FILM), one(FILM_OPENS)),
    "tokens": TOKENS,
    "a11y": a11y("The <code>aria-label</code> reads “{title}, film, {opens or in theatres}, {rating}, {runtime}”, for example "
                 "“The Lighthouse Fox, film, In theatres, PG, 1h 34m”. The poster is decorative: <code>alt=\"\"</code>. Text cut by an ellipsis is whole in the label."),
    "content": ["When: <code>Opens Fri, Jul 3</code> before the opening day, <code>In theatres</code> from it.",
                "Facts: the Canadian rating, then the runtime: <code>PG · 1h 34m</code>, <code>G · 1h 22m</code>.",
                "The pill always reads “Film”, for families and in the Admin preview.",
                "Use the feed’s title as it is. The card cuts it at two lines.",
                "Nothing on the card says the carousel was filled from tags or a query."],
    "dos": [
        (one(FILM), "Keep to when, title, rating and runtime.",
         one(FILM.replace("PG · 1h 34m<", "PG · 1h 34m · Animation, Adventure<")), "Genres push the runtime out of a small card. They belong on the film’s page."),
        (row(one(EVENT), one(FILM)), "Give a film the event card’s size, so the row keeps one rhythm.",
         row(one(EVENT), '<div style="width: var(--carousel-card-wide-sm)">' + FILM + "</div>"), "A bigger poster card breaks the row and pushes the events aside."),
    ],
    "code": FILM_CODE,
    "classes": [(".event-card.carousel-film", "The card. An <code>&lt;a&gt;</code> for families, a <code>&lt;span&gt;</code> in a preview."),
                (".event-card__art", "The poster frame, with the carousel’s ratio. The poster is cropped from the top."),
                (".event-card__kind", "The Film pill: the event card’s Free label."), (".event-card__meta", "Opens {day}, or In theatres."),
                (".event-card__title", "Title, two lines."), (".event-card__where", "Rating and runtime, one line.")],
    "sources": SOURCES,
    "drift": "none. The design’s “Opens Fri 20 Jun” is written “Opens Fri, Jul 3” in the app’s format (L2-414 criterion 8).",
}

# ------------------------------------------------------- restaurant card ----
CLOSED = part(TODAY, "carousel-place", 0)       # Pasta Corner, closed now
OPEN = part(TODAY, "carousel-place", 1)         # Little Dumpling, open now
DRAWN = part(TODAY, "carousel-place", 2)        # Bangkok Table: no cover, the placeholder drawing
PLACE_STATIC = part(ADMIN, "carousel-place", 0)
PLACE_CODE = """<a class="event-card carousel-place" href="/r/little-dumpling"
   aria-label="Little Dumpling, restaurant, open now, Chinese, $">
  <span class="event-card__art">
    <img src="…" alt="" loading="lazy">
    <span class="event-card__kind">Place to eat</span>
  </span>
  <span class="event-card__meta">Open now</span>
  <span class="event-card__title">Little Dumpling</span>
  <span class="event-card__where">Chinese · $</span>
</a>"""

carousel_place = {
    "slug": "carousel-place",
    "name": "Carousel restaurant card",
    "group": "Oggio",
    "lead": "A restaurant in a Today carousel: its cover, “Place to eat”, open or closed now, the name, the cuisine and the price, all one link to the restaurant’s page.",
    "native": "<code>&lt;a&gt;</code> to <code>/r/{slug}</code>, in the same tab",
    "overview": '<p>Use only in a carousel filled “From tags” or “From a query” (L2-414). It takes the <a href="event-card.html">event card</a>’s box, '
                'so it sits between events and <a href="carousel-film.html">films</a> in one <a href="event-carousel.html">event carousel</a>. '
                'Built as <code>og-carousel-place</code> (<code>CarouselPlace</code>). A restaurant with no cover shows the placeholder drawing. '
                'In Oggio Admin’s preview the pill reads “Restaurant” and the card opens nothing. It has no Share and no Not interested control. '
                'The full listing card is the restaurant card of the Restaurants page, which is larger and carries a summary.</p>',
    "anatomy": {
        "figure": one(OPEN),
        "callouts": [(24, 14), (20, 66), (20, 77), (20, 90)],
        "parts": [("Place to eat pill", "Top left of the cover. The event card’s Free label."),
                  ("Open now", "“Open now” or “Closed now”, at the moment Today is built."),
                  ("Name", "Two lines at most, then an ellipsis."), ("Cuisine and price", "One line: <code>Chinese · $</code>.")],
    },
    "variants": [
        {"html": one(OPEN), "caption": "Open now.", "code": PLACE_CODE},
        {"title": "Closed now", "html": one(CLOSED), "caption": "Closed now reads the same weight: it is a fact, not a warning."},
        {"title": "No cover", "html": one(DRAWN), "caption": "A restaurant with no cover shows the placeholder drawing in the frame."},
        {"title": "Wide", "html": one(OPEN, wide=True), "caption": "In a wide carousel: the 16:10 frame and the larger name."},
        {"title": "Preview", "html": one(PLACE_STATIC),
         "caption": "In Oggio Admin’s “As families see it” the card is a <code>&lt;span&gt;</code> and its pill reads “Restaurant”."},
    ],
    "sizes": {"note": "The card fills its list item: 148px or 172px in a standard carousel, 248px or 280px in a wide one, and a grid column on See all.",
              "html": row(one(OPEN), one(OPEN, wide=True))},
    "states": {"note": "Forced with <code>data-state</code>. Hover zooms the cover slightly; nothing else changes.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Restaurant card", one(stateful(OPEN, "carousel-place"))),
                                                        ("No cover", one(stateful(DRAWN, "carousel-place")))]},
    "responsive": ["The card follows the width of its list item; it never sets one, from 320px up.",
                   "The name wraps to two lines at every width; the open line and the cuisine line never wrap.",
                   "The cover keeps the carousel’s ratio: 4:3, or 16:10 in a wide carousel."],
    "theming": "The card has no surface. The pill sits on <code>--color-bg-surface</code> over the cover, and the drawing takes the illustration colours of each theme.",
    "themes": row(one(OPEN), one(DRAWN)),
    "tokens": TOKENS,
    "a11y": a11y("The <code>aria-label</code> reads “{name}, restaurant, {open or closed now}, {cuisine}, {price}”, for example "
                 "“Little Dumpling, restaurant, open now, Chinese, $”. The cover and the drawing are decorative."),
    "content": ["Open line: <code>Open now</code> or <code>Closed now</code>. No hours: they are on the restaurant’s page.",
                "Facts: the cuisine, then the price range in dollar signs: <code>Italian · $$</code>.",
                "The pill reads “Place to eat” for families and “Restaurant” in the Admin preview.",
                "A draft, closed or removed restaurant never shows (L2-376)."],
    "dos": [
        (one(OPEN), "Keep to open now, name, cuisine and price.",
         one(OPEN.replace("Chinese · $<", "Chinese · $ · Chinatown · Big tables<")), "The area and family details do not fit one line. They belong on the page."),
        (one(CLOSED), "Say “Closed now” plainly and keep the card.",
         one(CLOSED.replace("Closed now<", "Sorry, closed — opens today at 11:30<")), "An apology and hours crowd the card. The page has the hours."),
    ],
    "code": PLACE_CODE,
    "classes": [(".event-card.carousel-place", "The card. An <code>&lt;a&gt;</code> for families, a <code>&lt;span&gt;</code> in a preview."),
                (".event-card__art", "The cover frame, with the carousel’s ratio."), (".event-card__art .art", "The placeholder drawing when there is no cover."),
                (".event-card__kind", "The Place to eat pill: the event card’s Free label."), (".event-card__meta", "Open now or Closed now."),
                (".event-card__title", "Name, two lines."), (".event-card__where", "Cuisine and price, one line.")],
    "sources": SOURCES,
    "drift": "none. The design’s pounds become the app’s dollar signs.",
}

# ---------------------------------------------------- tag and query source ----
def safe(markup):
    """Quiet lifted admin markup: no in-page jumps, and an id list in aria-describedby made unique with its ids."""
    out = re.sub(r'href="#[^"]+"', 'href="#"', markup)
    ids = set(re.findall(r'\sid="([^"]+)-\{n\}"', out))

    def fix(m):
        return m.group(1) + " ".join(f"{t}-{{n}}" if t in ids else t for t in m.group(2).split()) + '"'
    return re.sub(r'(\saria-(?:describedby|labelledby)=")([^"]+ [^"]+)"', fix, out)


def lift(source, cls, nth=0):
    return safe(part(source, cls, nth))


def adm(markup):
    """Admin rules are scoped to .adm. On a page that class is the app grid, so a specimen switches the grid off."""
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%"><div style="max-width: 40rem; display: grid; gap: var(--space-5)">{markup}</div></div>'


TAGS_PANEL = lift(ADMIN, "adm-source")
MATCH = next(f for f in (lift(ADMIN, "adm-roles", i) for i in range(4)) if "<legend>Match</legend>" in f)
SHOW = lift(ADMIN, "adm-show") + lift(ADMIN, "range-field")
ORDER = lift(ADMIN, "adm-order-list")
BAD = "pages/admin-carousel/tags-invalid"
TAGS_BAD = lift(BAD, "adm-source")
SHOW_BAD = lift(BAD, "adm-show") + lift(BAD, "adm-issue", 1)
UNUSED_CHIPS = lift("pages/admin-carousel/tags-unused", "adm-tagchosen")
QUERY_PANEL = lift("pages/admin-carousel/query", "adm-querysource")
QUERY_BAD = lift("pages/admin-carousel/query-error", "adm-querysource")
SOURCE_CODE = """<section class="adm-source" aria-labelledby="tags-title">
  <h2 id="tags-title">Tags <span class="text-muted">2 of 10</span></h2>
  <ul class="adm-tagchosen" aria-label="Chosen tags">
    <li><span class="adm-tag adm-tag--rose"><span>Date Night</span><button type="button" class="adm-tag__remove" aria-label="Remove Date Night">…</button></span></li>
  </ul>
  <div class="field"><label class="section-label" for="tag-find">Add a tag</label>
    <input class="input" id="tag-find" type="search" placeholder="Type to find a tag in use" aria-controls="tag-options" aria-describedby="tag-find-hint">
    <small id="tag-find-hint" class="text-caption">Tags in use, with how many events, films and restaurants carry each.</small></div>
  <ul class="adm-tagpick" id="tag-options" aria-label="Tags in use">
    <li><button type="button" class="adm-tagpick__add" aria-label="Add 18+, 4 items">…</button><span class="adm-tag adm-tag--ink"><span>18+</span></span><small>4 items</small></li>
  </ul>
</section>
<fieldset class="adm-roles adm-roles--row"><legend>Match</legend>…Any of them · All of them…</fieldset>
<fieldset class="adm-roles adm-roles--row adm-show"><legend>Show</legend>
  <label for="show-events"><input type="checkbox" id="show-events" name="show" checked><span><b>Events</b></span></label>…
</fieldset>
<div class="range-field">…Show up to, 6 to 30…<small class="text-caption">Counts events, films and restaurants together.</small></div>"""

tag_source = {
    "slug": "tag-source",
    "name": "Tag and query source",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "How a Today carousel fills itself from tags or a query: the tags or the query, what kinds it shows, how many, and the order families will see.",
    "native": "A list of tag chips, a search field over a list of buttons, radio and checkbox groups, a range input and an ordered list",
    "overview": '<p>Use in the carousel editor when the kind is “From tags” (L2-412) or “From a query” (L2-413). With tags, the admin chooses 1 to 10 '
                '<a href="tag.html">tags</a> in use and, from two tags, whether an item must carry any or all of them. With a query, the admin writes one '
                'in the event picker’s language in the query field of the <a href="event-pick-list.html">event picker</a>. Both then choose which of events, films and '
                'restaurants to show and how many, 6 to 30 together. The Order list shows one of each in turn (L2-414). The '
                '<a href="source-panel.html">collection source</a> is the same shape for “From collections”.</p>',
    "anatomy": {
        "figure": adm(TAGS_PANEL),
        "parts": [("Count", "“2 of 10” beside the heading."), ("Chosen tags", "Chips in the order chosen, each with Remove, in the tag’s colour."),
                  ("Add a tag", "Filters the tags in use as the admin types."),
                  ("Tags in use", "Each with an add button and how many items carry it.")],
    },
    "variants": [
        {"title": "From tags", "html": adm(TAGS_PANEL), "caption": "Date Night and New and exciting chosen; the rest of the tags in use below.", "code": SOURCE_CODE},
        {"title": "Match, Show and Show up to", "html": adm(MATCH + SHOW),
         "caption": "Match shows from two tags, with “Any of them” chosen. All three kinds are ticked for a new carousel from tags."},
        {"title": "A tag no longer in use", "html": adm(UNUSED_CHIPS),
         "caption": "A tag chosen earlier stays although nothing carries it. With none in use the list row reads “Needs a tag” and Today leaves the carousel out."},
        {"title": "From a query", "html": adm(QUERY_PANEL),
         "caption": "The coloured query field and the hint with an example. Only Events is ticked for a new carousel from a query."},
        {"title": "Query with a mistake", "html": adm(QUERY_BAD), "caption": "The mistake shows under the field once typing pauses, with its column."},
        {"title": "Nothing chosen", "html": adm(TAGS_BAD + SHOW_BAD),
         "caption": "After Save: “Choose 1 to 10 tags.” and “Choose at least one of events, films and restaurants.”, also in the summary at the top."},
        {"title": "Order", "html": adm(ORDER), "caption": "What the carousel holds, numbered, each marked Event, Film or Restaurant."},
    ],
    "sizes": {"na": "One size. Rows fill the column."},
    "states": {"na": "The chips, checkboxes, radios and the range are the standard <a href=\"tag.html\">tag</a>, <a href=\"checkbox.html\">checkbox</a>, "
                     "<a href=\"radio-group.html\">radio group</a> and <a href=\"slider.html\">slider</a>; the invalid state is under Variants."},
    "responsive": ["Chosen chips wrap. Each row of tags in use keeps the add button, the chip and the count on one line.",
                   "Match and Show sit side by side when each option has 224px, else stacked."],
    "theming": "Chips keep their tag colour in both themes; rows sit between hairlines on the page.",
    "a11y": {"role": "A labelled list of chips; a search field that controls a list of buttons; fieldsets of radios and checkboxes; a range; an ordered list.",
             "keys": [("<kbd>Tab</kbd>", "Moves through Remove buttons, the field, the add buttons and the groups."),
                      ("<kbd>Enter</kbd>, <kbd>Space</kbd> on Add or Remove", "Adds or removes the tag; focus moves to the field."),
                      ("<kbd>Space</kbd> on a checkbox", "Ticks or unticks the kind."), ("<kbd>←</kbd> / <kbd>→</kbd> on the range", "Changes the number by one.")],
             "focus": RING, "labelling": "Remove buttons read “Remove {tag}”; add buttons “Add {tag}, {n} items”. The field is described by its hint, or by its error. "
                                         "The range reads “20 items”. The query field is described by its mistake and its hint.",
             "contrast": [TEXT, MUTED, RING_PAGE], "motion": "None.", "touch": "Add and Remove buttons have 44px and 24px targets; Remove sits inside a chip with space around it."},
    "content": ["Hints: “Type to find a tag in use”, “Counts events, films and restaurants together.”, and the query example of L2-413.",
                "Errors: “Choose 1 to 10 tags.”, “Choose at least one of events, films and restaurants.”, “Choose tags that are in use.”, “Enter a query.”",
                "A chip no longer carried reads “{tag} · not in use”.",
                "The Order line reads “{n} of {limit} · from tags” or “· from a query”."],
    "dos": [
        (adm(UNUSED_CHIPS), "Keep a tag nothing carries, and say so.", adm(UNUSED_CHIPS.replace(" · not in use", "")),
         "A silent chip makes an empty carousel look like a fault."),
        (adm(ORDER), "Mark each item with its kind.", adm(re.sub(r'<span class="adm-flag adm-muted">[^<]*</span>', "", ORDER)),
         "Without it the admin cannot see the turns of event, film and restaurant."),
    ],
    "code": SOURCE_CODE,
    "classes": [(".adm-tagchosen", "The chosen chips."), (".adm-tagpick / __add", "Tags in use, each with its add button and count."),
                (".adm-show", "The Show checkboxes."), (".adm-querysource", "The Query section."),
                (".adm-previewcount", "The count line above the preview: “2 events, 1 film and 2 restaurants carry these tags.”"),
                (".adm-order-list", "The Order list, numbered.")],
    "sources": ["pages/admin-carousel/tags", "pages/admin-carousel/tags-unused", "pages/admin-carousel/tags-invalid", "pages/admin-carousel/query",
                "pages/admin-carousel/query-error", "pages/admin-carousels/default"],
}

COMPONENTS = [carousel_film, carousel_place, tag_source]

for _c in COMPONENTS:
    _c["anatomy"]["figure"] = f'<div style="width: 100%">{_c["anatomy"]["figure"]}</div>'
