"""Collections (L1-037, L2-325 to L2-343).

Oggio Admin's Collections list and editor, the "From collections" kind of Today carousel, and the public collection page
with its share sheet, signup, confirmation, update email and the page that stops it. They follow the Magic Patterns project
"Oggio": its Collections, Collection Editor, Collection Page, Carousel, Update Email and Confirm Email frames. Ottawa
events and the Oggio team replace the design's examples. Derived here: the loading, empty and failed states, the dialogs'
busy and invalid states, the scheduled, stale and preview states, the confirm page and the unsubscribe page. Where the
specs depart from the design, the Decisions in docs/specs/L2.md say why.
"""
from html import escape
from urllib.parse import quote

OPL = "https://booking.biblioottawalibrary.ca/en/rss-events"
EVENT_PAGE = "../../pages/event/default.html"  # every card opens the event’s own page (L2-300)
LISTING = '<svg class="icon" aria-hidden="true" viewBox="0 0 24 24"><path d="M7 7h10v10M7 17 17 7"/></svg>'
PRIVACY = "../../../../PRIVACY.md"
DAY = {"Mon": "Monday", "Tue": "Tuesday", "Wed": "Wednesday", "Thu": "Thursday", "Fri": "Friday", "Sat": "Saturday", "Sun": "Sunday"}
MONTH = {"Jun": "June", "Jul": "July"}
ICONS = {
    "layers": '<path d="m12 2 10 5-10 5L2 7z"/><path d="m2 17 10 5 10-5"/><path d="m2 12 10 5 10-5"/>',
    "link": '<path d="M10 13a5 5 0 0 0 7.5.5l3-3a5 5 0 0 0-7-7l-1.7 1.7"/><path d="M14 11a5 5 0 0 0-7.5-.5l-3 3a5 5 0 0 0 7 7l1.7-1.7"/>',
    "eye": '<path d="M2 12s3.6-7 10-7 10 7 10 7-3.6 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
    "type": '<path d="M4 7V4h16v3M9 20h6M12 4v16"/>',
    "gallery": '<path d="M2 3v18M22 3v18"/><rect x="6" y="3" width="12" height="18" rx="2"/>',
    "copy": '<rect x="9" y="9" width="13" height="13" rx="2"/><path d="M5 15H4a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h9a2 2 0 0 1 2 2v1"/>',
    "mail-check": '<path d="M22 13V6a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2v12a2 2 0 0 0 2 2h8"/><path d="m22 7-10 6L2 7"/><path d="m16 19 2 2 4-4"/>',
}

# ---- Ottawa events: public facts only (L2-332 criterion 10) ---------------------------------------------------------
# key: title, venue, day, date, start, price, ages, photo, activity
EVENTS = {
    "splash": ("Splash pad opening day", "Brewer Park", "Sat", "13 Jun", "10:00 AM", "Free", "All ages", "swim", "Swimming"),
    "turtle": ("Turtle talk at the pond", "Fletcher Wildlife Garden", "Sat", "13 Jun", "3:00 PM", "Free", "All ages", "outdoors", "Nature"),
    "canoe": ("Paddle a canoe: first try", "Mooney’s Bay Beach", "Sat", "13 Jun", "3:30 PM", "$10", "Ages 6+", "outdoors", "Nature"),
    "wave": ("Wave pool family hour", "Splash Wave Pool", "Sat", "13 Jun", "4:30 PM", "$7", "All ages", "swim", "Swimming"),
    "petrie": ("Beach day at Petrie Island", "Petrie Island Beach", "Sun", "14 Jun", "10:00 AM", "Free", "All ages", "outdoors", "Nature"),
    "slide": ("Splash and slide family swim", "Plant Recreation Centre", "Sun", "14 Jun", "12:00 PM", "$6", "All ages", "swim", "Swimming"),
    "regatta": ("Paper boat regatta", "Dow’s Lake Pavilion", "Sun", "14 Jun", "12:30 PM", "Free", "Ages 4–10", "crafts", "Nature"),
    "taster": ("Learn-to-swim taster", "Champagne Bath", "Tue", "16 Jun", "4:30 PM", "$8", "Ages 4–10", "swim", "Swimming"),
    "dipping": ("Pond dipping for beginners", "Mud Lake", "Wed", "17 Jun", "10:00 AM", "Free", "Ages 5+", "outdoors", "Nature"),
    "sandcastle": ("Sandcastle contest", "Britannia Beach", "Sat", "20 Jun", "10:30 AM", "Free", "All ages", "outdoors", "Nature"),
    "lifeguard": ("Junior lifeguard try-it", "Dovercourt Recreation Centre", "Sat", "20 Jun", "2:00 PM", "$10", "Ages 8+", "swim", "Swimming"),
    "kayak": ("Family kayak tour", "Dow’s Lake Pavilion", "Sun", "21 Jun", "9:30 AM", "$25", "Ages 8+", "outdoors", "Nature"),
    "pedal": ("Pedal boats on the canal", "Dow’s Lake Pavilion", "Sun", "21 Jun", "1:00 PM", "$18", "All ages", "outdoors", "Nature"),
    "river": ("Rideau River nature walk", "Strathcona Park", "Sat", "27 Jun", "10:00 AM", "Free", "All ages", "outdoors", "Nature"),
    "party": ("Splash pad party", "Brewer Park", "Sat", "27 Jun", "1:00 PM", "Free", "All ages", "swim", "Swimming"),
    "canadaswim": ("Canada Day swim", "Plant Recreation Centre", "Wed", "1 Jul", "11:00 AM", "Free", "All ages", "swim", "Swimming"),
    "dragon": ("Dragon boat taster", "Mooney’s Bay Beach", "Sat", "4 Jul", "9:00 AM", "$15", "Ages 10+", "outdoors", "Nature"),
    "shorebird": ("Shorebird walk", "Petrie Island Beach", "Sun", "5 Jul", "8:30 AM", "Free", "Ages 6+", "outdoors", "Nature"),
    "scavenger": ("Nature scavenger hunt", "Hog’s Back Park", "Sat", "13 Jun", "10:30 AM", "Free", "Ages 4–10", "outdoors", "Nature"),
    "kite": ("Kite making and flying", "Major’s Hill Park", "Sat", "13 Jun", "1:30 PM", "Free", "All ages", "crafts", "Arts & crafts"),
    "seed": ("Seed planting for kids", "Central Experimental Farm", "Sat", "13 Jun", "2:00 PM", "Free", "Ages 3–8", "outdoors", "Nature"),
    "drum": ("Drum circle in the park", "Strathcona Park", "Sat", "13 Jun", "5:00 PM", "Free", "All ages", "music", "Music"),
    "storygarden": ("Storytime in the garden", "Rockcliffe Park pavilion", "Sun", "14 Jun", "11:00 AM", "Free", "Ages 2–6", "toddler", "Books & stories"),
    "animaltales": ("Animal tales storytime", "Rockcliffe Park branch, Ottawa Public Library", "Sat", "13 Jun", "11:00 AM", "Free", "Ages 3–8", "toddler", "Books & stories"),
    "bilingual": ("Bilingual story time", "Main branch, Ottawa Public Library", "Mon", "15 Jun", "10:30 AM", "Free", "Ages 2–5", "toddler", "Books & stories"),
    "softplay": ("Toddler soft play", "Jack Purcell Community Centre", "Mon", "15 Jun", "10:00 AM", "$5", "Ages 1–4", "toddler", "Play"),
    "rhyme": ("Baby rhyme time", "Rosemount branch, Ottawa Public Library", "Tue", "16 Jun", "10:30 AM", "Free", "Ages 0–2", "toddler", "Books & stories"),
    "tot": ("Parent and tot swim", "Champagne Bath", "Wed", "17 Jun", "9:30 AM", "$6", "Ages 0–3", "swim", "Swimming"),
    "movement": ("Music and movement for little ones", "Ottawa Dance Directive", "Thu", "18 Jun", "10:00 AM", "$8", "Ages 1–5", "music", "Dance"),
    "babyanimals": ("Meet the baby animals", "Canada Agriculture and Food Museum", "Sat", "20 Jun", "10:00 AM", "$13", "All ages", "outdoors", "Animals"),
    "messy": ("Messy painting for toddlers", "Ottawa School of Art", "Sun", "21 Jun", "10:30 AM", "$12", "Ages 2–5", "crafts", "Arts & crafts"),
    "dinogallery": ("Dinosaur gallery tour", "Canadian Museum of Nature", "Sat", "13 Jun", "1:30 PM", "$17", "All ages", "museum", "Museums"),
    "dinodig": ("Dinosaur dig and Lego build", "Main branch, Ottawa Public Library", "Sat", "13 Jun", "2:00 PM", "Free", "Ages 5–12", "museum", "Books & stories"),
    "fossil": ("Fossil hunters’ workshop", "Canadian Museum of Nature", "Sun", "21 Jun", "11:00 AM", "$12", "Ages 6–12", "museum", "Museums"),
    "dinofilm": ("Dinosaurs on the big screen", "Canada Science and Technology Museum", "Sat", "27 Jun", "2:00 PM", "$12", "All ages", "museum", "Films"),
    "puppet": ("Puppet show: The Three Bears", "Ottawa Children’s Theatre", "Sun", "14 Jun", "11:00 AM", "$12", "Ages 2–7", "crafts", "Theatre"),
    "clay": ("Clay animals workshop", "Ottawa School of Art", "Sat", "20 Jun", "1:00 PM", "$20", "Ages 6+", "crafts", "Arts & crafts"),
    "planetarium": ("Planetarium pop-up", "Canada Aviation and Space Museum", "Sun", "21 Jun", "2:00 PM", "$10", "All ages", "museum", "Museums"),
    "lego": ("Lego free build", "Greenboro branch, Ottawa Public Library", "Sat", "27 Jun", "10:30 AM", "Free", "Ages 5+", "crafts", "Books & stories"),
}
SUMMER = ("splash", "turtle", "canoe", "wave", "petrie", "slide", "regatta", "taster", "dipping", "sandcastle", "lifeguard", "kayak",
          "pedal", "river", "party", "canadaswim", "dragon", "shorebird")
WEEKEND = SUMMER[:7]
FREE = ("splash", "scavenger", "kite", "seed", "turtle", "drum", "petrie", "storygarden", "regatta", "dipping", "sandcastle", "river")
LITTLE = ("softplay", "rhyme", "tot", "movement", "babyanimals", "messy")
DINO = ("dinogallery", "dinodig", "fossil", "dinofilm")
RAINY = ("dinogallery", "puppet", "dinodig", "clay", "planetarium", "fossil", "lego", "dinofilm")
NEW = ("petrie", "sandcastle", "kayak")
FOUND = ("animaltales", "storygarden", "bilingual")
# "From collections" for the sample household today: Summer by the Water and Free This Summer mixed, one from each in
# turn, repeats skipped. Paddle a canoe is for ages 6 and up, and Ada is 5 (L2-331 criterion 5).
MIXED = (("splash", "summer"), ("scavenger", "free"), ("turtle", "summer"), ("kite", "free"), ("wave", "summer"),
         ("seed", "free"), ("drum", "free"))

FREQ = {  # how often: label in Send, its hint, the signup line, the same inside a sentence
    "weekly": ("Weekly", "Thursdays at 17:00", "Every Thursday", "every Thursday"),
    "monthly": ("Monthly", "First Monday, 08:00", "Once a month", "once a month"),
    "added": ("When events are added", "At most once a day", "When new events are added", "when new events are added"),
}
WHY = "Our favourite way to start the summer: calm water, patient instructors and life jackets in every size."
BEFORE = ("Pack sunscreen, water and a change of clothes. Beaches post a swim advisory when the water isn’t safe, "
          "so check it before you leave.")
