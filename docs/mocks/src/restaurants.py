"""Restaurants: the public Restaurants page and a restaurant's own page (L1-039, L2-385, L2-386).

They follow the Magic Patterns project "Oggio": its Restaurants, Restaurant Page and Restaurant Card frames
(https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=ihBUSBVRbZArtTzBZ2VUdv). Ottawa places with Canadian prices
and no star rating replace the design's examples (see docs/design-parity.md). Derived here: the loading, empty, no-results,
error, closed-now, unavailable and member states. The pictures are the mocks' stock photos until restaurants have their own.
"""
from html import escape

# key: name, cuisine, area, price, address, summary, opens today (Sat 13 Jun, 8:40 in Ottawa), week, family details
RESTAURANTS = {
    "pancake": dict(name="Maple Pancake House", cuisine="Brunch", area="The Glebe", price=1, open=True, until="15:00", next="",
                    summary="Pancake stacks every way, a colouring wall by the window and a kids’ menu to $8.",
                    address="842 Bank St, Ottawa", phone="613-555-0142", site="maplepancakehouse.example", book="",
                    family=["Kids’ menu", "High chairs", "Change table"], diet=["Vegetarian", "Gluten-free"],
                    week=[("Mon–Fri", "7:30 – 15:00"), ("Sat–Sun", "7:30 – 16:00")]),
    "pasta": dict(name="Pasta Corner", cuisine="Italian", area="Centretown", price=2, open=False, until="", next="Opens today at 11:30",
                  summary="Pasta for the whole table, a patio in summer and half portions for little ones.",
                  address="12 Elgin St, Ottawa", phone="613-555-0100", site="pastacorner.example", book="pastacorner.example/book",
                  family=["Kids’ menu", "High chairs", "Patio", "Play area"], diet=["Vegetarian", "Gluten-free", "Nut-free"],
                  week=[("Mon–Thu", "11:30 – 21:00"), ("Fri–Sat", "11:30 – 22:00"), ("Sun", "12:00 – 20:00")]),
    "thai": dict(name="Bangkok Table", cuisine="Thai", area="Westboro", price=2, open=False, until="", next="Opens today at 11:30",
                 summary="Mild curries for children, noodles for sharing and fast, friendly service.",
                 address="391 Richmond Rd, Ottawa", phone="613-555-0177", site="bangkoktable.example", book="",
                 family=["Kids’ menu", "High chairs"], diet=["Vegetarian", "Vegan", "Halal"],
                 week=[("Mon–Sun", "11:30 – 21:30")]),
    "dumpling": dict(name="Little Dumpling", cuisine="Chinese", area="Chinatown", price=1, open=True, until="21:00", next="",
                     summary="Hand-folded dumplings, a lazy Susan on every big table and tea for the grown-ups.",
                     address="650 Somerset St W, Ottawa", phone="613-555-0119", site="", book="",
                     family=["High chairs", "Big tables"], diet=["Vegetarian"],
                     week=[("Mon–Sun", "11:00 – 21:00")]),
    "canal": dict(name="The Canal Patio", cuisine="Café", area="Old Ottawa South", price=2, open=False, until="", next="Closed today",
                  summary="Lunches by the water, a kids’ colouring pack and a view of the boats.",
                  address="1 Echo Dr, Ottawa", phone="613-555-0155", site="canalpatio.example", book="",
                  family=["Kids’ menu", "Patio", "Stroller space"], diet=["Vegetarian"],
                  week=[("Tue–Sun", "10:00 – 17:00"), ("Mon", "Closed")]),
}
ORDER = ("pancake", "dumpling", "pasta", "thai", "canal")
CUISINES = ["Any cuisine", "Brunch", "Café", "Chinese", "Italian", "Thai"]
DOLLARS = {1: "$", 2: "$$", 3: "$$$"}
DETAILS = ["Kids’ menu", "High chairs", "Patio", "Play area"]
INTRO = "Every place to eat we’ve checked for families, with hours you can trust and what they offer for children."


