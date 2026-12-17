"""Explore: choose an area and search every stored event (L1-032, L2-281 to L2-284).

Magic Patterns has no Explore screen, so these pages are derived. They reuse Welcome's header, the standard fields and the
outing list. One area list and one button stand between a visitor and the results.
"""
import events
import score as S
import share

AREAS = ["Greater Toronto", "Hamilton & Burlington", "Ottawa & Gatineau", "Montréal & Laval", "Vancouver & Lower Mainland",
         "Calgary", "Fredericton", "Halifax & Dartmouth", "Kingston", "Kitchener, Waterloo & Guelph", "London & Middlesex",
         "Moncton & Dieppe", "Niagara Region", "Québec City", "Saint John", "Saskatoon", "Sherbrooke",
         "Trois-Rivières & Shawinigan", "Vancouver Island"]
CHOSEN = "Ottawa & Gatineau"
TOTAL = 1284
TIMES = ["Any time", "Morning", "Afternoon", "Evening"]
ORDERS = ["Variety", "One per day", "Soonest", "Highest price", "Lowest price", "Memorable", "Casual"]
TOPICS = ["All activities", "Books (214)", "Swimming (196)", "Music (88)", "Crafts (73)", "Nature (41)"]
FREE_THAT_DAY = ["All activities", "Books (6)", "Music (3)", "Crafts (2)"]

# Day, price, title, time, venue, ages, (score, tier) and the day the listing was last checked.
EVENTS = [
    ("Sat, Jun 13", "Free", "Family splash", "10:00 am – 11:00 am", "Plant Recreation Centre", "All ages", (91, "favourite"), "Jun 13"),
    ("Sat, Jun 13", "$12", "Dinosaur dig workshop", "1:30 pm – 3:00 pm", "Canadian Museum of Nature", "Ages 6–10", (88, "favourite"), "Jun 13"),
    ("Sun, Jun 14", "Free", "Sunday songs and stories", "11:30 am – 12:15 pm", "Vanier branch, Ottawa Public Library", "All ages", (74, "worth"), "Jun 13"),
    ("Sat, Jul 4", "Check price", "Canal boat parade", "2:00 pm · end unlisted", "Rideau Canal, Dows Lake", "All ages", (None, "new"), "Jun 9"),
    ("Fri, Aug 21", "$8", "Outdoor film night", "8:30 pm – 10:15 pm", "Strathcona Park", "All ages", (63, "worth"), "Jun 11"),
    ("Sat, Nov 28", "$24", "The Nutcracker", "2:00 pm – 4:15 pm", "National Arts Centre", "Ages 5+", (93, "favourite"), "Jun 2"),
    ("Tue, Mar 16, 2027", "$35", "March Break museum sleepover", "6:30 pm – 10:00 pm", "Canadian Museum of Nature", "Ages 6–12", (None, "new"), "May 28"),
]
MUSIC = [
    ("Sat, Jun 20", "Free", "Choir in the park", "11:00 am – 12:00 pm", "Strathcona Park", "All ages", (77, "worth"), "Jun 12"),
    ("Sat, Jun 20", "Free", "Baby drum circle", "1:00 pm – 1:45 pm", "Rideau branch, Ottawa Public Library", "Ages 0–3", (None, "new"), "Jun 13"),
    ("Sat, Jun 20", "Free", "Steel pan on the steps", "4:00 pm – 5:30 pm", "Ottawa City Hall", "All ages", (81, "worth"), "Jun 10"),
]
LONG = [
    ("Wed, Sep 30", "Check price", "Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team and friends",
     "10:30 am · end unlisted", "St-Laurent branch, Ottawa Public Library, in the community room beside the St-Laurent Complex arena", "Ages 4–12",
     (None, "new"), "Apr 30"),
    ("Thu, Dec 31", "From $1,249.50", "Réveillon familial : spectacle, patinage et feu d’artifice au parc Jacques-Cartier",
     "5:00 pm – 11:59 pm", "Parc Jacques-Cartier, Gatineau", "All ages", (58, "skip"), "Jun 13"),
    ("Fri, Jan 1, 2027", "Free", "Festival of stories", "10:30 am – 11:30 am · check opening hours", "Main branch, Ottawa Public Library", "Ages 3–5",
     (None, "new"), "Jun 13"),
]


