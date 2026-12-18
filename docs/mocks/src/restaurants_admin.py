"""Admin · Restaurants and Add or edit restaurant (L1-039, L2-387, L2-388).

They follow the Magic Patterns project "Oggio Admin": its Restaurants and Add Restaurant frames
(https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=tASiNB7sGMw4Z1Tnazno95), modelled on Events and Add event.
Derived here: loading, empty, no-results, error, forbidden, the row menu, the removal question and the form's states.
"""
from html import escape

from admin import button, flag, path, summary
from restaurants import DOLLARS, ORDER, RESTAURANTS
from tags import RESTAURANT_TAGS, tag_field, tag_filter, tag_list

ROWS = [("pancake", "published", "2 hours ago"), ("pasta", "published", "Yesterday"), ("thai", "draft", "Yesterday"),
        ("dumpling", "published", "9 Jun"), ("canal", "closed", "30 May")]
STATUS = {"published": "Published", "draft": "Draft", "closed": "Closed"}


def register(group, shell, skeleton, icon, empty, retry):
    def i(name):
        return icon(name, "icon icon--sm")

    def search(term=""):
        return (f'<form class="search" role="search" action="{path("restaurants", "no-results")}">{i("search")}'
                f'<input class="input" type="search" aria-label="Search restaurants" placeholder="Search by name" value="{term}"></form>')

    def row(key, status, edited, *, opened=False, marked=()):
        r = RESTAURANTS[key]
        name = escape(r["name"])
        photo = key != "thai"
        thumb = '<img src="../../assets/carousels/food.jpg" alt="">' if photo else icon("image-off")
        issue = "" if photo else f'<span class="adm-issue">{i("alert-triangle")}No photo</span>'
        actions = button(i("pencil") + "Edit", path("add-restaurant", "edit"), "adm-option")
        if status != "published":
            actions += button(i("eye") + "Publish", path("restaurants"), "adm-option")
        if status == "published":
            actions += button(i("eye-off") + "Unpublish", path("restaurants"), "adm-option")
            actions += button(i("lock") + "Mark closed", path("restaurants"), "adm-option")
        actions += button(i("trash") + "Remove…", path("restaurants", "remove"), "adm-option")
        return f'''<li class="adm-row">
  <a href="{path("add-restaurant", "edit")}" class="adm-open">
    <span class="adm-thumb">{thumb}</span>
    <span class="adm-summary">
      <span><b class="adm-crop" title="{name}">{name}</b></span>
      <small class="adm-crop">{r["cuisine"]} · {r["area"]} · {DOLLARS[r["price"]]}</small>
      {tag_list(RESTAURANT_TAGS.get(key, []), 3, marked)}
      <span class="adm-compact"><span>{STATUS[status]}</span>{issue}</span>
    </span>
  </a>
  <span class="adm-col">{issue or "Photo"}</span>
  <span class="adm-col"><span class="adm-status {"adm-published" if status == "published" else ""}">{STATUS[status]}</span></span>
  <span class="adm-col">{edited}</span>
  <details class="adm-actions"{" open" if opened else ""}>
    <summary aria-label="Actions for {name}" title="Actions for {name}">{icon("more")}</summary>
    <div class="adm-menu">{actions}</div>
  </details>
</li>'''

    def listing(state):
        rows = [] if state == "empty" else ROWS
        term = "sushi" if state == "no-results" else ""
        need = ("Date Night", "18+") if state == "tags" else ()
        shown = [] if term else [r for r in rows if (state != "filters" or r[1] != "draft") and all(t in RESTAURANT_TAGS.get(r[0], []) for t in need)]
        needs = sum(k == "thai" for k, _, _ in rows)
        head = summary("Restaurants", "&nbsp;" if state in ("loading", "error", "forbidden") else f"{len(rows)} restaurants · {needs} need a photo")
        head += button("Add restaurant", path("add-restaurant"), "btn btn--accent")
        head += f'<div class="adm-event-tools">{search(term)}' + button(i("sliders") + "Filters", path("restaurants", "default" if state in ("filters", "tags") else "filters"), "pick-round") + '</div>'
        if state in ("filters", "tags"):
            carried = {}
            for k, _, _ in rows:
                for t in RESTAURANT_TAGS.get(k, []):
                    carried[t] = carried.get(t, 0) + 1
            in_use = sorted(carried.items(), key=lambda x: (-x[1], x[0]))

            def pills(label, options):
                return f'<div class="pick-group"><p class="pick-name">{label}</p><div class="pick-pills">' + "".join(
                    button(c, path("restaurants"), "pick-pill") for c in options) + '</div></div>'
            head += ('<aside class="adm-event-panel" aria-label="Filters">' + tag_filter(in_use, "restaurants", need=need) + pills("Area", ["Any area", "Centretown", "The Glebe", "Westboro", "Chinatown"])
                     + pills("Cuisine", ["Any cuisine", "Brunch", "Café", "Chinese", "Italian", "Thai"])
                     + pills("Status", ["Any status", "Published", "Draft", "Closed"]) + pills("Photo", ["Any", "Missing a photo"]) + '</aside>')
        counts = {"All": len(rows), "Published": sum(s == "published" for _, s, _ in rows), "Drafts": sum(s == "draft" for _, s, _ in rows),
                  "Closed": sum(s == "closed" for _, s, _ in rows), "Needs a photo": needs}
        quiet = state in ("loading", "error", "forbidden")
        head += '<nav class="adm-filters" aria-label="Filter">' + "".join(
            f'<a href="{path("restaurants")}"{" aria-current=" + chr(34) + "page" + chr(34) if n == "All" else ""}>{n}{"" if quiet else f"<span>{c}</span>"}</a>'
            for n, c in counts.items()) + '</nav>'
        if state == "loading":
            body = skeleton()
        elif state == "error":
            body = retry("restaurants", "restaurants")
        elif state == "forbidden":
            body = empty("You don’t have access to Restaurants", "Ask an owner to add you to Oggio Admin, then sign in again.",
                         button("Back to Events", path("events"), "btn"), "lock")
        elif state == "empty":
            body = empty("No restaurants yet", "Add the first place to eat, then publish it when it is ready.",
                         button("Add restaurant", path("add-restaurant"), "btn btn--accent"), "utensils")
        elif state == "no-results":
            body = empty("No restaurants match “sushi”", "Try another name, or clear the filters.",
                         button("Clear search and filters", path("restaurants"), "btn btn--link"), "search")
        else:
            body = ('<div class="adm-row adm-labels" aria-hidden="true"><span>Restaurant</span><span>Photo</span><span>Status</span><span>Last changed</span></div>'
                    '<ul class="adm-list">' + "".join(row(k, s, e, opened=state == "menu" and k == "pasta", marked=need) for k, s, e in shown) + "</ul>")
        if state == "remove":
            body += ('<section class="card" role="alertdialog" aria-labelledby="rm-title" aria-describedby="rm-text"><h2 id="rm-title">Remove Pasta Corner?</h2>'
                     '<p id="rm-text">Families will no longer see it, and its page stops opening. Collections that hold it drop it. This can’t be undone.</p>'
                     + button("Remove restaurant", path("restaurants"), "btn btn--danger") + button("Cancel", path("restaurants"), "btn") + '</section>')
        return shell("restaurants", head + body)

    group("restaurants", "Restaurants", "L2-387 L2-394",
          {st: listing(st) for st in ("default", "loading", "empty", "error", "forbidden", "filters", "tags", "no-results", "menu", "remove")}, route="/restaurants")

    def form(state):
        edit = state == "edit"
        filled = state != "default"

        def v(text):
            return text if filled else ""

        def field(label, value="", kind="text", bad=""):
            err = f'<span class="field__error" role="alert">{bad}</span>' if bad and state == "errors" else ""
            return f'<label>{label}<input class="input" type="{kind}" value="{v(value)}"{" aria-invalid=" + chr(34) + "true" + chr(34) if err else ""}>{err}</label>'

        def go(label, target, cls="btn"):
            return button(label, path("add-restaurant", target), cls)

        photo = '<img src="../../assets/carousels/food.jpg" alt="Families at long tables in a bright dining room" width="180">'
        if state == "published":
            return shell("restaurants", f'<section class="card">{photo}<h1>Pasta Corner is live</h1>'
                         + button("View on oggio.ca", "../restaurant/default.html") + go("Add another", "default") + go("Back to Restaurants", "default") + '</section>')
        notice = {"errors": "Finish these to publish: add the address and describe the cover photo.",
                  "error": "The upload failed. Everything you entered is kept. Choose a JPEG or PNG and try again.",
                  "duplicate": "Pasta Corner at 12 Elgin St is already listed. Open it, or carry on if this is a different place.",
                  "loading": "Processing the photo…", "saved": "Draft saved. Only admins can see it."}.get(state, "")
        photos = go("Upload photos", "loading") + button("Generate", path("generate-image", "default", "dialogs"))
        if filled:
            photos += photo + field("Alt text", "" if state == "errors" else "Families at long tables in a bright dining room") + '<p>Cover · Upload</p>' + go("Remove", "default")
        week = "".join(f'<tr><th scope="row">{d}</th><td>{h}</td></tr>' for d, h in RESTAURANTS["pasta"]["week"]) if filled else ""
        hours = ('<table class="restaurant-hours"><caption class="visually-hidden">Opening hours</caption><tbody>' + week + '</tbody></table>'
                 + go("Add hours", state) + '<p class="text-muted">Add a closed day by leaving it out, and split hours as two lines.</p>')
        chips = "".join(f'<label><input type="checkbox"{" checked" if filled and x in ("Kids’ menu", "High chairs", "Patio") else ""}> {x}</label>'
                        for x in ("Kids’ menu", "High chairs", "Patio", "Play area", "Change table", "Stroller space"))
        body = button("Restaurants", path("restaurants")) + f'<header class="adm-heading adm-pair"><h1>{"Edit restaurant" if edit else "Add restaurant"}</h1>{flag("Published") if edit else ""}</header>'
        if notice:
            body += f'<p role="status">{notice}</p>'
        body += '<div class="manual-layout"><div>'
        sections = [
            ("The basics", field("Name", "Pasta Corner") + field("Cuisine", "Italian") + field("One-line summary", "Pasta for the whole table.")
             + field("Description", "A family place with a patio and half portions for little ones.")),
            ("Photos", photos),
            ("Where", field("Address", "12 Elgin St, Ottawa", bad="Enter the address.") + field("Area", "Centretown") + field("Latitude and longitude", "45.4215, -75.6972")
             + field("Time zone", "America/Toronto")),
            ("Opening hours", hours),
            ("Price and family details", f'<label>Price range<select class="input"><option>{"$$" if filled else "Choose"}</option><option>$</option><option>$$$</option></select></label>'
             + f'<fieldset><legend>Family details</legend>{chips}</fieldset>' + field("Dietary options", "Vegetarian, gluten-free")),
            ("Contact", field("Website", "https://pastacorner.example") + field("Phone", "613-555-0100") + field("Booking link", "https://pastacorner.example/book")),
        ]
        if edit:
            sections.append(("Tags", tag_field(RESTAURANT_TAGS["pasta"])))
        for title, content in sections:
            body += f'<section class="card"><h2>{title}</h2>{content}</section>'
        preview = ("Add a name and photo to preview the listing." if not filled else
                   photo + '<p class="restaurant-status">Closed now · opens today at 11:30</p><h3>Pasta Corner</h3>Italian · $$ · Centretown')
        left = {"default": "9 things to finish", "errors": "2 things to finish", "loading": "Processing…"}.get(state, "Ready to publish")
        publish = go("Save changes" if edit else "Publish", "published" if state not in ("default", "errors") else "errors", "btn btn--accent")
        footer = f'<footer class="adm-pending"><p>{left}</p><div>' + go("Save draft", "saved") + publish + "</div></footer>"
        return shell("restaurants", body + f'</div><aside class="card" aria-label="Family preview"><h2>Preview</h2>{preview}</aside></div>', footer=footer)

    group("add-restaurant", "Add restaurant", "L2-388 L2-393", {s: form(s) for s in
          ("default", "filled", "edit", "duplicate", "errors", "loading", "error", "saved", "published")},
          route="/restaurants/new", origin="restaurants", na={"empty": "The default state is the empty form."})