INTRO = ("Ottawa is a river city, and summer is when it shows. Here are the beaches, splash pads, pools and paddles worth "
         "the trip, with new dates added every week.")
SELF = ("carousel", "Everything in this collection", "self", 30)
GET = ("signup", "Get updates", "We’ll email you when new events are added.")
COLLECTIONS = {
    "summer": dict(
        name="Summer by the Water", slug="summer-by-the-water", status="Published", tagline="Beaches, splash pads and paddling around Ottawa",
        intro=INTRO, alt="Children with buckets running along the water’s edge at sunset, a pier behind them", focus="bottom",
        way="rule", rule='activity IN ("Swimming", "Nature") ORDER BY date ASC', events=SUMMER, count=18, missing=3,
        emails="weekly", subs="1,284", week="+46 this week", last="Thu 11 Jun", next="Thu 18 Jun, 17:00",
        edited="30 minutes ago", by="Priya Shah", updated="13 June",
        sections=[("featured", "canoe", WHY),
                  ("carousel", "This weekend", ("query", 'activity IN ("Swimming", "Nature") AND date <= 2026-06-14'), 12),
                  SELF, ("text", "Before you go", BEFORE), ("carousel", "Free this summer", "free", 12),
                  ("signup", "New dates every week", "Get the latest summer events in your inbox each Thursday, in time to plan the weekend.")],
        history=[("Priya Shah changed the featured event", "30 minutes ago", True), ("Tom Okafor added “Before you go”", "9 Jun", True),
                 ("Schedule published it", "1 Jun, 07:00", False), ("Priya Shah created it", "28 May", True)]),
    "little": dict(
        name="Little Ones", slug="little-ones", status="Scheduled", live="Mon 15 Jun, 07:00",
        tagline="Gentle outings for babies, toddlers and preschoolers", intro="Short, soft and close to home: story times, splashes and "
        "play for the under-fives, with time left for naps.", alt="Toddlers playing with soft blocks on a play mat while parents sit around them",
        focus="middle", way="hand", events=LITTLE, count=6, emails="monthly", subs="0", week="None yet", last="Never",
        next="Mon 6 Jul, 08:00", edited="yesterday", by="Ellie Marsh", updated="12 June",
        sections=[SELF, ("signup", "Get updates", "We’ll email you once a month with new outings for little ones.")],
        history=[("Ellie Marsh scheduled it for Mon 15 Jun, 07:00", "Yesterday", True), ("Ellie Marsh created it", "10 Jun", True)]),
    "rainy": dict(
        name="Rainy Day Rescues", slug="rainy-day-rescues", status="Published", tagline="Indoor ideas for when the weather turns",
        intro="Museums, workshops, stories and shows under a roof, for the days the forecast gets it right.",
        alt="Families looking up at a dinosaur skeleton in a museum hall while rain streaks the windows", focus="middle",
        way="rule", rule='activity IN ("Museums", "Theatre", "Arts & crafts", "Books & stories", "Films") ORDER BY score DESC',
        events=RAINY, count=52, emails="added", subs="862", week="+12 this week", last="Wed 10 Jun", next="When events are added",
        edited="11 Jun", by="Tom Okafor", updated="11 June",
        sections=[("carousel", "Top picks for a wet day", "self", 12),
                  ("text", "Good to know", "Museums are busiest from 11 to 2. Arrive at opening and you’ll have the dinosaurs to yourselves."),
                  ("signup", "Never get caught out", "We’ll email you when new indoor events are added.")],
        history=[("Tom Okafor changed how often emails go", "11 Jun", True), ("Priya Shah published it", "2 May", True),
                 ("Priya Shah created it", "30 Apr", True)]),
    "free": dict(
        name="Free This Summer", slug="free-this-summer", status="Published", tagline="Days out that don’t cost a thing",
        intro="Splash pads, nature walks, story times and parks, all free, all summer long.",
        alt="Families picnicking on a lawn under bunting, with water beyond the trees", focus="middle",
        way="rule", rule="price = 0 AND date <= 2026-08-31 ORDER BY date ASC", events=FREE, count=74, emails="weekly",
        subs="2,310", week="+88 this week", last="Thu 11 Jun", next="Thu 18 Jun, 17:00", edited="10 Jun", by="Priya Shah",
        updated="10 June",
        sections=[("carousel", "This weekend", ("query", "price = 0 AND date <= 2026-06-14"), 12), SELF,
                  ("signup", "Free ideas every Thursday", "Get the week’s free events in your inbox, in time to plan the weekend.")],
        history=[("Priya Shah changed the rule", "10 Jun", True), ("Priya Shah published it", "15 May", True)]),
    "dinosaurs": dict(
        name="Dinosaur Days", slug="dinosaur-days", status="Draft", tagline="Fossils, digs and giant skeletons",
        intro="For children who can name more dinosaurs than you can. Galleries, digs and films around Ottawa.",
        alt="Children brushing sand away in a fossil dig pit", focus="middle", way="hand", events=DINO, count=4, emails=None,
        subs="0", week="None yet", last="Never", next="", edited="9 Jun", by="Tom Okafor", updated="9 June",
        sections=[("featured", "dinogallery", "The biggest skeletons in the city, and a guide who loves questions."), SELF, GET],
        history=[("Tom Okafor created it", "9 Jun", True)]),
    "canada": dict(
        name="Canada Day Weekend", slug="canada-day-weekend", status="Draft", tagline="", intro="", alt="", focus="middle",
        way="hand", events=(), count=0, emails="added", subs="0", week="None yet", last="Never", next="When events are added",
        edited="just now", by="Priya Shah", updated="", sections=[SELF, GET], history=[("Priya Shah created it", "Just now", True)]),
}
LISTED = ("summer", "little", "rainy", "free", "dinosaurs")  # most recently edited first (L2-325 criterion 5)
KIND = {"carousel": ("Carousel", "gallery"), "text": ("Text", "type"), "featured": ("Featured event", "star"), "signup": ("Email signup", "mail")}


def when(key, *, upper=False):
    _, _, day, date, start, *_ = EVENTS[key]
    line = f"{day} {date} · {start}"
    return line.upper() if upper else line


def spoken(key):
    title, venue, day, date, start, price, ages, *_ = EVENTS[key]
    number, month = date.split()
    return f"{title}, {DAY[day]} {number} {MONTH[month]}, {start}, {venue}, {price}, {ages}"


def hero(key, cls="", alt=None):
    c = COLLECTIONS[key]
    text = c["alt"] if alt is None else alt
    return (f'<img{f" class={chr(34)}{cls}{chr(34)}" if cls else ""} src="../../assets/collections/{key}.jpg" '
            f'alt="{escape(text)}" data-focus="{c["focus"]}">')


def photo(key):
    return f'<img src="../../assets/carousels/{EVENTS[key][7]}.jpg" alt="" loading="lazy">'


def events_of(c, source, limit):
    """The events a carousel section shows, in its source's order (L2-329 criterion 5)."""
    if source == "self":
        keys = c["events"]
    elif isinstance(source, tuple):
        keys = WEEKEND if "Swimming" in source[1] else tuple(k for k in FREE if EVENTS[k][3] in ("13 Jun", "14 Jun"))
    else:
        keys = COLLECTIONS[source]["events"]
    return keys[:limit]


def source_name(c, source):
    if source == "self":
        return "from this collection"
    if isinstance(source, tuple):
        return "from a query"
    return "from " + COLLECTIONS[source]["name"]


def section_title(sec):
    kind = sec[0]
    return EVENTS[sec[1]][0] if kind == "featured" else sec[1]


def ways(c):
    return f'{c["count"]} events · {"updates itself" if c["way"] == "rule" else "hand-picked"}'


# ---- the family's card, also used in Admin's carousel preview -------------------------------------------------------
def card(key, *, link=True):
    title, venue, day, date, start, price, ages, *_ = EVENTS[key]
    inner = (f'<span class="event-card__art">{photo(key)}</span><span class="event-card__meta">{day} {date} · {start}</span>'
             f'<span class="event-card__title">{escape(title)}</span><span class="event-card__where">{escape(venue)} · {price} · {ages}</span>')
    if not link:
        return f'<span class="event-card">{inner}</span>'
    return (f'<a class="event-card" href="{EVENT_PAGE}" aria-label="{escape(spoken(key))}">{inner}</a>'
            f'<span class="event-card__tools"><a class="event-card__share" href="{OPL}" target="_blank" rel="noopener noreferrer" '
            f'aria-label="{escape(title)} on the organiser’s site (opens in a new tab)">{LISTING}</a></span>')


# ---- "From collections", the fourth kind of Today carousel (L2-331) --------------------------------------------------
def source_form(k):
    """The Source, Combine and Order parts of the carousel editor."""
    i, button, path = k.i, k.button, k.path
    rows = ""
    order = ("summer", "free", "rainy", "little", "dinosaurs")
    states = {"summer": "default", "free": "free", "rainy": "rainy", "little": "scheduled", "dinosaurs": "dinosaurs"}
    for n, key in enumerate(order, 1):
        c = COLLECTIONS[key]
        chosen, draft = n <= 2, c["status"] == "Draft"
        line = (f'{c["count"]} events · draft — publish it to use here' if draft else
                f'{c["count"]} events · live from {c["live"]}' if c["status"] == "Scheduled" else ways(c))
        tools = ""
        if chosen:
            for symbol, label, off in (("arrow-up", "Move up", n == 1), ("arrow-down", "Move down", n == 2)):
                tools += (f'<button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="{label}: {c["name"]}" title="{label}"'
                          f'{" disabled" if off else ""}>{i(symbol)}</button>')
        rows += f'''<li class="adm-source__row{" adm-source__row--off" if draft else ""}">
  <label class="adm-source__pick"><input type="checkbox" aria-label="Use {c["name"]}" aria-describedby="src-{key}"{" checked" if chosen else ""}{" disabled" if draft else ""}></label>
  <span class="adm-thumb">{hero(key, alt="")}</span>
  <span class="adm-summary"><a href="{path("collection", states[key])}">{c["name"]}</a><small id="src-{key}">{line}</small></span>
  {f'<span class="adm-tools">{tools}</span>' if tools else ""}
</li>'''
    combine = "".join(f'<label><input type="radio" name="combine"{" checked" if label == "Mix them" else ""}><span><b>{label}</b><small>{hint}</small></span></label>'
                      for label, hint in (("Mix them", "One from each in turn"), ("One after another", "All of the first, then the next")))
    picks = "".join(f'''<li><span class="adm-order"><span class="sr-only">Position </span>{n}</span><span class="adm-thumb">{photo(key)}</span>
  <span class="adm-summary"><span><b class="adm-crop">{escape(EVENTS[key][0])}</b></span><small class="adm-crop">{when(key)} · {escape(EVENTS[key][1])}</small>
    <small>From {COLLECTIONS[source]["name"]}</small></span></li>''' for n, (key, source) in enumerate(MIXED, 1))
    return f'''<section class="adm-source" aria-labelledby="source-title">
  <h2 id="source-title">Source</h2>
  <p class="text-caption">Choose 1 to 5 published or scheduled collections. Chosen ones come first, in order.</p>
  <ul class="adm-source__list">{rows}</ul>
</section>
<fieldset class="adm-roles adm-roles--row"><legend>Combine</legend>{combine}</fieldset>
<div class="range-field">
  <div class="range-field__head"><label class="section-label" for="show-up-to">Show up to</label><span class="range-field__value">20</span></div>
  <input class="range" id="show-up-to" type="range" min="6" max="30" value="20" aria-valuetext="20 events" aria-describedby="show-up-to-hint">
  <div class="range-field__ends"><span>6</span><span>30</span></div>
  <small id="show-up-to-hint" class="text-caption">Repeats are skipped, and events that aren’t eligible never show.</small>
</div>
<div class="adm-pair adm-sectionhead"><h2 id="order-title">Order <span class="text-muted">{len(MIXED)} of 20 · from collections</span></h2></div>
<p class="text-caption">The order comes from the collections and updates as their events change.</p>
<ol class="adm-picks adm-order-list" aria-labelledby="order-title">{picks}</ol>'''


