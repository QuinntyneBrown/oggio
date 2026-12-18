"""Event pages (L1-034, L2-293 to L2-304).

The page, its share sheet and its sold-out, cancelled, finished and not-found states come from the Event Page screen of the Magic
Patterns design "Landing". The Canadian cast replaces the design's examples. Derived here: the loading and failed states, the page
with nothing added, the clipboard-blocked sheet and every Oggio Admin page for details, which the design does not draw.
"""
from html import escape
from urllib.parse import quote

import score as S

SLUG = "animal-tales-storytime-rockcliffe-park-branch-3f9a1c2b4d5e6f70"
ADDRESS = f"oggio.ca/e/{SLUG}"
LISTING = "https://biblioottawalibrary.ca/en/event/animal-tales-storytime"
MAP = "https://www.google.com/maps/dir/?api=1&destination=45.4513,-75.6767"
CALENDAR = "https://oggio.ca/api/events/3f9a1c2b4d5e6f70/calendar.ics"
PHOTOS = [("crafts", "A low table set with an open picture book, paintbrushes and two small stools"),
          ("toddler", "A soft play corner with a slide, a ball pit and stacking blocks"),
          ("music", "A small stage with a guitar on a stool and a string of lights")]
STORY = {
    "title": "Animal tales storytime", "category": "Stories", "area": "Rockcliffe Park",
    "day": "Sat 13 June", "start": "11:00 AM", "when": "Sat 13 June · 11:00 AM – 11:45 AM",
    "venue": "Rockcliffe Park branch", "address": "380 Springfield Road, Ottawa",
    "ages": "Ages 3–8, with a grown-up", "price": "Free", "price_note": "No registration. Just drop in.",
    "summary": "Stories, songs and puppets about animals big and small, read aloud in the children’s corner.",
    "about": ["Each Saturday a librarian reads three or four picture books on one theme. This week it is animals: a bear who can’t sleep, "
              "a very small frog and a fox who borrows a hat. There are songs between the stories, and the puppets come out at the end.",
              "The room is small and the floor is carpeted, so bring a cushion if you like. Children sit at the front and grown-ups stay "
              "close by. Afterwards the picture-book shelves are open, and you can borrow what you heard."],
    "good": ["Drop in. No registration.", "A grown-up stays with each child.", "Stroller parking inside the front door.",
             "Step-free entrance and an accessible washroom."],
    "ways": [("car", "By car", "Free parking beside the branch on Springfield Road. It fills by 10:45 on Saturdays."),
             ("bus", "By transit", "OC Transpo route 7 stops at Springfield and Maple Lane, two minutes away on foot."),
             ("bike", "By bike", "Bike racks at the front door. Springfield Road is a quiet street.")],
    "dates": ["Sat 20 June · 11:00 AM", "Sat 27 June · 11:00 AM"],
    "organiser": "Ottawa Public Library", "host": "biblioottawalibrary.ca", "listing": LISTING,
    "score": (88, "favourite", 31), "checked": "Checked this morning", "photos": PHOTOS,
}
BARE = {"title": STORY["title"], "day": STORY["day"], "start": STORY["start"], "when": STORY["when"], "venue": STORY["venue"], "price": "Check price"}
PAID = {**STORY, "price": "From $6", "price_note": "Children $6. Grown-ups come in free.", "photos": PHOTOS[:1],
        "good": ["Book a place. 20 children each week.", *STORY["good"][1:]]}
LONG = {**STORY,
        "title": "Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team and friends from the neighbourhood",
        "category": "Arts and crafts", "area": "Overbrook and Castle Heights",
        "day": "Wed 30 September", "start": "10:30 AM", "when": "Wed 30 September · 10:30 AM · end unlisted",
        "venue": "St-Laurent branch, Ottawa Public Library, in the community room beside the arena",
        "address": "515 Côté Street, at the corner of Donald Street, beside the St-Laurent Complex, Ottawa, Ontario K1K 0Z8",
        "ages": "Ages 4–12, and younger with a grown-up", "price": "Check price",
        "price_note": "The organiser lists a fee for materials on some weeks and none on others. Their page has this week’s.",
        "dates": ["Wed 7 October · 10:30 AM", "Wed 14 October · 10:30 AM", "Wed 21 October · 10:30 AM", "Wed 28 October · 10:30 AM",
                  "Wed 4 November · 10:30 AM", "Wed 11 November · 10:30 AM"]}
