"""Admin · Events: the "View" switch, the Swipe deck and the image control (L1-025, L1-040, L2-407 to L2-411).

They follow the Events screen of the Magic Patterns project "Oggio Admin"
(https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=wE29xa2zP5EaRRw46wkpkE) with its `view`, `swipeTags`, `swipeFault` and
`imageFault` controls. Kept different on purpose (docs/design-parity.md): the mocks show the plain CSS drawing of L2-411, the one a
browser with no WebGPU and no WebGL gets, so the tilt, the parallax and the burst are not drawn. Every button and toggle is at least
44 px high around a 32 px pill, the card's foot reads only "Published" or "Draft", and the cast is the mocks' own. On a row the
image control is the last item of the tags line, not a line of its own, and below 992 px the "View" switch shows its icons alone.
Derived here: a card held mid-drag as a still picture, a round started again, and Swipe with no events at all.

A Swipe state is a point in one story. Priya picks "Date Night" and "Rainy day", adds the new tag "Sitter needed", and works through
the nine events. The image states use the three events of the "Needs images" tab.
"""
from dataclasses import replace
from html import escape

from admin import ALT, GENERATED, button, path
from tags import EVENT_TAGS, IN_USE, STYLE, tag_list

BOTH = ["Date Night", "Rainy day"]
NEW = "Sitter needed"
LONG = "A very long tag that tries to describe the whole evening out in full"
# The picture the model makes: (asset, the sentence it wrote). Seashore gets the design's beach photo, the parade a park at dusk.
MADE = {"seashore": ("admin/bc1", "Families with buckets exploring a pebble beach beside the pier"),
        "lanterns": ("admin/b1", "Families carrying lanterns along a park path at dusk"),
        "lego": ("carousels/crafts", "Children building at a craft table in a library")}
IMAGE_STATES = ("generating", "preview", "saving", "saved", "refused", "limit", "failed", "expired", "save-failed")
IMAGE_ALERTS = {"refused": "Nano Banana wouldn’t make this one. Open the event to write your own prompt.",
                "limit": "You can generate 3 times a minute. Try again in 20 seconds.",
                "failed": "Couldn’t generate an image. Try again.",
                "expired": "This preview has expired. Generate again.",
                "save-failed": "Image wasn’t saved. Try again."}

# Each Swipe state: at = the top card (0 is the first), picked = the pressed tags, done = (tagged, skipped).
#   says = the message above the card, alert = a failure, drag = a card held mid-drag, carried = tags a swipe has already added.
DECK = {
    "swipe": {},
    "swipe-tags": {"picked": BOTH},
    "swipe-new-tag": {"picked": [*BOTH, NEW], "extra": [NEW]},
    "swipe-new-tag-invalid": {"picked": BOTH, "typed": LONG, "problem": "Keep a tag to 60 characters."},
    "swipe-nudge": {"at": 1, "nudge": True, "swiped": True},
    "swipe-tagged": {"picked": BOTH, "at": 1, "done": (1, 0), "says": "Tagged Date Night, Rainy day", "undo": True, "swiped": True},
    "swipe-already": {"picked": ["Date Night"], "at": 6, "done": (2, 3), "says": "Already tagged Date Night", "swiped": True},
    "swipe-undone": {"picked": BOTH, "says": "Removed Date Night, Rainy day"},
    "swipe-save-failed": {"picked": BOTH, "alert": "Tags weren’t saved. Try again."},
    "swipe-undo-failed": {"picked": BOTH, "at": 1, "done": (1, 0), "alert": "Couldn’t undo. Try again.", "swiped": True},
    "swipe-drag-right": {"picked": BOTH, "drag": "right"},
    "swipe-drag-one": {"picked": ["Rainy day"], "at": 2, "done": (1, 1), "drag": "right", "swiped": True},
    "swipe-drag-next": {"drag": "right"},
    "swipe-drag-left": {"picked": BOTH, "at": 1, "done": (1, 0), "drag": "left", "swiped": True},
    "swipe-no-image": {"picked": BOTH, "at": 8, "done": (2, 6), "swiped": True},
    "swipe-end": {"picked": BOTH, "at": 9, "done": (3, 6), "swiped": True},
    "swipe-again": {"picked": [*BOTH, NEW], "extra": [NEW], "carried": {"seashore": [*BOTH, NEW]}},
    "swipe-needs": {"tab": "needs"},
    "swipe-loading": {"body": "loading"},
    "swipe-error": {"body": "error"},
    "swipe-no-results": {"body": "no-results"},
    "swipe-empty": {"body": "empty"},
}
DECK.update({"swipe-image-" + st: {"tab": "needs", "image": st} for st in IMAGE_STATES})
# The image control on a row of the list: "Midsummer lantern parade" on the "Needs images" tab. "several" has three at once.
ROWS = {"image-" + st: {"lanterns": st} for st in IMAGE_STATES}
ROWS["image-several"] = {"seashore": "generating", "lego": "preview", "lanterns": "saved"}
ROWS["image-unavailable"] = {}
STATES = (*DECK, *ROWS)

