"""Carousels "From tags" and "From a query", and the film and restaurant cards they hold (L2-412 to L2-414).

They follow the Carousel screen of the Magic Patterns project "Oggio Admin"
(https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=rMB1xWR1kqq3tauV77TsJw) and its "Today — live carousels" screen,
view "Mixed" (https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=hBCdjW6DT6gjc4aJn23Vs3). Kept different on purpose
(docs/design-parity.md): the kind is chosen once on /carousels/new, the query uses the event picker's language, and the places,
prices and ratings are Canadian. Derived here: no tag, nothing to show, a tag no longer in use and a query with a mistake.

The Admin parts take the admin kit `k`; the family cards take the family builder's `P` and its landscape drawing.
"""
from html import escape

import tags as T
from query import query_field, FIELD, OP, VALUE, KEYWORD, ERROR
from restaurants import RESTAURANTS, DOLLARS

LIMIT = 20
POSTER = "../../assets/lighthouse-fox.jpg"  # the design fixture's poster; every sample film uses it
FOOD = "../../assets/carousels/food.jpg"
# key: title, rating, runtime, when it opens ("" once it is in theatres)
FILMS = {"fox": ("The Lighthouse Fox", "PG", "1h 34m", ""),
         "mice": ("Harbour Mice", "G", "1h 22m", "Fri, Jul 3"),
         "kite": ("The Kite Makers", "G", "1h 28m", "Fri, Jul 17")}
NO_COVER = ("thai",)  # restaurants without a cover show the placeholder drawing

# The admin catalogue's published items that carry "Date Night" or "New and exciting" (tags.py), in the order L2-414 gives.
TAGGED = (("event", "cinema"), ("film", "kite"), ("restaurant", "pasta"), ("event", "bats"), ("restaurant", "dumpling"))
CHOSEN = {"tags": ("Date Night", "New and exciting"), "tags-unused": ("Patio season",), "tags-invalid": ()}
UNUSED = "Patio season"  # chosen earlier; nothing carries it any more

# The query's example in L2-413 and what it finds: fictional Toronto and Mississauga evenings, apart from the Brighton catalogue.
QUERY = [(FIELD, "city"), (OP, "IN"), (VALUE, '("Toronto",'), (VALUE, '"Mississauga")'), (KEYWORD, "AND"),
         (FIELD, "startTime"), (OP, ">="), (VALUE, "17:00"), (KEYWORD, "AND"),
         (FIELD, "tag"), (OP, "IN"), (VALUE, '("Date Night",'), (VALUE, '"Live music")')]
MISTAKE = [*QUERY[:5], (ERROR, "startTim"), *QUERY[6:]]
MISTAKE_TEXT = "Unknown field. Try startTime. (column 40)"
HINT = ('Same language as the event picker. For example: city IN ("Toronto", "Mississauga") AND startTime &gt;= 17:00 '
        'AND tag IN ("Date Night")')
EVENINGS = {
    "jazz": ("Jazz on the patio", "Distillery District, Toronto", "Fri 19 Jun · 19:00", "music"),
    "ferry": ("Sunset ferry with a live band", "Jack Layton Ferry Terminal, Toronto", "Fri 19 Jun · 18:30", "outdoors"),
    "market": ("Night market and food trucks", "Celebration Square, Mississauga", "Sat 20 Jun · 17:30", "food"),
    "strings": ("Candlelight strings", "St. James Cathedral, Toronto", "Sat 20 Jun · 21:00", "music"),
    "salsa": ("Open-air salsa lesson", "Harbourfront Centre, Toronto", "Sun 21 Jun · 18:00", "music"),
    "comedy": ("Comedy night at the pavilion", "Port Credit, Mississauga", "Sun 21 Jun · 20:00", "music"),
}
PLACES = {"trattoria": ("Trattoria Sul Lago", "Italian", "$$", "Toronto", False),
          "oyster": ("Lakeshore Oyster Bar", "Seafood", "$$$", "Mississauga", False)}
FOUND = (("event", "jazz"), ("restaurant", "trattoria"), ("event", "ferry"), ("restaurant", "oyster"),
         ("event", "market"), ("event", "strings"), ("event", "salsa"), ("event", "comedy"))