def source_preview(title):
    cards = "".join(f"<li>{card(key, link=False)}</li>" for key, _ in MIXED)
    preview = f'''<div class="carousel">
  <div class="carousel__head"><div><p class="carousel__title">{escape(title)}</p></div></div>
  <ul class="carousel__track" tabindex="0" aria-label="Preview of {escape(title)}">{cards}</ul>
</div>'''
    caption = ("Fictional Toronto household · ages 5 and 8 · 30 min drive · 8:40 AM. 7 events qualify today. "
               "Paddle a canoe: first try is left out, because it’s for ages 6 and up.")
    return preview, caption


# ---- Oggio Admin --------------------------------------------------------------------------------------------------
def register_admin(k):
    i, icon, button, flag, path, modal, notice = k.i, k.icon, k.button, k.flag, k.path, k.modal, k.notice
    k.icons.update(ICONS)
    editor_state = {"summer": "default", "little": "scheduled", "rainy": "rainy", "free": "free", "dinosaurs": "dinosaurs", "canada": "new"}
    tab_states = {"summer": ("default", "events", "email"), "little": ("scheduled", "hand-picked", "email-unavailable"),
                  "canada": ("new", "empty", "")}

    def status_flag(status, live=""):
        if status == "Published":
            return flag("Published", "adm-success")
        if status == "Scheduled":
            return flag(f"Goes live {live}", "adm-accent")
        return flag("Draft", "adm-muted")

    def emails_line(c):
        return f'{icon("mail", "icon icon--sm")}{c["subs"]} subscribers' if c["emails"] else f'{icon("mail", "icon icon--sm")}Emails off'

    # ---- the list (L2-325) ----------------------------------------------------------------------------------------
    def row(key, status=None):
        c = COLLECTIONS[key]
        status = status or c["status"]
        open_it = path("collection", editor_state[key])
        name = c["name"]
        view = (f'<a class="btn btn--sm" href="../../pages/collection/default.html" target="_blank" rel="noopener">'
                f'{i("external-link")}View page<span class="sr-only"> of {name} (opens in a new tab)</span></a>') if status == "Published" else ""
        return f'''<li class="adm-coll">
  <a class="adm-coll__art" href="{open_it}" tabindex="-1" aria-label="Edit {name}">{hero(key, alt="")}</a>
  <div class="adm-coll__body">
    <h2 class="adm-coll__name"><a href="{open_it}">{name}</a>{status_flag(status, c.get("live", ""))}</h2>
    <p class="adm-coll__tagline">{escape(c["tagline"])}</p>
    <p class="adm-coll__meta"><span>{counted(ways(c))}</span><span>{emails_line(c)}</span><span>Edited {c["edited"]} by {c["by"]}</span></p>
  </div>
  <div class="adm-coll__tools">
    {button(i("link") + f'Copy link<span class="sr-only"> to {name}</span>', path("collections", "copied"), "btn btn--sm")}
    {view}
    <a class="btn btn--sm btn--primary" href="{open_it}">Edit<span class="sr-only"> {name}</span></a>
  </div>
</li>'''

    def counted(text):
        n, rest = text.split(" ", 1)
        return f"<b>{n}</b> {rest}"

    def collections(state="default", *, keys=LISTED, status=None, more=False):
        status = status or {}
        shown = {"published": [x for x in keys if status.get(x, COLLECTIONS[x]["status"]) == "Published"],
                 "scheduled": [x for x in keys if status.get(x, COLLECTIONS[x]["status"]) == "Scheduled"],
                 "drafts": [x for x in keys if status.get(x, COLLECTIONS[x]["status"]) == "Draft"]}
        new = button(i("plus") + "New collection", modal("new-collection"), "btn btn--sm btn--accent adm-newcoll")
        head = k.summary("Collections", "Themed sets of events with their own page and email list. Use them to fill carousels on Today.", new)
        current = state if state in shown else "default"
        if state not in ("loading", "empty", "error"):
            filters = "".join(f'<a href="{path("collections", name)}"' + (' aria-current="page"' if name == current else "")
                              + f'>{label}<span>{n}</span></a>'
                              for name, label, n in (("default", "All", len(keys)), ("published", "Published", len(shown["published"])),
                                                     ("scheduled", "Scheduled", len(shown["scheduled"])), ("drafts", "Draft", len(shown["drafts"]))))
            head += (f'<div class="adm-colltools"><nav class="adm-filters" aria-label="Filter">{filters}</nav>'
                     + k.search("Find a collection", path("collections", "no-match"), "lego" if state == "no-match" else "") + "</div>")
        if state == "loading":
            body = k.skeleton(5)
        elif state == "error":
            body = k.retry("collections", "collections")
        elif state == "empty":
            body = k.empty("No collections yet", "Make a themed set of events with its own page.",
                           button(i("plus") + "New collection", modal("new-collection")), "layers")
        elif state == "no-match":
            body = '<p class="adm-nomatch" role="status">No collections match.</p>'
        else:
            rows = shown.get(state, keys)
            body = f'<ul class="adm-colls">{"".join(row(x, status.get(x)) for x in rows)}</ul>'
        return k.shell("collections", head + body, more=more)

    variants = {st: collections(st) for st in ("default", "published", "scheduled", "drafts", "no-match", "loading", "empty", "error")}
    variants["copied"] = collections() + k.toast_region(k.toast("success", "Link copied · oggio.ca/c/summer-by-the-water"))
    variants["more"] = (collections(more=True) + '\n<p class="mock-note" style="top: 5rem; right: 1rem;">More shows below 768 px only, '
                        "where the bar has room for five tabs. From 768 px the sidebar lists all six (L2-325).</p>")
    k.group("collections", "Collections", "L2-114 L2-325 L2-343", variants, route="/collections")

    # ---- New collection (L2-325 criteria 7 and 8) ------------------------------------------------------------------
    def new_dialog(state):
        busy = state == "busy"
        name, slug = ("Summer by the Water", "summer-by-the-water") if state == "invalid" else ("Canada Day Weekend", "canada-day-weekend")
        error = f"oggio.ca/c/{slug} is taken. Choose another name." if state == "invalid" else ""
        described = ' aria-describedby="new-name-error new-name-hint" aria-invalid="true"' if error else ' aria-describedby="new-name-hint"'
        body = (f'<div class="field"><label class="field__label" for="new-name">Name</label>'
                f'<input class="input" id="new-name" type="text" value="{name}" maxlength="60"{described}{" autofocus" if not busy else " readonly"}>'
                + (f'<span class="field__error" id="new-name-error" role="alert">{icon("alert-circle")}{error}</span>' if error else "")
                + f'<span class="field__help" id="new-name-hint">Its page will be at <b>oggio.ca/c/{slug}</b>. It stays a draft until you publish.</span></div>')
        controls = button("Cancel", "" if busy else path("collections"), "btn btn--ghost")
        controls += (button(i("loader") + "Creating…", "", "btn btn--primary", ' aria-busy="true"') if busy else
                     button("Create and edit", path("collection", "new"), "btn btn--primary"))
        return k.dialog("New collection", body, controls, under=collections(), close_href=path("collections"), busy=busy)

    k.group("new-collection", "New collection", "L2-114 L2-325 L2-326", {st: new_dialog(st) for st in ("default", "busy", "invalid")},
            origin="collections", kind="dialog")

    # ---- the editor (L2-326 to L2-330, L2-337, L2-339, L2-341) ------------------------------------------------------
    def field(fid, label, value="", *, limit=0, error="", optional=False, hint="", ph="", area=False, rows=3, prefix="", code=False,
              alert=False, typ="text"):
        ids = " ".join(x for x, on in ((f"{fid}-error", error), (f"{fid}-hint", hint)) if on)
        attrs = (f' maxlength="{limit}"' if limit else "") + (f' placeholder="{escape(ph)}"' if ph else "")
        attrs += (f' aria-describedby="{ids}"' if ids else "") + (' aria-invalid="true"' if error else "")
        if area:
            control = (f'<textarea class="input textarea{" adm-code" if code else ""}" id="{fid}" rows="{rows}"'
                       f'{" spellcheck=" + chr(34) + "false" + chr(34) if code else ""}{attrs}>{escape(value)}</textarea>')
        else:
            control = f'<input class="input" id="{fid}" type="{typ}" value="{escape(value)}"{attrs}>'
        if prefix:
            control = f'<div class="input-group adm-slug"><span class="addon" aria-hidden="true">{prefix}</span>{control}</div>'
        role = ' role="alert"' if alert else ""
        more = (f'<small id="{fid}-error" class="adm-issue"{role}>{i("alert-circle")}{error}</small>' if error else "")
        more += f'<small id="{fid}-hint" class="text-caption">{hint}</small>' if hint else ""
        count = f'<span class="field__counter">{len(value)} / {limit}</span>' if limit else ""
        opt = ' <span class="text-caption">optional</span>' if optional else ""
        return f'<div class="field"><label class="section-label" for="{fid}">{label}{opt}</label>{control}{more}{count}</div>'

    def radios(name, legend, options, picked, extra=" adm-roles--row"):
        items = "".join(f'<label><input type="radio" name="{name}"{" checked" if label == picked else ""}{" disabled" if off else ""}>'
                        f'<span><b>{label}</b>{f"<small>{hint}</small>" if hint else ""}</span></label>' for label, hint, off in options)
        return f'<fieldset class="adm-roles{extra}"><legend>{legend}</legend>{items}</fieldset>'

    def tools(label, first, last, gone="trash"):
        out = ""
        for symbol, what, off in (("arrow-up", "Move up", first), ("arrow-down", "Move down", last), (gone, "Remove", False)):
            out += (f'<button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="{what}: {escape(label)}" title="{what}"'
                    f'{" disabled" if off else ""}>{i(symbol)}</button>')
        return f'<span class="adm-tools">{out}</span>'

    def section_item(c, n, sec, *, opened=False, emails_on=True, ended=False):
        kind = sec[0]
        label, symbol = KIND[kind]
        title = section_title(sec)
        if ended:
            title = "This event has ended"
        summary = f"{escape(title)} · {source_name(c, sec[2])}" if kind == "carousel" else escape(title)
        sid = f"section-{n}"
        go = "" if opened else ' data-mock-href="' + k.path("collection", "sections") + '"' if (c is COLLECTIONS["summer"] and n == 2) else ""
        off = kind == "signup" and not emails_on
        body = ""
        if opened and kind == "text":
            body = f'''<div class="adm-section__body" id="{sid}">
  {field(f"{sid}-heading", "Heading", sec[1], limit=60)}
  {field(f"{sid}-text", "Text", sec[2], limit=1200, area=True, rows=3, hint="A blank line starts a paragraph")}
</div>'''
        elif opened and kind == "signup":
            body = f'''<div class="adm-section__body" id="{sid}">
  {field(f"{sid}-heading", "Heading", sec[1], limit=60)}
  {field(f"{sid}-text", "Text", sec[2], limit=200)}
</div>'''
        elif opened and kind == "featured":
            event = EVENTS[sec[1]]
            gone = f'<small id="{sid}-event-error" class="adm-issue">{i("alert-circle")}This event has ended. Choose another.</small>' if ended else ""
            chosen = "" if ended else (f'<p class="adm-chosen"><span class="adm-thumb">{photo(sec[1])}</span><span class="adm-summary"><b class="adm-crop">{escape(event[0])}</b>'
                                       f'<small class="adm-crop">{event[2]} {event[3]} · {escape(event[1])}</small></span></p>')
            told = f' aria-describedby="{sid}-event-error" aria-invalid="true"' if ended else ""
            body = f'''<div class="adm-section__body" id="{sid}">
  <div class="field adm-addevent"><label class="section-label" for="{sid}-event">Event</label>{chosen}
    <div class="search">{i("search")}<input class="input" id="{sid}-event" type="search" placeholder="{"Choose an event" if ended else "Choose another event"}"{told}></div>{gone}</div>
  {field(f"{sid}-why", "Why we picked it", sec[2], limit=280, area=True, rows=2)}
</div>'''
        elif opened:
            query = isinstance(sec[2], tuple)
            picked = "Events matching a query" if query else "This collection’s events" if sec[2] == "self" else f"Collection: {COLLECTIONS[sec[2]]['name']}"
            others = [x for x in COLLECTIONS.values() if x is not c and x["status"] != "Draft"]
            options = ["This collection’s events"] + [f"Collection: {x['name']}" for x in others] + ["Events matching a query"]
            shows = "".join(f'<option{" selected" if o == picked else ""}>{o}</option>' for o in options)
            body = f'''<div class="adm-section__body" id="{sid}">
  {field(f"{sid}-title", "Title", title, limit=40)}
  <div class="field"><label class="section-label" for="{sid}-shows">Shows</label><select class="select" id="{sid}-shows">{shows}</select></div>
  {field(f"{sid}-query", "Query", sec[2][1], area=True, rows=2, code=True, hint="7 events match today") if query else ""}
  <div class="field"><label class="section-label" for="{sid}-max">Show up to</label>
    <input class="input adm-number" id="{sid}-max" type="number" min="1" max="30" value="{sec[3]}" aria-describedby="{sid}-max-hint">
    <small id="{sid}-max-hint" class="text-caption">1–30 events</small></div>
</div>'''
        note_off = (f'<small class="adm-section__note">{i("bell-off")}Email updates are off — turn them on in Email updates</small>' if off else "")
        return f'''<li class="adm-section{" adm-section--open" if opened else ""}">
  <div class="adm-section__head">
    <span class="adm-section__icon">{i(symbol)}</span>
    <button class="adm-section__open" type="button" aria-expanded="{"true" if opened else "false"}"{f' aria-controls="{sid}"' if opened else ""}{go}>
      <span class="adm-section__words"><span class="adm-section__kind">{label}</span><span class="adm-section__summary">{summary}</span></span>{i("chevron-down")}</button>
    {tools(title, n == 1, n == len(c["sections"]))}
  </div>{note_off}{body}
</li>'''

    def mini(c, *, slug=None, emails_on=True, ended=False):
        """Page preview: the page in miniature, following every edit before it is saved (L2-329 criterion 11)."""
        key = next(x for x, v in COLLECTIONS.items() if v is c)
        parts = ""
        for sec in c["sections"]:
            kind = sec[0]
            if kind == "featured":
                parts += "" if ended else f'<li class="adm-mini__pick">{photo(sec[1])}<b>{escape(EVENTS[sec[1]][0])}</b></li>'
            elif kind == "carousel":
                keys = events_of(c, sec[2], sec[3])
                thumbs = "".join(photo(x) for x in keys[:5])
                total = min(sec[3], c["count"]) if sec[2] == "self" else len(keys)
                parts += (f'<li><p><b>{escape(sec[1])}</b> · {total}</p>' +
                          (f'<span class="adm-mini__thumbs">{thumbs}</span>' if keys else '<small>No events</small>') + '</li>')
            elif kind == "text":
                parts += f'<li class="adm-mini__text"><b>{escape(sec[1])}</b><small>{escape(sec[2])}</small></li>'
            elif emails_on and c["emails"]:
                parts += f'<li class="adm-mini__signup"><b>{escape(sec[1])}</b><span class="adm-mini__field"></span></li>'
        art = hero(key, alt="") if key != "canada" else '<span class="adm-mini__noart"></span>'
        return f'''<section class="adm-previewbox" aria-labelledby="preview-title">
  <h2 id="preview-title">Page preview</h2>
  <div class="adm-mini">
    <p class="adm-mini__url">oggio.ca/c/{slug or c["slug"]}</p>
    <div class="adm-mini__hero">{art}<div class="adm-mini__band"><b>{escape(c["name"])}</b>{f'<span>{escape(c["tagline"])}</span>' if c["tagline"] else ""}</div></div>
    <ul class="adm-mini__sections">{parts}</ul>
  </div>
</section>'''

    def page_tab(c, state):
        key = next(x for x, v in COLLECTIONS.items() if v is c)
        bad = state == "invalid"
        published = c["status"] == "Published"
        slug = "summer" if state == "unsaved" else c["slug"]
        details = (field("name", "Name", c["name"], limit=60)
                   + field("tagline", "Tagline", c["tagline"], limit=100, hint="One line under the name",
                           error="Enter a tagline." if bad else "")
                   + field("intro", "Introduction", c["intro"], limit=600, area=True, rows=4, optional=True)
                   + field("slug", "Link", slug, prefix="oggio.ca/c/",
                           hint="Changing it keeps the old link working as a redirect." if published else ""))
        uploaded = bad
        if key == "canada" and not uploaded:
            art = (f'<div class="adm-herobox adm-herobox--empty">{icon("image-off")}<span>No hero image yet</span></div>')
            replace = button(i("images") + 'Choose<span class="sr-only"> a hero image</span>', modal("collection-hero"), "adm-text")
        else:
            src = ('<img src="../../assets/carousels/outdoors.jpg" alt="" data-focus="middle">' if uploaded else hero(key))
            art = f'<div class="adm-herobox">{src}</div>'
            replace = button(i("images") + 'Replace<span class="sr-only"> the hero image</span>', modal("collection-hero"), "adm-text")
        focus = "".join(f'<button type="button" aria-pressed="{"true" if c["focus"] == x.lower() else "false"}">{x}</button>'
                        for x in ("Top", "Middle", "Bottom"))
        alt_empty = not c["alt"] or uploaded
        # There is nothing to crop or describe before an image is chosen.
        words = "" if key == "canada" and not uploaded else f'''<div class="adm-focus" role="group" aria-labelledby="focus-label"><span class="section-label" id="focus-label">Keep in view</span>{focus}</div>
  {field("alt", "Alt text", "" if alt_empty else c["alt"], limit=140,
         hint="Required before publishing" if alt_empty else "Read aloud by screen readers", error="Enter alt text." if bad else "")}'''
        heroes = f'''<section class="adm-group" aria-labelledby="hero-title">
  <div class="adm-pair"><h2 id="hero-title">Hero image</h2>{replace}</div>
  {art}
  {words}
</section>'''
        # The first section starts open, as in the design. One is open at a time.
        opened = {"sections": 2, "text-section": 4, "signup-section": 6}.get(state, 1)
        adding = state == "sections"
        items = "".join(section_item(c, n, sec, opened=n == opened, emails_on=bool(c["emails"]), ended=state == "featured-ended" and n == 1)
                        for n, sec in enumerate(c["sections"], 1))
        signup_used = any(sec[0] == "signup" for sec in c["sections"])
        if adding:
            kinds = ""
            for kind, (label, symbol) in KIND.items():
                off = kind == "signup" and signup_used
                kinds += (f'<button type="button" class="adm-kinds__item"{" disabled" if off else ""}>{i(symbol)}'
                          f'<span><b>{label}</b>{"<small>This page already has one</small>" if off else ""}</span></button>')
            add = f'<div class="adm-kinds" role="group" aria-label="Add section">{kinds}</div>'
        else:
            add = button(i("plus") + "Add section", path("collection", "sections") if key == "summer" else "", "btn adm-addsection")
            if key != "summer":
                add = f'<button type="button" class="btn adm-addsection">{i("plus")}Add section</button>'
        sections = f'''<section class="adm-group" aria-labelledby="sections-title">
  <h2 id="sections-title">Page sections</h2>
  <p class="text-caption">In order, under the hero. Carousels can show this collection, another one, or a query.</p>
  <ol class="adm-sections">{items}</ol>
  {add}
</section>'''
        return f'<section class="adm-group" aria-labelledby="details-title"><h2 id="details-title">Details</h2>{details}</section>{heroes}{sections}'

    def event_row(key, n=0, total=0):
        title, venue, day, date, *_ = EVENTS[key]
        move = tools(title, n == 1, n == total, gone="x") if n else ""
        return (f'<li><span class="adm-thumb">{photo(key)}</span><span class="adm-summary"><span><b class="adm-crop">{escape(title)}</b></span>'
                f'<small class="adm-crop">{day} {date} · {escape(venue)} · {escape(EVENTS[key][8])}</small></span>{move}</li>')

    def events_tab(c, state):
        rule = c["way"] == "rule"
        how = radios("how", "How events are chosen", [("By a rule", "New events that match join by themselves", False),
                                                      ("Hand-picked", "Exactly these, in this order", False)],
                     "By a rule" if rule else "Hand-picked")
        if rule:
            broken = state == "rule-error"
            text = 'activity = "Swimming" AND driveMinutes <= 30' if broken else c["rule"]
            out = how + field("rule", "Rule", text, area=True, rows=3, code=True, alert=True,
                              error="driveMinutes needs a household, so a collection can’t use it. (column 27)" if broken else "",
                              hint="Same language as the event picker. A collection can use activity, category, tag, date, startTime, price, "
                                   "age, minAge, maxAge, score, verified, city, venue, organiser, title and text.")
            if broken:
                return out + '<p class="adm-nomatch" role="status">Fix the rule to see its events.</p>'
            out += f'<div><p class="adm-listhead"><b>{c["count"]} events</b> match today · the list changes as listings do</p>'
            body = ""
            if c.get("missing"):
                body += (f'<p class="adm-banner adm-banner--warn">{i("image-off")}<span><a href="{path("events", "needs")}">'
                        f'{c["missing"]} more match but have no picture, so they’re left out.</a></span></p>')
            keys = c["events"][:20]
            body += f'<ol class="adm-members">{"".join(event_row(x) for x in keys)}</ol>'
            if c["count"] > 20:
                body += f'<p class="text-caption">and {c["count"] - 20} more</p>'
            return f'{out}{body}</div>'
        searching = state == "hand-picked"
        found = ""
        if searching:
            found = "".join(f'''<li><button type="button"><span class="adm-thumb">{photo(x)}</span><span class="adm-summary"><b class="adm-crop"><span class="sr-only">Add </span>{escape(EVENTS[x][0])}</b>
  <small class="adm-crop">{EVENTS[x][2]} {EVENTS[x][3]} · {escape(EVENTS[x][1])}</small></span>{i("plus")}</button></li>''' for x in FOUND)
            found = f'<ul class="adm-found" aria-label="Events matching story">{found}</ul>'
        search = (f'<div class="field adm-addevent"><label class="sr-only" for="add-event">Add an event</label>'
                  f'<div class="search">{i("search")}<input class="input" id="add-event" type="search" value="{"story" if searching else ""}"'
                  f' placeholder="Add an event"></div>{found}</div>')
        out = how + search
        keys = c["events"]
        if not keys:
            return out + '<p class="adm-nomatch">No events yet. Add some above.</p>'
        out += f'<div><p class="adm-listhead"><b>{len(keys)} events</b> in this order</p>'
        return out + f'<ol class="adm-members">{"".join(event_row(x, n, len(keys)) for n, x in enumerate(keys, 1))}</ol></div>'

    def email_tab(c, state):
        off = state == "emails-off"
        unset = state == "email-unavailable"
        on = bool(c["emails"]) and not off
        switch = (f'<div class="adm-switchrow"><label class="switch"><input type="checkbox" role="switch" aria-describedby="emails-hint"'
                  f'{" checked" if on else ""}{" disabled" if unset else ""}><span>Let families sign up for updates</span></label>'
                  '<small id="emails-hint">Shows a signup box on the page and sends an HTML email to everyone on the list.</small></div>')
        out = ""
        if unset:
            out += (f'<div class="adm-banner adm-banner--warn" role="status">{i("alert-triangle")}<span><b>Email updates can’t go out yet</b> '
                    'Oggio’s email delivery, sender and postal address need setting up on the server first. '
                    'Until then the page shows no signup box.</span></div>')
        out += switch
        if off:
            return out + (f'<p class="adm-keeps">{i("lock")}<span>The {c["subs"]} subscribers stay on the list. Once you publish, the page '
                          'loses its signup box and nothing is sent until you turn updates back on.</span></p>')
        week = c["week"]
        stats = (f'<dl class="adm-stats"><div><dt>Subscribers</dt><dd><b>{c["subs"]}</b><small>{week}</small></dd></div>'
                 f'<div><dt>Last sent</dt><dd><b>{c["last"]}</b></dd></div><div><dt>Next</dt><dd><b>{c["next"]}</b></dd></div></dl>')
        label = FREQ[c["emails"]][0]
        send = radios("send", "Send", [(FREQ[x][0], FREQ[x][1], unset) for x in ("added", "weekly", "monthly")], label, "")
        out += stats + send
        keys = NEW if c is COLLECTIONS["summer"] else c["events"][:3]
        subject = f"{len(keys)} new in {c['name']}"
        rows = "".join(event_row(x) for x in keys)
        headline, intro = (("Three new ways to cool off", "Petrie Island opens for the season, and there’s a sandcastle contest at Britannia. "
                            "Here’s what’s new by the water.") if c is COLLECTIONS["summer"] else ("", ""))
        test = button(i("send") + "Send me a test", "" if unset else notice("collection-notice", "test-sent"), "btn btn--sm")
        out += f'''<section class="adm-nextmail" aria-labelledby="next-title">
  <div class="adm-pair"><h2 id="next-title">Next email</h2>{test}</div>
  <p class="adm-nextmail__subject"><small>Subject</small><b>{subject}</b></p>
  <ol class="adm-picks">{rows}</ol>
  {field("headline", "Headline", headline, limit=80, optional=True, ph=subject)}
  {field("mail-intro", "Intro", intro, limit=300, optional=True, area=True, rows=3, ph=c["tagline"], hint="Used for the next email only, then cleared.")}
</section>
<p class="text-caption">Every email has a one-click unsubscribe and only goes to confirmed addresses.</p>'''
        return out

    def editor(state="default", *, status=None, live=None):
        key = {"scheduled": "little", "hand-picked": "little", "email-unavailable": "little", "new": "canada", "empty": "canada",
               "invalid": "canada", "rainy": "rainy", "free": "free", "dinosaurs": "dinosaurs"}.get(state, "summer")
        c = COLLECTIONS[key]
        status = status or c["status"]
        live = live or c.get("live", "")
        back = f'<a class="adm-back" href="{path("collections")}">{i("arrow-left")}Collections</a>'
        if state == "loading":
            return k.shell("collections", back + k.summary("Collection", "Loading…") + '<p class="sr-only" role="status">Loading…</p>'
                           '<div class="adm-editor" aria-hidden="true"><div>' + '<div class="skeleton skeleton--row"></div>' * 7
                           + '</div><div class="skeleton skeleton--art"></div></div>')
        if state == "error":
            return k.shell("collections", back + k.summary("Collection", "Summer by the Water") + k.retry("this collection", "collection"))
        if state == "missing":
            return k.shell("collections", back + "<h1>Collection unavailable</h1>" + k.empty("This collection doesn’t exist any more", "Someone on the team may have deleted it.",
                                                         f'<a class="btn btn--primary" href="{path("collections")}">Back to Collections</a>', "layers"))
        tab = ("events" if state in ("events", "rule-error", "hand-picked", "empty") else
               "email" if state in ("email", "emails-off", "email-unavailable") else "page")
        published = status == "Published"
        subs = f'{c["subs"]} subscribers' if c["emails"] and state != "emails-off" else "emails off"
        line = f'{c["count"]} events · {subs} · edited {c["edited"]} by {c["by"]}'
        view = (f'<a class="btn" href="../../pages/collection/default.html" target="_blank" rel="noopener">{i("eye")}View page'
                '<span class="sr-only"> (opens in a new tab)</span></a>' if published else
                f'<a class="btn" href="../../pages/collection/preview.html" target="_blank" rel="noopener">{i("eye")}Preview'
                '<span class="sr-only"> (opens in a new tab)</span></a>')
        menu = ""
        if published:
            menu += button(i("eye-off") + "Unpublish" + i("chevron-right"), modal("unpublish-collection"), "adm-option")
        if status == "Scheduled" or state == "changes-scheduled":
            menu += button(i("x") + "Cancel schedule", notice("collection-notice", "unscheduled"), "adm-option")
        menu += button(i("trash") + "Delete collection" + i("chevron-right"), modal("delete-collection"), "adm-option adm-option--danger")
        actions = (f'<div class="adm-headtools">{button(i("link") + "Copy link", notice("collection-notice", "copied"), "btn")}{view}'
                   f'<details class="adm-actions"{" open" if state == "menu" else ""}><summary aria-label="More actions" title="More actions">'
                   f'{icon("more")}</summary><div class="adm-menu">{menu}</div></details></div>')
        head = (f'<div class="page-head adm-heading adm-collhead"><div><h1>{escape(c["name"])} {status_flag(status, live)}</h1>'
                f'<p class="text-muted">{line}</p></div>{actions}</div>')
        top = ""
        if state == "invalid":
            top = k.alert('<b>Fix 2 things before publishing.</b> <a href="#tagline">Enter a tagline</a> · <a href="#alt">Enter alt text</a>')
            top = top.replace('<p class="adm-alert" role="alert">', '<p class="adm-alert" role="alert" tabindex="-1">')
        elif state == "stale":
            top = (f'<p class="adm-alert" role="alert">{i("alert-circle")}<span><b>Tom Okafor changed this collection 2 minutes ago.</b> '
                   f'Your changes are still here. Reload to see the latest version.</span>{button("Reload", path("collection"), "adm-text")}</p>')
        targets = tab_states.get(key, (editor_state[key], "", ""))
        tablist = ""
        for n, (name, label) in enumerate((("page", "Page"), ("events", f"Events · {c['count']}"), ("email", "Email updates"))):
            here = name == tab
            go = f' data-mock-href="{path("collection", targets[n])}"' if targets[n] and not here else ""
            tablist += (f'<button class="tab" type="button" role="tab" id="tab-{name}" aria-selected="{"true" if here else "false"}"'
                        f'{"" if here else " tabindex=" + chr(34) + "-1" + chr(34)}{" aria-controls=" + chr(34) + "panel" + chr(34) if here else ""}{go}>{label}</button>')
        tabs = f'<div class="tabs adm-tabs" role="tablist" aria-label="{escape(c["name"])}">{tablist}</div>'
        if tab == "page":
            form = page_tab(c, state)
        elif tab == "events":
            form = events_tab(c, state)
        else:
            form = email_tab(c, state)
        form = (f'<div class="adm-tabpanel" id="panel" role="tabpanel" aria-labelledby="tab-{tab}">'
                f'<form class="adm-form" novalidate>{top}{form}</form></div>')
        history = "".join(('<li class="adm-person">' if person else "<li>") + f"<b>{what}</b><span>· {at}</span></li>"
                          for what, at, person in c["history"])
        side = (f'<aside class="adm-side">{mini(c, slug="summer" if state == "unsaved" else None, emails_on=state != "emails-off", ended=state == "featured-ended")}'
                f'<section><h2>History</h2><ol class="adm-history">{history}</ol></section></aside>')
        dirty = state in ("unsaved", "stale", "rule-error", "emails-off", "invalid")
        bar = ""
        publish = button("Publish changes" if published else "Publish",
                         modal("publish-collection", "changes" if published else "default") if state != "invalid" else path("collection", "invalid"),
                         "btn btn--primary")
        if state == "rule-error":
            publish = button("Publish changes", path("collection", "rule-error"), "btn btn--primary")
        if dirty:
            what = "the live page won’t change until you publish" if published else "it stays a draft until you publish"
            bar = (f'<footer class="adm-pending adm-pending--wrap" aria-label="Unsaved changes"><p><span><b>Unsaved changes</b> · {what}</span></p><div>'
                   f'{button("Discard", path("collection", editor_state[key]), "btn btn--ghost")}'
                   f'{button("Save draft", notice("collection-notice", "saved") if state != "rule-error" else path("collection", "rule-error"), "btn")}'
                   f'{publish}</div></footer>')
        elif state == "unpublished":
            bar = (f'<footer class="adm-pending adm-pending--wrap" aria-label="Unpublished changes"><p><span><b>Unpublished changes</b> · the live page won’t change until you publish</span></p><div>'
                   f'{publish}</div></footer>')
        elif status == "Scheduled":
            bar = (f'<footer class="adm-pending adm-pending--wrap" aria-label="Scheduled"><p><span><b>Scheduled</b> · it goes live {live or "Mon 15 Jun, 07:00"}</span></p><div>'
                   f'{button("Publish", modal("publish-collection", "schedule"), "btn btn--primary")}</div></footer>')
        elif state == "changes-scheduled":
            bar = (f'<footer class="adm-pending adm-pending--wrap" aria-label="Scheduled"><p><span><b>Scheduled</b> · your changes go live Mon 15 Jun, 07:00</span></p><div>'
                   f'{publish}</div></footer>')
        elif status == "Draft":
            bar = (f'<footer class="adm-pending adm-pending--wrap" aria-label="Draft"><p><span><b>Draft</b> · it stays a draft until you publish</span></p><div>'
                   f'{button("Publish", modal("publish-collection") if key != "canada" else path("collection", "invalid"), "btn btn--primary")}</div></footer>')
        return k.shell("collections", back + head + tabs + f'<div class="adm-editor adm-editor--collection">{form}{side}</div>', footer=bar)

    edit_states = ("default", "sections", "text-section", "featured-ended", "signup-section", "menu", "events", "rule-error", "email", "emails-off", "unsaved", "unpublished", "changes-scheduled", "stale", "scheduled",
                   "hand-picked", "email-unavailable", "new", "empty", "invalid", "rainy", "free", "dinosaurs", "loading", "error", "missing")
    k.group("collection", "Collection", "L2-114 L2-326 L2-327 L2-328 L2-329 L2-330 L2-337 L2-339 L2-340 L2-341 L2-343",
            {st: editor(st) for st in edit_states}, route="/collections/:id")

    # ---- Hero image (L2-327) -----------------------------------------------------------------------------------------
    HERO_PROMPT = (f"Wide panoramic photograph for a collection of family outings called “{COLLECTIONS['summer']['name']}”: "
                   "families outdoors together, open sky on the left for the title, bright natural light")

    def hero_sheet(state):
        if state in ("generate", "generate-results"):  # the sheet turns into the panel of L2-363 at 21:9 (L2-365)
            back = button(i("arrow-left") + "Image library", modal("collection-hero"), "adm-back")
            go = {"generate": modal("collection-hero", "generate-results"), "use": modal("collection-hero", "generated")}
            panel = k.generate_panel("results" if state == "generate-results" else "default", hero=True, prompt=HERO_PROMPT, go=go)
            return k.bare(k.dialog("Generate a hero image", back + panel, "", under=editor(), close_href=path("collection")))
        busy, bad, uploaded, made = state == "busy", state == "invalid", state == "uploaded", state == "generated"
        intro = '<p class="text-muted">Shown wide at the top of the page and in link previews. At least 2400 × 1000 px; keep faces away from the edges.</p>'
        if bad:
            intro = k.alert("This image is 1600 × 900. Choose one at least 2400 × 1000.") + intro
        upload = (f'<button type="button" class="adm-upload" disabled>{i("loader")}Uploading…</button><p class="sr-only" role="status">Uploading…</p>' if busy else
                  button(i("upload") + "Upload an image", modal("collection-hero", "uploaded"), "adm-upload", " autofocus"))
        generate = button(i("sparkles") + "Generate one", "" if busy else modal("collection-hero", "generate"), "adm-upload adm-upload--generate")
        upload = f'<div class="adm-ways adm-ways--two">{upload}{generate}</div>'
        tiles = []
        if uploaded:
            tiles.append(("../../assets/carousels/outdoors.jpg", "canoe-at-dawn.jpg, just uploaded", True, False))
        if made:  # the picked option joins the library first, chosen (L2-365 criterion 3)
            tiles.append((f"../../assets/{k.SHOTS[True][0]}.jpg", k.HERO_ALT, True, True))
        for key in ("summer", "rainy", "free", "little", "dinosaurs"):
            tiles.append((f"../../assets/collections/{key}.jpg", COLLECTIONS[key]["name"], key == "summer" and not (uploaded or made), False))
        for key in ("splash", "kite", "drum", "storygarden"):
            tiles.append((f"../../assets/carousels/{EVENTS[key][7]}.jpg", EVENTS[key][0], False, False))

        def marks(on, generated):
            chip = flag(i("sparkles") + "Generated", "adm-made") if generated else ""
            tick = flag(i("check"), "adm-tick") if on else ""
            return f"<span>{chip}{tick}</span>" if chip or tick else ""
        grid = "".join(f'<li><button type="button" class="adm-photo" aria-pressed="{"true" if on else "false"}"'
                       f'{" disabled" if busy else ""}><img src="{src}" alt="{escape(label)}">'
                       f'{marks(on, generated)}</button></li>' for src, label, on, generated in tiles)
        library = f'<ul class="adm-library" aria-label="Library">{grid}</ul>'
        controls = button("Cancel", "" if busy else path("collection"), "btn btn--ghost")
        controls += button("Use this image", "" if busy or bad else path("collection"),
                           "btn btn--primary", ' aria-busy="true"' if busy else "")
        return k.dialog("Hero image", intro + upload + library, controls, under=editor(), close_href=path("collection"), busy=busy)

    k.group("collection-hero", "Hero image", "L2-114 L2-327 L2-363 L2-365",
            {st: hero_sheet(st) for st in ("default", "uploaded", "busy", "invalid", "generate", "generate-results", "generated")},
            origin="collection", kind="dialog")

    # ---- Publish, unpublish and delete (L2-330) ------------------------------------------------------------------------
    def publish(state):
        changes = state == "changes"
        busy, bad = state == "busy", state == "invalid"
        later = state in ("schedule", "invalid")
        c = COLLECTIONS["summer" if changes else "dinosaurs"]
        slug = "summer" if changes else c["slug"]
        lead = f'The page goes live at <b class="adm-code">oggio.ca/c/{slug}</b> with {c["count"]} events.'
        if changes:
            lead += f' {c["subs"]} subscribers get the next update as normal.'
        body = radios("when", "When", [("Now", "", busy), ("At a date and time", "Toronto time", busy)], "At a date and time" if later else "Now", "")
        if later:
            body += ('<div class="adm-fields2">' + field("publish-date", "Date", "2026-06-13" if bad else "2026-06-15", typ="date")
                     + field("publish-time", "Time", "08:42" if bad else "07:00", typ="time",
                             error="Choose a time at least 5 minutes from now." if bad else "", alert=bad) + "</div>")
        back = path("collection", "unsaved" if changes else "dinosaurs")
        go = notice("collection-notice", "changes" if changes else "info" if later else "success")
        label = "Schedule" if later else "Publish now"
        controls = button("Cancel", "" if busy else back, "btn btn--ghost")
        controls += (button(i("loader") + "Publishing…", "", "btn btn--primary", ' aria-busy="true"') if busy else
                     button(label, "" if bad else go, "btn btn--primary"))
        title = "Publish your changes?" if changes else f"Publish {c['name']}?"
        return k.dialog(title, body, controls, under=editor("unsaved" if changes else "dinosaurs"), close_href=back, desc=lead, busy=busy)

    k.group("publish-collection", "Publish a collection", "L2-114 L2-330", {st: publish(st) for st in ("default", "schedule", "busy", "invalid", "changes")},
            origin="collection", kind="dialog")
    no_input = {"invalid": "This confirmation has no editable fields."}
    summer = COLLECTIONS["summer"]

    def unpublish(state):
        return k.confirm(f"Unpublish {summer['name']}?",
                         f"<p>Its page will say this collection isn’t available, and carousels on Today stop using it. Its {summer['subs']} "
                         "subscribers stay on the list but get nothing until you publish it again.</p>",
                         editor("menu"), path("collection", "menu"), "Unpublish", notice("collection-notice", "unpublished"), state)

    def delete(state):
        return k.confirm(f"Delete {summer['name']}?",
                         "<p>Its page and link stop working for good, and the link is never used again. Carousels on Today stop using it, "
                         f"and its {summer['subs']} subscribers are removed with their addresses. This can’t be undone.</p>",
                         editor("menu"), path("collection", "menu"), "Delete collection", notice("collection-notice", "deleted"), state,
                         destructive=True, cancel="Keep it")

    k.group("unpublish-collection", "Unpublish a collection", "L2-114 L2-330", {st: unpublish(st) for st in ("default", "busy")},
            origin="collection", kind="dialog", na=no_input)
    k.group("delete-collection", "Delete a collection", "L2-114 L2-330", {st: delete(st) for st in ("default", "busy")},
            origin="collection", kind="dialog", na=no_input)

    # ---- Messages ----------------------------------------------------------------------------------------------------
    view = "../../pages/collection/default.html"
    k.messages("collection-notice", "Collection feedback", "L2-325 L2-330 L2-339", "collection", {
        "success": k.message(editor("dinosaurs", status="Published"), "Published · oggio.ca/c/dinosaur-days", "success", "View page", view),
        "changes": k.message(editor(), f"Published · oggio.ca/c/{COLLECTIONS['summer']['slug']}", "success", "View page", view),
        "info": k.message(editor("dinosaurs", status="Scheduled", live="Mon 15 Jun, 07:00"), "Scheduled for Mon 15 Jun, 07:00", "info"),
        "saved": k.message(editor(), "Draft saved"),
        "copied": k.message(editor(), "Link copied · oggio.ca/c/summer-by-the-water"),
        "test-sent": k.message(editor("email"), "Test email sent to priya@oggio.ca"),
        "unpublished": k.message(editor(status="Draft"), "Unpublished", "info"),
        "unscheduled": k.message(editor("scheduled", status="Draft"), "Schedule cancelled", "info"),
        "deleted": k.message(collections(keys=tuple(x for x in LISTED if x != "summer")), "Summer by the Water deleted", "info"),
        "danger": k.message(editor("unsaved"), "Couldn’t save. Try again.", "danger", "Try again", path("collection", "unsaved")),
    })


