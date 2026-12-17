"""Static states of the shared Admin picker. All times are local to Toronto."""
from html import escape
from query import query_field, FIELD, OP, VALUE, KEYWORD, ERROR

STATES = ("default", "selected", "filters", "suggesting", "ai-failed", "no-results", "busy", "failed",
          "query", "next-word", "invalid", "ask", "proposal", "unavailable", "declined", "saved", "limit", "loading")
ROWS = (
    ("seashore", "Pond life at Maple Park", "9:00 AM", "Maple Park", "Free", "Nature", "Leave by 8:30 AM. It’s too late to arrive.", 30),
    ("printmaking", "Print your own postcards", "2:00 PM", "Oak Studio", "$8 CAD", "Art", "", 12),
    ("dino", "Dinosaur trail", "4:30 PM", "Fern Valley", "Free", "Science", "Beyond the 30-minute limit.", 45),
    ("cinema", "Family swim", "5:00 PM", "Birch Pool", "Free", "Swimming", "", 15),
)
FIELDS = (("title", "Title"), ("venue", "Venue"), ("organiser", "Organiser"), ("date", "Date"), ("startTime", "Start time"),
          ("city", "City"), ("distance", "Distance (km)"), ("driveMinutes", "Drive minutes"), ("age", "Age"),
          ("category", "Category"), ("price", "Price (CAD)"), ("score", "Score"), ("eligible", "Eligible"))
EXAMPLES = ("Free things for under-5s today", "Art or music within 20 minutes, under $10", "Best-rated events in Toronto",
            "Evening events for older children", "Verified events, closest first")