KIND_WORD = {"event": "Event", "film": "Film", "restaurant": "Restaurant"}


def plural(n, word):
    return f"{n} {word}{'' if n == 1 else 's'}"


def counted(items):
    """“2 events, 1 film and 2 restaurants”, leaving out a kind with none."""
    parts = [plural(sum(1 for kind, _ in items if kind == word), word) for word in ("event", "film", "restaurant")
             if any(kind == word for kind, _ in items)]
    return parts[0] if len(parts) == 1 else ", ".join(parts[:-1]) + " and " + parts[-1]


# ---- the cards ---------------------------------------------------------------------------------------------------
def film_facts(key):
    title, rating, runtime, opens = FILMS[key]
    return title, f"Opens {opens}" if opens else "In theatres", f"{rating} · {runtime}"


def place_facts(key):
    if key in PLACES:
        name, cuisine, price, _, open_now = PLACES[key]
    else:
        r = RESTAURANTS[key]
        name, cuisine, price, open_now = r["name"], r["cuisine"], DOLLARS[r["price"]], r["open"]
    return name, "Open now" if open_now else "Closed now", f"{cuisine} · {price}"


def film_card(key, *, href="", pill="Film", attrs=""):
    """A film in a carousel (L2-414 criterion 8). With `href` the whole card is one link; without, the Admin preview."""
    title, when, facts = film_facts(key)
    rating, runtime = FILMS[key][1:3]
    inner = (f'<span class="event-card__art"><img src="{POSTER}" alt="" loading="lazy"><span class="event-card__kind">{pill}</span></span>'
             f'<span class="event-card__meta">{when}</span><span class="event-card__title">{escape(title)}</span>'
             f'<span class="event-card__where">{facts}</span>')
    if not href:
        return f'<span class="event-card carousel-film">{inner}</span>'
    name = escape(f"{title}, film, {when}, {rating}, {runtime}")
    return f'<a class="event-card carousel-film" href="{href}" aria-label="{name}"{attrs}>{inner}</a>'


def place_card(key, *, href="", pill="Place to eat", landscape="", attrs=""):
    """A restaurant in a carousel (L2-414 criterion 9): the cover, or the placeholder drawing when it has none."""
    name, now, facts = place_facts(key)
    picture = (f'<span class="art art--leaf" aria-hidden="true">{landscape}</span>' if key in NO_COVER and landscape
               else f'<img src="{FOOD}" alt="" loading="lazy">')
    inner = (f'<span class="event-card__art">{picture}<span class="event-card__kind">{pill}</span></span>'
             f'<span class="event-card__meta">{now}</span><span class="event-card__title">{escape(name)}</span>'
             f'<span class="event-card__where">{facts}</span>')
    if not href:
        return f'<span class="event-card carousel-place">{inner}</span>'
    cuisine, price = facts.split(" · ")
    spoken = escape(f"{name}, restaurant, {now.lower()}, {cuisine}, {price}")
    return f'<a class="event-card carousel-place" href="{href}" aria-label="{spoken}"{attrs}>{inner}</a>'


# ---- Oggio Admin: the editor's source parts ------------------------------------------------------------------------
def _check(name, label, on, *, invalid=False):
    fid = f"show-{label.lower()}"
    return (f'<label for="{fid}"><input type="checkbox" id="{fid}" name="{name}"{" checked" if on else ""}'
            f'{" aria-invalid=" + chr(34) + "true" + chr(34) if invalid else ""}><span><b>{label}</b></span></label>')


def _show(ticked, invalid):
    error = ('<small id="show-error" class="adm-issue">Choose at least one of events, films and restaurants.</small>' if invalid else "")
    boxes = "".join(_check("show", label, label in ticked, invalid=invalid) for label in ("Events", "Films", "Restaurants"))
    described = ' aria-describedby="show-error"' if invalid else ""
    return (f'<fieldset class="adm-roles adm-roles--row adm-show"{described}><legend>Show</legend>{boxes}</fieldset>{error}'
            '<div class="range-field">'
            '<div class="range-field__head"><label class="section-label" for="show-up-to">Show up to</label><span class="range-field__value">20</span></div>'
            '<input class="range" id="show-up-to" type="range" min="6" max="30" value="20" aria-valuetext="20 items" aria-describedby="show-up-to-hint">'
            '<div class="range-field__ends"><span>6</span><span>30</span></div>'
            '<small id="show-up-to-hint" class="text-caption">Counts events, films and restaurants together.</small></div>')