# You may also like (L2-320): image, reason, title, day, place, price, ages. Best first, as the server sends them.
SIMILAR = [
    ("toddler", "Also at Rockcliffe Park branch", "Pyjama storytime", "Wed 17 Jun", "Ottawa", "Free", "2–6"),
    ("crafts", "Also at Rockcliffe Park branch", "Make a paper bear", "Sat 20 Jun", "Ottawa", "Free", "4–10"),
    ("music", "More books & stories in Ottawa", "Sunday songs and stories", "Sun 14 Jun", "Ottawa", "Free", "0–5"),
    ("museum", "More books & stories in Ottawa", "Puppet tales in the park", "Sat 20 Jun", "Ottawa", "$6", "3–9"),
    ("", "More books & stories", "Bedtime tales at the lighthouse", "Fri 19 Jun", "Aylmer", "Free", "3–8"),
    ("outdoors", "More books & stories", "Story walk around the pond", "Sun 14 Jun", "Chelsea", "Free", "4+"),
    ("swim", "Also by Ottawa Public Library", "Float and read", "Thu 18 Jun", "Nepean", "$4", "3–7"),
    ("food", "Also by Ottawa Public Library", "Cook a story", "Tue 16 Jun", "Kanata", "$5", "6–11"),
    ("toddler", "Nearby in Ottawa", "Soft play Saturday", "Sat 13 Jun", "Ottawa", "$7", "1–5"),
    ("museum", "Nearby in Ottawa", "Dinosaur dig", "Sun 14 Jun", "Ottawa", "$9", "4–12"),
    ("music", "Same weekend", "Drums for beginners", "Sun 14 Jun", "Gatineau", "Free", "5–12"),
    ("outdoors", "Families love it", "Butterfly count", "Sat 20 Jun", "Orléans", "Free", "5+"),
    ("crafts", "Families love it", "Paint your own mug", "Sun 21 Jun", "Kanata", "$12", "4+"),
    ("basketball", "You might like it", "Try basketball", "Mon 22 Jun", "Nepean", "Free", "6–10"),
    ("", "You might like it", "Family yoga on the lawn", "Tue 23 Jun", "Gatineau", "Check price", ""),
]
SIMILAR_LONG = [
    ("museum", "Also at St-Laurent branch, Ottawa Public Library, in the community room beside the arena",
     "Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team and friends", "Wed 30 Sept", "Salaberry-de-Valleyfield", "$12.50", "4–12"),
    *SIMILAR[1:8]]
INVITE = ("One good thing to do today, picked for your family.",
          "Tell us who’s coming and what you’ve got on. Each morning we pick from what’s on nearby.", "Get your picks — free")
SHARE_HELP = "Anyone with the link can see this page. They don’t need an account."
NOT_FOUND = ("We can’t find that event", "The link may be mistyped, or the organiser took the event down. Events stay here for a month after they finish.")
STATUS = {
    "sold-out": ("sold", "alert-triangle", "Sold out for this date.", "Next date with places: Sat 27 June · 11:00 AM.", "Sold out"),
    "cancelled": ("cancelled", "ban", "Cancelled by the organiser.", "No new date yet.", "No longer running"),
    "past": ("past", "clock", "This one has finished.", "It runs again Sat 20 June · 11:00 AM.", "No longer running"),
}
R_EVENT = ("L2-293 L2-294 L2-295 L2-296 L2-298 L2-299 L2-300 L2-301 L2-302 L2-304 "
           "L2-318 L2-319 L2-320 L2-321 L2-322 L2-324 L2-344 "
           "L2-078 L2-079 L2-080 L2-081 L2-082 L2-083 L2-085 L2-086 L2-089 L2-109")


def title_link(g, title):
    """A card's title as the link to its event page (L2-300)."""
    return f'<a class="event-link" href="{g["P"]("event")}">{title}</a>'