def render(k, state, under, home=False):
    name = "home-events" if home else "carousel-events"
    link = lambda variant="default": k.modal(name, variant)
    back = k.path("home-page" if home else "carousel")
    i = lambda symbol: k.icon(symbol, "icon icon--sm")
    busy = state == "busy"
    selected = state in ("selected", "busy", "limit", "filters")
    mode = "Query" if state in ("query", "next-word", "invalid", "proposal") else "Ask" if state in ("ask", "unavailable", "declined") else "Filters"
    word = "Ready" if home else "Eligible"

    def plain(label, target="default", cls="", attrs=""):
        return f'<button type="button" class="{cls}" data-mock-href="{link(target)}"{attrs}>{label}</button>'

    def action(label, target="default", kind="secondary", block=False):
        return k.button(label, link(target), f'btn btn--sm btn--{kind}{" btn--block" if block else ""}')

    # ---- The header: what is being chosen, saved searches and how to search ----
    menu = ""
    if state == "saved":
        menu = ('<section class="src-menu" aria-label="Saved searches"><h3>Saved searches</h3>' + "".join(
            f'<div><button type="button" class="src-use" data-mock-href="{link("query")}"><span class="sr-only">Use </span><b>{title}</b><code>{text}</code></button>'
            f'<button type="button" class="src-text">Rename<span class="sr-only"> {title}</span></button>'
            f'<button type="button" class="src-text">Delete<span class="sr-only"> {title}</span></button></div>' for title, text in
            (("Toronto weekends", 'city = "Toronto" ORDER BY startTime ASC'), ("Free and close", "price = 0 AND driveMinutes &lt;= 20"))) + "</section>")
    saved = (f'<div class="src-tools pick-saved">{plain(i("bookmark") + "<span>Saved searches</span>", "default" if menu else "saved", attrs=f""" aria-label="Saved searches" aria-expanded="{str(bool(menu)).lower()}" """)}'
             f'{plain(i("bookmark-plus") + "<span>Save search</span>", "saved", attrs=""" aria-label="Save search" """)}{menu}</div>')
    modes = "".join(plain(i(symbol) + tab, target, attrs=f' aria-pressed="{str(mode == tab).lower()}"') for tab, target, symbol in
                    (("Filters", "default", "sliders"), ("Query", "query", "code"), ("Ask", "ask", "sparkles")))
    if mode == "Query":
        free = [(FIELD, "price"), (OP, "="), (VALUE, "0"), (KEYWORD, "AND")]
        words = {"invalid": [(ERROR, "prize"), (OP, "="), (VALUE, "0")], "next-word": [*free, (None, "c")]}.get(
            state, [*free, (FIELD, "city"), (OP, "="), (VALUE, '"Toronto"'), (KEYWORD, "ORDER BY"), (FIELD, "startTime"), (KEYWORD, "ASC")])
        ways = query_field(i, "Event query", words, "price = 0 AND eligible = true ORDER BY startTime ASC", link(),
                           "Unknown field. Try price. (column 1)" if state == "invalid" else "",
                           (("city", "City"), ("category", "Category")) if state == "next-word" else (), 0)
    elif mode == "Ask":
        message = {"unavailable": "Ask is unavailable on this device. Filters and Query are still available.",
                   "declined": "Permission declined. Filters and Query are still available."}.get(state, "")
        ways = ('<label class="pick-ask">Ask on this device<textarea class="pick-query" rows="2">Free events in Toronto, earliest first</textarea></label>'
                '<p class="pick-small">Chrome processes your words on this device and may download its model. Review and apply the query yourself.</p>'
                f'{action("Suggest query", "proposal", "primary")}<p role="status" class="pick-small">{message}</p>')
    else:
        ways = k.search("Title, venue or organiser", link("no-results"), "skating" if state == "no-results" else "")
    rule = "One event. Ready: published, with a cover and alt text." if home else "Up to 30. Published events that are still to come."
    head = (f'<p class="pick-rule">{rule}</p>{saved}<div class="pick-how"><div class="pick-modes" role="group" aria-label="Search with">{modes}</div>'
            f'<div class="pick-ways">{ways}</div></div>')

    # ---- The rail: filters, the query's fields or examples to ask ----
    def group(label, body, value=""):
        return f'<div class="pick-group" role="group" aria-label="{label}"><p class="pick-name">{label}{f"<span>{value}</span>" if value else ""}</p>{body}</div>'

    def pills(labels, on=""):
        return '<div class="pick-pills">' + "".join(
            f'<button type="button" class="pick-pill" aria-pressed="{str(label == on).lower()}">{label}</button>' for label in labels) + "</div>"

    def ticks(rows):
        return "".join(f'<label class="pick-tick"><input type="checkbox"><span>{label}</span><small>{count}</small></label>' for label, count in rows)

    def find(label, rows):
        return (f'<span class="search">{k.icon("search")}<input class="input" aria-label="{label}" placeholder="{label}"></span>'
                + "".join(f'<label class="pick-tick"><input type="checkbox"><span>{row}</span></label>' for row in rows))

    if mode == "Filters":
        rail = ('<div class="pick-head"><p>Filters</p><button type="button" class="pick-quiet">Reset</button></div>'
                + group("Ready" if home else "Eligibility", '<div class="pick-switch">' + "".join(
                    f'<button type="button" aria-pressed="{str(label == "All").lower()}">{label}</button>' for label in (word, "All", f"Not {word.lower()}")) + "</div>")
                + group("Date", pills(("Any date", "Today", "Tomorrow", "This weekend", "Next 7 days", "Next 30 days"), "Any date")
                        + '<div class="pick-pair"><label>From<input class="input" type="date"></label><label>To<input class="input" type="date"></label></div>')
                + group("Time of day", pills(("Morning", "Afternoon", "Evening")))
                + group("Travel time", '<input type="range" min="5" max="90" step="5" value="90" aria-label="Longest drive in minutes"><p class="pick-small">By car from central Toronto</p>'
                        '<label>Within an hour’s drive of<input class="input" placeholder="Such as M5V 2T6"></label>' + action("Show within an hour"), "Any")
                + group("Ages it suits", '<div class="pick-range"><select class="input" aria-label="From age"><option>From</option></select><span aria-hidden="true">–</span>'
                        '<select class="input" aria-label="To age"><option>To</option></select></div>')
                + group("Price", pills(("Any", "Free", "Up to $10", "Up to $20"), "Any"))
                + group("Oggio score", '<input type="range" min="0" max="95" step="5" value="0" aria-label="Lowest Oggio score">'
                        '<p class="pick-small pick-ends"><span>Any</span><span>60 worth it</span><span>85 favourite</span></p>' + pills(("Not rated yet", "Verified today")), "Any")
                + group("Category", ticks((("Art", 1), ("Nature", 1), ("Science", 1), ("Swimming", 1))))
                + group("Location", ticks((("Toronto", 4),)))
                + group("Venue", find("Find a venue", ("Birch Pool", "Fern Valley", "Maple Park", "Oak Studio")))
                + group("Organiser", find("Find an organiser", ("City of Toronto", "Oak Studio")))
                + group("Another condition", '<label>Filter field<select class="input"><option>Date</option></select></label><label>Comparison<select class="input"><option>=</option></select></label>'
                        '<label>Filter value<input class="input" placeholder="today or YYYY-MM-DD"></label><button type="button" class="btn btn--sm btn--secondary" disabled>Add filter</button>')
                + f'<div class="pick-back">{action("Show 4 events", "selected", "primary", True)}</div>')
    elif mode == "Query":
        rail = ('<p class="pick-title">Fields</p><p class="pick-small">Choose one to add it. Combine conditions with AND, OR, NOT and parentheses. '
                'Quote text and times. Use null for unknown prices and scores.</p><ul class="pick-fields">'
                + "".join(f'<li><button type="button"><code>{key}</code><span>{label}</span></button></li>' for key, label in FIELDS) + "</ul>")
    else:
        rail = ('<p class="pick-title">Try asking</p><ul class="pick-examples">' + "".join(f'<li>{plain(text, "ask")}</li>' for text in EXAMPLES)
                + '</ul><p class="pick-small">Ask writes a query you can check and edit. It only searches. It never changes events or what you have chosen.</p>')
    rail = f'<aside class="pick-rail{" pick-rail--shown" if state == "filters" else ""}" aria-label="{"Filters" if mode == "Filters" else "Help"}">{rail}</aside>'

    # ---- The results ----
    chips = ["Free", 'city = "Toronto"'] if mode == "Query" else []
    count = 0 if state == "no-results" else 4
    tally = f"{count and 3} ready" if home else f"{count and 2} qualify for the sample household"
    known = state not in ("loading", "failed")
    bar = (f'<div class="pick-bar"><p role="status">{f"<b>{count} events</b> <span>· {tally}</span>" if known else ""}</p><div class="pick-order">'
           + (plain(i("sliders") + "Filter events", "filters", "pick-round pick-narrow") if mode == "Filters" else "")
           + f'<label class="pick-round">{i("sort")}<span class="sr-only">Sort</span><select><option>Soonest first</option><option>Highest score</option></select></label></div></div>')
    if chips:
        bar += ('<div class="pick-chips">' + "".join(f'<button type="button" aria-label="Remove {escape(chip, True)}">{escape(chip)}{i("x")}</button>' for chip in chips)
                + plain("Clear filters", "default", "pick-quiet") + "</div>")
    if not home and known and count:
        bar += '<p class="pick-small">Checked against a fictional household · Toronto · 13 Jun, 8:40 AM local · 30 min drive · ages 5 and 8 · lunch noon–1 PM</p>'
    if state == "limit":
        bar += '<p class="pick-note" role="status"><b>The carousel is full.</b> Untick an event to make room for another.</p>'
    if state == "failed":
        body = '<p role="alert">Couldn’t load events.</p>' + action("Try again")
    elif state in ("suggesting", "ai-failed"):
        body = '<section class="pick-suggested"><h3>Suggested for “By the sea”</h3>' + (
            '<p class="pick-small" role="status">Finding events that fit…</p>' if state == "suggesting" else
            '<p class="pick-small" role="status">Couldn’t get suggestions. You can still pick events below.</p>' + action("Try again", "suggesting")) + "</section><h3>All upcoming events</h3>"
    elif state == "loading":
        body = '<div aria-busy="true"><span class="sr-only">Loading events…</span>' + '<div class="skeleton skeleton--art"></div>' * 2 + "</div>"
    elif state == "no-results":
        body = f'<div class="pick-none"><p>No events match “skating”</p>{action("Clear search")}</div>'
    else:
        body = ""
    if state not in ("failed", "loading", "no-results"):
        body += ('<div class="pick-columns" aria-hidden="true">' + "".join(f"<span>{label}</span>" for label in
                 ("", "", "Event", "When", "Travel", "Ages", "Price", "Category", "Score")) + '</div><ul class="pick-rows" aria-label="Event results">')
        for n, (key, title, time, venue, price, category, reason, drive) in enumerate(ROWS):
            event = next(e for e in k.EVENTS if e.key == key)
            blocked = home and n == 3
            chosen = selected and (n == 2 if home else n in (1, 2))
            score = k.S.SCORES[key]
            note = ""
            if home and not n:
                note = '<span class="adm-flag adm-flag--live">Live</span>'
            elif blocked:
                note = f'<span class="pick-wrong">{i("alert-circle")}Needs a cover image</span>'
            elif not home:
                note = reason
            mark = (i("check") if home else str(n)) if chosen else ""
            fix = f'<a class="pick-fix" href="{k.path("events")}">Fix in Events<span class="sr-only"> for {escape(title)}</span></a>' if blocked else ""
            body += (f'<li{" class=pick-blocked" if blocked else ""}><label><span class="pick-box"><input type="{"radio" if home else "checkbox"}" name="event"'
                     f'{" checked" if chosen else ""}{" disabled" if blocked or busy else ""}><span aria-hidden="true">{mark}</span></span>'
                     f'<span class="pick-photo">{k.icon("image-off") if blocked else k.thumb(event)}</span><span class="pick-about"><b>{escape(title)}</b><span class="pick-place">{venue}</span>'
                     f'<span class="pick-facts"><span class="pick-when">{i("clock")}<span>Sat 13 Jun</span><span class="pick-gap"> · </span><span>{time}</span></span>'
                     f'<span>{i("car")}{drive} min<span class="pick-word"> drive</span></span><span><span class="pick-word">Ages </span>4–12</span><span>{price}</span><span>{category}</span>'
                     f'<span>{k.S.badge(k.S.shown(score), k.S.tier(score), small=True)}</span></span>'
                     f'{f"""<span class="pick-notes">{note}</span>""" if note else ""}</span></label>{fix}</li>')
        body += "</ul>"
    content = f'<div class="pick-bench">{rail}<div class="pick-results">{bar}{body}</div></div>'

    # ---- The tray ----
    thumb = lambda event, n, title: (f'<button type="button" class="pick-thumb" aria-label="Remove {n}. {title}">{k.thumb(event)}<span>{n}</span></button>')
    clear = plain("Clear", "default", "pick-quiet") if selected else ""
    if home:
        tray = (f'<span class="pick-thumb">{k.thumb(k.DINO)}</span><p role="status"><small>Home page event</small><b>Dinosaur trail</b></p>{clear}'
                if selected else '<p role="status" class="pick-small">Choose one event</p>')
    else:
        total = 30 if state == "limit" else 7 if selected else 5
        find_event = lambda key: next(e for e in k.EVENTS if e.key == key)
        strip = thumb(find_event("printmaking"), 1, "Print your own postcards") + thumb(k.DINO, 2, "Dinosaur trail") if selected else ""
        tray = (f'<div class="pick-count"><p role="status"><b>{total}</b> <span>of 30</span></p><span class="pick-meter" aria-hidden="true"><i style="width: {total / 30:.0%}"></i></span></div>'
                f'<div class="pick-thumbs">{strip}</div>{clear}')
    alert = '<p role="alert" class="pick-wrong">A carousel holds up to 30 events.</p>' if state == "limit" else ""
    use = (k.path("home-page", "dino") if home else k.path("carousel", "unsaved")) if selected and not busy else ""
    footer = (f'<div class="pick-actions">{alert}<section class="pick-tray" aria-label="Selection">{tray}</section><div class="pick-go">'
              + k.button("Cancel", "" if busy else back, "btn btn--ghost") + k.button("Preview event" if home else "Use these events", use) + "</div></div>")
    page = k.dialog("Choose the home page event" if home else "Choose carousel events", content, footer, under=under, close_href=back, busy=busy)
    return (page.replace('class="dialog"', 'class="dialog dialog--full"', 1)
            .replace('</div>\n    <div class="dialog__body">', head + '</div>\n    <div class="dialog__body">', 1))