def _thumb(k, kind, key):
    if kind == "film":
        return f'<img src="{POSTER}" alt="">'
    if kind == "restaurant":
        return k.icon("image-off") if key in NO_COVER else f'<img src="{FOOD}" alt="">'
    if key in EVENINGS:
        return f'<img src="../../assets/carousels/{EVENINGS[key][3]}.jpg" alt="">'
    return k.thumb(next(e for e in k.EVENTS if e.key == key))


def _facts(k, kind, key):
    if kind == "film":
        title, when, facts = film_facts(key)
        return title, f"{when} · {facts}"
    if kind == "restaurant":
        name, now, facts = place_facts(key)
        area = PLACES[key][3] if key in PLACES else RESTAURANTS[key]["area"]
        return name, f"{facts} · {area} · {now}"
    if key in EVENINGS:
        title, venue, when, _ = EVENINGS[key]
        return title, f"{when} · {venue}"
    e = next(e for e in k.EVENTS if e.key == key)
    return e.title, f"{e.day} · {e.venue}"


def _order(k, items, origin, turns):
    rows = ""
    for n, (kind, key) in enumerate(items, 1):
        title, line = _facts(k, kind, key)
        rows += (f'<li><span class="adm-order"><span class="sr-only">Position </span>{n}</span><span class="adm-thumb">{_thumb(k, kind, key)}</span>'
                 f'<span class="adm-summary"><span><b class="adm-crop">{escape(title)}</b></span><small class="adm-crop">{escape(line)}</small></span>'
                 f'{k.flag(KIND_WORD[kind], "adm-muted")}</li>')
    return (f'<div class="adm-pair adm-sectionhead"><h2 id="order-title">Order <span class="text-muted">{len(items)} of {LIMIT} · {origin}</span></h2></div>'
            f'<p class="text-caption">{turns}</p>'
            f'<ol class="adm-picks adm-order-list" aria-labelledby="order-title">{rows}</ol>')


def _chip(label):
    chip = T.tag(label, remove=True)
    if label == UNUSED:
        chip = chip.replace(f"<span>{escape(label)}</span>", f"<span>{escape(label)} · not in use</span>", 1)
    return f"<li>{chip}</li>"


def tags_form(k, state):
    """Tags, Add a tag, Match, Show and Show up to, then the Order (L2-412 criteria 2 to 5)."""
    chosen = CHOSEN[state]
    bad = state == "tags-invalid"
    chips = (f'<ul class="adm-tagchosen" aria-label="Chosen tags">{"".join(_chip(t) for t in chosen)}</ul>' if chosen else
             '<p class="text-muted">No tags yet. Add one below.</p>')
    offered = "".join(
        f'<li><button type="button" class="adm-tagpick__add" aria-label="Add {escape(t)}, {plural(n, "item")}" title="Add">{k.i("plus")}</button>'
        f'{T.tag(t)}<small>{plural(n, "item")}</small></li>' for t, n in T.IN_USE if t not in chosen)
    describe = ' aria-invalid="true" aria-describedby="tag-find-error"' if bad else ' aria-describedby="tag-find-hint"'
    note = ('<small id="tag-find-error" class="adm-issue">Choose 1 to 10 tags.</small>' if bad else
            '<small id="tag-find-hint" class="text-caption">Tags in use, with how many events, films and restaurants carry each.</small>')
    form = (f'<section class="adm-source" aria-labelledby="tags-title">'
            f'<h2 id="tags-title">Tags <span class="text-muted">{len(chosen)} of 10</span></h2>{chips}'
            f'<div class="field"><label class="section-label" for="tag-find">Add a tag</label>'
            f'<input class="input" id="tag-find" type="search" placeholder="Type to find a tag in use" aria-controls="tag-options"{describe}>{note}</div>'
            f'<ul class="adm-tagpick" id="tag-options" aria-label="Tags in use">{offered}</ul></section>')
    if len(chosen) > 1:
        form += ('<fieldset class="adm-roles adm-roles--row"><legend>Match</legend>'
                 '<label><input type="radio" name="match" checked><span><b>Any of them</b><small>Carries at least one of the tags</small></span></label>'
                 '<label><input type="radio" name="match"><span><b>All of them</b><small>Carries every tag</small></span></label></fieldset>')
    form += _show(() if bad else ("Events", "Films", "Restaurants"), bad)
    if state == "tags":
        form += _order(k, TAGGED, "from tags", "One of each in turn: an event, a film, a restaurant.")
    return form