ICONS = {"list": '<path d="M3 6h.01M3 12h.01M3 18h.01M8 6h13M8 12h13M8 18h13"/>'}


def view_of(state):
    return "swipe" if state in DECK else "list"


def tab_of(state):
    return "needs" if state in ROWS or DECK.get(state, {}).get("tab") == "needs" else ""


def body_of(state):
    return DECK.get(state, {}).get("body", "")


def build(i, icon):
    def made(key):
        asset, alt = MADE[key]
        return f'<img src="../../assets/{asset}.jpg" alt="{escape(alt)}">'

    def view_switch(view):
        def choice(key, label, symbol, target):
            on = key == view
            # Below 992 px the word is not rendered and the icon stands alone, so the name is on the button (L2-407).
            return (f'<button type="button" role="radio" aria-label="{label}" aria-checked="{str(on).lower()}"{"" if on else " tabindex=" + chr(34) + "-1" + chr(34)}'
                    f' data-mock-href="{target}"><span>{i(symbol)}<span class="adm-view__word">{label}</span></span></button>')
        return ('<div class="adm-view" role="radiogroup" aria-label="View">' + choice("list", "List", "list", path("events"))
                + choice("swipe", "Swipe", "layers", path("events", "swipe")) + '</div>')

    def image_control(event, phase, where):
        """The buttons, the note and the alert of the image control (L2-410). `where` is "row" or "card"."""
        name = escape(event.title)
        prefix = "swipe-image-" if where == "card" else "image-"
        go = lambda st: path("events", prefix + st)
        home = path("events", "swipe-needs" if where == "card" else "needs")
        label = "Regenerate image" if event.images or phase == "saved" else "Generate image"
        hidden = f'<span class="sr-only"> for {name}</span>'
        again = button(f'<span>{i("sparkles")}{label}</span>', go("generating"), "adm-genimg__btn", f' aria-label="{label} for {name}"')
        save = button(f'<span>{i("check")}Save image{hidden}</span>', go("saving"), "adm-genimg__btn adm-genimg__btn--save")
        discard = button(f'<span>Discard{hidden}</span>', home, "adm-genimg__btn adm-genimg__btn--discard")
        unsaved = '<span class="adm-flag adm-ink adm-genimg__unsaved" role="status">Not saved</span>' if where == "card" else ""
        note = '<p class="adm-genimg__note" role="status">Preview. Not saved yet.</p>' if where == "row" else ""
        alert = f'<p class="adm-genimg__alert" role="alert">{IMAGE_ALERTS[phase]}</p>' if phase in IMAGE_ALERTS else ""
        if phase == "generating":
            inside = (f'<button type="button" class="adm-genimg__btn" disabled><span>{icon("loader", "icon icon--sm spin")}Generating…</span></button>'
                      f'<p class="sr-only" role="status">Generating an image for {name}…</p>')
        elif phase in ("preview", "save-failed"):
            inside = unsaved + save + discard + note + alert
        elif phase == "saving":
            inside = (unsaved + f'<button type="button" class="adm-genimg__btn adm-genimg__btn--save" disabled><span>{icon("loader", "icon icon--sm spin")}Saving…</span></button>'
                      + f'<button type="button" class="adm-genimg__btn adm-genimg__btn--discard" disabled><span>Discard{hidden}</span></button>' + note)
        elif phase == "saved":
            inside = again + f'<p class="adm-genimg__done" role="status">{i("check")}Image saved</p>'
        else:
            inside = again + alert
        return f'<div class="adm-genimg adm-genimg--{where}" data-no-swipe-keys>{inside}</div>'

    def row_image(event, state):
        """A row's thumb and its image control. Returns (thumb or None to keep the row's own, the control, the event as the row shows it)."""
        if state == "image-unavailable":
            return None, "", event
        phase = ROWS.get(state, {}).get(event.key, "")
        line = image_control(event, phase, "row")
        if phase == "generating":
            return "busy", line, event
        if phase in ("preview", "saving", "save-failed"):
            return "preview", line, event
        if phase == "saved":
            return "saved", line, replace(event, images=(GENERATED, *event.images))
        return None, line, event

    def thumb(event, kind, usual):
        """The row's picture while the image control works on it."""
        if kind == "busy":
            return f'<span class="adm-thumb adm-thumb--busy">{usual}<span class="adm-veil">{icon("loader", "icon spin")}</span></span>'
        if kind == "preview":
            return f'<span class="adm-thumb adm-thumb--preview">{made(event.key)}</span>'
        if kind == "saved":
            return f'<span class="adm-thumb">{made(event.key)}</span>'
        return f'<span class="adm-thumb">{usual}</span>'

    def said(tags):
        return ", ".join(tags)

    def toggle(label, pressed, colour="sand"):
        colour = STYLE.get(label, (colour,))[0]
        mark = i("check") if pressed else '<span class="adm-swipe__dot"></span>'
        return (f'<button type="button" class="adm-swipe__tag adm-swipe__tag--{colour}" aria-pressed="{str(pressed).lower()}" '
                f'data-mock-href="{path("events", "swipe" if pressed else "swipe-tags")}"><span>{mark}{escape(label)}</span></button>')

    def tag_bar(d):
        picked, extra = d.get("picked", []), d.get("extra", [])
        nudge = d.get("nudge", False)
        says = ("Pick tags first. A right swipe only moves on." if nudge else f"Swipe right adds {escape(said(picked))}" if picked
                else "Pick tags to add with a right swipe")
        clear = button("Clear tags", path("events", "swipe"), "adm-text") if picked else ""
        toggles = "".join(toggle(t, t in picked) for t, _ in IN_USE) + "".join(toggle(t, t in picked) for t in extra)
        problem = d.get("problem", "")
        wrong = f' aria-invalid="true" aria-describedby="swipe-new-problem"' if problem else ""
        new = (f'<form class="adm-swipe__new" action="{path("events", "swipe-new-tag")}"><label><span class="sr-only">New tag</span>'
               f'<input type="text" placeholder="New tag" value="{escape(d.get("typed", ""))}"{wrong}></label>'
               + button("Add", path("events", "swipe-new-tag"), "adm-text") + '</form>')
        problem = f'<p class="adm-issue" id="swipe-new-problem" role="alert">{problem}</p>' if problem else ""
        return (f'<div class="adm-swipe__bar{" adm-swipe__bar--nudge" if nudge else ""}" role="group" aria-labelledby="swipe-bar-says">'
                f'<div class="adm-swipe__barhead"><p id="swipe-bar-says" role="status">{says}</p>{clear}</div>'
                f'<div class="adm-swipe__pick"><div class="adm-swipe__tags">{toggles}</div>{new}</div>{problem}</div>')

    def progress(at, total, done):
        shown = min(at + 1, total)
        return (f'<div class="adm-swipe__progress"><p><b>{shown} of {total}</b></p>'
                f'<div class="progress adm-swipe__meter" role="progressbar" aria-label="Events swiped" aria-valuemin="0" aria-valuemax="{total}" '
                f'aria-valuenow="{at}" style="--value: {round(100 * at / total)}%"><div class="progress__bar"></div></div>'
                f'<p class="adm-swipe__counts">{done[0]} tagged · {done[1]} skipped</p></div>')

    def photo(event, alt=True):
        if not event.images:
            return ""
        key = event.images[0]
        return f'<img src="../../assets/admin/{key}.jpg" alt="{escape(ALT[key]) if alt else ""}">'

    def card(event, d):
        name = escape(event.title)
        phase = d.get("image", "")
        labels = [*EVENT_TAGS.get(event.key, []), *d.get("carried", {}).get(event.key, [])]
        if phase in ("preview", "saving", "save-failed", "saved"):
            picture = made(event.key)
        else:
            picture = photo(event) or f'<span class="adm-swipe__nophoto">{icon("image-off")}No image yet</span>'
        veil = f'<span class="adm-veil">{icon("loader", "icon icon--lg spin")}</span>' if phase == "generating" else ""
        tags = tag_list(labels, 4) if labels else '<p class="adm-swipe__none">No tags yet</p>'
        status = "Draft" if event.draft else "Published"
        picked = d.get("picked", [])
        stamp = "Next" if not picked else "+ " + escape(picked[0]) if len(picked) == 1 else f"+ {len(picked)} tags"
        drag = f' data-drag="{d["drag"]}"' if d.get("drag") else ""
        # The organiser's listing, when the event came from one; an editor's draft has none (L2-407 criterion 11).
        site = ("" if event.draft else f'<a class="adm-swipe__site" href="https://example.org/{event.key}" target="_blank" rel="noopener">'
                f'Organiser site{i("external-link")}<span class="sr-only"> for {name} (opens in a new tab)</span></a>')
        return f'''<article class="adm-swipe__card" aria-labelledby="swipe-title"{drag}>
  <div class="adm-swipe__photo">{picture}{veil}{image_control(event, phase, "card")}</div>
  <span class="adm-swipe__stamp adm-swipe__stamp--tag" aria-hidden="true">{stamp}</span>
  <span class="adm-swipe__stamp adm-swipe__stamp--skip" aria-hidden="true">Skip</span>
  <div class="adm-swipe__text">
    <h2 class="adm-swipe__title" id="swipe-title">{name}</h2>
    <p class="adm-swipe__line">{i("clock")}<span>{event.day} · {event.time}</span></p>
    <p class="adm-swipe__line">{i("map-pin")}<span>{escape(event.venue)}</span></p>
    {tags}
    <div class="adm-swipe__foot"><span class="adm-status {"" if event.draft else "adm-published"}">{status}</span>
      {site}<a class="adm-swipe__details" href="{path("event-details")}">Details{i("arrow-up-right")}<span class="sr-only"> of {name}</span></a></div>
  </div>
</article>'''

    def controls(event, d):
        name = escape(event.title)
        picked = d.get("picked", [])
        label = "Next" if not picked else "Tag " + escape(picked[0]) if len(picked) == 1 else f"Tag {len(picked)} tags"
        # The name starts with the words on the button (L2-409): "Tag Rainy day on {title}", "Tag 2 tags on {title}: Date Night, Rainy day".
        named = ("Next event" if not picked else f"Tag {escape(picked[0])} on {name}" if len(picked) == 1
                 else f"Tag {len(picked)} tags on {name}: {escape(said(picked))}")
        after = "swipe-tagged" if picked else "swipe-nudge"
        undo = button(i("undo"), path("events", "swipe-undone") if d.get("swiped") else "", "adm-swipe__undo",
                      ' aria-label="Undo last swipe" title="Undo last swipe"')
        return ('<div class="adm-swipe__controls">'
                + button(f'{i("x")}<span>Skip</span><kbd aria-hidden="true">&lt;</kbd>', path("events", "swipe-drag-left"), "adm-swipe__skip",
                         f' aria-label="Skip {name}" aria-keyshortcuts="&lt;"')
                + undo
                + button(f'{i("check")}<span>{label}</span><kbd aria-hidden="true">&gt;</kbd>', path("events", after), "adm-swipe__go",
                         f' aria-label="{named}" aria-keyshortcuts="&gt;"')
                + '</div><p class="adm-swipe__keys">Drag the card, or press <kbd>&lt;</kbd> to skip and <kbd>&gt;</kbd> to '
                + ("tag" if picked else "move on") + ' · <kbd>U</kbd> undoes</p>')

    def loading():
        return ('<p class="sr-only" role="status">Loading…</p><div class="adm-swipe" aria-hidden="true"><div class="adm-swipe__stage">'
                '<div class="adm-swipe__stack"><div class="adm-swipe__card adm-swipe__card--loading"></div></div></div></div>')

    def deck(state, shown):
        """The deck in the place of the rows. `shown` is the list's events for the active tab, in the list's order."""
        d = DECK[state]
        total, at, done = len(shown), d.get("at", 0), d.get("done", (0, 0))
        picked = d.get("picked", [])
        out = '<section class="adm-swipe" aria-label="Swipe through events">' + tag_bar(d) + progress(at, total, done)
        if at >= total:
            stage = ('<div class="adm-swipe__stage" data-graphics="css"><span class="adm-swipe__glow" aria-hidden="true"></span>'
                     f'<div class="adm-swipe__end"><span class="adm-swipe__endmark">{icon("check")}</span>'
                     f'<h2 tabindex="-1">That’s all {total} events</h2><p role="status">You tagged {done[0]} and skipped {done[1]} this round.</p>'
                     '<div class="adm-swipe__endactions">' + button("Start again", path("events", "swipe-again"))
                     + button("Undo last", path("events", "swipe-no-image"), "btn") + button("Back to list", path("events"), "btn btn--link")
                     + '</div></div></div>')
            return out + stage + '</section>'
        event = shown[at]
        glow = ""
        if d.get("drag") == "left":
            glow = ' data-glow="skip"'
        elif d.get("drag") == "right":
            glow = f' data-glow="{STYLE.get(picked[0], ("sand",))[0] if picked else "go"}"'
        if d.get("alert"):
            message = f'<p class="adm-swipe__message adm-swipe__message--alert" role="alert">{i("alert-triangle")}<span>{d["alert"]}</span></p>'
        elif d.get("says"):
            undo = button("<span>Undo</span>", path("events", "swipe-undone"), "adm-swipe__undolink") if d.get("undo") else ""
            message = f'<div class="adm-swipe__message"><p role="status">{escape(d["says"])}</p>{undo}</div>'
        else:
            message = '<div class="adm-swipe__message" hidden><p role="status"></p></div>'
        behind = "".join(f'<div class="adm-swipe__behind adm-swipe__behind--{n}" aria-hidden="true">{photo(e, alt=False)}</div>'
                         for n, e in reversed(list(enumerate(shown[at + 1:at + 3], 1))))
        out += (f'<div class="adm-swipe__stage" data-graphics="css"{glow}><span class="adm-swipe__glow" aria-hidden="true"></span>{message}'
                f'<div class="adm-swipe__stack">{behind}{card(event, d)}</div></div>' + controls(event, d))
        return out + '</section>'

    return view_switch, row_image, thumb, deck, loading


def notes(state):
    """The note a mock carries for what a still picture cannot show."""
    d = DECK.get(state, {})
    text = ("The card is held mid-drag. Past 120 px it is swiped on release; short of that it springs back." if d.get("drag") else
            "The tag bar shakes once here. With reduced motion it does not." if state == "swipe-nudge" else
            "Drawn with plain CSS, as a browser with no WebGPU and no WebGL gets it. The graphics add the tilt, the parallax and the burst."
            if state == "swipe" else
            "The picture is one the model made. Nothing is stored until “Save image”." if state in ("image-preview", "swipe-image-preview") else "")
    return f'<p class="mock-note" style="top: 5rem; right: 1rem;">{text}</p>' if text else ""