def register(g):
    screen, add, icon, note, esc = g["screen"], g["add"], g["icon"], g["note"], g["esc"]
    P, D, app, wordmark, mark = g["P"], g["D"], g["app"], g["wordmark"], g["mark"]
    status, inert, toast_region, toast = g["status"], g["inert"], g["toast_region"], g["toast"]
    NEW_TAB = '<span class="visually-hidden"> (opens in a new tab)</span>'
    OUT = 'target="_blank" rel="noopener noreferrer"'

    def visitor(main):
        """No household: the wordmark, Sign in and Get your picks, and no tab bar (L2-296)."""
        home = wordmark("lg", P("welcome")).replace("Oggio, Today", "Oggio, Welcome")
        return f'''<div class="app">
  <header class="app__top">
    <div class="app__top-inner">
      {home}
      <span class="app__top-end"><a class="btn btn--ghost btn--sm event-signin" href="{P("sign-in")}">Sign in</a><a class="btn btn--primary btn--sm" href="{P("welcome")}">Get your picks</a></span>
    </div>
  </header>
  <main id="main" class="app__main">
{main}
  </main>
</div>'''

    def shell(main, member):
        return app("today", main, signed_in=True) if member else visitor(main)

    def gallery(e, muted=False, illustration=False):
        photos = e.get("photos")
        if not photos:
            return ""
        key, alt = photos[0]
        thumbs = ""
        if len(photos) > 1:
            items = "".join(
                f'<li><button class="photo-gallery__thumb" type="button" aria-pressed="{"true" if n == 0 else "false"}" aria-label="Photo {n + 1}: {esc(a)}">'
                f'<img src="../../assets/carousels/{k}.jpg" alt="" loading="lazy"></button></li>' for n, (k, a) in enumerate(photos))
            thumbs = f'<ul class="photo-gallery__thumbs" aria-label="Photos">{items}</ul>'
        # Text on a solid chip, read once after the photo's alt text (L2-367).
        label = ('<span class="illustration-label photo-gallery__label"><span class="visually-hidden">, </span>Illustration</span>'
                 if illustration else "")
        return (f'<div class="photo-gallery{" photo-gallery--muted" if muted else ""}"><div class="photo-gallery__frame">'
                f'<img class="photo-gallery__main" src="../../assets/carousels/{key}.jpg" alt="{esc(alt)}">{label}</div>{thumbs}</div>')

    def fact(ic, term, value, more=""):
        second = f'<span class="fact-list__note">{esc(more)}</span>' if more else ""
        return f'<div class="fact-list__row"><dt>{icon(ic)}<span class="visually-hidden">{term}</span></dt><dd>{esc(value)}{second}</dd></div>'

    def facts(e):
        rows = fact("clock", "When", e["when"]) + fact("map-pin", "Where", e["venue"], e.get("address", ""))
        if e.get("ages"):
            rows += fact("users", "Ages", e["ages"])
        return f'<dl class="fact-list">{rows}{fact("ticket", "Price", e["price"], e.get("price_note", ""))}</dl>'

    def trust(e):
        if not e.get("score") and not e.get("checked"):
            return ""
        value, tier, _ = e.get("score") or (None, None, None)
        badge = S.badge(value, tier, word=True) if value else ""
        checked = f'<span class="verified">{icon("badge-check")}{e["checked"]}</span>' if e.get("checked") else ""
        return f'<p class="event-trust">{badge}{checked}</p>'

    def main_action(e, state):
        """The way to the organiser, or the words that replace it (L2-295, L2-298). Empty when there is no listing."""
        if state in STATUS:
            return f'<span class="event-off">{STATUS[state][4]}</span>'
        if not e.get("listing"):
            return ""
        label = "See it on the organiser’s site" if e["price"] in ("Free", "Check price") else "Book on the organiser’s site"
        return (f'<a class="btn btn--accent btn--lg btn--block" href="{e["listing"]}" {OUT}>{label}{icon("arrow-up-right")}{NEW_TAB}</a>')

    def actions(e, state, sheet):
        go = main_action(e, state)
        share = f'<button class="btn event-actions__share" type="button" data-mock-href="{sheet}">{icon("share")}Share</button>'
        calendar = (f'<button class="btn" type="button" disabled>{icon("calendar-plus")}<span class="only-phone">Add to calendar</span><span class="only-md">Calendar</span></button>'
                    if state == "past" else
                    f'<a class="btn" href="{CALENDAR}" download>{icon("calendar-plus")}<span class="only-phone">Add to calendar</span><span class="only-md">Calendar</span></a>')
        directions = f'<a class="btn" href="{MAP}" {OUT}>{icon("map-pin")}Directions{NEW_TAB}</a>'
        solo = "" if go else " event-actions--solo"
        return f'''<div class="event-actions{solo}">
              {f'<div class="event-actions__main">{go}</div>' if go else ""}
              <div class="event-actions__row">{share}{calendar}{directions}</div>
            </div>'''

    def bar(e, state, sheet):
        """Below MD: Share and the main action stay in reach (L2-295). Without a main action there is no bar."""
        go = main_action(e, state)
        if not go:
            return ""
        return (f'<div class="action-bar"><button class="action-bar__share" type="button" aria-label="Share this event" data-mock-href="{sheet}">{icon("share")}</button>'
                f'{go}</div>')

    def section(sid, title, body, extra=""):
        head = f'<div class="event-section__head"><h2 id="{sid}">{title}</h2>{extra}</div>' if extra else f'<h2 id="{sid}">{title}</h2>'
        return f'<section class="event-section" aria-labelledby="{sid}">{head}{body}</section>'

    def detail(e, member):
        out = ""
        if e.get("about"):
            out += section("about", "About", "".join(f"<p>{esc(p)}</p>" for p in e["about"]))
        if e.get("good"):
            out += section("good", "Good to know", '<ul class="event-good">' + "".join(f'<li>{icon("check")}<span>{esc(x)}</span></li>' for x in e["good"]) + "</ul>")
        if e.get("ways"):
            rows = "".join(
                f'<li>{icon(ic)}<span><span class="visually-hidden">{label}: </span>'
                + ('<b>6 min</b> ' if member and ic == "car" else "") + f'{esc(text)}</span></li>' for ic, label, text in e["ways"])
            out += section("ways", "Getting there", f'<ul class="event-ways">{rows}</ul>',
                           f'<a class="event-section__link" href="{MAP}" {OUT}>Open in Maps{icon("arrow-up-right")}{NEW_TAB}</a>')
        if e.get("dates"):
            out += section("dates", "Other dates", '<ul class="event-dates">' + "".join(f'<li><a href="{P("event")}">{d}</a></li>' for d in e["dates"]) + "</ul>")
        return out

    def invite():
        line, text, go = INVITE
        return f'''<section class="event-panel event-panel--invite" aria-labelledby="invite">
              {wordmark()}
              <h2 id="invite">{line}</h2>
              <p>{text}</p>
              <a class="btn btn--accent" href="{P("welcome")}">{go}</a>
            </section>'''

    def fit():
        return f'''<section class="event-panel event-panel--fit" aria-labelledby="fit">
              <h2 id="fit">{mark()}Why it fits your family</h2>
              <p class="why"><span>Ada loves animals, a 6-minute drive away. It starts after Ada’s Ballet.</span></p>
              <p class="meta"><span>{icon("car")}6 min drive from home</span></p>
            </section>'''

    def panels(e, member, fits=True):
        out = (fit() if fits else "") if member else invite()
        if e.get("score"):
            value, tier, sources = e["score"]
            out += f'''<section class="event-panel" aria-labelledby="score">
              <h2 id="score">The Oggio score</h2>
              <p class="event-panel__score">{S.badge(value, tier)}<span>{S.TIERS[tier][0]}</span></p>
              <p>From {sources} reviews and listings: what families say, how well it’s made for children, value, and whether it runs as listed.</p>
            </section>'''
        if e.get("organiser"):
            host = (f'<a class="event-section__link" href="{e["listing"]}" {OUT}>{e["host"]}{icon("arrow-up-right")}{NEW_TAB}</a>' if e.get("listing") else "")
            out += f'''<section class="event-panel" aria-labelledby="organiser">
              <h2 id="organiser">Organiser</h2>
              <p class="event-panel__name">{esc(e["organiser"])}</p>{host}
            </section>'''
        return out

    def similar(events, member=False, state=""):
        """You may also like (L2-320, L2-321)."""
        head = '<h2 class="carousel__title" id="also-like">You may also like</h2>'
        if state == "error":
            return (f'<section class="carousel carousel--similar" aria-labelledby="also-like"><div class="carousel__head"><div>{head}</div></div>'
                    f'<div class="carousel__failed" role="alert"><p>We couldn’t load suggestions just now.</p>'
                    f'<button class="btn btn--sm" type="button" data-mock-href="{P("event", "also-like-loading")}">{icon("refresh")}Try again</button></div></section>')
        if state == "loading":
            blank = ('<li><span class="skeleton skeleton--card"></span><span class="skeleton skeleton--text" style="width: 33%;"></span>'
                     '<span class="skeleton skeleton--text" style="width: 83%;"></span><span class="skeleton skeleton--text" style="width: 50%;"></span></li>') * 5
            return (f'<section class="carousel carousel--similar" aria-labelledby="also-like" aria-busy="true"><div class="carousel__head"><div>{head}</div></div>'
                    f'<ul class="carousel__track" aria-hidden="true">{blank}</ul></section>')
        cards = "".join(
            f'<li><a class="similar-card" href="{P("event")}"><span class="similar-card__art">'
            + (f'<img src="../../assets/carousels/{k}.jpg" alt="" loading="lazy">' if k else g["art"]("", ""))
            + f'</span><span class="similar-card__reason">{esc(why)}</span><span class="similar-card__title">{esc(title)}</span>'
            f'<span class="similar-card__meta">{day} · {esc(place)}</span><span class="similar-card__meta">{price}{f" · ages {ages}" if ages else ""}</span></a>'
            + (f'<button class="similar-card__hide" type="button" aria-label="Not interested: {esc(title)}" title="Not interested" data-mock-href="{D("not-interested")}">'
               f'{icon("more-horizontal")}</button>' if member else "") + "</li>"
            for k, why, title, day, place, price, ages in events)
        nav = (f'<div class="carousel__tools"><span class="carousel__nav"><button class="carousel__btn" type="button" data-carousel-scroll="back" aria-label="Scroll back" disabled>{icon("chevron-left")}</button>'
               f'<button class="carousel__btn" type="button" data-carousel-scroll="forward" aria-label="Scroll on">{icon("chevron-right")}</button></span></div>' if len(events) > 4 else "")
        picked = ", picked for your family" if member else ""
        return (f'<section class="carousel carousel--similar" aria-labelledby="also-like"><div class="carousel__head"><div>{head}'
                f'<p class="carousel__note">{len(events)} events like this one{picked}</p></div>{nav}</div><ul class="carousel__track">{cards}</ul></section>')

    def foot(e):
        source = ""
        if e.get("organiser"):
            source = f'<p>Details from {esc(e["organiser"])}.{" Check their site before you go." if e.get("listing") else ""}</p>'
        return f'<footer class="event-foot"><p class="event-foot__address">{ADDRESS}</p>{source}</footer>'

    BACK = f'<a class="back-link" href="{P("today")}">{icon("arrow-left")}Back</a>'

    def page(e=STORY, *, member=False, state="", shared=False, also=SIMILAR, also_state="", fits=True, illustration=False):
        sheet = D("event-share", "member" if member else "default")
        hide = (f'<div class="event-own"><button class="btn btn--ghost btn--sm" type="button" data-mock-href="{D("not-interested")}">{icon("eye-off")}Not interested'
                f'<span class="visually-hidden">: {esc(e["title"])}</span></button></div>')
        banner = ""
        if shared:
            banner += '<p class="event-shared"><span class="avatar avatar--sm" aria-hidden="true">M</span><span><b>Maya</b> shared this with you</span></p>'
        if state in STATUS:
            tone, ic, first, second, _ = STATUS[state]
            banner += f'<p class="status-banner status-banner--{tone}" role="status">{icon(ic)}<span><strong>{first}</strong> {second}</span></p>'
        kicker = " · ".join(x for x in (e.get("category"), e.get("area")) if x)
        photo = gallery(e, muted=state in ("past", "cancelled"), illustration=illustration)
        body = detail(e, member)
        side = panels(e, member, fits)
        split = ""
        if body or side:
            both = bool(body and side)
            split = (f'<div class="event-detail{"" if both else " event-detail--solo"}">'
                     + (f'<div class="event-detail__main">{body}</div>' if body else "")
                     + (f'<aside class="event-detail__side" aria-label="About this page">{side}</aside>' if side else "") + "</div>")
        fixed = bar(e, state, sheet)
        return shell(f'''      <div class="event-page{" event-page--bar" if fixed else ""}">
        {BACK if member else ""}{banner}
        <div class="event-hero{"" if photo else " event-hero--no-photo"}">
          {photo}
          <div class="event-hero__facts">
            <div class="event-head">
            {f'<p class="event-kicker">{esc(kicker)}</p>' if kicker else ""}
            <h1 class="event-title{" event-title--off" if state == "cancelled" else ""}" tabindex="-1">{esc(e["title"])}</h1>
            {f'<p class="event-summary">{esc(e["summary"])}</p>' if e.get("summary") else ""}
            </div>
            {facts(e)}
            {trust(e)}
            {actions(e, state, sheet)}
            {hide if member else ""}
          </div>
        </div>
        {split}
        {similar(also, member, also_state) if also else ""}
        {foot(e)}
      </div>
      {fixed}''', member)

    states = ["default", "bare", "one-photo", "edge", "loading", "error", "phone", "shared", "member", "sold-out", "cancelled", "past", "not-found",
              "also-like-few", "also-like-long", "also-like-loading", "also-like-error", "also-like-none", "illustration"]
    screen("event", "page", "Event", states, route="/e/:slug", opens_from="today", reqs=R_EVENT + " L2-367",
           na={"empty": "An event always has a title, a time, a venue and a price. With nothing else to show, the page is the `bare` state."})
    add("event", "default", "A visitor with no household: photos, the facts, the score, every detail and the invitation to get picks.", page())
    add("event", "illustration", "The first photo was generated, so it carries “Illustration” at its top left. The second photo was uploaded and has none.",
        page(illustration=True),
        note("The label is text on a solid chip, not part of the picture. A screen reader reads it once, after the alt text (L2-367).",
             "top: 5rem; right: 1rem;"))
    add("event", "bare", "Nothing added, no photo, no score and no listing: the title, When, Where, Price, Share, Calendar and Directions. Nothing looks missing.",
        page(BARE, also=None),
        note("With no listing there is no main action, so there is no bottom bar on a phone and Share stays in the row (L2-295).", "top: 5rem; right: 1rem;"))
    add("event", "one-photo", "One photo, so no thumbnails. The event has a price, so the main action reads “Book on the organiser’s site”.", page(PAID))
    add("event", "edge", "A long title, venue and address wrap. Six other dates is the most the page lists.", page(LONG))
    skeleton = shell(f'''      <div class="event-page" aria-busy="true">
        <div class="event-hero" aria-hidden="true">
          <div class="photo-gallery"><span class="skeleton skeleton--art"></span></div>
          <div class="event-hero__facts">
            <span class="skeleton skeleton--text" style="width: 40%;"></span>
            <span class="skeleton skeleton--title" style="width: 85%; height: 2.5rem;"></span>
            <span class="skeleton skeleton--text"></span><span class="skeleton skeleton--text" style="width: 70%;"></span>
            <span class="skeleton skeleton--row"></span><span class="skeleton skeleton--row"></span><span class="skeleton skeleton--row"></span>
          </div>
        </div>
        <h1 class="visually-hidden" tabindex="-1">Event</h1>
        {status("Opening…")}
      </div>''', False)
    add("event", "loading", "Skeletons hold the layout while the facts load, and “Opening…” is announced.", skeleton)
    add("event", "error", "The facts failed to load: the message and Try again.", shell(f'''      <div class="event-page">
        <div class="page-error" role="alert">
          <span class="page-error__icon">{icon("alert-circle", "icon icon--lg")}</span>
          <h1 class="page-error__title" tabindex="-1">We couldn’t open this event.</h1>
          <div class="cluster"><button class="btn btn--primary" type="button" data-mock-href="{P("event", "loading")}">{icon("refresh")}Try again</button></div>
        </div>
      </div>''', False))
    add("event", "phone", "Below MD: Share and the main action sit in a bar fixed to the bottom. Add to calendar and Directions sit under the facts.", page(),
        note("View this below 768px. From MD it is the default page: the main action sits under the facts and there is no bar (L2-295).", "top: 5rem; right: 1rem;"))
    add("event", "shared", "Opened from a share email that names its sender.", page(shared=True),
        note("The name comes from Oggio’s record of the share, never from the address (L2-296).", "top: 9rem; right: 1rem;"))
    add("event", "member", "A household: the family shell, Back, why it fits and the travel time by car. No invitation.", page(member=True))
    add("event", "sold-out", "Sold out for this date, with the next date that has places.", page(state="sold-out"))
    add("event", "cancelled", "Cancelled by the organiser: the title is struck through and the photo is muted.", page({**STORY, "dates": []}, state="cancelled"))
    add("event", "past", "Finished within the last 30 days: the photo is muted and Add to calendar is off.", page(state="past"),
        note("Seen on Sunday 14 June. The page stays for 30 days after the event ends (L2-298).", "top: 5rem; right: 1rem;"))
    add("event", "not-found", "An unknown address, or an event that finished more than a month ago. The document answers 404.", visitor(f'''      <div class="event-page">
        <div class="empty event-missing">
          {mark("mark--muted")}
          <h1 class="page-title" tabindex="-1">{NOT_FOUND[0]}</h1>
          <p class="text-muted">{NOT_FOUND[1]}</p>
          <a class="btn btn--primary" href="{P("explore")}">See what’s on near you</a>
        </div>
      </div>'''), note("A household sees its own shell and “Back to today” in place of the button (L2-298).", "top: 5rem; right: 1rem;"))

    # ---- You may also like (L2-320, L2-321). The loaded row is on every other state of the page. ----------------------
    add("event", "also-like-few", "Three events like this one, the fewest the row shows. Every card fits, so there are no scroll buttons.", page(also=SIMILAR[:3]))
    add("event", "also-like-long", "A long venue, title and place are cut off inside the card. The next card stays level.", page(LONG, also=SIMILAR_LONG))
    add("event", "also-like-loading", "The event is ready and its suggestions are not: the heading and five placeholder cards. The section is marked busy.",
        page(also_state="loading"))
    add("event", "also-like-error", "The suggestions failed to load: the message and Try again. Nothing else on the page changes.", page(also_state="error"))
    add("event", "also-like-none", "Fewer than three events are like this one, so the whole section is left out, heading included.", page(also=None),
        note("The page ends with its details and the footer (L2-321).", "top: 5rem; right: 1rem;"))

    # ---- Share sheet (L2-297) ----------------------------------------------------------------------------------------
    def share_sheet(state="default", member=False):
        e = STORY
        back = P("event", "member" if member else "default")
        copied, blocked = state == "copied", state == "blocked"
        text = f'{e["title"]} · {e["day"]}, {e["start"]}'
        body = quote(f"{text}\nhttps://{ADDRESS}")
        mail = (f'<a class="share-sheet__way" href="{P("share")}">{icon("mail")}Email</a>' if member else
                f'<a class="share-sheet__way" href="mailto:?subject={quote(e["title"])}&amp;body={body}">{icon("mail")}Email</a>')
        copy = (f'<button class="btn btn--sm share-sheet__copy share-sheet__copy--done" type="button">{icon("check")}Copied</button>' if copied else
                f'<button class="btn btn--primary btn--sm share-sheet__copy" type="button" data-mock-href="{D("event-share", "copied")}">Copy</button>')
        help_ = f'<p class="field__help" id="link-help">{SHARE_HELP}</p>'
        if blocked:
            help_ = f'<p class="field__error" id="link-blocked" role="alert">{icon("alert-circle")}Press Ctrl+C or ⌘C to copy</p>' + help_
        described = "link-blocked link-help" if blocked else "link-help"
        sheet = f'''{inert(page(member=member))}
<div class="backdrop"></div>
<div class="dialog" role="dialog" aria-modal="true" aria-labelledby="dlg-title" data-dismiss-on-escape data-dismiss-href="{back}">
  <div class="dialog__panel share-sheet">
    <div class="dialog__header">
      <h2 class="dialog__title" id="dlg-title">Share this event</h2>
      <button class="btn btn--ghost btn--icon" type="button" aria-label="Close" data-mock-href="{back}">{icon("x")}</button>
    </div>
    <div class="dialog__body">
      <div class="share-sheet__preview">
        <img src="../../assets/carousels/{PHOTOS[0][0]}.jpg" alt="">
        <p class="share-sheet__site">oggio.ca</p>
        <p class="share-sheet__title">{esc(e["title"])}</p>
        <p class="share-sheet__line">{e["day"]} · {e["venue"]} · {e["price"]}</p>
      </div>
      <div class="field">
        <label class="field__label" for="event-link">Link</label>
        <div class="share-sheet__link"><input class="input" id="event-link" type="text" readonly value="{ADDRESS}" aria-describedby="{described}"{" autofocus" if blocked else ""}>{copy}</div>
        {help_}
      </div>
      <ul class="share-sheet__ways">
        <li><a class="share-sheet__way" href="https://wa.me/?text={body}" {OUT}>{icon("message-circle")}WhatsApp{NEW_TAB}</a></li>
        <li>{mail}</li>
        <li><button class="share-sheet__way" type="button">{icon("more-horizontal")}More</button></li>
      </ul>
    </div>
  </div>
</div>'''
        return sheet + (toast_region(toast("success", "Link copied")) if copied else "")

    NO_FORM = "The sheet sends nothing and has no field to fill in: the link is read-only."
    screen("event-share", "dialog", "Share this event", ["default", "copied", "blocked", "member"], opens_from="event",
           reqs="L2-297 L2-080 L2-081 L2-087 L2-088 L2-089", na={"busy": NO_FORM, "invalid": NO_FORM})
    add("event-share", "default", "The link as it will look when it arrives, the link itself with Copy, and three other ways to send it.", share_sheet(),
        note("A bottom sheet below MD, centred from MD. “More” shows only where the device has its own share menu (L2-297).", "top: 1rem; right: 1rem;"))
    add("event-share", "copied", "Copy worked: the button reads “Copied” and a toast is announced once.", share_sheet("copied"),
        note("The sheet closes as the toast appears. This shows the moment between (L2-297).", "top: 1rem; right: 1rem;"))
    add("event-share", "blocked", "The browser refused the clipboard: the link is selected and the keys to copy it show under it.", share_sheet("blocked"))
    add("event-share", "member", "A signed-in household: Email opens the Share page for this event.", share_sheet(member=True))