def query_form(k, state):
    """Query, Show and Show up to, then the Order (L2-413 criteria 2 to 5)."""
    wrong = state == "query-error"
    field = query_field(k.i, "Query", MISTAKE if wrong else QUERY, 'city = "Toronto" AND startTime >= 17:00',
                        k.path("carousel", "query"), MISTAKE_TEXT if wrong else "")
    field = field.replace('<button type="button" class="btn btn--sm">Apply</button>', "")
    field = field.replace('aria-describedby="query-error"', 'aria-describedby="query-error query-hint"') if wrong else \
        field.replace('<textarea aria-label="Query"', '<textarea aria-label="Query" aria-describedby="query-hint"', 1)
    form = (f'<section class="adm-source adm-querysource" aria-labelledby="query-title"><h2 id="query-title">Query</h2>{field}'
            f'<small id="query-hint" class="text-caption">{HINT}</small></section>')
    form += _show(("Events", "Restaurants"), False)
    if not wrong:
        form += _order(k, FOUND, "from a query", "One of each in turn: an event, then a restaurant. Films are not shown.")
    return form


def source_form(k, kind, state):
    return tags_form(k, state) if kind == "tags" else query_form(k, state)


def source_preview(k, kind, state, title, event_card):
    """“As families see it” for both kinds: the cards in turn and how many of each, or why there is nothing to see."""
    def empty(text):
        return f'<p class="carousel__title">{escape(title)}</p><p class="text-muted adm-nomatch">{text}</p>', ""
    if state == "tags-invalid":
        return empty("Choose a tag to see the carousel.")
    if state == "tags-unused":
        return empty("Nothing carries these tags now, so families don’t see this carousel.")
    if state == "query-error":
        return empty("Fix the query to see the carousel.")
    items = TAGGED if kind == "tags" else FOUND
    events = {e.key: e for e in k.EVENTS}

    def one(kind_, key):
        if kind_ == "film":
            return film_card(key)
        if kind_ == "restaurant":
            return place_card(key, pill="Restaurant", landscape=k.icon("image-off"))
        if key in EVENINGS:
            t, venue, when, photo = EVENINGS[key]
            return (f'<span class="event-card"><span class="event-card__art"><img src="../../assets/carousels/{photo}.jpg" alt=""></span>'
                    f'<span class="event-card__meta">{when}</span><span class="event-card__title">{escape(t)}</span>'
                    f'<span class="event-card__where">{escape(venue)}</span></span>')
        return event_card(events[key])
    cards = "".join(f"<li>{one(kind_, key)}</li>" for kind_, key in items)
    line = f'{counted(items)} {"carry these tags" if kind == "tags" else "match"}.'
    preview = f'''<p class="adm-previewcount">{line}</p><div class="carousel">
  <div class="carousel__head"><div><p class="carousel__title">{escape(title)}</p></div></div>
  <ul class="carousel__track" tabindex="0" aria-label="Preview of {escape(title)}">{cards}</ul>
</div>'''
    return preview, "Visibility rules off · everything that matches, on any day"


# ---- the family side ----------------------------------------------------------------------------------------------
# "Date night" holds events, films and restaurants in turn: an event, a film, a restaurant, then again (L2-414 criterion 4).
def mixed_items(event_keys):
    films, places = ["fox", "mice", "kite"], ["pasta", "dumpling", "thai"]
    out, events = [], list(event_keys)
    while events or films or places:
        for kind, pool in (("event", events), ("film", films), ("restaurant", places)):
            if pool:
                out.append((kind, pool.pop(0)))
    return out
