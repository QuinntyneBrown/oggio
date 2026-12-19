"""Offline Oggio Admin scenarios from Magic Patterns. The public app uses a different catalog."""
from dataclasses import dataclass
from html import escape

import score as S


@dataclass(frozen=True)
class Event:
    key: str
    title: str
    day: str
    time: str
    venue: str
    organiser: str
    images: tuple[str, ...]
    draft: bool = False
    cost: str = "Check price"

    @property
    def issue(self):
        if not self.images:
            return "No images"
        count = sum(not ALT[img] for img in self.images)
        return f"{count} missing alt text" if count else ""

    @property
    def blocked(self):
        if not self.images:
            return "Needs a cover image"
        if self.draft:
            return "Draft — publish it first"
        return "" if ALT[self.images[0]] else "Cover needs alt text"


EVENTS = [
    Event("seashore", "Seashore safari with the Sea Life Trust", "Sat 14 Jun", "11:00 – 12:30",
          "Hove Lagoon", "Sussex Wildlife Trust", ("s1", "s2", "s3")),
    Event("printmaking", "Family print workshop at Hove Museum", "Sat 14 Jun", "14:00 – 15:30",
          "Hove Museum & Art Gallery", "Brighton & Hove Museums", ("p1", "p2")),
    Event("dino", "Dinosaur trail at Stanmer Park", "Sun 15 Jun", "11:45 – 14:00",
          "Stanmer Park", "Stanmer Trust", ("d1", "d2")),
    Event("bats", "Twilight bat walk", "Tue 17 Jun", "20:30 – 21:45",
          "Preston Park", "Brighton Bat Group", ("b1",)),
    Event("lego", "Storytime & Lego club", "Wed 18 Jun", "16:00 – 17:00",
          "Jubilee Library", "Brighton & Hove Libraries", ("l1",), True),
    Event("cinema", "Outdoor cinema on the lawns", "Fri 20 Jun", "19:30 – 22:00",
          "Hove Lawns", "Screen on the Green", ("c1",)),
    Event("beach", "Family beach clean", "Sat 21 Jun", "10:00 – 11:30",
          "West Pier, Brighton", "Surfers Against Sewage", ("bc1",)),
    Event("farm", "Feeding time at the city farm", "Sun 22 Jun", "10:00 – 12:00",
          "Stanmer City Farm", "Stanmer City Farm", ("f1",)),
    Event("lanterns", "Midsummer lantern parade", "Sat 28 Jun", "19:00 – 20:30",
          "Hove Park", "Same Sky", (), True),
]
CONCERT = Event("original", "Charlie Brown Christmas", "Sat 19 Dec", "2:00 PM – 3:30 PM",
                "Hugh’s Room Live, Toronto", "Sullivan-Parker-Kettlewell Trio", ("concert",), cost="From $16.37")
ALT = {
    "concert": "A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live",
    "s1": "A family exploring rock pools with a guide",
    "s2": "A child holding a shore crab over a rock pool",
    "s3": "",
    "p1": "Children printing with paint at a museum table",
    "p2": "Dinosaur lino prints drying on a line above the table",
    "d1": "Families walking the woodland dinosaur trail",
    "d2": "A boy pointing at a triceratops sculpture",
    "b1": "A family with a torch on a park path at dusk",
    "l1": "",
    "c1": "Families on blankets watching a big screen by the sea",
    "bc1": "Parents and children picking litter on the pebble beach",
    "f1": "A little girl feeding a goat through a fence",
    "g1": "Families with buckets exploring a pebble beach beside the pier",
}
# Image generation (L2-363 to L2-365). The mocks show Admin with generation set up.
GENERATED = "g1"  # the option Priya adds to Seashore safari; the file is one of the design's photos
SHOTS = {False: ("admin/bc1", "collections/summer"), True: ("admin/s3", "admin/bc1")}  # the two options: event, hero
HERO_ALT = "Families wading in shallow water below white cliffs under an open sky"
LIVE, DINO = EVENTS[0], EVENTS[2]
READY = [event for event in EVENTS if not event.blocked]
ALTERNATIVES = [event for event in READY if event != LIVE]
TEAM = [
    ("Priya Shah", "priya@oggio.ca", "Owner", "Now"),
    ("Tom Okafor", "tom@oggio.ca", "Editor", "2 hours ago"),
    ("Ellie Marsh", "ellie@oggio.ca", "Editor", "3 days ago"),
    ("Josh Bennett", "josh@oggio.ca", "Invited", "Invited 1 Jun"),
]
NAV = [("events", "Events", "images"), ("restaurants", "Restaurants", "utensils"), ("sources", "Sources", "refresh"), ("carousels", "Carousels", "rows"),
       ("collections", "Collections", "layers"), ("tags", "Tags", "tag"), ("home-page", "Home page", "home"), ("admins", "Admins", "users")]
PHONE = ("events", "carousels", "collections", "home-page")  # the rest sit under More below 768 px (L2-325)


def image(key, alt=""):
    asset = {"concert": "charlie-brown-christmas", GENERATED: SHOTS[False][0]}.get(key, "admin/" + key)
    return f'<img src="../../assets/{asset}.jpg" alt="{escape(alt)}">'


def path(sid, state="default", folder="pages"):
    return f"../../{folder}/admin-{sid}/{state}.html"


def modal(sid, state="default"):
    return path(sid, state, "dialogs")


def notice(sid, state):
    return path(sid, state, "notifications")


def button(text, target="", cls="btn btn--primary", attrs=""):
    go = f' data-mock-href="{target}"' if target else ' disabled'
    return f'<button type="button" class="{cls}"{go}{attrs}>{text}</button>'


def avatar(initials="PS", muted=False):
    return f'<span aria-hidden="true" class="adm-avatar{" adm-avatar--muted" if muted else ""}">{initials}</span>'


def flag(text, tone=""):
    return f'<span class="adm-flag {tone}">{text}</span>'


def summary(title, desc, action="", badges=""):
    return (f'<div class="page-head adm-heading"><div>{badges}<h1>{title}</h1>'
            f'<p class="text-muted">{desc}</p></div>{action}</div>')