def register(g):
    screen, add, icon, wordmark = g["screen"], g["add"], g["icon"], g["wordmark"]
    P, note, esc, status = g["P"], g["note"], g["esc"], g["status"]
    listing, LICENCE = g["listing"], g["LICENCE"]

    def select(fid, label, options, chosen="", disabled=False):
        items = "".join(f'<option{" selected" if o == chosen else ""}>{esc(o)}</option>' for o in options)
        return (f'<div class="field"><label class="field__label" for="{fid}">{label}</label>'
                f'<select class="select" id="{fid}"{" disabled" if disabled else ""}>{items}</select></div>')

    def chooser(area="", busy=False, opening=False):
        """The only two controls before the results: the area and Find events."""
        first = "Loading areas…" if opening else "Choose an area"
        off = " disabled" if opening or busy or not area else ""
        go = "" if off else f' data-mock-href="{P("explore", "loading")}"'
        button = (f'<button class="btn btn--primary btn--lg" type="button"{off}{" aria-busy=true" if busy else ""}{go}>'
                  + (f'{icon("loader", "icon spin")}Finding events…' if busy else "Find events") + "</button>")
        return (f'<div class="cluster" style="align-items: flex-end; margin-top: var(--space-6);">'
                f'<div style="flex: 0 1 22rem; min-width: min(100%, 17.5rem);">{select("area", "Area", [first, *AREAS], area, opening or busy)}</div>'
                f"{button}</div>")

    def search(expanded=False, query="", clear=False):
        """Search and filters. Day is a date field, because events can be months away."""
        fields = "".join([
            f'<div class="field"><label class="field__label" for="day">Day</label><input class="input" id="day" type="date" min="2026-06-13" max="2027-11-20"{" value=2026-06-20" if clear else ""}></div>',
            select("time", "Time", TIMES), select("topic", "Activity", FREE_THAT_DAY if clear else TOPICS, "Music (3)" if clear else ""), select("sort", "Sort by", ORDERS)])
        pressed = "true" if clear else "false"
        panel = (f'<div id="event-filters"><div style="display: grid; gap: var(--space-3); margin-top: var(--space-4); grid-template-columns: repeat(auto-fit, minmax(min(100%, 11rem), 1fr));">{fields}</div>'
                 f'<div class="cluster" style="margin-top: var(--space-4);"><button class="chip" type="button" aria-pressed="{pressed}">{icon("check", "chip__check")}Free only</button>'
                 f'<button class="btn btn--link btn--sm" type="button">Clear filters</button></div></div>') if expanded else ""
        return f'''<search class="panel panel--sm" aria-label="Search events" style="margin-top: var(--space-4);">
          <div class="field"><label class="field__label" for="q">Search events</label>
            <input class="input" id="q" type="search" placeholder="Activity, venue or day" autocomplete="off" value="{esc(query)}" aria-describedby="q-help"></div>
          <p class="text-caption" id="q-help" style="margin-top: var(--space-2);">Search stays on this device. Try “tomorrow after 3 pm”.</p>
          <div class="cluster" style="margin-top: var(--space-3);"><button class="btn btn--sm" type="button" aria-expanded="{"true" if expanded else "false"}"{' aria-controls="event-filters"' if expanded else f' data-mock-href="{P("explore", "filters")}"'}>Filters{icon("chevron-down")}</button>{'<button class="btn btn--link btn--sm" type="button">Clear filters</button>' if query and not expanded else ""}</div>
          {panel}
        </search>'''

    def card(event, n, total):
        day, price, title, when, where, ages, (score, tier), checked = event
        free = ' class="event__free"' if price == "Free" else ""
        return f'''<li aria-posinset="{n}" aria-setsize="{total}"><article class="event" aria-label="{esc(title)}">
            <p class="event__when"><time>{day}</time><span{free}>{price}</span></p>
            <h3 class="event__title">{events.title_link(g, title)}</h3>
            <p>{S.badge(score, tier, small=True)}</p>
            <p class="meta"><span>{icon("clock")}{when}</span></p>
            <p class="meta"><span>{icon("map-pin")}{where}</span></p>
            <p class="text-caption">{ages}</p>
            <div class="event__foot"><p class="text-caption">Last checked {checked}</p><span class="cluster">{listing(title, primary=False)}{share.button(g, title, small=True)}</span></div>
            {LICENCE}
          </article></li>'''

    def results(events, total, *, reserve=0, **panel):
        cards = "".join(card(e, i + 1, total) for i, e in enumerate(events))
        rest = f'<li class="outings__reserved" aria-hidden="true" style="height: {reserve}px;">The other {total - len(events):,} events · not in the page</li>' if reserve else ""
        count = f'<p role="status" style="margin-top: var(--space-5);"><strong>{total:,} event{"" if total == 1 else "s"}</strong></p>'
        body = (f'<ol class="outings" aria-label="Event results">{cards}{rest}</ol>' if events
                else '<p style="margin-top: var(--space-2);">Nothing matches. Try a different day or clear the filters.</p>')
        return f'''<section aria-labelledby="area-title" style="margin-top: var(--space-10);">
        <h2 id="area-title" style="font: var(--text-h2);">{esc(CHOSEN)}</h2>
        <p class="text-caption">Times are local to the venue. Check the listing before you go.</p>
        {search(**panel)}
        {count}
        {body}
      </section>'''

    def page(form, rest=""):
        return f'''<div class="landing">
  <header class="landing__header">{wordmark("lg")}<a class="back-link" href="{P("welcome")}">{icon("arrow-left")}Back to Oggio</a></header>
  <main id="main" class="landing__inner">
    <h1 class="page-title">Find local events</h1>
    <p style="margin-top: var(--space-2); color: var(--color-fg-muted);">Choose an area to see everything coming up. You don’t need an account.</p>
    {form}
    {rest}
  </main>
</div>'''

    def failed(title, text):
        return f'''<div class="page-error" role="alert" style="margin-top: var(--space-8);">
        <span class="page-error__icon">{icon("alert-circle", "icon icon--lg")}</span>
        <h2 class="page-error__title">{title}</h2>
        <p>{text}</p>
        <div class="cluster"><button class="btn btn--primary" type="button" data-mock-href="{P("explore", "loading")}">{icon("refresh")}Try again</button></div>
      </div>'''

    def skeletons(n):
        item = ('<li><div class="event"><span class="skeleton skeleton--text" style="width: 35%;"></span><span class="skeleton skeleton--title" style="width: 80%;"></span>'
                '<span class="skeleton skeleton--text" style="width: 60%;"></span><span class="skeleton skeleton--text" style="width: 70%;"></span></div></li>')
        return f'<ol class="outings" aria-hidden="true" style="margin-top: var(--space-10);">{item * n}</ol>'

    screen("explore", "page", "Explore", ["default", "opening", "chosen", "loading", "results", "filters", "no-results", "error",
                                          "unavailable", "empty", "edge"], route="/explore", opens_from="welcome",
           reqs="L2-281 L2-282 L2-283 L2-284 L2-057 L2-061 L2-062 L2-072 L2-076 L2-110 L2-111 L2-112 L2-120 L2-078 L2-080 L2-085 L2-086 L2-087 L2-088 L2-089")

    add("explore", "default", "Arrival: one area list, and Find events waiting for a choice.", page(chooser()),
        note("The list holds only areas with upcoming events, from GET /api/events/areas (L2-281).", "top: 9rem; right: 1rem;"))
    add("explore", "opening", "The list of areas is on its way.", page(chooser(opening=True), status("Loading areas…")),
        note("Only after 300 ms.", "top: 9rem; right: 1rem;"))
    add("explore", "chosen", "An area is chosen. Find events is the only step left.", page(chooser(CHOSEN)))
    add("explore", "loading", "Every event in the area loads in one go.", page(chooser(CHOSEN, busy=True), status("Finding events…") + skeletons(6)))
    add("explore", "results", "Every upcoming event in the area, however far ahead. The area and the button stay in reach.",
        page(chooser(CHOSEN), results(EVENTS, TOTAL, reserve=360)),
        note("One virtually scrolled list (L2-112). The dashed block is reserved height, shown only in the mock.", "top: 9rem; right: 1rem;"))
    add("explore", "filters", "Filters open: a date field, time, activity, order and Free only. They narrow what is already loaded.",
        page(chooser(CHOSEN), results(MUSIC, len(MUSIC), expanded=True, clear=True)),
        note("Closest and Within 15 min need a home, so Explore leaves them out (L2-283).", "top: 9rem; right: 1rem;"))
    add("explore", "no-results", "Nothing matches the search. The area’s events are still loaded.",
        page(chooser(CHOSEN), results([], 0, query="trapeze")))
    add("explore", "error", "The events could not be loaded. The chosen area stays.",
        page(chooser(CHOSEN), failed("We couldn’t load events.", "Check your connection and try again.")))
    add("explore", "unavailable", "The list of areas could not be loaded.",
        page(chooser(), failed("We couldn’t load the areas.", "Check your connection and try again.")))
    add("explore", "empty", "No area has an upcoming event, so there is nothing to choose.", page("", f'''<div class="empty-card" style="margin-top: var(--space-8);">
        <h2 class="empty-card__title">No events yet</h2>
        <p>Oggio has no upcoming events right now. New ones are added every day.</p>
      </div>'''))
    add("explore", "edge", "Long titles, long venues and a large price wrap inside their cards. A holiday may close a library, so its time says what to check.",
        page(chooser(CHOSEN), results(LONG, len(LONG), query="festival")))