# ======================================================================================================================
# Oggio Admin: an event's details (L2-303). Derived: the design does not draw this page.
# ======================================================================================================================
SEASHORE = {
    "summary": ("Wade into the rock pools at Hove Lagoon with a Sea Life Trust guide and find crabs, anemones and blennies.", 200),
    "about": ("A guide from the Sea Life Trust meets families by the lagoon café and walks everyone down to the pools at low tide. "
              "Children get a net, a bucket and a chart of what lives there.\n"
              "Everything goes back where it was found. The session ends with ten minutes of drawing what you saw.", 600),
    "good": ("Wear wellies or old trainers.\nNets and buckets are provided.\nChildren bring a grown-up.\nToilets and a café by the lagoon.", 80),
    "ages": ("Ages 4–11, with a grown-up", 40),
    "price-note": ("Free, but book a place. 20 children each session.", 120),
    "address": ("Kingsway, Hove BN3 4LX", 120),
    "organiser": ("Sussex Wildlife Trust", 80),
    "car": ("Pay-and-display on Kingsway, three minutes away on foot.", 120),
    "transit": ("Buses 1, 6 and 49 stop at Hove Lagoon.", 120),
    "bike": ("Racks by the café. The seafront cycle lane passes the gate.", 120),
    "walk": ("", 120),
}
LABELS = {"summary": "Summary", "about": "About", "good": "Good to know", "ages": "Ages", "price-note": "Price note", "address": "Address",
          "organiser": "Organiser", "car": "By car", "transit": "By transit", "bike": "By bike", "walk": "On foot"}
