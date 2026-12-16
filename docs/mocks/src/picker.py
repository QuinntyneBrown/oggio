"""Static states of the shared Admin picker. All times are local to Toronto."""
from html import escape

STATES = ("default", "selected", "suggesting", "ai-failed", "no-results", "busy", "failed",
          "query", "invalid", "ask", "proposal", "unavailable", "declined", "saved", "limit", "loading")
ROWS = (
    ("seashore", "Pond life at Maple Park", "9:00 AM", "Maple Park", "Free", "Nature", "Leave by 8:30 AM. It’s too late to arrive.", 30),
    ("printmaking", "Print your own postcards", "2:00 PM", "Oak Studio", "$8 CAD", "Art", "Qualifies", 12),
    ("dino", "Dinosaur trail", "4:30 PM", "Fern Valley", "Free", "Science", "Beyond the 30-minute limit.", 45),
    ("cinema", "Family swim", "5:00 PM", "Birch Pool", "Free", "Swimming", "Qualifies", 15),
)


def render(k, state, under, home=False):
    name = "home-events" if home else "carousel-events"
    link = lambda variant="default": k.modal(name, variant)
    back = k.path("home-page" if home else "carousel")
    busy = state == "busy"
    selected = state in ("selected", "busy", "limit")
    query = state in ("query", "invalid", "proposal")
    ask = state in ("ask", "unavailable", "declined")
    mode = "Query" if query else "Ask" if ask else "Filters"

    def action(label, target="default", active=False):
        return k.button(label, link(target), "btn btn--sm " + ("btn--primary" if active else "btn--ghost"))

    tabs = "".join(action(tab, target, mode == tab) for tab, target in
                   (("Filters", "default"), ("Query", "query"), ("Ask", "ask")))
    tools = f'<div class="picker-tools">{tabs}{action("Saved searches", "saved")}{action("Save search", "saved")}</div>'
    sidebar = ""
    if query:
        expression = "prize = 0" if state == "invalid" else 'price = 0 AND city = "Toronto" ORDER BY startTime ASC'
        error = '<p role="alert">Unknown field “prize”. Try price.</p>' if state == "invalid" else ""
        tools += (f'<label>Review query<textarea class="input">{expression}</textarea></label>{error}'
                  f'<div class="picker-tools">{action("price", "query")}{action("city", "query")}{action("Apply", active=True)}</div>')
    elif ask:
        message = {"unavailable": "Ask isn’t available here.", "declined": "Permission declined."}.get(state, "")
        tools += (f'<label>Ask on this device<textarea class="input">Free events in Toronto, earliest first</textarea></label>'
                  f'<p role="status">{message} You can always use Filters or Query.</p>{action("Suggest query", "proposal")}')
    elif state == "saved":
        tools += (f'<label>Search name<input class="input" value="Toronto weekends"></label>'
                  f'<div class="picker-tools">{action("Use search", "query")}{action("Rename")}{action("Delete")}</div>')
    else:
        tools += k.search("Search events, venues, organisers", link("no-results"))
        fields = "".join(f'<label>{field}<input class="input" placeholder="Any"></label>' for field in
                         ("Date", "Start time", "City", "Distance (km)", "Drive minutes", "Age", "Activity",
                          "Category", "Price (CAD)", "Score", "Verification", "Ready" if home else "Eligibility"))
        sidebar = f'<aside><details open><summary>Filters</summary>{fields}</details></aside>'
    if state in ("failed", "ai-failed"):
        body = '<p role="alert">Couldn’t load events.</p>' if state == "failed" else '<p role="alert">Couldn’t get suggestions. You can still pick events below.</p>'
        body += action("Try again")
    elif state in ("loading", "suggesting"):
        body = '<div aria-busy="true">Loading events…<div class="skeleton skeleton--art"></div></div>'
    elif state == "no-results":
        body = '<p role="status">No events match “skating”</p>' + action("Clear search")
    else:
        count = "3 ready" if home else "2 qualify for the sample household"
        body = (f'<div class="picker-tools"><b role="status">4 events · {count}</b>'
                '<label>Sort <select class="input"><option>Soonest first</option><option>Score</option></select></label></div>'
                f'{action("Toronto ×")} {action("Clear filters")}<ul class="adm-checklist">')
        for n, (key, title, time, venue, price, category, reason, drive) in enumerate(ROWS):
            event = next(e for e in k.EVENTS if e.key == key)
            blocked = home and n == 3
            chosen = selected and (n == 2 if home else n in (1, 2))
            note = ("Live" if not n else "Ready") if home else reason
            if blocked:
                note = f'Needs a described cover. <a href="{k.path("events")}">Edit event</a>'
            score = k.S.SCORES[key]
            mark = k.S.badge(k.S.shown(score), k.S.tier(score), small=True)
            position = f'<strong>{n}</strong>' if chosen and not home else ""
            body += (f'<li><label><input type="{"radio" if home else "checkbox"}" name="event"'
                     f'{" checked" if chosen else ""}{" disabled" if blocked or busy else ""}>{position}'
                     f'<span class="adm-thumb">{k.thumb(event)}</span><span class="adm-summary"><b>{escape(title)}</b>'
                     f'<small>13 Jun · {time} · {venue} · {drive} min</small>'
                     f'<small>Ages 4–12 · {price} · {category}</small><small>{note}</small></span>{mark}</label></li>')
        body += "</ul>"
    if not home:
        tools += '<small>Fictional household · Toronto · 13 Jun, 8:40 AM · 30 min by car · ages 5 and 8</small>'
    if state == "limit":
        tools += '<p role="alert">A carousel holds up to 30 events.</p>'
    count = 30 if state == "limit" else 7 if selected else 5
    tray = "Dinosaur trail" if home and selected else "Choose one" if home else f"{count} of 30"
    if selected:
        tray = f'<span class="adm-thumb">{k.thumb(k.DINO)}</span>{tray} {action("Clear")}'
    footer = (f'<div class="picker-tools">{tray}</div>' + k.button("Cancel", "" if busy else back, "btn btn--ghost")
              + k.button("Preview event" if home else "Use these events",
                         k.path("home-page", "dino") if home and selected else
                         k.path("carousel", "unsaved") if selected and not busy else ""))
    return k.dialog("Choose event" if home else "Add events",
                    tools + f'<div class="picker-results">{sidebar}<section>{body}</section></div>',
                    footer, under=under, close_href=back, busy=busy)