def register(g):
    screen, add, icon, note, P, wordmark = g["screen"], g["add"], g["icon"], g["note"], g["P"], g["wordmark"]
    g["ICONS"].update({
        "phone": '<path d="M22 16.9v3a2 2 0 0 1-2.2 2 19.8 19.8 0 0 1-8.6-3.1 19.5 19.5 0 0 1-6-6A19.8 19.8 0 0 1 2.1 4.2 2 2 0 0 1 4.1 2h3a2 2 0 0 1 2 1.7c.1 1 .4 1.9.7 2.8a2 2 0 0 1-.5 2.1L8.1 9.9a16 16 0 0 0 6 6l1.3-1.3a2 2 0 0 1 2.1-.4c.9.3 1.8.6 2.8.7a2 2 0 0 1 1.7 2z"/>',
        "navigation": '<path d="m3 11 19-9-9 19-2-8z"/>',
    })
    shared = "L2-078 L2-080 L2-085 L2-086 L2-087 L2-088 L2-089"

    def top(member):
        if member:
            return f'''<header class="collection-top">
  <div class="collection-top__inner"><a class="back-link" href="{P("today")}">{icon("arrow-left")}Today</a>{wordmark("lg")}</div>
</header>'''
        brand = wordmark("lg", P("welcome")).replace('aria-label="Oggio, Today"', 'aria-label="Oggio"')
        return f'''<header class="collection-top">
  <div class="collection-top__inner">{brand}<a class="btn btn--sm btn--primary" href="{P("welcome")}">Get your picks</a></div>
</header>'''

    def status(r):
        if r["open"]:
            return f'<span class="restaurant-status restaurant-status--open">Open now · until {r["until"]}</span>'
        return f'<span class="restaurant-status">Closed now · {r["next"].lower() if r["next"] != "Closed today" else "closed today"}</span>'

    def card(key, *, illustration=False):
        r = RESTAURANTS[key]
        label = '<span class="illustration-label">Illustration</span>' if illustration else ""
        return f'''<a class="restaurant-card" href="{P("restaurant")}">
  <span class="restaurant-card__art"><img src="../../assets/carousels/food.jpg" alt="" loading="lazy">{label}</span>
  {status(r)}
  <span class="restaurant-card__title">{escape(r["name"])}</span>
  <span class="restaurant-card__meta">{r["cuisine"]} · {DOLLARS[r["price"]]} · {r["area"]}</span>
  <span class="restaurant-card__text">{escape(r["summary"])}</span></a>'''

    def filters(*, cuisine="Any cuisine", chosen=(), open_now=False, price="Any price"):
        opts = "".join(f'<option{" selected" if c == cuisine else ""}>{c}</option>' for c in CUISINES)
        prices = "".join(f'<option{" selected" if p == price else ""}>{p}</option>' for p in ("Any price", "$", "$$", "$$$"))
        chips = "".join(f'<button class="chip" type="button" aria-pressed="{"true" if d in chosen else "false"}">{d}</button>' for d in DETAILS)
        return f'''<form class="restaurant-filters" role="search" aria-label="Filter restaurants" novalidate>
  <div class="field"><label class="field__label" for="r-area">Area</label>
    <select class="select" id="r-area"><option>Ottawa &amp; Gatineau</option></select></div>
  <div class="field"><label class="field__label" for="r-cuisine">Cuisine</label><select class="select" id="r-cuisine">{opts}</select></div>
  <div class="field"><label class="field__label" for="r-price">Price</label><select class="select" id="r-price">{prices}</select></div>
  <label class="restaurant-filters__open"><input type="checkbox" class="switch"{" checked" if open_now else ""}> Open now</label>
  <div class="chip-group restaurant-filters__details" role="group" aria-label="Family details">{chips}</div>
</form>'''

    def landing(member, body, *, busy=False):
        return f'''<div class="collection-page">
{top(member)}
<main id="main" class="collection restaurants-landing"{' aria-busy="true"' if busy else ""}>
  <div class="collection-body">
    <h1 class="collections-landing__title">Places to eat</h1>
    <p class="collections-landing__lede">{INTRO}</p>
    {body}
  </div>
</main>
</div>'''

    def grid(keys):
        return f'<ul class="restaurant-grid">{"".join(f"<li>{card(k)}</li>" for k in keys)}</ul>'

    def count(n, text="places to eat in Ottawa & Gatineau"):
        return f'<p class="restaurants-count" role="status">{n} {text}</p>'

    screen("restaurants", "page", "Restaurants", ["default", "member", "filtered", "loading", "empty", "no-results", "error"],
           route="/restaurants", opens_from="today", reqs="L2-385 L2-375 L2-343 " + shared)
    add("restaurants", "default", "A visitor’s view: the area, the filters and every published restaurant as a card, A to Z.",
        landing(False, filters() + count(5) + grid(ORDER)),
        note("The cards lead with whether the place is open now, not with a date.", "bottom: 6rem; right: 1rem;"))
    add("restaurants", "member", "A household that has finished setup gets Today to go back. Nothing else differs.",
        landing(True, filters() + count(5) + grid(ORDER)))
    add("restaurants", "filtered", "Open now, a play area and a price: the filters are in the address, so the page can be shared.",
        landing(False, filters(open_now=True, chosen=("High chairs",), price="$") + count(2, "places match") + grid(("pancake", "dumpling"))))
    add("restaurants", "loading", "Opened from inside the app: placeholders of the filters and six cards.", landing(True,
        '<p class="visually-hidden" role="status">Loading…</p><div aria-hidden="true"><span class="skeleton restaurant-filters__skeleton"></span>'
        '<ul class="restaurant-grid">' + '<li><span class="skeleton restaurant-card__art"></span><span class="skeleton skeleton--text"></span></li>' * 6 + '</ul></div>', busy=True))
    add("restaurants", "empty", "No restaurant is published in this area yet: say so, and offer another area.", landing(False, filters() +
        f'''<section class="empty"><span class="empty__icon">{icon("map-pin")}</span><h2 class="empty__title">No places to eat in Kingston yet</h2>
  <p class="empty__text">We’re adding places area by area. Try another area, or see what’s on.</p>
  <div class="empty__actions"><a class="btn btn--primary" href="{P("restaurants")}">Show Ottawa &amp; Gatineau</a><a class="btn" href="{P("explore")}">See what’s on</a></div></section>'''))
    add("restaurants", "no-results", "The filters leave nothing: clear them to see every place again.", landing(False,
        filters(cuisine="Thai", open_now=True, chosen=("Play area",)) + count(0, "places match") +
        f'''<section class="empty"><span class="empty__icon">{icon("search")}</span><h2 class="empty__title">Nothing matches all of those</h2>
  <p class="empty__text">Try fewer filters, or a different cuisine.</p>
  <div class="empty__actions"><a class="btn btn--primary" href="{P("restaurants")}">Clear filters</a></div></section>'''))
    add("restaurants", "error", "The list could not be fetched. Try again reloads it.", landing(True, g["page_error"](
        "Couldn’t load places to eat", "Check your connection and try again.", f'<a class="btn btn--primary" href="{P("restaurants")}">Try again</a>')))

    # ---- A restaurant (L2-386) -------------------------------------------------------------------------------------
    def week(r):
        rows = "".join(f'<tr><th scope="row">{d}</th><td>{h}</td></tr>' for d, h in r["week"])
        return f'<table class="restaurant-hours"><caption class="visually-hidden">Opening hours</caption><tbody>{rows}</tbody></table>'

    def page_of(key, *, member=False, illustration=False):
        r = RESTAURANTS[key]
        label = '<span class="illustration-label"><span class="visually-hidden">, </span>Illustration</span>' if illustration else ""
        acts = []
        if r["book"]:
            acts.append(f'<a class="btn btn--primary" href="#">Book a table<span class="visually-hidden"> (opens in a new tab)</span></a>')
        if r["site"]:
            acts.append(f'<a class="btn" href="#">Website<span class="visually-hidden"> (opens in a new tab)</span></a>')
        acts.append(f'<a class="btn" href="tel:{r["phone"]}">{icon("phone")}Call {r["phone"]}</a>')
        chips = "".join(f'<li class="tag">{x}</li>' for x in r["family"])
        diet = "".join(f'<li class="tag">{x}</li>' for x in r["diet"])
        more = "".join(f"<li>{card(k)}</li>" for k in ORDER if k != key)[:0] or "".join(f"<li>{card(k)}</li>" for k in [k for k in ORDER if k != key][:3])
        return f'''<div class="collection-page">
{top(member)}
<main id="main" class="collection restaurant-page">
  <div class="restaurant-hero"><img class="restaurant-hero__img" src="../../assets/carousels/food.jpg" alt="Families at long tables in a bright dining room">{label}</div>
  <div class="collection-body">
    <p class="restaurant-page__eyebrow">{r["cuisine"]} · {DOLLARS[r["price"]]} · {r["area"]}</p>
    <h1 class="restaurant-page__title">{escape(r["name"])}</h1>
    <p class="restaurant-page__status">{status(r)}</p>
    <p class="restaurant-page__summary">{escape(r["summary"])}</p>
    <div class="cluster restaurant-page__actions">{"".join(acts)}<button class="btn btn--sm" type="button" data-mock-href="{g["D"]("collection-share")}">{icon("share")}Share</button></div>
    <div class="restaurant-page__grid">
      <section aria-labelledby="h-hours"><h2 id="h-hours" class="restaurant-page__h">Opening hours</h2>{week(r)}</section>
      <section aria-labelledby="h-where"><h2 id="h-where" class="restaurant-page__h">Where</h2>
        <div class="restaurant-map" role="img" aria-label="Map showing {escape(r["address"])}">{icon("map-pin", "icon icon--lg")}</div>
        <p>{escape(r["address"])}</p><a class="btn btn--sm" href="#">{icon("navigation")}Get directions<span class="visually-hidden"> (opens in a new tab)</span></a></section>
      <section aria-labelledby="h-family"><h2 id="h-family" class="restaurant-page__h">For families</h2><ul class="tag-list">{chips}</ul>
        <h3 class="restaurant-page__h restaurant-page__h--sub">Dietary options</h3><ul class="tag-list">{diet}</ul></section>
    </div>
    <section class="restaurant-more" aria-labelledby="h-more"><div class="restaurant-more__head"><h2 id="h-more" class="restaurant-page__h">More places to eat</h2>
      <a class="link" href="{P("restaurants")}">See all</a></div><ul class="restaurant-grid">{more}</ul></section>
    <footer class="collection-foot"><p><code>oggio.ca/r/{r["name"].lower().replace(" ", "-")}</code></p><p>Hours are the restaurant’s own. Check before you go.</p></footer>
  </div>
</main>
</div>'''

    def gone(member):
        return f'''<div class="collection-page">
{top(member)}
<main id="main" class="collection collection--gone"><section class="empty"><span class="empty__icon">{icon("map-pin")}</span>
  <h1 class="empty__title">We can’t find that restaurant</h1>
  <p class="empty__text">It may have closed, or the link is mistyped. Have a look at places to eat near you instead.</p>
  <div class="empty__actions"><a class="btn btn--primary" href="{P("restaurants")}">See all places to eat</a></div></section></main>
</div>'''

    screen("restaurant", "page", "Restaurant", ["default", "member", "closed-now", "illustration", "unavailable", "loading", "error"],
           route="/r/:slug", opens_from="restaurants", reqs="L2-386 L2-376 L2-367 L2-343 " + shared,
           na={"empty": "A restaurant page shows one restaurant. One that is not published is Unavailable."})
    add("restaurant", "default", "Open now: the photo, what it is, today’s status, actions, the week, the address, family details and three more places.",
        page_of("pancake"))
    add("restaurant", "member", "A household that has finished setup gets Today to go back. Nothing else differs.", page_of("pancake", member=True))
    add("restaurant", "closed-now", "Closed for now: the status says when it opens, and Book a table is still offered.", page_of("pasta"))
    add("restaurant", "illustration", "The photo was generated, so it carries “Illustration” at the top left.", page_of("pancake", illustration=True),
        note("Text on a solid chip, read once after the alt text (L2-367).", "top: 5rem; right: 1rem;"))
    add("restaurant", "unavailable", "An unpublished, closed or removed restaurant, or an unknown link: 404, and a way to places to eat.", gone(False))
    add("restaurant", "loading", "Opened from inside the app: placeholders of the photo and the details.", f'''<div class="collection-page">
{top(True)}
<main id="main" class="collection restaurant-page" aria-busy="true"><h1 class="visually-hidden">Restaurant</h1><p class="visually-hidden" role="status">Loading…</p>
  <div aria-hidden="true"><div class="restaurant-hero"><span class="skeleton restaurant-hero__img"></span></div>
  <div class="collection-body"><span class="skeleton skeleton--text"></span><span class="skeleton skeleton--text"></span></div></div></main></div>''')
    add("restaurant", "error", "Opened from inside the app, and the restaurant could not be fetched.", f'''<div class="collection-page">
{top(True)}
<main id="main" class="collection collection--gone"><h1 class="visually-hidden">Restaurant</h1>{g["page_error"](
        "Couldn’t load this restaurant", "Check your connection and try again.", f'<a class="btn btn--primary" href="{P("restaurant")}">Try again</a>')}</main></div>''')