def register(screen, add, icons, icon, wordmark, appearance, dialog, toast_region, toast):
    import collection
    icons.update(collection.ICONS)
    import swipe
    icons.update(swipe.ICONS)
    icons.update({
        "images": '<rect x="6" y="2" width="16" height="16" rx="3"/><path d="M2 7v13a2 2 0 0 0 2 2h13M6 16l4-4 2 2 6-6 4 4"/><circle cx="11" cy="7" r="1"/>',
        "image-off": '<path d="m2 2 20 20M8 3h10a3 3 0 0 1 3 3v10M3 6v12a3 3 0 0 0 3 3h12M3 17l5-5 4 4 2-2M17 11l4 4"/>',
        "rss": '<path d="M4 11a9 9 0 0 1 9 9M4 4a16 16 0 0 1 16 16"/><circle cx="5" cy="19" r="1"/>',
        "bookmark": '<path d="m19 21-7-4-7 4V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2z"/>',
        "bookmark-plus": '<path d="m19 21-7-4-7 4V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2zM12 7v6M9 10h6"/>',
        "sliders": '<path d="M3 5h8m4 0h6M3 12h4m4 0h10M3 19h10m4 0h4M13 3v4M9 10v4M15 17v4"/>',
        "code": '<path d="m16 18 6-6-6-6M8 6l-6 6 6 6"/>',
        "sort": '<path d="m3 16 4 4 4-4M7 20V4m14 4-4-4-4 4m4-4v16"/>',
        "play": '<path d="M6 3.5v17L20 12z"/>',
        "pause": '<rect x="6" y="4" width="4" height="16" rx="1"/><rect x="14" y="4" width="4" height="16" rx="1"/>',
        "search": '<circle cx="10" cy="10" r="7"/><path d="m15 15 6 6"/>',
        "more": '<path d="M5 12h.01M12 12h.01M19 12h.01" stroke-width="3"/>',
        "phone": '<rect x="6" y="2" width="12" height="20" rx="2"/><path d="M11 18h2"/>',
        "sign-out": '<path d="M10 3H4v18h6M9 12h12m-5-5 5 5-5 5"/>',
        "user-plus": '<circle cx="8" cy="7" r="4"/><path d="M1 21v-2a4 4 0 0 1 4-4h6a4 4 0 0 1 4 4v2M16 9h7M19.5 5.5v7"/>',
        "star": '<path d="m12 2 3.2 6.4 6.8 1-5 5 1.2 7-6.2-3.3-6.2 3.3 1.2-7-5-5 6.8-1z"/>',
        "upload": '<path d="M12 16V3m-5 5 5-5 5 5M3 15v4a2 2 0 0 0 2 2h14a2 2 0 0 0 2-2v-4"/>',
        "cpu": '<rect x="5" y="5" width="14" height="14" rx="2"/><rect x="9" y="9" width="6" height="6" rx="1"/><path d="M9 2v3m6-3v3M9 19v3m6-3v3M2 9h3m-3 6h3m14-6h3m-3 6h3"/>',
        "user-check": '<circle cx="9" cy="7" r="4"/><path d="M2 21v-2a4 4 0 0 1 4-4h6a4 4 0 0 1 4 4v2m0-10 2 2 4-4"/>',
        "trending-down": '<path d="m22 17-8.5-8.5-5 5L2 7"/><path d="M16 17h6v-6"/>',
        "undo": '<path d="M9 14 4 9l5-5"/><path d="M4 9h10.5a5.5 5.5 0 0 1 0 11H11"/>',
        "gauge": '<path d="m12 14 4-4"/><path d="M3.3 19a10 10 0 1 1 17.4 0"/>',
        "rows": '<rect x="2" y="4" width="8" height="6" rx="1.5"/><rect x="14" y="4" width="8" height="6" rx="1.5"/><rect x="2" y="14" width="8" height="6" rx="1.5"/><rect x="14" y="14" width="8" height="6" rx="1.5"/>',
        "utensils": '<path d="M4 3v7a3 3 0 0 0 3 3v8M7 3v7M10 3v7a3 3 0 0 1-3 3M17 21V3c-2 1-4 4-4 8 0 2 1 3 4 3"/>',
        "eye-off": '<path d="m2 2 20 20M6.7 6.7C3.8 8.5 2 12 2 12s3.6 7 10 7c2 0 3.700-.6 5.200-1.500M9.900 5.200C10.600 5.100 11.300 5 12 5c6.400 0 10 7 10 7s-.8 1.500-2.200 3"/>',
        "lock": '<rect x="4" y="11" width="16" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
        "trash": '<path d="M3 6h18M8 6V4h8v2M6 6l1 14h10l1-14"/>',
        "eye": '<path d="M2 12s3.600-7 10-7 10 7 10 7-3.600 7-10 7S2 12 2 12z"/><circle cx="12" cy="12" r="3"/>',
        "arrow-up": '<path d="m5 12 7-7 7 7M12 19V5"/>',
        "arrow-down": '<path d="m19 12-7 7-7-7M12 5v14"/>',
        "pause": '<rect x="6" y="4" width="4" height="16" rx="1"/><rect x="14" y="4" width="4" height="16" rx="1"/>',
        "tag": '<path d="M12.6 2.6A2 2 0 0 0 11.200 2H4a2 2 0 0 0-2 2v7.200a2 2 0 0 0 .6 1.400l8.700 8.700a2.400 2.400 0 0 0 3.400 0l6.600-6.600a2.400 2.400 0 0 0 0-3.400z"/><circle cx="7.500" cy="7.500" r=".5" fill="currentColor"/>',
    })

    def group(sid, title, code, variants, *, route="", origin="", kind="page", na=None):
        reqs = "L2-078 L2-082 L2-083 L2-087 L2-088 L2-089 L2-109 " + code
        if route:
            reqs += " L2-119"
        screen("admin-" + sid, kind, "Admin · " + title, list(variants),
               route=route, opens_from="admin-" + origin if origin else None, reqs=reqs, na=na)
        for name, content in variants.items():
            content, notes = content if isinstance(content, tuple) else (content, "")
            content = "\n".join(line for line in content.splitlines() if line.strip())
            add("admin-" + sid, name, f"Oggio Admin · {title} · {name.replace('-', ' ')}", content, notes)

    def i(name):
        return icon(name, "icon icon--sm")

    def brand(size=""):
        return f'<span class="adm-logo">{wordmark(size)}{flag("Admin", "adm-ink")}</span>'

    def account(phone, opened, editor):
        name, email, _, _ = TEAM[1 if editor else 0]
        initials = "TO" if editor else "PS"
        who = "" if phone else f'<span><b>{name}</b> <small>{email}</small></span>'
        theme = appearance(True).replace('name="appearance-rail"', 'name="appearance-phone"') if phone else ""
        return f'''<details class="adm-account"{" open" if opened else ""}>
  <summary aria-label="{initials} {name} {email}, Account">{avatar(initials)} {who}</summary>
  <div class="adm-menu"><p>Signed in with Google<br><b>{email}</b></p>{theme}
    {button(i("sign-out") + "Sign out", path("sign-in", "signed-out"), "adm-option")}
  </div>
</details>'''

    def shell(active, body, *, opened=False, footer="", editor=False, more=False):
        links = {}
        for sid, title, symbol in NAV:
            current = ' aria-current="page"' if sid == active or sid == active[:len(sid)] else ""
            links[sid] = f'<a href="{path(sid)}"{current}>{icon(symbol)}{title}</a>'
        bottom = "".join(f"<li>{links[sid]}</li>" for sid in PHONE)
        rest = [sid for sid, _, _ in NAV if sid not in PHONE]
        inside = any('aria-current' in links[sid] for sid in rest)
        bottom += (f'<li><details class="adm-navmore"{" open" if more else ""}><summary{" data-current" if inside else ""}>'
                   f'{icon("more")}More</summary><div class="adm-menu">{"".join(links[sid] for sid in rest)}</div></details></li>')
        return f'''<div class="app adm">
  <aside class="app__side">
    <div class="app__brand">{brand("lg")}</div>
    <nav class="side-nav" aria-label="Admin">{"".join(links.values())}</nav>
    <div class="app__household">{appearance(True)}{account(False, opened, editor)}</div>
  </aside>
  <div class="app__body">
    <header class="app__top">{brand()}{account(True, opened, editor)}</header>
    <main id="main" class="app__main">{body}</main>{footer}
  </div>
  <nav class="bottom-nav" aria-label="Admin"><ul>{bottom}</ul></nav>
</div>'''

    def alert(text, symbol="alert-circle"):
        return f'<p class="adm-alert" role="alert">{i(symbol)}<span>{text}</span></p>'

    def empty(title, explanation, action, symbol="image-off"):
        return (f'<div class="empty"><span class="empty__icon">{icon(symbol)}</span>'
                f'<h2 class="empty__title">{title}</h2><p class="text-muted">{explanation}</p>{action}</div>')

    def retry(what, sid):
        return empty(f"Couldn’t load {what}.", "Check your connection and try again.",
                     button("Try again", path(sid), "btn"), "wifi-off")

    def skeleton(n=6):
        row = ('<div class="adm-placeholder"><span class="skeleton skeleton--row"></span>'
               '<div><div class="skeleton skeleton--text"></div><div class="skeleton skeleton--text"></div></div></div>')
        return f'<p class="sr-only" role="status">Loading…</p><div aria-hidden="true">{row*n}</div>'

    import sources
    sources.register(group, shell, skeleton, icon, empty, retry, dialog, lambda text: toast_region(toast("success", text)))
    import add_event
    add_event.register(group, shell)
    import restaurants_admin
    restaurants_admin.register(group, shell, skeleton, icon, empty, retry)
    import tags
    tags.register(group, shell, skeleton, icon, empty, retry, lambda text: toast_region(toast("success", text)), dialog)
    import imports
    imports.register(group, shell, icon, dialog, toast_region, toast)

    def sign_in(state):
        denied, busy = state == "denied", state == "signing-in"
        google = '<img width="20" height="20" alt="" src="../../assets/admin/google.svg">'
        title = "This account isn’t an admin" if denied else "Sign in to manage Oggio"
        text = ("<b>sam.porter@example.com</b> signed in with Google, but it isn’t on the Oggio admin list. "
                "Ask an owner to add you, or use your work account." if denied else
                "Event images and the home page pick, for the Oggio team. Use the Google account on your invitation.")
        label = "Use another Google account" if denied else "Continue with Google"
        control = button(google + label, path("sign-in") if denied else path("events"), "btn btn--block")
        if busy:
            control = '<span role="status">' + button(i("loader") + "Waiting for Google…", cls="btn btn--block") + '</span>'
        elif state == "error":
            control += alert("Google sign-in didn’t finish. Please try again.")
        elif state == "expired":
            control += alert("Your session ended. Sign in again to continue.")
        elif state == "unconfigured":
            control = button(google + label, cls="btn btn--block") + alert("Google sign-in hasn’t been set up yet. Contact the Oggio team.")
        elif state == "unavailable":
            control = alert("Couldn’t check your account.") + button("Try again", path("sign-in"), "btn btn--block")
        elif state == "loading":
            control = button(google + label, cls="btn btn--block")
        return f'''<main id="main" class="adm-entry">
  <section><header>{brand("lg")}</header>
    <div class="adm-entry__form">
      {flag(icon("shield"), "adm-warning") if denied else ""}
      <h1>{title}</h1><p>{text}</p>
      {control}
      {"" if denied else '<small>Only accounts on the admin list can get in.</small>'}
    </div>
    <footer>admin.oggio.ca</footer>
  </section>
  <aside>{image("s1", ALT["s1"])}<div><small>On the home page now</small><p>{LIVE.title}</p></div></aside>
</main>''' + (toast_region(toast("info", "You’re signed out. See you next time.")) if state == "signed-out" else "")

    group("sign-in", "Sign in", "L2-113",
          {st: sign_in(st) for st in ("default", "signing-in", "error", "denied", "signed-out", "expired", "unconfigured", "unavailable", "loading")},
          route="/sign-in", na={"empty": "Google is the only sign-in method. There is no collection."})

    def search(label, target, term=""):
        return (f'<form class="search" role="search" action="{target}">{i("search")}'
                f'<input class="input" type="search" aria-label="{label}" placeholder="{label}" value="{term}"></form>')

    def thumb(event):
        return image(event.images[0]) if event.images and ALT[event.images[0]] else icon("image-off")

    def images_link(event):
        return path("event-images", "default" if event == LIVE else "empty" if not event.images else event.key)

    def score_link(event):
        named = {"dino": "default", "printmaking": "overridden", "cinema": "review", "lego": "new", "lanterns": "unscored"}
        return path("event-score", named.get(event.key, event.key))

    def score_cell(event):
        d = S.SCORES[event.key]
        review = d["swing"] and not d["override"]
        under = (f'<span class="adm-set">{i("user-check")}Overridden</span>' if d["override"] else
                 f'<span class="adm-issue">{i("alert-triangle")}<span class="sr-only">Score review: </span>'
                 f'{d["swing"][0]} → {d["swing"][1]}</span>' if review else "")
        cell = f'<a class="adm-scorelink" href="{score_link(event)}">{S.badge(S.shown(d), S.tier(d))}{under}</a>'
        compact = S.badge(S.shown(d), S.tier(d), small=True) + ('<span class="adm-issue">Score review</span>' if review else "")
        return cell, compact

    def event_row(event, state, live):
        is_live = event == live
        # The image control of L2-410: the last item of the row's tags line, and the row's picture while it works.
        picture, image_line, now = row_image(event, state)
        score, compact = score_cell(event)
        status = "Draft" if event.draft else "Published"
        issue = f'<span class="adm-issue">{i("alert-triangle")}{now.issue}</span>' if now.issue else ""
        name = escape(event.title)
        count = len(now.images)
        opened = state == "menu-" + event.key
        put = modal("set-home", "from-events" if event == DINO else event.key) if not event.blocked and not is_live else ""
        go = i("chevron-right")
        actions = button(i("images") + "Manage images" + go, images_link(event), "adm-option")
        actions += button(i("gauge") + "Score and override" + go, score_link(event), "adm-option")
        actions += button(i("pencil") + "Details" + go, path("event-details"), "adm-option")
        actions += button(i("eye-off") + "Hide similar" + go, modal("hide-similar", "none-found" if event == CONCERT else "default"), "adm-option")
        why = f"<small>{event.blocked}</small>" if event.blocked else ""
        home = f'<span>{"Already on the home page" if is_live else "Put on the home page"}{why}</span>'
        actions += button(i("home") + home + (go if put else ""), put, "adm-option")
        # The day its source last listed it (L2-390). The original concert has no source.
        checked = "" if event == CONCERT else " · Checked " + ("Jun 11" if event.draft else "Jun 14")
        return f'''<li class="adm-row">
  <a href="{images_link(event)}" class="adm-open">
    {row_thumb(event, picture, thumb(event))}
    <span class="adm-summary">
      <span><b class="adm-crop" title="{name}">{name}</b>{flag(i("home")+"Home") if is_live else ""}</span>
      <small class="adm-crop" title="{escape(event.venue)}">{event.day} · {escape(event.venue)}{checked}</small>
      <span class="adm-compact">{compact}<span class="adm-issue adm-count">{i("images")}{count}</span>{issue}<span>{status}</span></span>
    </span>
  </a>
  <span class="adm-col">{score}</span>
  <span class="adm-col"><b>{count}</b> {"image" if count == 1 else "images"}{issue}</span>
  <span class="adm-col"><span class="adm-status {"adm-published" if not event.draft else ""}">{status}</span></span>
  <details class="adm-actions"{" open" if opened else ""}>
    <summary aria-label="Actions for {name}" title="Actions for {name}">{icon("more")}</summary>
    <div class="adm-menu">{actions}</div>
  </details>
  {row_tags(event, state, image_line)}
</li>'''

    from tags import EVENT_TAGS, tag_field, tag_filter, tag_list
    view_switch, row_image, row_thumb, deck, deck_loading = swipe.build(i, icon)

    # Tags added and removed right in the row (L2-406). "row-tags" opens the Lego club's field, "row-tags-failed" shows a failed save.
    def row_tags(event, state, image=""):
        labels = EVENT_TAGS.get(event.key, [])
        name = escape(event.title)
        if state in ("row-tags", "row-tags-failed") and event.key == "lego":
            field = tag_field(labels, fid="row-tags", typed="" if state == "row-tags-failed" else "Fam",
                              state="failed" if state == "row-tags-failed" else "create")
            return (f'<div class="adm-rowtags"><div class="adm-tagedit" role="group" aria-label="Tags of {name}">{field}'
                    + button("Done", path("events"), "btn btn--secondary btn--sm") + '</div>' + image + '</div>')
        edit = "Edit tags" if labels else "Add tags"
        return ('<div class="adm-rowtags">' + tag_list(labels, 3, ("Date Night",) if state == "tags" else ())
                + button(i("pencil" if labels else "plus") + edit + f'<span class="sr-only"> for {name}</span>',
                         path("events", "row-tags"), "adm-rowtags__edit") + image + '</div>')

    def events(state, live=LIVE):
        # A Swipe state or an image state (L2-407 to L2-411) stands on one of the list's own: its tab, or loading, error, empty, no-results.
        view, asked = swipe.view_of(state), state
        if state in swipe.STATES:
            state = swipe.body_of(state) or swipe.tab_of(state) or "default"
        base = [] if state == "empty" else [CONCERT, *EVENTS] if state == "original" else EVENTS
        if state == "original":
            live = CONCERT
        from query import query_field, FIELD, OP, VALUE, ERROR
        query = "skating" if state == "no-results" else "Stanmer" if state == "results" else ""
        activities = {"Dinosaurs": "dino", "Films": "cinema", "Lego": "lego", "Painting": "printmaking", "Swimming": ""}
        selected = list(activities)[:3] if state in ("activities", "query") else []
        matches = [e for e in base if query in " ".join((e.title, e.venue, e.organiser))
                   and (not selected or e.key in [activities[a] for a in selected])
                   and (state != "tags" or "Date Night" in EVENT_TAGS.get(e.key, []))]
        needs = [e for e in matches if e.issue]
        drafts = [e for e in matches if e.draft]
        review = [e for e in matches if S.SCORES[e.key]["swing"] and not S.SCORES[e.key]["override"]]
        shown = needs if state == "needs" else review if state == "review" else drafts if state in ("drafts", "menu-lanterns", "menu-lego") else matches
        head = summary("Events", "&nbsp;" if state in ("loading", "error") else f"{len(matches)} events · {len(needs)} need image work")
        head += '<div class="adm-viewbar">' + view_switch(view) + button("Add event", path("add-event"), "btn btn--accent") + '</div>'
        def tool(label, target, symbol):
            return button(i(symbol) + label, path("events", "default" if state in (target, "tags") and target == "filters" or state == target else target), "pick-round")
        head += ('<div class="adm-event-tools">' + search("Search events, venues, organisers", path("events", "results"), query)
                 + tool("Filters", "filters", "sliders") + tool("Query", "query", "code") + tool("Ask", "ask", "sparkles")
                 + tool("Saved searches", "saved", "bookmark") + tool("Save search", "saved", "bookmark-plus")
                 + '<label class="pick-round">Sort<select><option>Soonest first</option><option>Highest score</option></select></label></div>')
        if state in ("query", "invalid"):
            wrong = state == "invalid"
            words = [(ERROR, "prize"), (OP, "="), (VALUE, "0")] if wrong else [(FIELD, "activity"), (OP, "IN"), (VALUE, '("Dinosaurs", "Films", "Lego")')]
            head += query_field(i, "Event query", words, "minAge >= 18 AND date >= TODAY", path("events"),
                                "Unknown field. Try price. (column 1)" if wrong else "")
        elif state == "saved":
            head += '<section class="pick-group" aria-label="Saved searches"><h2 class="pick-name">Saved searches</h2>' + tool("Weekend ideas", "query", "bookmark") + '</section>'
        elif state.startswith("ask"):
            # L2-405: plain words become a checked query, written in the browser.
            # Issue 787: a query already filled in is where Ask starts, until Start fresh.
            built = state == "ask-from-query"
            start = "price = 0 ORDER BY title ASC"
            asked = state != "ask"
            words = ("in the GTA tomorrow" if built else "Write a query to find events happening in the GTA tomorrow") if asked else ""
            written = 'date >= "2026-06-14" AND date <= "2026-06-14" AND city IN ("Toronto", "Mississauga")'
            if built:
                written = "price = 0 AND " + written + " ORDER BY title ASC"
            head += ('<section class="pick-group pick-ask-panel" aria-labelledby="ask-title">'
                     f'<h2 class="pick-name" id="ask-title">{i("sparkles")}Ask in plain words</h2>')
            if built:
                head += ('<div class="pick-suggestion"><p class="pick-name">Starting from your query</p>'
                         f'<code class="pick-code">{escape(start)}</code>'
                         '<div class="pick-ask-go">' + button(i("x") + "Start fresh", path("events", "ask"), "btn btn--secondary btn--sm")
                         + '<p class="pick-small">Your words add to this query.</p></div></div>')
            head += (
                     f'<label class="pick-ask"><span class="sr-only">What are you looking for?</span><textarea rows="2" class="pick-query" placeholder="Events happening in the GTA tomorrow">{words}</textarea></label>'
                     '<div class="pick-ask-go">' + button("Write query", path("events", "ask-nothing" if state == "ask-nothing" else "ask-suggested"))
                     + '<p class="pick-small">Days count from today. Regions become the cities your events are in.</p></div>')
            if state == "ask-nothing":
                head += '<p class="pick-small" role="status">Couldn’t write a query from those words. Try a day, a place, a price or an activity.</p>'
            elif asked:
                copied = state == "ask-copied"
                head += ('<div class="pick-suggestion"><p class="pick-name">Suggested query</p>'
                         f'<code class="pick-code">{escape(written)}</code>'
                         '<p class="pick-small">Tomorrow is Sunday 14 June. GTA: 2 cities with events.</p>'
                         '<div class="pick-suggestion__actions">'
                         + button(i("check" if copied else "copy") + 'Copy<span class="sr-only"> query</span>', path("events", "ask-copied"), "btn btn--secondary btn--sm")
                         + button(i("play") + "Use query", path("events", "query"), "btn btn--primary btn--sm")
                         + f'</div><p class="pick-small pick-done" role="status">{"Query copied." if copied else ""}</p></div>')
            head += '</section>'
        head += ('<section class="pick-group" aria-label="Activities"><h2 class="pick-name">Activities</h2>'
                 + search("Search activities", path("events", "activities"), "din" if state == "activity-search" else ""))
        if selected:
            head += '<div class="pick-chips">' + "".join(button(a + i("x"), path("events"), "pick-round", f' aria-label="Remove {a}"') for a in selected) + '</div>'
        if state == "hidden":
            gone = ", ".join(HIDDEN)
            head += ('<div class="pick-chips">' + button(f"Not {HIDDEN[0]}, {HIDDEN[1]} +{len(HIDDEN) - 2}" + i("x"), path("events"), "pick-round",
                                                       f' aria-label="Remove Not {gone}" title="Hidden: {gone}"') + '</div>')
        if state not in ("loading", "error"):
            head += '<div class="pick-pills">' + button("All activities", path("events"), "pick-pill", f' aria-pressed="{str(not selected).lower()}"') + "".join(
                button(f"{a} {sum(e.key == key for e in base)}", path("events", "activities"), "pick-pill", f' aria-pressed="{str(a in selected).lower()}"')
                for a, key in activities.items() if state != "activity-search" or a == "Dinosaurs") + '</div>'
        head += '</section>'
        if state in ("filters", "tags"):
            def pills(label, options):
                return f'<div class="pick-group"><p class="pick-name">{label}</p><div class="pick-pills">' + "".join(
                    button(choice, path("events", "results"), "pick-pill") for choice in options) + '</div></div>'
            carried = {}
            for e in base:
                for t in EVENT_TAGS.get(e.key, []):
                    carried[t] = carried.get(t, 0) + 1
            in_use = sorted(carried.items(), key=lambda x: (-x[1], x[0]))
            head += ('<aside class="adm-event-panel" aria-label="Filters">'
                     + tag_filter(in_use, "events", need=("Date Night",) if state == "tags" else ())
                     + pills("Dates", ["Any date", "Today", "Tomorrow", "This weekend", "Next 7 days", "Next 30 days"])
                     + pills("Time of day", ["Morning", "Afternoon", "Evening"])
                     + '<div class="pick-group"><p class="pick-name">Ages it suits</p><label>From age<select class="input"><option>From</option></select></label><label>To age<select class="input"><option>To</option></select></label></div>'
                     + pills("Price", ["Any", "Free", "Up to $10", "Up to $20"])
                     + '<div class="pick-group"><label>Oggio score<input type="range" min="0" max="95" value="0"></label></div>'
                     + '<div class="pick-group"><label>Filter field<select class="input"><option>Date</option></select></label><label>Filter value<input class="input"></label>'
                     + button("Add filter", path("events", "results")) + '</div></aside>')
        filters = []
        for key, label, n in [("default", "All", len(matches)), ("needs", "Needs images", len(needs)),
                              ("review", "Score review", len(review)), ("drafts", "Drafts", len(drafts))]:
            current = "drafts" if shown is drafts else "needs" if shown is needs else "review" if shown is review else "default"
            selected = ' aria-current="page"' if key == current else ""
            there = {"default": "swipe", "needs": "swipe-needs"}.get(key, "swipe") if view == "swipe" else key
            filters.append(f'<a href="{path("events", there)}"{selected}>{label}{"" if state in ("loading", "error") else f"<span>{n}</span>"}</a>')
        head += f'<nav class="adm-filters" aria-label="Filter">{"".join(filters)}</nav>'
        if state == "loading":
            body = deck_loading() if view == "swipe" else skeleton()
        elif state == "error":
            body = retry("events", "events")
        elif state == "empty":
            body = empty("No events yet", "Events appear once a source has been read.", button("Check again", path("events"), "btn btn--link"), "search")
        elif state == "no-results":
            body = empty("No events match “skating”", "Try a venue or organiser name instead.",
                         button("Clear search and filters", path("events"), "btn btn--link"), "search")
        elif view == "swipe":
            # The count of the list stays above the deck, which takes the place of the rows (L2-407).
            body = f'<p class="adm-listhead"><b>{len(shown):,}</b> of {len(base):,}</p>' + deck(asked, shown)
        else:
            # One continuous list (L2-403). "scrolled" stands 412 rows down a list of 1,240: only the rows
            # near the screen are in the page, and spacers keep the height of the rest.
            scrolled = state == "scrolled"
            total, all_ = (1240, 1240) if scrolled else (len(shown), len(base))
            first = 412 if scrolled else 1
            rows = "".join(event_row(e, asked, live).replace('<li class="adm-row">',
                           f'<li class="adm-row" aria-posinset="{first + n}" aria-setsize="{total}">', 1)
                           for n, e in enumerate(shown))
            if scrolled:
                rows = (f'<li class="adm-spacer" aria-hidden="true" style="height: {(first - 1) * 88}px"></li>' + rows
                        + f'<li class="adm-spacer" aria-hidden="true" style="height: {(total - first - len(shown) + 1) * 88}px"></li>')
            body = (f'<p class="adm-listhead"><b>{total:,}</b> of {all_:,}</p>'
                    '<div class="adm-row adm-labels" aria-hidden="true"><span>Event</span><span>Oggio score</span><span>Images</span><span>Status</span></div>'
                    '<ul class="adm-list">' + rows + "</ul>")
        if state == "hidden":
            body += toast_region(toast("info", f"Hid {len(HIDDEN)} titles. Remove the chip to bring them back.", "Undo", path("events")))
        return shell("events", head + body, opened=state == "account")

    # "Hide similar" on a recurring drop-in, as in issue 771 (L2-404). The titles are the issue's own.
    HIDDEN = ["Leisure Swim", "Basketball", "Leisure Skate", "Track", "Open Gym"]
    SIMILAR = [("Leisure Swim", 42), ("Leisure Skate", 18), ("Open Gym", 15), ("Basketball", 12), ("Volleyball", 9), ("Track", 6)]

    def hide_similar(state):
        lone = state == "none-found"
        title = CONCERT.title if lone else "Leisure Swim"
        offered = [(CONCERT.title, 1)] if lone else SIMILAR
        ticked = [] if state == "none-ticked" else [t for t, _ in offered if not (state == "kept" and t == "Volleyball")]
        about = (f"Couldn’t find events like this one, so only “{title}” will be hidden." if lone else
                 f"These recurring events are like {title}. Untick any you want to keep. Nothing is deleted: this only filters the list.")
        rows = "".join(f'<li><label class="adm-hide__title"><input type="checkbox"{" checked" if t in ticked else ""}>'
                       f'<span>{escape(t)}</span><small>{n} {"event" if n == 1 else "events"}</small></label></li>' for t, n in offered)
        adds = ("NOT title IN (" + ", ".join(f"&quot;{escape(t)}&quot;" for t in ticked) + ")") if ticked else "Nothing, tick a title to hide it"
        body = (f'<fieldset class="adm-hide"><legend class="sr-only">Titles to hide</legend><ul>{rows}</ul></fieldset>'
                f'<p class="adm-hide__adds">Adds to the query</p><code class="adm-hide__query">{adds}</code>')
        n = len(ticked)
        label = f"Hide {n} {'title' if n == 1 else 'titles'}" if n else "Hide titles"
        go = path("events", "hidden") if n else ""
        controls = button("Cancel", path("events"), "btn btn--ghost")
        controls += button(label, go, "btn btn--primary", "" if n else " disabled")
        return dialog(f"Hide events like “{escape(title)}”", body, controls, under=events("original" if lone else "default"),
                      close_href=path("events"), desc=about)

    group("hide-similar", "Hide similar", "L2-115 L2-404",
          {st: hide_similar(st) for st in ("default", "kept", "none-ticked", "none-found")}, origin="events", kind="dialog",
          na={"loading": "The titles are worked out from the list already loaded.", "error": "Nothing is fetched or saved.", "busy": "Hiding filters the loaded list at once; there is nothing to wait for.",
              "invalid": "Ticking titles cannot make an invalid choice; none ticked disables the button."})

    group("events", "Events", "L2-113 L2-114 L2-115 L2-116 L2-117 L2-120 L2-128 L2-394 L2-403 L2-404 L2-405 L2-406 L2-407 L2-408 L2-409 L2-410 L2-411",
          {st: (events(st), swipe.notes(st)) for st in ("default", "loading", "empty", "error", "results", "no-results", "needs", "review", "drafts",
                                     "activities", "activity-search", "filters", "tags", "row-tags", "row-tags-failed", "query", "invalid", "ask", "ask-suggested", "ask-copied", "ask-nothing", "ask-from-query", "saved",
                                     "menu-dino", "menu-lanterns", "menu-lego", "menu-seashore", "account", "original", "scrolled", "hidden",
                                     *swipe.STATES)}, route="/events")

    def preview(event, phone):
        cover = event.images[0]
        day, number, _ = event.day.split()
        cta = '<span class="adm-find">Find events</span>'
        return f'''<div class="adm-preview {"adm-preview--phone" if phone else ""}">
    <div class="adm-preview__card">
      <div class="adm-pair">{wordmark()}{"" if phone else cta}</div>
      <div class="adm-hero">{image(cover, ALT[cover])}{flag("Today’s pick", "adm-white")}</div>
      <div class="adm-meta">
        <span class="adm-date">{day}<b>{number}</b></span>
        <div><p>{escape(event.title)}</p><div>
          <span>{i("clock")}{event.time}</span><span>{i("map-pin")}{escape(event.venue)}</span>
          <span>{i("ticket")}{event.cost}</span>
        </div></div>
      </div>
      {cta if phone else ""}
    </div>
  </div>'''

    def home_view(event, live, phone):
        def target(phone):
            if event == CONCERT:
                return "original-phone" if phone else "original"
            if event == live:
                return "phone" if phone else "default"
            return event.key + ("-phone" if phone else "")
        mark = flag("Preview · not live yet") if event != live else flag("Live now", "adm-success")
        modes = ""
        for name, symbol, small in [("Desktop", "monitor", False), ("Phone", "phone", True)]:
            attrs = f' role="radio" aria-checked="{str(small == phone).lower()}" aria-label="{name}" title="{name}"'
            modes += button(i(symbol), path("home-page", target(small)), "adm-mode", attrs)
        return (f'<section><div class="adm-pair"><h2>{mark}</h2>'
                f'<div class="adm-toggle" role="radiogroup" aria-label="Preview size">{modes}</div></div>'
                f'{preview(event, phone)}</section>')

    def home_row(e, pick, live, phone):
        state = ("phone" if phone else "default") if e == LIVE else e.key + ("-phone" if phone else "")
        route = "" if e.blocked else path("home-page", state)
        status = flag("Live", "adm-success") if e == live else ""
        title = escape(e.title)
        desc = e.blocked or f"{e.day} · {escape(e.venue)}"
        contents = (f'<span class="adm-thumb">{thumb(e)}</span><span class="adm-summary">'
                    f'<b class="adm-crop" title="{title}">{title}</b><small class="adm-crop" title="{desc}">{desc}</small></span>'
                    f'{status}<span class="adm-radio">{i("check") if pick == e else ""}</span>')
        fix = f'<a href="{images_link(e)}">Fix in Events</a>' if e.blocked else ""
        return "<li>" + button(contents, route, "adm-choice", f' role="radio" aria-checked="{str(e == pick).lower()}"') + fix + "</li>"

    def home(state="default", pick=LIVE, live=LIVE, phone=False):
        head = summary("Home page", "The one event every visitor sees first, before they tell us about their family.",
                       f'<a class="adm-public" href="https://oggio.ca/" target="_blank" rel="noopener">Open oggio.ca {i("external-link")}</a>')
        foot = ""
        if state == "loading":
            body = f'<div class="adm-home"><div class="skeleton skeleton--art"></div>{skeleton()}</div>'
        elif state == "error":
            body = retry("the home page", "home-page")
        elif state == "empty":
            body = empty("No events are ready", "Choose a published event with a cover and alt text.",
                         button("Review events", path("events")))
        else:
            query = "skating" if state == "no-results" else "bat" if state == "results" else ""
            catalog = [CONCERT, *EVENTS] if live == CONCERT else EVENTS
            shown = catalog[:5] if state == "paged" else catalog
            rows = "".join(home_row(e, pick, live, phone) for e in shown if query in e.title.lower())
            choices = (f'<div role="radiogroup" aria-label="Home page event"><ul class="adm-choices">{rows}</ul></div>' if rows else
                       empty("No events match “skating”", "Try a different event title.",
                             button("Clear search", path("home-page")), "search"))
            if state == "paged":
                choices += button("Show more events", path("home-page"), "btn btn--block")
            body = (f'<div class="adm-home">{home_view(pick, live, phone)}'
                    f'<section><div class="adm-pair"><h2>Choose the event</h2><small>{sum(not e.blocked for e in catalog)} ready</small></div>'
                    f'<div class="adm-find-events">{search("Find an event", path("home-page", "results"), query)}{button("<span>Open picker</span>", modal("home-events"), "adm-opener")}</div>{choices}</section></div>')
            if live != pick:
                target = modal("set-home", "default" if pick == DINO else pick.key)
                foot = (f'<footer class="adm-pending"><p>Replacing <b>{live.title}</b></p><div>'
                        f'{button("Discard", path("home-page"), "btn btn--ghost")}{button("Put it live", target)}</div></footer>')
        return shell("home-page", head + body, footer=foot)

    home_states = {st: home(st) for st in ("default", "loading", "empty", "error", "results", "no-results", "paged")}
    home_states["phone"] = home(phone=True)
    home_states["original"] = home(pick=CONCERT, live=CONCERT)
    home_states["original-phone"] = home(pick=CONCERT, live=CONCERT, phone=True)
    for event in ALTERNATIVES:
        home_states[event.key] = home(pick=event)
        home_states[event.key + "-phone"] = home(pick=event, phone=True)
    group("home-page", "Home page", "L2-114 L2-115 L2-116 L2-117", home_states, route="/home-page")

    def confirm(title, body, under, back, action, target, state, *, destructive=False, cancel="Cancel"):
        busy = state == "busy"
        controls = button(cancel, "" if busy else back, "btn btn--ghost", "" if busy else " autofocus")
        controls += button(action, "" if busy else target, "btn btn--danger" if destructive else "btn btn--primary",
                           ' aria-busy="true"' if busy else "")
        error = alert("Couldn’t save the change. Please try again.") if state == "failed" else ""
        return dialog(title, error + body, controls, under=under, close_href=back, sm=True, alert=True, busy=busy)

    def publish(event, state):
        row = state == "from-events"
        under = events("default") if row else home(pick=event)
        back = path("events") if row else path("home-page", event.key)
        if event == LIVE:
            under, back = events("default", DINO), notice("event-notice", "success")
            target = path("events")
        else:
            target = notice("event-notice", "success") if row else notice("home-notice", "success" if event == DINO else event.key)
        photo = event.images[0]
        return confirm("Put this event on the home page?",
                       f'<div class="adm-confirm">{image(photo, ALT[photo])}<p><b>{escape(event.title)}</b> becomes the first '
                       f'thing every visitor sees. It replaces <b>{DINO.title if event == LIVE else LIVE.title}</b>.</p></div>',
                       under, back, "Put it live", target, state)

    no_input = {"invalid": "This confirmation has no editable fields."}
    swaps = {st: publish(DINO, st) for st in ("default", "from-events", "busy", "failed")}
    swaps.update({e.key: publish(e, e.key) for e in ALTERNATIVES if e != DINO})
    swaps[LIVE.key] = publish(LIVE, LIVE.key)
    group("set-home", "Put an event live", "L2-114 L2-115 L2-117", swaps, origin="home-page", kind="dialog", na=no_input)

    EVENT_PROMPT = (f"Natural photograph of families at “{LIVE.title}”, at {LIVE.venue}, children in the foreground, "
                    "soft daylight, documentary style")

    # One details form is a side panel on wide screens and a modal sheet below LG.
    def details(state, selected):
        first = selected == "s1"
        edited = state in ("editing", "busy", "failed", "saved")
        text = "A guide showing the rock pools to families at Hove Lagoon" if edited else ALT[selected]
        invalid, busy = not text, state == "busy"
        feedback = (f"{len(text)} / 140 · read aloud by screen readers" if text else
                    "Needed before this image can be the cover.")
        intro = (alert('<a href="#alt">Describe the photo</a> before making it the cover.') if invalid else
                 alert("Couldn’t save the alt text. Please try again.") if state == "failed" else "")
        save = notice("image-notice", "success") if edited and state != "saved" and not busy else ""
        make = (f'<p class="adm-cover">{i("star")} This is the cover</p>' if first else
                button(i("star") + "Make cover", "" if invalid or busy else notice("image-notice", "cover"), "btn btn--block"))
        delete = button(i("trash") + "Delete image", "" if busy else modal("delete-image", "cover" if first else "default"),
                        "btn btn--ghost btn--block adm-remove")
        size = {"s1": "2400 × 1350 · 1.8 MB", "s2": "2000 × 1500 · 1.2 MB", "s3": "2000 × 1500 · 1.4 MB",
                GENERATED: "1184 × 864 · 0.3 MB"}[selected]
        made = selected == GENERATED
        by = "Tom Okafor, 9 Jun" if selected == "s3" else "Priya Shah, 13 Jun" if made else "Priya Shah, 2 Jun"
        made_with = (f'''<div class="adm-madewith"><b>{i("sparkles")}Made with Nano Banana</b>
      <p>Families see it labelled “Illustration”.</p>
      <p class="text-muted">Prompt: {EVENT_PROMPT}</p></div>''' if made else "")
        close = button(i("x"), "" if busy else path("event-images"), "btn btn--ghost btn--icon", ' aria-label="Close details"')
        back = '' if busy else f' data-dismiss-on-escape data-dismiss-href="{path("event-images")}"'
        progress = ' aria-busy="true"' if busy else ""
        return f'''<aside class="adm-details" aria-labelledby="details-title"{back}>
  <div class="adm-pair"><h2 id="details-title">Image details</h2>{close}</div>
  <div class="stack">
    <div><p class="section-label">How it crops</p><div class="adm-crops">
      <figure>{image(selected)}<figcaption>{"Home page, desktop" if first else "Wide screens"}</figcaption></figure>
      <figure>{image(selected)}<figcaption>Phone</figcaption></figure>
    </div></div>
    {intro}
    <div class="field"><label class="section-label" for="alt">Alt text</label>
      <textarea id="alt" class="textarea" rows="3" maxlength="140" aria-describedby="alt-info"
        aria-invalid="{str(invalid).lower()}" placeholder="Describe the picture in a sentence"{" readonly" if busy else ""}>{text}</textarea>
      <small id="alt-info" class="{"adm-issue" if invalid else "text-caption"}">{feedback}</small>
    </div>
    {button("Save alt text", save, "btn btn--primary btn--block", progress)}
    <dl><dt>Size</dt><dd>{size}</dd><dt>{"Generated" if made else "Uploaded"}</dt><dd>{by}</dd></dl>
    {made_with}
    <div class="stack stack--sm">{make}{delete}</div>
  </div>
</aside>'''

    def event_head(ev, tab, home_event, action=""):
        badges = flag(i("home") + "On the home page") if home_event else flag("Draft", "adm-muted") if ev.draft else ""
        here = ' aria-current="page"'
        tabs = "".join(f'<a href="{target}"{here if name == tab else ""}>{label}</a>'
                       for name, label, target in (("images", "Images", images_link(ev)), ("score", "Score", score_link(ev)),
                                                    ("details", "Details", path("event-details"))))
        return (f'<a class="adm-back" href="{path("events")}">{i("arrow-left")}Events</a>'
                + summary(escape(ev.title), f'{ev.day} · {ev.time} · {escape(ev.venue)}', action, badges)
                + f'<nav class="adm-filters" aria-label="Event">{tabs}</nav>')

    def images(state="default", ev=LIVE):
        home_event = ev in (LIVE, CONCERT) or state == "only-cover"
        items = list(ev.images)
        if state == "deleted":
            items.remove("s2")
        elif state == "deleted-cover":
            items.pop(0)
        elif state == "cover-set":
            items[0], items[1] = items[1], items[0]
        elif state == "uploaded":
            items += ["s3", "s2"]
        elif state == "generated":
            items.append(GENERATED)
        selected = {"cover": "s1", "selected": "s2", "invalid": "s3", "editing": "s3",
                    "busy": "s3", "failed": "s3", "saved": "s3", "generated": GENERATED}.get(state)
        upload = button(i("upload") + "Upload images", modal("upload"), "btn btn--accent")
        generate = button(i("sparkles") + "Generate", modal("generate-image"), "btn")
        head = event_head(ev, "images", home_event, f'<div class="adm-headtools">{generate}{upload}</div>')
        if state == "loading":
            return shell("events", head + '<div class="adm-gallery" aria-busy="true"><div class="skeleton skeleton--art"></div>'
                         '<div class="skeleton skeleton--art"></div></div>')
        if state == "error":
            return shell("events", head + retry("event images", "event-images"))
        if state == "missing":
            return shell("events", '<h1>Event unavailable</h1>' +
                         empty("This event is no longer available", "Choose another event to manage its images.",
                               button("Return to Events", path("events"))))
        if not items:
            return shell("events", head + '<div class="adm-drop">' +
                         empty("No images yet", "Events without a picture can’t be shown on the home page. "
                               "Upload a photo, or generate an illustration from the event details.",
                               '<div class="cluster">' + upload.replace("btn--accent", "btn--primary")
                               + button(i("sparkles") + "Generate one", modal("generate-image"), "btn") + '</div>') + '</div>')
        missing = sum(not ALT[k] for k in items) if state != "saved" else 0
        if state == "uploaded":
            missing = 3
        if missing:
            text = "1 image needs" if missing == 1 else f"{missing} images need"
            head += alert(f"<b>{text} alt text.</b> Screen readers read it out on Today and the home page.", "alert-triangle")
        tiles = ""
        for n, key in enumerate(items):
            current = n == 0 and bool(ALT[key])
            invalid = (not ALT[key] and state != "saved") or state == "uploaded" and n >= 3
            emblem = flag(i("star") + "Cover", "adm-white") if current else ""
            emblem += flag(i("alert-triangle") + "No alt", "adm-danger") if invalid else ""
            made = key == GENERATED
            emblem += flag(i("sparkles") + "Generated", "adm-made") if made else ""
            match = key == selected
            emblem += flag(i("check"), "adm-tick") if match else ""
            next_state = "default" if match else "cover" if current else "invalid" if invalid else "generated" if made else "selected"
            alt = "Photo without alt text" if invalid else ALT[key] or "A guide showing the rock pools to families at Hove Lagoon"
            tags = ("Cover " if current else "") + ("No alt " if invalid else "")
            attrs = f' aria-pressed="{str(match).lower()}" aria-label="{tags}Image {n + 1}, {alt}{" — Generated" if made else ""}"'
            tile = button(image(key, "" if invalid else alt) + f'<span>{emblem}</span>',
                          path("event-images", next_state), "adm-photo", attrs)
            tiles += f'<li class="{"adm-wide" if current else ""}">{tile}</li>'
        more = (f'<div class="adm-more adm-more--split"><button type="button" data-mock-href="{modal("upload")}">{icon("upload")}Upload</button>'
                f'<button type="button" data-mock-href="{modal("generate-image")}">{icon("sparkles")}Generate</button></div>')
        count = str(len(items)) + (" image" if len(items) == 1 else " images")
        hint = "The cover shows on the home page" if home_event else "Choose a cover for this event"
        right = (details(state, selected) if selected else '<aside class="adm-note"><b>Pick an image</b>'
                 '<p>Edit its alt text, see how it crops, or make it the cover.</p></aside>')
        return shell("events", head + f'''<div class="adm-gallery">
  <section><div class="adm-pair"><h2>{count}</h2><small>{hint}</small></div>
    <ul>{tiles}<li>{more}</li></ul>
  </section>{right}
</div>''')

    image_states = {st: images(st) for st in ("default", "loading", "error", "missing", "cover", "selected",
                                               "invalid", "editing", "busy", "failed", "generated")}
    image_states.update({e.key if e.images else "empty": images(ev=e) for e in EVENTS[1:]})
    image_states["original"] = images(ev=CONCERT)
    group("event-images", "Event images", "L2-114 L2-115 L2-116 L2-117 L2-363 L2-364", image_states, route="/events/:id/images")

    def sheet(name, title, content, action, state, target, extra=""):
        busy = state == "busy"
        back = path("event-images" if name == "upload" else "admins")
        under = images() if name == "upload" else admins()
        controls = button("Done" if state == "mixed" else "Cancel", "" if busy else back, "btn btn--ghost")
        controls += button(action, "" if busy else target, "btn btn--primary", ' aria-busy="true"' if busy else "")
        return dialog(title, extra + content, controls, under=under, close_href=back, busy=busy)

    def upload_sheet(state):
        chosen = state != "default"
        error = state in ("invalid", "uploading")
        busy = state == "busy"
        mixed = state == "mixed"
        intro = (alert("Upload didn’t finish. Your selection is still here. Please try again.") if state == "failed" else
                 alert('<a href="#file-error">Check one file</a>. The other two are ready to add.') if state == "invalid" else "")
        zone = (f'<span class="empty__icon">{icon("upload")}</span><b>Drop photos here, or choose files</b>'
                '<small>JPG or PNG · landscape · at least 1600 px wide · up to 8 MB and 24 megapixels</small>')
        body = button(zone, "" if busy else modal("upload", "uploading"), "adm-drop adm-picker",
                      "" if busy else ' autofocus aria-describedby="file-error" aria-invalid="true"' if error else ' autofocus')
        if not chosen:
            body += button(i("sparkles") + "No photo? Generate one", modal("generate-image"), "btn btn--link btn--sm adm-instead")
        if chosen:
            second = 64 if state in ("uploading", "busy") else 100
            body += '<ul class="adm-queue">'
            for label, size, thumb, progress in [("lagoon-group.jpg", "1.4 MB", "s3", 100), ("crab-closeup.jpg", "1.2 MB", "s2", second)]:
                if mixed and thumb == "s2":
                    body += (f'<li>{image(thumb)}<div><div class="adm-pair"><b>{label}</b><small>{size}</small></div>'
                             '<p class="adm-issue">Couldn’t save your changes. Please try again.</p>'
                             + button("Retry", notice("image-notice", "uploaded"), "adm-text", f' aria-label="Retry {label}"')
                             + f'</div>{i("alert-circle")}</li>')
                    continue
                body += (f'<li>{image(thumb)}<div><div class="adm-pair"><b>{label}</b><small>{size}</small></div>'
                         f'<progress aria-label="{label}" value="{progress}" max="100">{progress}%</progress></div>'
                         f'{flag(i("check") + "Added", "adm-success") if mixed else i("check" if progress == 100 else "loader")}</li>')
            if error:
                body += ('<li><span></span><div><div class="adm-pair"><b>IMG_4410.HEIC</b><small>11.4 MB</small></div>'
                         '<p id="file-error" class="adm-issue">Too large. Choose a JPG or PNG under 8 MB.</p></div>' + i("alert-circle") + '</li>')
            body += "</ul>"
        target = notice("image-notice", "uploaded") if chosen else ""
        return sheet("upload", "Upload images", body, "Add images" if mixed else "Add 2 images", state, "" if mixed else target, intro)

    group("upload", "Upload images", "L2-114 L2-116 L2-364",
          {st: upload_sheet(st) for st in ("default", "uploading", "ready", "invalid", "busy", "mixed", "failed")},
          origin="event-images", kind="dialog")

    def generate_panel(state, *, hero, prompt, go):
        """The panel of L2-363 in one state: default, busy, results, changing, single, invalid or error.

        `go` names where Generate, Apply, the main button, New options and the picked option lead in the mocks."""
        working, changing = state == "busy", state == "changing"
        locked = working or changing
        shots = SHOTS[hero][:1 if state == "single" else 2] if state in ("results", "changing", "single", "error") else ()
        picked = 1 if changing else 0
        what = "collection" if hero else "event"
        focus = " autofocus" if state in ("default", "invalid") else ""
        out = f'''<div class="field"><div class="label-row"><label class="field__label" for="prompt">Describe the image</label>
  <span class="field__counter">{"21:9" if hero else "4:3"}</span></div>
  <textarea class="textarea" id="prompt" rows="3" maxlength="1000" aria-describedby="prompt-help"{" readonly" if locked else ""}{focus}>{prompt}</textarea>
  <p class="field__help" id="prompt-help">Drafted from the {what}. Say who’s in it, where, the light and the mood. No logos or real people.</p>
</div>'''
        if not shots and not working:
            out += button(i("sparkles") + "Generate", go["generate"], "btn btn--accent btn--sm adm-generate__start")
        if state == "invalid":
            out += (f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}<div class="alert__body">'
                    '<p class="alert__title">Nano Banana wouldn’t make this one</p>'
                    '<p>The prompt may ask for a logo or a real person. Describe the scene instead, then try again.</p></div></div>')
        if state == "error":
            out += (f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}<div class="alert__body">'
                    '<p>You can generate 3 times a minute. Try again in 42 seconds.</p></div></div>')
        if working or shots:
            tiles = ""
            for n in range(2 if working else len(shots)):
                waiting = working or changing and n == picked
                on = not waiting and n == picked
                inside = ('<span class="adm-generate__pulse"></span>' if waiting else
                          f'<img src="../../assets/{shots[n]}.jpg" alt="">')
                inside += f'<span class="adm-generate__tick">{i("check")}</span>' if on else ""
                first = " autofocus" if state in ("results", "single") and n == 0 else ""
                tiles += (f'<li><button type="button" class="adm-generate__option" aria-pressed="{str(on).lower()}" '
                          f'aria-label="Option {n + 1}"{" disabled" if locked else first}>{inside}</button></li>')
            status, seconds = {"busy": ("Generating two options…", " 4s"), "changing": (f"Changing option {picked + 1}…", " 3s"),
                               "single": ("One option came back. You can change it with a short instruction before using it.", "")
                               }.get(state, ("Pick one. You can change it with a short instruction before using it.", ""))
            out += (f'<ul class="adm-generate__options{" adm-generate__options--wide" if hero else ""}" aria-label="Options">{tiles}</ul>'
                    f'<p class="adm-generate__status"><span role="status">{status}</span>'
                    + (f'<span aria-hidden="true">{seconds}</span>' if seconds else "") + '</p>')
        if shots:
            typed = "warmer light, later in the day" if changing else ""
            out += (f'<div class="adm-generate__change"><div class="search">{i("sparkles")}<input class="input input--sm" type="text" '
                    f'aria-label="Change something" placeholder="Change something, e.g. warmer light" maxlength="200" autocomplete="off" '
                    f'value="{typed}"{" readonly" if locked else ""}></div>'
                    + button("Apply", "", "btn btn--sm", ' aria-busy="true"' if changing else "") + '</div>')
            out += ('<div class="adm-generate__actions">'
                    + button("Use as hero" if hero else "Add to event", "" if locked else go["use"], "btn btn--primary btn--sm")
                    + button(i("refresh") + "New options", "" if locked else go["generate"], "btn btn--ghost btn--sm") + '</div>')
        model = "Nano Banana Pro (Gemini 3 Pro Image)" if hero else "Nano Banana (Gemini 2.5 Flash Image)"
        out += (f'<p class="adm-generate__note">Made by {model} through Oggio’s server. Images carry Google’s SynthID watermark and are '
                f'marked “Illustration” on the {what}’s page.</p>')
        return f'<div class="adm-generate">{out}</div>'

    def bare(sheet_html):
        """A sheet whose only actions are in its body has no footer bar."""
        return sheet_html.replace('<div class="dialog__footer"></div>', "")

    def mock_note(text):
        return f'<p class="mock-note" style="top: 5rem; right: 1rem;">{text}</p>'

    GENERATE_NOTES = {
        "busy": "The seconds count up from the request and are not announced: a screen reader hears “Generating two options…” once. "
                "The tiles pulse; with reduced motion they stay still.",
        "results": "Focus moves to Option 1 when the options arrive. Choosing a tile picks it; Apply changes only the picked one.",
        "changing": "Option 2 was picked, then “warmer light, later in the day” applied. Option 1 stays. The field empties when the new picture arrives.",
        "single": "The model made one picture, so one tile shows.",
        "invalid": "The model declined. Focus returns to the prompt, which can be edited and tried again.",
        "error": "A fourth request inside a minute. The options stay and nothing is added to the event.",
    }

    def generate_sheet(state):
        go = {"generate": modal("generate-image", "busy"), "use": notice("image-notice", "generated")}
        prompt = (f"The {LIVE.organiser} logo over families at “{LIVE.title}”" if state == "invalid" else EVENT_PROMPT)
        sheet_html = bare(dialog("Generate an image", generate_panel(state, hero=False, prompt=prompt, go=go), "",
                                 under=images(), close_href=path("event-images")))
        return (sheet_html, mock_note(GENERATE_NOTES[state])) if state in GENERATE_NOTES else sheet_html

    group("generate-image", "Generate an image", "L2-114 L2-363 L2-364",
          {st: generate_sheet(st) for st in ("default", "busy", "results", "changing", "single", "invalid", "error")},
          origin="event-images", kind="dialog")

    def delete_image(state):
        cover = state in ("cover", "only-cover")
        body = ("Choose another home page event or add another photo with alt text before deleting this cover." if state == "only-cover" else
                "The next available image with alt text becomes the cover. The home page changes with it." if cover else
                "It comes off the event straight away.")
        source = "cover" if cover else "selected"
        return confirm("Delete the cover image?" if cover else "Delete this image?", f"<p>{body}</p>",
                       images("only-cover", CONCERT) if state == "only-cover" else images(source), path("event-images", source),
                       "Delete image", "" if state == "only-cover" else notice("image-notice", "deleted-cover" if cover else "deleted"),
                       state, destructive=True, cancel="Keep it")

    group("delete-image", "Delete image", "L2-114 L2-116 L2-117",
          {st: delete_image(st) for st in ("default", "cover", "only-cover", "busy", "failed")},
          origin="event-images", kind="dialog", na=no_input)

    def admins(state="default"):
        editor = state == "read-only"
        invite = button(i("user-plus") + "Invite admin", modal("invite"), "btn btn--primary")
        head = summary("Admins", "Who can sign in here with Google. Everyone else is turned away at the door.",
                       "" if editor else invite)
        if state == "loading":
            return shell("admins", head + skeleton(4))
        if state == "error":
            return shell("admins", head + retry("admins", "admins"))
        if editor:
            head += '<p class="adm-readonly">Only owners can invite or remove admins.</p>'
        if state == "manual":
            head += ('<div class="adm-share"><b>Access granted to alex@example.com.</b>'
                     '<p>Invite email is unavailable. Share the sign-in link with Alex.</p>'
                     '<input class="input" aria-label="Sign-in link" readonly value="https://admin.oggio.ca/sign-in"></div>')
        members = [] if state == "single" else TEAM[1:]
        members = TEAM[:1] + members
        if state in ("invited", "manual"):
            members.append(("Alex", "alex@example.com", "Invited", "Invited just now"))
        if state in ("removed", "removed-tom"):
            members.pop(1 if state == "removed-tom" else 2)
        if state == "cancelled":
            members.pop(3)
        rows = ""
        for n, (name, email, role, last) in enumerate(members):
            me = n == (1 if editor else 0)
            pending = role == "Invited"
            initials = "".join(part[0] for part in name.split())
            if editor:
                actions = ""
            elif me:
                actions = '<small>Owner can’t be removed</small>'
            elif pending:
                actions = (button("Resend", notice("team-notice", "resent"), "adm-text") +
                           button("Cancel invite", notice("team-notice", "cancelled"), "adm-text text-muted"))
            else:
                actions = button("Remove", modal("remove", "tom" if n == 1 else "default"), "adm-text adm-remove")
            rows += f'''<li class="adm-member">
  <div class="adm-identity">{avatar(initials, pending)}
    <div><b>{name}</b>{" (you)" if me else ""}<small>{email}</small></div>
  </div>
  <span>{flag("Invited", "adm-muted") if pending else role}</span><small>{"" if pending else '<span class="adm-last">Last signed in: </span>'}{last}</small>
  <div class="adm-tools">{actions}</div>
</li>'''
        content = (head + '<div class="adm-member adm-labels" aria-hidden="true"><span>Person</span><span>Role</span>'
                   '<span>Last signed in</span></div><ul class="adm-list">' + rows + "</ul>")
        return shell("admins", content, editor=editor)

    group("admins", "Admins", "L2-113 L2-114 L2-118",
          {st: admins(st) for st in ("default", "loading", "error", "single", "read-only", "manual")},
          route="/admins", na={"empty": "The signed-in owner cannot remove their own access."})

    def invite_sheet(state):
        owner, busy = state == "owner", state == "busy"
        email = {"default": "", "invalid": "alex@", "duplicate": "priya@oggio.ca"}.get(state, "alex@example.com")
        error = {"invalid": "Enter a complete Google account email address.",
                 "duplicate": "priya@oggio.ca is already an admin."}.get(state, "")
        intro = (alert(f'<a href="#email">{error}</a>') if error else
                 alert("Couldn’t invite this admin. Check the address and try again.") if state == "failed" else "")
        status = ' aria-invalid="true" aria-describedby="email-error"' if error else ""
        message = f'<small id="email-error" class="adm-issue">{error}</small>' if error else ""
        roles = ""
        for role, description in (("Editor", "Manages event images and picks the home page event."),
                                  ("Owner", "Everything an editor can do, plus inviting and removing admins.")):
            checked = " checked" if owner == (role == "Owner") else ""
            roles += (f'<label><input type="radio" name="role" value="{role}"{checked}>'
                      f'<span><b>{role}</b><small>{description}</small></span></label>')
        lead = ("Email delivery is unavailable. Share the sign-in link after granting access." if state == "manual" else
                "They’ll get an email and sign in with this Google account. No password to set.")
        body = f'''<p class="text-muted">{lead}</p>
<div class="field"><label for="email" class="section-label">Google account email</label>
  <input type="email" class="input" id="email" value="{email}" placeholder="name@oggio.ca" required{status}{" readonly" if busy else " autofocus"}>
  {message}
</div>
<fieldset class="adm-roles"{" disabled" if busy else ""}><legend>Role</legend>{roles}</fieldset>'''
        target = path("admins", "manual") if state == "manual" else notice("team-notice", "success") if email and not error else ""
        return sheet("invite", "Invite an admin", body, "Grant access" if state == "manual" else "Send invite", state, target, intro)

    group("invite", "Invite an admin", "L2-114 L2-118",
          {st: invite_sheet(st) for st in ("default", "editor", "owner", "duplicate", "invalid", "busy", "failed", "manual")},
          origin="admins", kind="dialog")

    def remove_member(state):
        name, email, _, _ = TEAM[1 if state == "tom" else 2]
        return confirm(f"Remove {name}?", f"<p>They’re signed out straight away and can’t sign in with {email} again. "
                       "The images they uploaded stay.</p>", admins(), path("admins"), "Remove access",
                       notice("team-notice", "removed-tom" if state == "tom" else "removed"), state, destructive=True)

    group("remove", "Remove admin access", "L2-114 L2-118",
          {st: remove_member(st) for st in ("default", "busy", "failed", "tom")}, origin="admins", kind="dialog", na=no_input)

    # The Oggio score: what families see, how the engine got there, and who changed it.
    SCORE_STATES = {"default": DINO, "overridden": EVENTS[1], "review": EVENTS[5], "new": EVENTS[4], "unscored": EVENTS[8],
                    "seashore": LIVE, "bats": EVENTS[3], "beach": EVENTS[6], "farm": EVENTS[7], "original": CONCERT}
    NEW_REASON = "Half the trail is closed for path repairs until July. Visited 12 June."

    def score_view(ev=DINO, d=None, *, state="default", log=()):
        d = d or S.SCORES[ev.key]
        head = event_head(ev, "score", ev in (LIVE, CONCERT))
        if state == "loading":
            return shell("events", head + '<p class="sr-only" role="status">Loading…</p><div class="adm-scoring" aria-hidden="true">'
                         '<div class="skeleton skeleton--art"></div><div>' + '<div class="skeleton skeleton--row"></div>' * 5 + '</div></div>')
        if state == "error":
            return shell("events", head + retry("the score", "event-score"))
        if state == "missing":
            return shell("events", '<h1>Event unavailable</h1>' +
                         empty("This event is no longer available", "Choose another event to review its score.",
                               button("Return to Events", path("events"))))
        eng, ok, over, swing = S.engine(d), S.enough(d), d["override"], d["swing"]
        pending, busy = swing and not over, state == "rescoring"
        name = S.tier(d)
        own = next(key for key, event in SCORE_STATES.items() if event == ev)
        banner = ""
        if pending:
            verb = "drop this" if swing[1] < swing[0] else "raise this"
            banner = f'''<section class="adm-swing" aria-labelledby="swing-title">{i("trending-down")}
  <div><p id="swing-title"><b>The engine wants to {verb} from {swing[0]} to {swing[1]}</b></p>
    <p>{swing[2]} Families still see {swing[0]} until you decide.</p></div>
  <div class="adm-swing__actions">{button("Set my own", modal("override-score", "review"), "btn btn--sm")}
    {button(f"Accept {swing[1]}", notice("score-notice", "accepted"), "btn btn--primary btn--sm")}</div>
</section>'''
        count = f'{d["sources"]} {"source" if d["sources"] == 1 else "sources"}'
        if busy:
            source = f'<p role="status">{icon("loader", "icon icon--sm spin")}Re-scoring — reading {count}…</p>'
        elif over:
            source = (f'<p class="adm-set">{i("user-check")}Set by {over[2]}, {over[3]}</p><blockquote>“{over[1]}”</blockquote>'
                      f'<p>{i("cpu")}Engine says {eng if ok else "New"} · {count} · {d["at"]}</p>')
        elif ok:
            source = f'<p>{i("cpu")}Engine score from {count} · {d["at"]}</p>'
        else:
            source = f'<p>{i("cpu")}Only {count} — the engine scores from {S.MIN_SOURCES}</p>'
        actions = button(i("pencil") + ("Change override" if over else "Override score"),
                         "" if busy else modal("override-score", own), "btn btn--primary")
        if over:
            actions += button(i("undo") + "Revert to engine", "" if busy else modal("revert-score"), "btn")
        else:
            again = notice("score-notice", "info") if ev == DINO else path("event-score", "rescoring")
            actions += button(i("refresh") + "Re-score now", "" if busy else again, "btn")
        rows = ""
        for (label, weight), rating, reason in zip(S.FACTORS, d["ratings"], d["reasons"]):
            number = rating if ok else '<span aria-hidden="true">–</span><span class="sr-only">Not rated</span>'
            share = f'<span>+{rating * weight / 100:.1f}</span>' if ok else ""
            rows += (f'<li><p><b>{label}</b> <span>× {weight}%</span></p><p class="adm-rating"><b>{number}</b>{share}</p>'
                     f'<p class="adm-why">{reason}</p></li>')
        past = list(log)
        if swing:
            past.append((f"Engine re-scored {swing[0]} → {swing[1]}, held for review", d["at"], False))
        if over:
            past.append((f"{over[2]} overrode to {over[0]}", over[3], True))
        past.append((f"Engine scored {eng}" if ok else "Engine checked — not enough sources", d["at"], False))
        past.append(("First scored when the event was added", "28 May", False))
        history = "".join(f"<li{' class=adm-person' if person else ''}><b>{what}</b> · {when}</li>" for what, when, person in past)
        value = "New" if name == "new" else S.shown(d)
        return shell("events", head + banner + f'''<div class="adm-scoring">
  <section class="adm-scorecard" aria-labelledby="live-title">
    <p id="live-title" class="adm-scorecard__label">{"Families see" if pending else "Live score"}</p>
    <p class="adm-scorecard__value">{S.mark(name, "xl")}<span>{value}</span></p>
    <p class="adm-scorecard__verdict">{S.TIERS[name][0]}</p>
    <div class="adm-scorecard__source">{source}</div>
    <div class="adm-scorecard__actions">{actions}</div>
  </section>
  <section>
    <div class="adm-pair"><h2>Engine breakdown</h2><p class="adm-ai">{i("sparkles")}Ratings and reasons by AI</p></div>
    <ul class="adm-factors">{rows}</ul>
    <p class="adm-total"><span>Engine score</span><b>{eng if ok else "Not enough sources"}</b></p>
    <h2>History</h2>
    <ol class="adm-history">{history}</ol>
  </section>
</div>''')

    score_states = {st: score_view(state=st) for st in ("default", "loading", "error", "missing", "rescoring")}
    score_states.update({st: score_view(ev) for st, ev in SCORE_STATES.items() if st != "default"})
    group("event-score", "Event score", "L2-114 L2-120 L2-123 L2-124 L2-129 L2-132", score_states, route="/events/:id/score",
          na={"empty": "Every event has a score record. With too few sources the page shows the `new` and `unscored` states."})

    def override_sheet(state):
        ev = SCORE_STATES.get(state, DINO)
        d = S.SCORES[ev.key]
        eng, ok, over = S.engine(d), S.enough(d), d["override"]
        value, reason = {"invalid": (64, "Too low")}.get(state, (84, NEW_REASON) if state in ("editing", "busy", "failed") else
                                                         (over[0] if over else eng if ok else 70, over[1] if over else ""))
        busy, short = state == "busy", state == "invalid"
        same = ok and value == eng
        name = S.tier_of(value, S.MIN_SOURCES)
        back = path("event-score", state if state in SCORE_STATES else "default")
        problem = f"Say why in at least {S.MIN_REASON} characters — families will read this."
        intro = (alert(f'<a href="#reason">{problem}</a>') if short else
                 alert("Couldn’t save the score. Your number and reason are still here. Please try again.") if state == "failed" else "")
        info = (f'<small id="reason-info" class="adm-issue">{problem}</small>' if short else
                '<small id="reason-info" class="text-caption">Shown to families beside “Reviewed by Oggio”.</small>')
        lock = " readonly" if busy else ""
        body = f'''{intro}<div class="adm-setscore">{S.mark(name, "lg")}
  <p><b>{value}</b><span>{S.TIERS[name][0]}</span></p>
  <p class="adm-ai">{i("cpu")}Engine: {eng if ok else "New"}</p>
</div>
<div class="range-field">
  <div class="range-field__head"><label class="section-label" for="score">Score</label>
    <input class="input adm-number" type="number" min="0" max="100" value="{value}" aria-label="Score, 0 to 100"{lock}></div>
  <input class="range" id="score" type="range" min="0" max="100" value="{value}"{" disabled" if busy else ""}>
  <div class="range-field__ends"><span>0</span><span>60 · Worth the trip</span><span>85 · Favourite</span><span>100</span></div>
</div>
<div class="field"><label class="section-label" for="reason">Why are you changing it?</label>
  <textarea id="reason" class="textarea" rows="3" maxlength="280" aria-describedby="reason-info" aria-invalid="{str(short).lower()}"
    placeholder="e.g. The bad reviews were about last year’s venue — we visited the new one in May."{lock}{"" if busy or reason else " autofocus"}>{reason}</textarea>
  {info}
</div>
<p class="adm-keeps">Your score stays until someone reverts it. The engine keeps re-scoring underneath, and if its number moves {S.HOLD} points away from yours, you’ll be asked to look again.</p>'''
        target = ("" if same or busy else modal("override-score", "invalid") if short or not reason else
                  notice("score-notice", "success") if ev == DINO else back)
        controls = button("Cancel", "" if busy else back, "btn btn--ghost")
        controls += button(f"Set score to {value}", target, "btn btn--primary", ' aria-busy="true"' if busy else "")
        return dialog("Override score", body, controls, under=score_view(ev), close_href=back, busy=busy)

    group("override-score", "Override score", "L2-114 L2-120 L2-130",
          {st: override_sheet(st) for st in ("default", "editing", "invalid", "busy", "failed", *list(SCORE_STATES)[1:])},
          origin="event-score", kind="dialog")

    def revert_score(state):
        ev = SCORE_STATES["overridden"]
        d = S.SCORES[ev.key]
        eng, (value, _, by, _) = S.engine(d), d["override"]
        return confirm(f"Go back to the engine’s {eng}?",
                       f"<p>{by}’s score of {value} and its reason come off the event. Families see {eng} from now, "
                       "and the nightly re-score takes over again.</p>", score_view(ev), path("event-score", "overridden"),
                       "Use the engine’s score", notice("score-notice", "reverted"), state, cancel=f"Keep {value}")

    group("revert-score", "Revert to the engine’s score", "L2-114 L2-131",
          {st: revert_score(st) for st in ("default", "busy", "failed")}, origin="event-score", kind="dialog", na=no_input)

    def message(base, copy, tone="success", action="", url=""):
        return base + toast_region(toast(tone, copy, action, url), alert=tone == "danger")

    def messages(sid, title, code, origin, states):
        missing = {tone: "This outcome appears inline or in the confirmation dialog."
                   for tone in ("info", "warning", "danger") if tone not in states}
        group(sid, title, "L2-114 " + code, states, origin=origin, kind="notification", na=missing)

    messages("event-notice", "Events feedback", "L2-115 L2-117", "events", {
        "success": message(events("default", DINO), "Home page updated. Visitors see the new event now.", "success",
                           "View", notice("home-notice", "success")),
        "danger": message(events("default"), "Couldn’t change the home page.", "danger", "Retry", modal("set-home", "from-events")),
    })
    messages("home-notice", "Home page feedback", "L2-117", "home-page", {
        ("success" if e == DINO else e.key): message(home(pick=e, live=e), f"Home page updated. Visitors see {e.title} now.")
        for e in ALTERNATIVES
    })
    messages("image-notice", "Image feedback", "L2-116 L2-364", "event-images", {
        "success": message(images("saved"), "Alt text saved."),
        "cover": message(images("cover-set"), "New cover set. Today shows it from now."),
        "uploaded": message(images("uploaded"), "2 images added."),
        "generated": message(images("generated"), "Generated image added. Check its alt text."),
        "deleted": message(images("deleted"), "Image deleted.", "info", "Undo", path("event-images")),
        "deleted-cover": message(images("deleted-cover"), "Image deleted.", "info", "Undo", path("event-images")),
        "info": message(images(), "Image restored."),
        "warning": message(images(), "One image needs alt text.", "warning", "Review", path("event-images", "invalid")),
        "danger": message(images("deleted"), "This image can no longer be restored.", "danger"),
    })
    dino, printed, cinema = (S.SCORES[key] for key in ("dino", "printmaking", "cinema"))
    messages("score-notice", "Score feedback", "L2-129 L2-130 L2-131 L2-132", "event-score", {
        "success": message(score_view(DINO, {**dino, "override": (84, NEW_REASON, "Priya Shah", "Just now")}),
                           "Score overridden. Families see it with “Reviewed by Oggio”."),
        "reverted": message(score_view(EVENTS[1], {**printed, "override": None},
                                       log=[("Priya Shah went back to the engine’s score", "Just now", True),
                                            ("Tom Okafor overrode to 88", "8 Jun", True)]), "Back to the engine’s score."),
        "accepted": message(score_view(EVENTS[5], {**cinema, "swing": None},
                                       log=[("Priya Shah accepted 71 → 53", "Just now", True),
                                            ("Engine re-scored 71 → 53, held for review", cinema["at"], False)]),
                            "New score accepted and live."),
        "info": message(score_view(log=[("Engine re-scored — no change", "Just now", False)]), "Re-scored. No change.", "info"),
        "danger": message(score_view(), "Couldn’t re-score. Families still see 91.", "danger", "Retry", path("event-score", "rescoring")),
    })
    messages("team-notice", "Admin feedback", "L2-118", "admins", {
        "success": message(admins("invited"), "Invite sent. They can sign in with Google once they accept."),
        "resent": message(admins(), "Invite sent to Josh Bennett."),
        "cancelled": message(admins("cancelled"), "Invite cancelled.", "info"),
        "removed": message(admins("removed"), "Ellie Marsh can no longer sign in.", "info"),
        "removed-tom": message(admins("removed-tom"), "Tom Okafor can no longer sign in.", "info"),
        "info": message(admins("manual"), "Access granted. Share the sign-in link.", "info"),
        "danger": message(admins(), "Couldn’t resend the invite.", "danger", "Retry", notice("team-notice", "resent")),
    })

    # Carousels (L1-027) reuse this kit.
    import carousels
    from types import SimpleNamespace
    carousels.register(SimpleNamespace(**{**globals(), **locals()}))
    # Event details (L1-034) reuse it too.
    import events
    events.register_admin(SimpleNamespace(**{**globals(), **locals()}))
    # So do collections (L1-037).
    collection.register_admin(SimpleNamespace(**{**globals(), **locals()}))