# ---- The collection page and what goes with it ---------------------------------------------------------------------
def register(g):
    screen, add, icon, note, P, D, N = g["screen"], g["add"], g["icon"], g["note"], g["P"], g["D"], g["N"]
    wordmark, welcome, dialog = g["wordmark"], g["welcome"], g["dialog"]
    g["ICONS"].update(ICONS)
    summer = COLLECTIONS["summer"]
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

    def carousel(c, n, title, keys):
        cid = f"c-{n}"
        cards = "".join(f"<li>{card(x)}</li>" for x in keys)
        return f'''<section class="carousel carousel--collection" aria-labelledby="{cid}">
  <div class="carousel__head">
    <h2 class="carousel__title" id="{cid}">{escape(title)}</h2><p class="carousel__note">{len(keys)}<span> events</span></p>
    <div class="carousel__tools"><span class="carousel__nav">
      <button class="carousel__btn" type="button" data-carousel-scroll="back" aria-label="Scroll {escape(title)} back" disabled>{icon("chevron-left")}</button>
      <button class="carousel__btn" type="button" data-carousel-scroll="forward" aria-label="Scroll {escape(title)} forward">{icon("chevron-right")}</button>
    </span></div>
  </div>
  <ul class="carousel__track">{cards}</ul>
</section>'''

    def featured(key, why):
        title, venue, *_ = EVENTS[key]
        return f'''<section class="collection-pick" aria-labelledby="pick-title">
  <div class="collection-pick__art">{photo(key)}</div>
  <div class="collection-pick__body">
    <p class="collection-pick__eyebrow">Our pick</p>
    <h2 class="collection-pick__title" id="pick-title">{escape(title)}</h2>
    <p class="collection-pick__why">{escape(why)}</p>
    <ul class="collection-pick__facts"><li>{icon("clock", "icon icon--sm")}{when(key)}</li><li>{icon("map-pin", "icon icon--sm")}{escape(venue)}</li></ul>
    <a class="btn btn--primary" href="{EVENT_PAGE}">See the event<span class="visually-hidden">: {escape(title)}</span></a>
  </div>
</section>'''

    def signup(c, heading, text, state="form", value=""):
        name = c["name"]
        often, inside = FREQ[c["emails"]][2], FREQ[c["emails"]][3]
        if state == "sent":
            return f'''<section class="signup-box" id="signup" aria-labelledby="signup-title">
  <div class="signup-box__done" role="status">{icon("mail-check", "icon signup-box__icon")}
    <h2 class="signup-box__title" id="signup-title" tabindex="-1">Check your inbox</h2>
    <p>We’ve sent a link to <b>{value}</b>. Tap it to confirm and you’ll get {name} updates — {inside}.</p></div>
</section>'''
        busy = state == "sending"
        error = {"invalid": "That email doesn’t look quite right.", "error": "Couldn’t sign you up. Try again."}.get(state, "")
        described = "signup-email-error signup-small" if error else "signup-small"
        go = "" if busy else f' data-mock-href="{P("collection", "signup-sending")}"'
        btn = (f'<button class="btn btn--accent" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Signing up…</button>' if busy else
               f'<button class="btn btn--accent" type="button"{go}>Sign up</button>')
        err = (f'<span class="field__error signup-box__error" id="signup-email-error" role="alert">{icon("alert-circle")}{error}</span>' if error else "")
        return f'''<section class="signup-box" id="signup" aria-labelledby="signup-title">
  <div class="signup-box__copy">
    <h2 class="signup-box__title" id="signup-title">{escape(heading)}</h2>
    <p>{escape(text)}</p>
    <p class="signup-box__when">{icon("mail", "icon icon--sm")}{often} · unsubscribe any time</p>
  </div>
  <form class="signup-box__form" novalidate>
    <div class="field"><label class="field__label" for="signup-email">Email</label>
      <div class="signup-box__row"><input class="input" id="signup-email" type="email" autocomplete="email" inputmode="email" placeholder="you@example.com"
        value="{value}" aria-describedby="{described}"{' aria-invalid="true"' if state == "invalid" else ""}{" readonly" if busy else ""}>{btn}</div>
      {err}</div>
    <p class="signup-box__small" id="signup-small">We’ll only email you about {name}. <a href="{PRIVACY}" target="_blank" rel="noopener">See our privacy notice.</a></p>
  </form>
</section>'''

    # Text on a solid chip, read once after the picture's alt text (L2-367).
    LABEL = '<div class="collection-hero__label"><span class="illustration-label"><span class="visually-hidden">, </span>Illustration</span></div>'

    def page(c=summer, *, member=False, emails=True, signup_state="form", value="", empty=False, preview=False, illustration=False):
        key = next(x for x, v in COLLECTIONS.items() if v is c)
        emails = emails and bool(c["emails"])
        count = 0 if empty else c["count"]
        hero_html = f'''<div class="collection-hero">
  {hero(key, "collection-hero__img")}{LABEL if illustration else ""}
  <div class="collection-hero__band">
    <p class="collection-hero__count">Collection · {count} events</p>
    <h1 class="collection-hero__title">{escape(c["name"])}</h1>
    <p class="collection-hero__tagline">{escape(c["tagline"])}</p>
  </div>
</div>'''
        share = f'<button class="btn btn--sm" type="button" data-mock-href="{D("collection-share")}">{icon("share")}Share</button>'
        anchor = "#signup" if signup_state == "sent" else "#signup-email"
        updates = f'<a class="btn btn--sm btn--accent" href="{anchor}">{icon("mail")}Get updates</a>' if emails else ""
        intro = f'<div class="collection-intro"><p>{escape(c["intro"])}</p><div class="cluster">{share}{updates}</div></div>'
        parts = ""
        for n, sec in enumerate(c["sections"], 1):
            kind = sec[0]
            if empty and kind != "signup":
                continue
            if kind == "featured":
                parts += featured(sec[1], sec[2])
            elif kind == "carousel":
                parts += carousel(c, n, sec[1], events_of(c, sec[2], sec[3]))
            elif kind == "text":
                parts += f'<section class="collection-text" aria-labelledby="t-{n}"><h2 id="t-{n}">{escape(sec[1])}</h2><p>{escape(sec[2])}</p></section>'
            elif emails:
                if empty:
                    parts += (f'<section class="empty empty--compact collection-none">{icon("calendar", "icon empty__icon")}'
                              f'<h2 class="empty__title">Nothing’s coming up in {escape(c["name"])} right now.</h2>'
                              '<p class="empty__text">New dates are added as they’re announced.</p></section>')
                parts += signup(c, sec[1], sec[2], signup_state, value)
        if empty and not emails:
            parts += (f'<section class="empty empty--compact collection-none"><h2 class="empty__title">Nothing’s coming up in {escape(c["name"])} right now.</h2>'
                      '<p class="empty__text">New dates are added as they’re announced.</p></section>')
        banner = ""
        if preview:
            banner = (f'<aside class="preview-banner" aria-label="Preview">{icon("eye")}<p><b>Preview · not published · only Oggio admins can see this</b></p>'
                      f'<a class="btn btn--sm" href="../../pages/admin-collection/dinosaurs.html">Back to the editor</a></aside>')
        foot = (f'<footer class="collection-foot"><p><code>oggio.ca/c/{c["slug"]}</code></p>'
                f'<p>Chosen by the Oggio team. Updated {c["updated"]}. <a href="{P("collections-page")}">See all collections</a></p></footer>')
        return f'''{banner}<div class="collection-page">
{top(member)}
<main id="main" class="collection">
{hero_html}
<div class="collection-body">
{intro}
<div class="collection-sections">{parts}</div>
{foot}
</div>
</main>
</div>'''

    def gone(member):
        action = (f'<a class="btn btn--primary" href="{P("today")}">Back to today</a>' if member else
                  f'<a class="btn btn--primary" href="{P("explore")}">See what’s on</a>')
        return f'''<div class="collection-page">
{top(member)}
<main id="main" class="collection collection--gone">
  <section class="empty">
    <span class="empty__icon">{icon("layers")}</span>
    <h1 class="empty__title">This collection isn’t available</h1>
    <p class="empty__text">It may not be published yet, or it’s been retired. Have a look at what’s on near you instead.</p>
    <div class="empty__actions">{action}</div>
  </section>
</main>
</div>'''

    def waiting():
        rows = g["carousel_skeleton"]() * 2
        return f'''<div class="collection-page">
{top(True)}
<main id="main" class="collection" aria-busy="true">
  <h1 class="visually-hidden">Collection</h1>
  <p class="visually-hidden" role="status">Loading…</p>
  <div aria-hidden="true"><div class="collection-hero collection-hero--waiting"><span class="skeleton"></span></div>
    <div class="collection-body">
    <div class="collection-sections">{rows}</div></div></div>
</main>
</div>'''

    def failed():
        return f'''<div class="collection-page">
{top(True)}
<main id="main" class="collection collection--gone">
  <h1 class="visually-hidden">Collection</h1>
  {g["page_error"]("Couldn’t load this collection", "Check your connection and try again.",
                   f'<a class="btn btn--primary" href="{P("collection")}">Try again</a>')}
</main>
</div>'''

    states = ["default", "member", "emails-off", "signup-sending", "signup-sent", "signup-invalid", "signup-error", "unavailable",
              "unavailable-member", "preview", "loading", "empty", "error", "illustration"]
    screen("collection", "page", "Collection", states, route="/c/:slug", opens_from="collection-email",
           reqs="L2-332 L2-333 L2-334 L2-335 L2-340 L2-342 L2-343 L2-367 " + shared)
    cards = note("A card and See the event open the event’s own page. The arrow on a card opens the organiser’s listing (L2-300).",
                 "bottom: 6rem; right: 1rem;")
    add("collection", "default", "A visitor’s view: the wordmark and Get your picks, the hero, the introduction, the team’s sections and the signup box.",
        page(), cards)
    add("collection", "member", "A household that has finished setup gets Today to go back. Nothing else differs.", page(member=True))
    add("collection", "emails-off", "Email updates are off: no signup box and no Get updates.", page(emails=False))
    add("collection", "signup-sending", "Signing up: the button waits and a second press does nothing.",
        page(signup_state="sending", value="alex@example.com"))
    add("collection", "signup-sent", "The box says to check the inbox. The answer is the same for any address.",
        page(signup_state="sent", value="alex@example.com"))
    add("collection", "signup-invalid", "The address has no dot in its domain, so nothing is sent.",
        page(signup_state="invalid", value="alex@example"))
    add("collection", "signup-error", "The server failed or took longer than 10 seconds. The address stays.",
        page(signup_state="error", value="alex@example.com"))
    add("collection", "unavailable", "A draft, a retired collection or an unknown link: 404, and a way to what’s on.", gone(False))
    add("collection", "unavailable-member", "The same for a household that has finished setup.", gone(True))
    add("collection", "preview", "The admin’s preview of a draft, on the admin host only.", page(COLLECTIONS["dinosaurs"], preview=True))
    add("collection", "loading", "Opened from inside the app: placeholders of the hero and two carousels.", waiting())
    add("collection", "empty", "Every section has nothing to show. The signup box stays.", page(empty=True),
        note("Shown as if every event in the collection had ended.", "bottom: 6rem; right: 1rem;"))
    add("collection", "error", "Opened from inside the app, and the collection could not be fetched.", failed())
    add("collection", "illustration", "The hero was generated, so it carries “Illustration” at the top left, in line with the page and clear of the name.",
        page(illustration=True),
        note("The label is text on a solid chip, not part of the picture. A screen reader reads it once, after the alt text (L2-367).",
             "top: 5rem; right: 1rem;"))

    # ---- Collections landing page (L2-384) ---------------------------------------------------------------------------
    screen("collections-page", "page", "Collections", ["default", "member", "loading", "empty", "error"], route="/collections",
           opens_from="collection", reqs="L2-384 L2-343 L2-367 " + shared)
    # Published collections only, the one updated most recently first (L2-384 criterion 2). Places to eat are counted as
    # events are (L2-383).
    PLACES = {"summer": 3, "rainy": 2, "free": 0}
    LIVE = [k for k in ("summer", "rainy", "free") if COLLECTIONS[k]["status"] == "Published"]

    def counts(k, light=False):
        c = COLLECTIONS[k]
        bits = [f'<span>{c["count"]} events</span>']
        if PLACES[k]:
            bits.append(f'<span>{PLACES[k]} places to eat</span>')
        if c["emails"] and c["subs"] != "0":
            bits.append(f'<span>{icon("mail", "icon icon--sm")} {c["subs"]} following</span>')
        return f'<span class="collections-counts{" collections-counts--light" if light else ""}">{"".join(bits)}</span>'

    def lead(k):
        c = COLLECTIONS[k]
        return f'''<a class="collections-lead" href="{P("collection")}">
  {hero(k, "collections-lead__img", alt=c["alt"])}
  <span class="collections-lead__band"><span class="collections-lead__eyebrow">Updated {c["updated"]}</span>
    <span class="collections-lead__title">{escape(c["name"])}</span>
    <span class="collections-lead__tagline">{escape(c["tagline"])}</span>{counts(k, True)}</span>
</a>'''

    def tile(k):
        c = COLLECTIONS[k]
        return f'''<li><a class="collections-card" href="{P("collection")}">
  {hero(k, "collections-card__img", alt="")}
  <span class="collections-card__title">{escape(c["name"])}</span>
  <span class="collections-card__tagline">{escape(c["tagline"])}</span>{counts(k)}</a></li>'''

    INTRO_LANDING = "Themed sets of things to do and places to eat, kept up to date by the Oggio team. Follow one and we’ll email you when there’s something new."

    def landing(member, body, busy=False):
        return f'''<div class="collection-page">
{top(member)}
<main id="main" class="collection collections-landing"{' aria-busy="true"' if busy else ""}>
  <div class="collection-body">
    <h1 class="collections-landing__title">Collections</h1>
    <p class="collections-landing__lede">{INTRO_LANDING}</p>
    {body}
  </div>
</main>
</div>'''

    def listing(member):
        return landing(member, lead(LIVE[0]) + f'<ul class="collections-grid">{"".join(tile(k) for k in LIVE[1:])}</ul>')

    def waiting_list():
        card = '<li aria-hidden="true"><span class="skeleton collections-card__img"></span><span class="skeleton skeleton--text"></span></li>'
        return landing(True, '<p class="visually-hidden" role="status">Loading…</p><div aria-hidden="true"><span class="skeleton collections-lead__img"></span></div>'
                       f'<ul class="collections-grid">{card * 2}</ul>', busy=True)

    add("collections-page", "default", "A visitor’s view: the wordmark and Get your picks, the collection updated most recently as a lead, the rest as cards.",
        listing(False), note("Only published collections show. A draft, a scheduled or an unpublished one never does (L2-384).", "bottom: 6rem; right: 1rem;"))
    add("collections-page", "member", "A household that has finished setup gets Today to go back. Nothing else differs.", listing(True))
    add("collections-page", "loading", "Opened from inside the app: a placeholder of the lead and two cards.", waiting_list())
    add("collections-page", "empty", "No collection is published yet: a calm message and a way to what’s on.", landing(True,
        f'''<section class="empty"><span class="empty__icon">{icon("layers")}</span>
    <h2 class="empty__title">No collections yet</h2>
    <p class="empty__text">The Oggio team is putting the first ones together. Have a look at what’s on near you in the meantime.</p>
    <div class="empty__actions"><a class="btn btn--primary" href="{P("today")}">Back to today</a></div></section>'''))
    add("collections-page", "error", "The list could not be fetched. Try again reloads it.", landing(True, g["page_error"](
        "Couldn’t load collections", "Check your connection and try again.", f'<a class="btn btn--primary" href="{P("collections-page")}">Try again</a>')))

    # ---- Share this collection (L2-334): the event page's share sheet (L2-297) --------------------------------------
    inert, toast_region, toast = g["inert"], g["toast_region"], g["toast"]
    NEW_TAB = '<span class="visually-hidden"> (opens in a new tab)</span>'
    OUT = 'target="_blank" rel="noopener noreferrer"'
    NO_FORM = "The sheet sends nothing and has no field to fill in: the link is read-only."
    screen("collection-share", "dialog", "Share this collection", ["default", "copied", "blocked"], opens_from="collection",
           reqs="L2-334 L2-297 L2-343 L2-080 L2-081 L2-087 L2-088 L2-089", na={"busy": NO_FORM, "invalid": NO_FORM})
    address = f"oggio.ca/c/{summer['slug']}"
    text = f"{summer['name']} — {summer['tagline']}"
    body = quote(f"{text}\nhttps://{address}")

    def sheet(state="default"):
        copied, blocked = state == "copied", state == "blocked"
        back = P("collection")
        copy = (f'<button class="btn btn--sm share-sheet__copy share-sheet__copy--done" type="button">{icon("check")}Copied</button>' if copied else
                f'<button class="btn btn--primary btn--sm share-sheet__copy" type="button" data-mock-href="{D("collection-share", "copied")}">Copy</button>')
        help_ = '<p class="field__help" id="link-help">Anyone with the link can see this page. They don’t need an account.</p>'
        if blocked:
            help_ = f'<p class="field__error" id="link-blocked" role="alert">{icon("alert-circle")}Press Ctrl+C or ⌘C to copy</p>' + help_
        described = "link-blocked link-help" if blocked else "link-help"
        html = f'''{inert(page())}
<div class="backdrop"></div>
<div class="dialog" role="dialog" aria-modal="true" aria-labelledby="dlg-title" data-dismiss-on-escape data-dismiss-href="{back}">
  <div class="dialog__panel share-sheet">
    <div class="dialog__header">
      <h2 class="dialog__title" id="dlg-title">Share this collection</h2>
      <button class="btn btn--ghost btn--icon" type="button" aria-label="Close" data-mock-href="{back}">{icon("x")}</button>
    </div>
    <div class="dialog__body">
      <div class="share-sheet__preview">
        {hero("summer", alt="")}
        <p class="share-sheet__site">oggio.ca</p>
        <p class="share-sheet__title">{summer["name"]}</p>
        <p class="share-sheet__line">{summer["tagline"]} · {summer["count"]} events</p>
      </div>
      <div class="field">
        <label class="field__label" for="collection-link">Link</label>
        <div class="share-sheet__link"><input class="input" id="collection-link" type="text" readonly value="{address}" aria-describedby="{described}"{" autofocus" if blocked else ""}>{copy}</div>
        {help_}
      </div>
      <ul class="share-sheet__ways">
        <li><a class="share-sheet__way" href="https://wa.me/?text={body}" {OUT}>{icon("message-circle")}WhatsApp{NEW_TAB}</a></li>
        <li><a class="share-sheet__way" href="mailto:?subject={quote(summer["name"])}&amp;body={body}">{icon("mail")}Email</a></li>
        <li><button class="share-sheet__way" type="button">{icon("more-horizontal")}More</button></li>
      </ul>
    </div>
  </div>
</div>'''
        return html + (toast_region(toast("success", "Link copied")) if copied else "")
    add("collection-share", "default", "The event page’s share sheet with the collection’s preview card, its link with Copy, and three other ways to send it.",
        sheet(), note("A bottom sheet below MD, centred from MD. “More” shows only where the device has its own share menu (L2-297).", "top: 1rem; right: 1rem;"))
    add("collection-share", "copied", "Copy worked: the button reads “Copied” and a toast is announced once.", sheet("copied"),
        note("The sheet closes as the toast appears. This shows the moment between (L2-297).", "top: 1rem; right: 1rem;"))
    add("collection-share", "blocked", "The browser refused the clipboard: the link is selected and the keys to copy it show under it.", sheet("blocked"))

    # ---- The emails (L2-335, L2-336, L2-338) -------------------------------------------------------------------------
    tones = {t: "An email someone receives. It has no outcome of its own." for t in ("info", "success", "warning", "danger")}
    screen("collection-email", "notification", "Collection emails", ["default", "generated", "confirm"], opens_from="collection",
           reqs="L2-335 L2-336 L2-338 L2-340", na=tones)
    mailing = "Oggio · Mailing address from the deployment’s settings"

    logo = f'<a class="email__logo email__logo--collection" href="https://oggio.ca" aria-label="Oggio">{wordmark()}</a>'

    def mail(subject, body, foot, **kw):
        return g["email"]("Collection email", escape(subject), body, (*foot, mailing), to="alex@example.com", address="collections@oggio.ca", light=True, **kw)

    def update(headline, intro):
        items = "".join(f'''<li><img class="email__photo" src="../../assets/carousels/{EVENTS[x][7]}.jpg" alt="{escape(EVENTS[x][0])}">
  <p class="email__when">{when(x, upper=True)}</p><h3 class="email__event">{escape(EVENTS[x][0])}</h3>
  <p class="email__where">{escape(EVENTS[x][1])} · {EVENTS[x][5]}</p>
  <a class="email__more" href="{EVENT_PAGE}">See the event<span class="visually-hidden">: {escape(EVENTS[x][0])}</span></a></li>''' for x in NEW)
        body = f'''<a class="email__hero" href="{P("collection")}">{hero("summer")}</a>
  <p class="email__name">{summer["name"]}</p>
  <h2 class="email__title">{escape(headline)}</h2>
  <p class="email__lead">{escape(intro)}</p>
  <ul class="email__list email__list--events">{items}</ul>
  <a class="btn btn--accent btn--block" href="{P("collection")}">See all {summer["count"]} in {summer["name"]}</a>
  <div class="email__about"><p>Want one good thing picked for your family every day?</p><a href="{P("welcome")}">Try Oggio, free</a></div>'''
        foot = (f'You’re getting this because you signed up for {summer["name"]} updates ({FREQ["weekly"][3]}).',
                f'<a href="{P("unsubscribe", "collection")}">Unsubscribe from {summer["name"]}</a> · <a href="{P("unsubscribe", "share-all")}">Stop all Oggio emails</a>')
        return mail(f"3 new in {summer['name']}", body, foot, preheader=escape(intro.split(". ")[0].rstrip(".") + "."), card="email__card--update",
                    logo=f'<div class="email__top">{logo}<a href="{P("collection")}">View in browser</a></div>')

    add("collection-email", "default", "An update with the team’s headline and intro: three new events, See all, and the way to Oggio.",
        update("Three new ways to cool off", "Petrie Island opens for the season, and there’s a sandcastle contest at Britannia. Here’s what’s new by the water."),
        note("Light in both themes, as the share email is (L2-336).", "top: 1rem; right: 1rem;"))
    add("collection-email", "generated", "No headline was written: the subject is the headline and the tagline is the intro.",
        update(f"3 new in {summer['name']}", summer["tagline"]))
    link = "https://oggio.ca/c/summer-by-the-water/confirm?t=gK7Yw2…"
    confirm_body = f'''<h2 class="email__title">One tap and you’re in</h2>
  <p class="email__lead">Someone — hopefully you — asked for <b>{summer["name"]}</b> updates at this address. Confirm and we’ll email you {FREQ["weekly"][3]}.</p>
  {hero("summer", "email__photo email__photo--wide")}
  <a class="btn btn--accent btn--block" href="{P("collection-confirm")}">Confirm my email</a>
  <p class="email__address">{link}</p>
  <p class="email__rules email__rules--small">Didn’t sign up? Ignore this email and you won’t hear from us. The link works for 7 days.</p>'''
    add("collection-email", "confirm", "The confirmation email. Nothing else is sent until the address is confirmed.",
        mail(f"Confirm your {summer['name']} updates", confirm_body, (), logo=logo))

    # ---- Confirm (L2-335 criteria 10 to 12) --------------------------------------------------------------------------
    screen("collection-confirm", "page", "Confirm collection updates", ["default", "loading", "done", "expired", "error"],
           route="/c/:slug/confirm", opens_from="collection-email", reqs="L2-335 L2-340 " + shared,
           na={"empty": "The page confirms one signup; there is no list to be empty."})
    name = summer["name"]
    ask_title = f'<h1 class="welcome__title">Confirm your {name} updates</h1>'
    not_you = '<p class="welcome__lead">Not you? Close this page and nothing changes.</p>'
    yes = f'<button class="btn btn--primary btn--lg btn--block" type="button" data-mock-href="{P("collection-confirm", "done")}">Confirm</button>'
    add("collection-confirm", "default", "Opening the link changes nothing, so a mail scanner subscribes nobody.", welcome(ask_title + not_you, yes, sample=False))
    add("collection-confirm", "loading", "Confirming: the button waits.", welcome(ask_title + not_you,
        f'<button class="btn btn--primary btn--lg btn--block" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Confirming…</button>'
        '<p class="visually-hidden" role="status">Confirming…</p>', sample=False))
    add("collection-confirm", "done", "Confirmed. Confirming again shows the same.", welcome(
        f'<h1 class="welcome__title" tabindex="-1">You’re in</h1><p class="welcome__lead">We’ll email you {FREQ["weekly"][3]} with what’s new in {name}.</p>',
        f'<a class="btn btn--primary btn--lg btn--block" href="{P("collection")}">See the collection</a>', sample=False))
    add("collection-confirm", "expired", "Expired, tampered with or gone: the page reveals nothing more.", welcome(
        f'<h1 class="welcome__title">This link has expired</h1><p class="welcome__lead">Sign up again on the <a href="{P("collection")}">{name} page</a>.</p>',
        "", sample=False))
    trouble = (f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}<div class="alert__body">'
               '<p>Couldn’t confirm. Try again.</p></div></div>')
    add("collection-confirm", "error", "The server failed. Nothing changed, and Confirm can be tried again.",
        welcome(trouble + ask_title + not_you, yes, sample=False))

    # ---- Stop one collection's emails (L2-338) -----------------------------------------------------------------------
    add("unsubscribe", "collection", "From an update’s footer: one collection. Opening the page changes nothing.", welcome(
        f'<h1 class="welcome__title">Stop {name} emails?</h1><p class="welcome__lead">You’ll stop getting {name} updates. Other Oggio emails don’t change.</p>',
        f'<a class="btn btn--primary btn--lg btn--block" href="{P("unsubscribe", "collection-done")}">Stop emails</a>'
        f'<a class="btn btn--ghost btn--block" href="{P("collection")}">Keep them</a>', sample=False))
    add("unsubscribe", "collection-done", "That collection’s emails are stopped and the address is deleted.", welcome(
        f'<h1 class="welcome__title" tabindex="-1">You won’t get {name} emails any more</h1>'
        f'<p class="welcome__lead">Changed your mind? <a href="{P("collection")}">Sign up again on the collection page.</a></p>',
        f'<a class="btn btn--primary btn--lg btn--block" href="{P("welcome")}">Open Oggio</a>', sample=False))