HINTS = {
    "summary": "Shows under the title on the event page, and as the description when the link is shared.",
    "about": "Shows under “About”. Up to 4 paragraphs, one on each line. The count is for the longest.",
    "good": "Shows as a list under “Good to know”. Up to 8 lines. The count is for the longest.",
    "ages": "Shows with When and Where, in place of the age range from the listing.",
    "price-note": "Shows under the price.",
    "address": "Shows under the venue.",
    "organiser": "Shows in the “Organiser” panel and at the foot of the page.",
    "car": "Shows under “Getting there”.", "transit": "Shows under “Getting there”.", "bike": "Shows under “Getting there”.",
    "walk": "Shows under “Getting there”.",
}
TOO_LONG = (SEASHORE["summary"][0] + " Bring a towel and a change of clothes, because somebody always falls in, and stay for an ice cream at the café afterwards.")
WITH_LINK = "Buses 1, 6 and 49 stop at Hove Lagoon. Times at www.buses.co.uk"


def register_admin(k):
    path, modal, button, i, LIVE = k.path, k.modal, k.button, k.i, k.LIVE
    PUBLIC = "../../pages/event/default.html"
    view = (f'<a class="adm-public" href="{PUBLIC}" target="_blank" rel="noopener noreferrer">View event page{i("arrow-up-right")}'
            '<span class="sr-only"> (opens in a new tab)</span></a>')

    def field(fid, value, *, rows=0, error="", lock=False):
        limit = SEASHORE[fid][1]
        left = limit - max((len(line) for line in value.split("\n")), default=0)
        count = f"{left} characters left" if left >= 0 else f"{-left} characters over"
        ids = f"{fid}-error {fid}-hint" if error else f"{fid}-hint"
        attrs = f' aria-describedby="{ids}"' + (' aria-invalid="true"' if error else "") + (" readonly" if lock else "")
        control = (f'<textarea class="textarea" id="{fid}" rows="{rows}"{attrs}>{escape(value)}</textarea>' if rows else
                   f'<input class="input" id="{fid}" type="text" value="{escape(value)}"{attrs}>')
        problem = f'<small id="{fid}-error" class="adm-issue">{error}</small>' if error else ""
        return (f'<div class="field"><label class="section-label" for="{fid}">{LABELS[fid]}</label>{control}{problem}'
                f'<small id="{fid}-hint" class="text-caption">{HINTS[fid]}</small><span class="field__counter">{count}</span></div>')

    def details(state="default"):
        head = k.event_head(LIVE, "details", True, view)
        if state == "loading":
            return k.shell("events", head + '<p class="sr-only" role="status">Loading…</p><div class="adm-editor" aria-hidden="true"><div class="adm-form">'
                           + '<div class="skeleton skeleton--row"></div>' * 6 + "</div></div>")
        empty, bad, busy = state == "empty", state == "invalid", state == "saving"
        values = {key: "" if empty else text for key, (text, _) in SEASHORE.items()}
        errors = {}
        if bad:
            values["summary"], values["transit"] = TOO_LONG, WITH_LINK
            errors = {"summary": f"Summary is {len(TOO_LONG) - 200} characters too long.", "transit": "By transit can’t hold a web address."}
        if state in ("unsaved", "error", "stale", "saving"):
            values["walk"] = "Ten minutes along the promenade from Hove station."
        top = ""
        if bad:
            top = k.alert('<b>Check 2 things.</b> <a href="#summary">Summary is too long</a> · <a href="#transit">By transit can’t hold a web address</a>')
        elif state == "error":
            top = k.alert("<b>Couldn’t save the details. Please try again.</b> What you typed is still here.")
        elif state == "stale":
            top = (f'<p class="adm-alert" role="alert">{i("alert-circle")}<span><b>Someone else changed these details.</b> '
                   f'Reload to see theirs. Nothing typed here is kept.</span>{button("Reload", path("event-details"), "adm-text")}</p>')

        def f(fid, rows=0):
            return field(fid, values[fid], rows=rows, error=errors.get(fid, ""), lock=busy)
        ways = "".join(f(fid) for fid in ("car", "transit", "bike", "walk"))
        options = "".join(f"<option{' selected' if n == 0 else ''}>{o}</option>" for n, o in enumerate(("Running as listed", "Sold out", "Cancelled")))
        form = top + f("summary", 3) + f("about", 7) + f("good", 5)
        form += f'<div class="adm-fields2">{f("ages")}{f("price-note")}</div><div class="adm-fields2">{f("address")}{f("organiser")}</div>'
        form += f'<fieldset class="adm-fieldset"><legend>Getting there</legend>{ways}</fieldset>'
        form += (f'<div class="field"><label class="section-label" for="status">Status</label><select class="select" id="status" aria-describedby="status-hint"{" disabled" if busy else ""}>{options}</select>'
                 '<small id="status-hint" class="text-caption">Sold out and Cancelled show a banner at the top of the event page and replace its main button.</small></div>')
        last = "Nothing added yet" if empty else "Last changed by Priya Shah, just now" if state == "saved" else "Last changed by Tom Okafor, 12 June"
        if state in ("unsaved", "error", "stale", "invalid"):
            last = f'<b class="adm-unsaved">Unsaved changes</b> · {last}'
        target = {"default": path("event-details", "saving"), "empty": path("event-details", "saving"), "unsaved": path("event-details", "saving"),
                  "invalid": path("event-details", "invalid"), "error": path("event-details", "saving"), "stale": path("event-details", "stale"),
                  "saved": path("event-details", "saving")}.get(state, "")
        save = (button("Save", "", "btn btn--primary", ' aria-busy="true"') if busy else button("Save", target, "btn btn--primary"))
        form = (f'<form class="adm-form" novalidate{" aria-busy=true" if busy else ""}>{form}'
                f'<div class="adm-formactions"><span class="text-caption">{last}</span>{save}</div></form>')
        from tags import EVENT_TAGS, tag_field
        side = ('<aside class="adm-side"><section aria-label="Tags">' + tag_field([] if empty else EVENT_TAGS["seashore"]) + '</section><section aria-labelledby="details-note"><h2 id="details-note">On the event page</h2>'
                '<p class="text-muted">Every field is optional. Families see only what you fill in: an empty field leaves no heading and no gap. '
                'Changes reach the event page within a minute.</p>'
                '<p class="text-muted">Keep to plain text. Web addresses are refused, because the page already links to the organiser.</p></section></aside>')
        page = k.shell("events", head + f'<div class="adm-editor">{form}{side}</div>')
        return page + (k.toast_region(k.toast("success", "Details saved")) if state == "saved" else "")

    k.group("event-details", "Event details", "L2-114 L2-303 L2-304 L2-393",
            {st: details(st) for st in ("default", "loading", "empty", "invalid", "saving", "saved", "error", "stale")}, route="/events/:id/details")
    back = path("event-details")
    leave = k.confirm("Leave without saving?", "<p>Your changes to the details of Seashore safari with the Sea Life Trust are not saved yet. If you leave, they are lost.</p>",
                      details("unsaved"), back, "Leave without saving", path("events"), "default", destructive=True, cancel="Keep editing")
    k.group("details-leave", "Leave event details", "L2-114 L2-303", {"default": leave}, origin="event-details", kind="dialog",
            na={"busy": "Leaving sends nothing, so there is nothing to wait for.", "invalid": "This confirmation has no editable fields."})
