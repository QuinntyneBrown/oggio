"""Oggio Admin · Carousels: the list, the editor, its dialogs and messages (L2-143 to L2-150).

The family side of the carousels lives in build.py with Today. These admin screens have no Magic Patterns
design; they follow the Oggio Admin layout and reuse its kit, passed in by admin.register.
"""
from html import escape

import carousel_sources
import collection
import tags as T

KINDS = {
    "hand": ("Hand-picked", "You choose the events and their order. AI can suggest more."),
    "auto": ("Automatic", "A rule fills it from the catalogue every day."),
    "personal": ("Personal", "A template that Oggio fills for each family from their own answers."),
    "collections": ("From collections", "Fills itself from one or more collections"),
    "tags": ("From tags", "Fills itself with what carries the tags you choose"),
    "query": ("From a query", "Fills itself with what a query finds"),
}
RULES = {
    "This morning": "Events that start before noon, earliest first.",
    "This afternoon": "Events that start from noon to 4:59 PM, earliest first.",
    "This evening": "Events that start at 5 PM or later, earliest first.",
    "Free": "Events with no charge, nearest first.",
    "Close to home": "Events 15 minutes away or less, nearest first.",
    "New on Oggio": "Events first seen in the last 24 hours, newest first.",
    "Family favourites": "Events with an Oggio score of 85 or more, highest first.",
    "This weekend": "Events on the coming Saturday and Sunday that suit the family, best fit first. Left out on Sundays.",
}
SIGNALS = {
    "A person’s interest": ("{name} {interest}", "One carousel for each person and interest with enough events. Up to 3 per family."),
    "Children together": ("{children} {ages}", "Events whose age range fits every child. Needs two or more children."),
    "Faith": ("{faith}", "Events tagged for the family’s faith. Only for families who shared one."),
    "Good fits": ("", "The best-ranked events after today’s picks."),
    "Something you saved": ("{saved}", "Events like the one the family saved most recently. Left out for families with nothing saved."),
    "A night out": ("{when}", "Evening events for two adults, for families with a partner who booked a sitter in the last 14 days."),
}
TOPUPS = ["Off", "Suggest events for me to approve", "Add matching events automatically"]
# key: title, note, kind, wide, status, rule or signal, chosen events, events AI wants to add, flag
CAROUSELS = [
    ("afternoon", "This afternoon", "Starts between noon and 5", "auto", True, "Live", "This afternoon", (), (), ""),
    ("interest", "Because {name} loves {interest}", "", "personal", False, "Live", "A person’s interest", (), (), ""),
    ("together", "For {children} together", "Things {children} can both do", "personal", False, "Live", "Children together", (), (), ""),
    ("free", "Free today", "", "auto", False, "Live", "Free", (), (), ""),
    ("sunshine", "Out in the sunshine", "", "hand", False, "Live", "", ("seashore", "dino", "beach", "farm", "bats"), ("cinema",), ""),
    ("faith", "Because you’re {faith}", "", "personal", False, "Live", "Faith", (), (), ""),
    ("favourites", "Family favourites", "Oggio score of 85 or more", "auto", False, "Live", "Family favourites", (), (), ""),
    ("saved", "Because you saved {saved}", "", "personal", False, "Live", "Something you saved", (), (), ""),
    ("night", "Just the two of you", "Because you booked a sitter {when}", "personal", False, "Live", "A night out", (), (), ""),
    ("weekend", "Coming up this weekend", "", "auto", True, "Live", "This weekend", (), (), ""),
    ("new", "New on Oggio", "Added in the last 24 hours", "auto", False, "Paused", "New on Oggio", (), (), ""),
    ("make", "Make something", "", "hand", False, "Draft", "", ("printmaking",), (), ""),
    ("collections", "Summer days out", "", "collections", False, "Draft", "", ("summer", "free"), (), ""),
    # L2-412 and L2-413: for "tags" the chosen tags, for "query" the query. Patio nights' one tag is no longer in use.
    ("datenight", "Date night", "", "tags", False, "Live", "", carousel_sources.CHOSEN["tags"], (), ""),
    ("patio", "Patio nights", "", "tags", False, "Live", "", carousel_sources.CHOSEN["tags-unused"], (), ""),
    ("evenings", "Evenings out", "", "query", False, "Draft", "", (), (), ""),
]
IN_USE = {t for t, _ in T.IN_USE}
SUGGESTED = [
    ("sea", "By the sea", "Sand, shingle and salt air", "hand", True, "Draft", "", ("seashore", "beach", "cinema"), (),
     "Three seafront events fall on the next two weekends."),
    ("animals", "Animals up close", "", "hand", False, "Draft", "", ("farm", "seashore", "bats"), (),
     "Goats, crabs and bats: three events where children meet animals this fortnight."),
]
WHY = {
    "seashore": "Rock pooling with a guide on Hove Lagoon beach.",
    "beach": "A beach clean by the West Pier, pickers provided.",
    "cinema": "An outdoor screening on the seafront lawns.",
    "farm": "Feeding and petting goats, built for young children.",
    "bats": "A dusk walk with bat detectors for children.",
    "dino": "A woodland trail, outdoors all the way round.",
    "printmaking": "A hands-on print workshop for families.",
}
MINUTES = {"seashore": 12, "printmaking": 9, "dino": 22, "bats": 14, "lego": 8, "cinema": 11, "beach": 7, "farm": 24, "lanterns": 10}
MIN_EVENTS, MAX_EVENTS, MAX_LIVE = 3, 30, 20


def register(k):
    S, i, icon, button, flag, path, modal, notice = k.S, k.i, k.icon, k.button, k.flag, k.path, k.modal, k.notice
    events = {e.key: e for e in k.EVENTS}
    published = [e for e in k.EVENTS if not e.draft]
    by_key = {c[0]: c for c in CAROUSELS + SUGGESTED}

    def state_of(key):
        c = by_key[key]
        named = {"sunshine": "default", "sea": "suggested", "animals": "suggested", "make": "thin", "faith": "faith",
                 "saved": "saved", "night": "night-out", "weekend": "weekend", "collections": "collections",
                 "datenight": "tags", "patio": "tags-unused", "evenings": "query"}
        return named.get(key, "automatic" if c[3] == "auto" else "personal")

    def filled(c):
        key, _, _, kind, _, _, source, chosen, waiting, _ = c
        if kind == "hand":
            n = len(chosen)
            return f'<b>{n}</b> {"event" if n == 1 else "events"} · Sample household {min(n, 1)} qualify (3 needed)'
        if kind == "collections":
            return f'From {len(chosen)} {"collection" if len(chosen) == 1 else "collections"}'
        if kind == "tags":
            more = f" +{len(chosen) - 2}" if len(chosen) > 2 else ""
            return f'Tags: {escape(", ".join(chosen[:2]))}{more}'
        if kind == "query":
            return "Query"
        return f'<b>{"Rule" if kind == "auto" else "Signal"}:</b> {source}'

    def issue(c):
        _, _, _, kind, _, status, _, chosen, waiting, _ = c
        if kind == "hand" and len(chosen) < MIN_EVENTS:
            return f'<span class="adm-issue">{i("alert-triangle")}Needs {MIN_EVENTS} events</span>'
        if kind == "tags" and not IN_USE.intersection(chosen):
            return f'<span class="adm-issue">{i("alert-triangle")}Needs a tag</span>'
        if waiting:
            return f'<span class="adm-set">{i("sparkles")}{len(waiting)} to review</span>'
        return ""

    def status_pill(status):
        return f'<span class="adm-status {"adm-published" if status == "Live" else ""}">{status}</span>'

    # ---- the carousel as families see it, with the admin catalogue ------------------------------
    def card(e):
        d = S.SCORES[e.key]
        free = e.key in ("seashore", "beach")
        line = f'{e.day} · {e.time.split(" ")[0]} · {MINUTES[e.key]} min'
        photo = (k.image(e.images[0]) if e.images else '<span class="art"></span>')
        return ('<span class="event-card">'
                f'<span class="event-card__art">{photo}{"<span class=\'event-card__free\'>Free</span>" if free else ""}'
                f'<span class="event-card__score">{S.badge(S.shown(d), S.tier(d), small=True)}</span></span>'
                f'<span class="event-card__meta">{line}</span>'
                f'<span class="event-card__title">{escape(e.title)}</span><span class="event-card__where">{escape(e.venue)}</span></span>')

    def family(title, sub, wide, keys):
        cards = "".join(f"<li>{card(events[key])}</li>" for key in keys)
        return f'''<div class="carousel{" carousel--wide" if wide else ""}">
  <div class="carousel__head"><div><p class="carousel__title">{title}</p>{f'<p class="carousel__note">{sub}</p>' if sub else ""}</div></div>
  <ul class="carousel__track" tabindex="0" aria-label="Preview of {escape(title)}">{cards}</ul>
</div>'''

    # ---- list ---------------------------------------------------------------------------------
    def row(c, n, total, opened):
        key, title, sub, kind, wide, status, _, _, _, _ = c
        name = escape(title)
        link = path("carousel", state_of(key))
        size = "Wide" if wide else "Standard"
        live = status == "Live"
        actions = button(i("pencil") + "Edit", link, "adm-option")
        if n > 1:
            actions += button(i("arrow-up") + "Move up", notice("carousel-notice", "moved"), "adm-option")
        if n < total:
            actions += button(i("arrow-down") + "Move down", notice("carousel-notice", "moved"), "adm-option")
        actions += (button(i("pause") + "Pause", notice("carousel-notice", "paused"), "adm-option") if live else
                    button(i("check") + "Publish", modal("publish-carousel"), "adm-option"))
        actions += button(i("trash") + "Delete", modal("delete-carousel"), "adm-option")
        return f'''<li class="adm-row adm-crow">
  <a href="{link}" class="adm-open">
    <span class="adm-order"><span class="sr-only">Position </span>{n}</span>
    <span class="adm-summary">
      <span><b class="adm-crop" title="{name}">{name}</b></span>
      <small class="adm-crop">{sub or "No note"} · {size}</small>
      <span class="adm-compact"><span>{KINDS[kind][0]}</span><span>{filled(c)}</span>{issue(c)}<span>{status}</span></span>
    </span>
  </a>
  <span class="adm-col">{KINDS[kind][0]}</span>
  <span class="adm-col">{filled(c)}{issue(c)}</span>
  <span class="adm-col">{status_pill(status)}</span>
  <details class="adm-actions"{" open" if opened else ""}>
    <summary aria-label="Actions for {name}" title="Actions for {name}">{icon("more")}</summary>
    <div class="adm-menu">{actions}</div>
  </details>
</li>'''

    def suggestion(c):
        key, title, sub, _, wide, _, _, chosen, _, why = c
        thumbs = "".join(f'<span class="adm-thumb">{k.image(events[e].images[0])}</span>' for e in chosen)
        review = path("carousel", "suggested")
        return f'''<li class="adm-suggest">
  <div>{flag(i("sparkles") + "Suggested by AI")}<h2>{title}</h2>
    <p class="text-muted">{len(chosen)} events · {"Wide" if wide else "Standard"}{" · “" + sub + "”" if sub else ""}</p>
    <p class="adm-ai">{i("cpu")}<span>{why}</span></p></div>
  <div class="adm-suggest__thumbs" aria-hidden="true">{thumbs}</div>
  <div class="adm-tools">{button("Review", review, "btn btn--sm btn--primary", f' aria-label="Review {title}"')}
    {button("Dismiss", notice("carousel-notice", "dismissed"), "btn btn--sm btn--ghost", f' aria-label="Dismiss {title}"')}</div>
</li>'''

    def carousels(state="default", rows=None, waiting=SUGGESTED):
        base = [] if state == "empty" else rows or CAROUSELS
        live = [c for c in base if c[5] == "Live"]
        drafts = [c for c in base if c[5] != "Live"]
        current = state if state in ("live", "drafts", "suggested") else "default"
        shown = live if state == "live" else drafts if state == "drafts" else base
        asking = state == "suggesting"
        ask = (button(i("loader") + "Reading 9 upcoming events…", "", "btn", ' aria-busy="true"') if asking else
               button(i("sparkles") + "Suggest carousels", "" if state == "ai-unavailable" else path("carousels", "suggesting"), "btn"))
        head = k.summary("Carousels", f"{len(live)} live · {len(drafts)} drafts · families see them in this order, under today’s picks",
                         f'<div class="adm-headtools">{ask}{button(i("plus") + "New carousel", path("carousel", "new"))}</div>')
        filters = "".join(
            f'<a href="{path("carousels", name)}"' + (' aria-current="page"' if name == current else "") + f'>{label}<span>{n}</span></a>'
            for name, label, n in (("default", "All", len(base)), ("live", "Live", len(live)), ("drafts", "Drafts", len(drafts)),
                                   ("suggested", "Suggested", len(waiting) if base else 0)))
        head += f'<nav class="adm-filters" aria-label="Filter">{filters}</nav>'
        if state == "ai-unavailable":
            head += (f'<p class="adm-banner" role="status">{i("info")}<span>Suggestions aren’t available right now. '
                     'Everything else works.</span></p>')
        elif asking:
            head += '<p class="sr-only" role="status">Reading 9 upcoming events…</p>'
        if state == "loading":
            body = k.skeleton()
        elif state == "error":
            body = k.retry("carousels", "carousels")
        elif state == "empty":
            body = k.empty("No carousels yet", "Families see only today’s picks until one is live. Start one yourself, or let AI propose a few from the catalogue.",
                           f'<div class="cluster">{button(i("plus") + "New carousel", path("carousel", "new"))}'
                           f'{button(i("sparkles") + "Suggest carousels", path("carousels", "suggesting"), "btn")}</div>', "rows")
        elif state == "suggested":
            body = (f'<ul class="adm-suggestions">{"".join(suggestion(c) for c in waiting)}</ul>'
                    '<p class="text-caption adm-footnote">AI reads public event details only. A suggestion is a draft: it reaches families when you publish it. '
                    'Unused suggestions are cleared after 7 days.</p>') if waiting else k.empty(
                "No suggestions right now", "The next ones arrive after tonight’s update.",
                button(i("sparkles") + "Suggest carousels", path("carousels", "suggesting"), "btn"), "sparkles")
        else:
            note = ""
            if state in ("default", "menu-sunshine", "suggesting") and waiting:
                note = (f'<p class="adm-banner">{i("sparkles")}<span><b>{len(waiting)} suggestions</b> from AI are waiting.</span>'
                        f'<a href="{path("carousels", "suggested")}">Review</a></p>')
            total = len(base)
            body = (note + '<div class="adm-row adm-labels" aria-hidden="true"><span>Carousel</span><span>Kind</span><span>Filled by</span><span>Status</span></div>'
                    '<ol class="adm-list adm-ordered">'
                    + "".join(row(c, base.index(c) + 1, total, state == "menu-" + c[0]) for c in shown) + "</ol>")
        return k.shell("carousels", head + body)

    list_states = ("default", "live", "drafts", "suggested", "menu-sunshine", "suggesting", "ai-unavailable", "loading", "empty", "error")
    k.group("carousels", "Carousels", "L2-412 L2-413 L2-114 L2-143 L2-146 L2-147 L2-244 L2-245 L2-246 L2-331", {st: carousels(st) for st in list_states}, route="/carousels")

    # ---- editor -------------------------------------------------------------------------------
    def field(fid, label, value, *, limit=0, error="", optional=False, typ="text", hint="", ph=""):
        bad = f' aria-invalid="true" aria-describedby="{fid}-error"' if error else (f' aria-describedby="{fid}-hint"' if hint else "")
        more = f'<small id="{fid}-error" class="adm-issue">{error}</small>' if error else (
            f'<small id="{fid}-hint" class="text-caption">{hint}</small>' if hint else "")
        count = f'<span class="field__counter">{len(value)} / {limit}</span>' if limit else ""
        opt = ' <span class="text-caption">optional</span>' if optional else ""
        return (f'<div class="field"><label class="section-label" for="{fid}">{label}{opt}</label>'
                f'<input class="input" id="{fid}" type="{typ}" value="{escape(value)}"{f" maxlength={limit}" if limit else ""}'
                f'{f" placeholder=\'{ph}\'" if ph else ""}{bad}>{more}{count}</div>')

    def radios(name, legend, options, picked, extra=""):
        items = "".join(f'<label><input type="radio" name="{name}"{" checked" if label == picked else ""}>'
                        f'<span><b>{label}</b>{f"<small>{desc}</small>" if desc else ""}</span></label>' for label, desc in options)
        return f'<fieldset class="adm-roles{extra}"><legend>{legend}</legend>{items}</fieldset>'

    def select(fid, label, options, picked, meaning):
        opts = "".join(f'<option{" selected" if o == picked else ""}>{o}</option>' for o in options)
        return (f'<div class="field"><label class="section-label" for="{fid}">{label}</label>'
                f'<select class="select" id="{fid}" aria-describedby="{fid}-hint">{opts}</select>'
                f'<small id="{fid}-hint" class="text-caption">{meaning}</small></div>')

    def pick(e, n, total, mark=""):
        d = S.SCORES[e.key]
        name = escape(e.title)
        tools = ""
        for symbol, label, off in (("arrow-up", "Move up", n == 1), ("arrow-down", "Move down", n == total), ("x", "Remove", False)):
            tools += (f'<button type="button" class="btn btn--ghost btn--icon btn--sm" aria-label="{label}: {name}" title="{label}"'
                      f'{" disabled" if off else ""}>{i(symbol)}</button>')
        return f'''<li><span class="adm-thumb">{k.thumb(e)}</span>
  <span class="adm-summary"><span><b class="adm-crop" title="{name}">{name}</b>{mark}</span>
    <small class="adm-crop">{e.day} · {escape(e.venue)}</small><small>{"Qualifies" if n == 1 else "Different day"}</small></span>
  {S.badge(S.shown(d), S.tier(d), small=True)}<span class="adm-tools">{tools}</span></li>'''

    def editor(state="default"):
        key = {"default": "sunshine", "automatic": "favourites", "personal": "interest", "faith": "faith", "suggested": "sea",
               "thin": "make", "saved": "saved", "night-out": "night", "weekend": "weekend", "unsaved": "sunshine", "stale": "sunshine", "new": "", "invalid": "",
               "live": "collections", "collections": "collections", "tags": "datenight", "tags-unused": "patio",
               "tags-invalid": "", "query": "evenings", "query-error": "evenings"}.get(state, "sunshine")
        back = f'<a class="adm-back" href="{path("carousels")}">{i("arrow-left")}Carousels</a>'
        if state == "loading":
            return k.shell("carousels", back + k.summary("Carousel", "Loading…") + '<p class="sr-only" role="status">Loading…</p>'
                           '<div class="adm-editor" aria-hidden="true"><div>' + '<div class="skeleton skeleton--row"></div>' * 6
                           + '</div><div class="skeleton skeleton--art"></div></div>')
        if state == "error":
            return k.shell("carousels", back + k.summary("Carousel", "Out in the sunshine") + k.retry("this carousel", "carousel"))
        if state == "missing":
            return k.shell("carousels", "<h1>Carousel unavailable</h1>" + k.empty(
                "This carousel is no longer here", "Someone on the team may have deleted it.",
                button("Return to Carousels", path("carousels")), "rows"))
        fresh = not key
        if fresh:
            c = ("", "Weekend treats" if state == "tags-invalid" else "", "", "tags" if state == "tags-invalid" else "hand",
                 False, "Draft", "", (), (), "")
        else:
            c = by_key[key]
        _, title, sub, kind, wide, status, source, chosen, waiting, why = c
        if state == "unsaved":
            title, sub = "Out in the sunshine", "Dry feet not guaranteed"
        live, bad = status == "Live", state == "invalid"
        ai = state == "suggested"
        badges = (flag(i("sparkles") + "Suggested by AI") if ai else
                  flag("Live", "adm-success") if live else flag(status, "adm-muted"))
        heading = "New carousel" if fresh else title
        where = "Not saved yet" if fresh else f"Position {next((n for n, x in enumerate(CAROUSELS, 1) if x[0] == key), len(CAROUSELS) + 1)} of {len(CAROUSELS) + (1 if ai else 0)} on Today · {KINDS[kind][0]}"
        top = ""
        if state == "tags-invalid":
            top = k.alert('<b>Check 2 things.</b> <a href="#tag-find">Choose 1 to 10 tags.</a> · '
                          '<a href="#show-events">Choose at least one of events, films and restaurants.</a>')
        elif state == "tags-unused":
            top = (f'<p class="adm-banner adm-banner--warn">{i("alert-triangle")}<span>Nothing carries Patio season any more, so Today leaves '
                   'this carousel out. Add a tag in use.</span></p>')
        elif bad:
            top = k.alert('<b>Check 2 things.</b> <a href="#title">Give the carousel a title</a> · <a href="#until">“Show until” is before “Show from”</a>')
        elif state == "stale":
            top = (f'<p class="adm-alert" role="alert">{i("alert-circle")}<span><b>Tom Okafor changed this carousel 2 minutes ago.</b> '
                   f'Your changes are still here. Reload to see his, then save again.</span>{button("Reload", path("carousel"), "adm-text")}</p>')
        elif ai:
            top = (f'<p class="adm-banner">{i("cpu")}<span><b>Why AI suggests this:</b> {why} Change anything. '
                   'It reaches families only when you publish.</span></p>')
        if fresh:
            kind_part = radios("kind", "Kind", [KINDS[x] for x in KINDS], KINDS[kind][0])
            kind_part += '<small class="text-caption">The kind can’t be changed after the first save.</small>'
        else:
            kind_part = (f'<p class="adm-kind">{flag(KINDS[kind][0], "adm-ink")}<span>{KINDS[kind][1]}</span></p>')
        form = top + kind_part
        form += field("title", "Title", title, limit=40, error="Give the carousel a title." if bad else "",
                      hint="Families read this above the carousel." if fresh and not bad else "", ph="e.g. Out in the sunshine")
        form += field("note", "Note", sub, limit=80, optional=True, ph="A short line under the title")
        form += radios("size", "Size", [("Standard", "Small cards. Best for most carousels."), ("Wide", "Large cards. Use for one or two that lead.")],
                       "Wide" if wide else "Standard", " adm-roles--row")
        if kind == "collections":
            form += collection.source_form(k)
        elif kind in ("tags", "query"):
            form += carousel_sources.source_form(k, kind, state)
        elif kind == "auto":
            form += select("rule", "Rule", RULES, source, RULES[source])
        elif kind == "personal":
            slots, meaning = SIGNALS[source]
            where_used = "note" if source == "A night out" else "title"
            form += select("signal", "Signal", SIGNALS, source, meaning + (f" The {where_used} must use {' and '.join(slots.split()[:2])}." if slots else ""))
            form += (f'<p class="adm-keeps">{i("lock")}<span>You write the template. Oggio fills it for each family from their own answers, on their own '
                     'screen. Admin never shows which families it matched, or how many.</span></p>')
        else:
            n = len(chosen)
            add = button(i("plus") + "Add events", modal("carousel-events"), "btn btn--sm")
            form += f'<div class="adm-pair adm-sectionhead"><h2 id="events-title">Events <span class="text-muted">{n} of {MAX_EVENTS}</span></h2>{add}</div>'
            if n:
                form += (f'<p class="adm-banner adm-banner--warn" role="status">Fictional Toronto household · ages 5 and 8 · 30 min drive · 8:40 AM. '
                         f'1 of {n} events qualifies for this sample household. Add 2 more qualifying events to appear on Today. '
                         f'{button("Refresh", path("carousel"), "adm-text")}</p>')
            if n < MIN_EVENTS:
                short = MIN_EVENTS - n
                lead = "Add events yourself, or let AI find ones that fit the title." if fresh else f"Families see a carousel from {MIN_EVENTS} events. Add {short} more."
                form += (f'<p class="adm-banner adm-banner--warn">{i("alert-triangle")}<span>{lead}</span>'
                         + ("" if fresh and not title else f'{button(i("sparkles") + "Fill with suggestions", modal("carousel-events"), "adm-text")}') + '</p>')
            if waiting:
                rows = "".join(
                    f'<li><span class="adm-thumb">{k.thumb(events[w])}</span><span class="adm-summary"><span><b>{escape(events[w].title)}</b></span>'
                    f'<small>{events[w].day} · {escape(events[w].venue)}</small><small class="adm-ai">{i("cpu")}{WHY[w]}</small></span>'
                    f'<span class="adm-tools">{button("Add", path("carousel", "unsaved"), "btn btn--sm", f" aria-label=\'Add {escape(events[w].title)}\'")}'
                    f'{button("Skip", path("carousel", "unsaved"), "btn btn--sm btn--ghost", f" aria-label=\'Skip {escape(events[w].title)}\'")}</span></li>'
                    for w in waiting)
                form += (f'<section class="adm-topup" aria-labelledby="topup-title"><h3 id="topup-title">{i("sparkles")}'
                         f'{len(waiting)} new event could fit</h3><ul class="adm-picks">{rows}</ul></section>')
            if chosen:
                mark = flag(i("sparkles") + "Suggested by AI") if ai else ""
                form += ('<ol class="adm-picks" aria-labelledby="events-title">'
                         + "".join(pick(events[e], n, len(chosen), mark) for n, e in enumerate(chosen, 1)) + "</ol>")
            form += radios("topup", "Top up with AI", [(TOPUPS[0], "Only the events you choose."),
                                                         (TOPUPS[1], "New events that fit wait here for you to add or skip."),
                                                         (TOPUPS[2], "Up to 5 a night join the end. They show to families without a review.")],
                           TOPUPS[1])
        dates_error = "“Show until” must be on or after “Show from”." if bad else ""
        form += ('<div class="adm-fields2">' + field("from", "Show from", "2026-06-20" if bad else "", typ="date", optional=True)
                 + field("until", "Show until", "2026-06-14" if bad else "", typ="date", optional=True, error=dates_error) + "</div>")
        dirty = state in ("unsaved", "stale", "invalid", "tags-invalid", "query-error") or fresh or ai
        saved = "" if dirty else '<span class="text-caption">All changes saved</span>'
        if state in ("unsaved", "stale"):
            saved = '<span class="text-caption"><b class="adm-unsaved">Unsaved changes</b></span>'
        actions = "" if fresh else button(i("trash") + "Delete", notice("carousel-notice", "dismissed") if ai else modal("delete-carousel"), "btn btn--ghost adm-remove")
        if live:
            actions += button(i("pause") + "Pause", notice("carousel-notice", "paused"), "btn")
            actions += button("Save changes", notice("carousel-notice", "saved") if state == "unsaved" else path("carousel", "stale") if state == "stale" else "",
                              "btn btn--primary")
        else:
            retry = state if state in ("tags-invalid", "query-error") else ""
            actions += button("Save draft", path("carousel", retry) if retry else path("carousel", "invalid") if fresh and not bad else notice("carousel-notice", "saved") if not bad else path("carousel", "invalid"), "btn")
            actions += button("Publish", path("carousel", retry) if retry else path("carousel", "invalid") if fresh else modal("publish-carousel"),
                              "btn btn--primary")
        form = f'<form class="adm-form" novalidate>{form}<div class="adm-formactions">{saved}{actions}</div></form>'

        # Preview and history
        sample = ""
        if kind == "collections":
            sample = flag("Sample household", "adm-muted")
            preview, caption = collection.source_preview(title)
            if state == "live":
                sample = ""
                caption = "Visibility rules off · All published matches"
        elif kind in ("tags", "query"):
            preview, caption = carousel_sources.source_preview(k, kind, state, title, card)
        elif kind == "personal":
            sample = flag("Sample family", "adm-muted")
            if source == "Faith":
                preview = ('<p class="carousel__title">Because you’re Christian</p>'
                           '<p class="text-muted adm-nomatch">No events match the sample family this week. Families who match see it when 3 events do.</p>')
            elif source == "Something you saved":
                preview = family("Because you saved Dinosaur trail at Stanmer Park", "", wide, ("seashore", "farm", "beach", "lanterns"))
            elif source == "A night out":
                preview = family("Just the two of you", "Because you booked a sitter last Friday", wide, ("cinema", "lanterns", "bats"))
            elif source == "Children together":
                preview = family("For Leo and Ada together", "Things Leo (8) and Ada (5) can both do", wide, ("seashore", "dino", "farm", "beach"))
            else:
                preview = family("Because Leo loves dinosaurs", "", wide, ("dino", "printmaking", "farm"))
            caption = ("A made-up family (Maya, Luca, Leo 8, Ada 5) with a made-up saved event and a made-up sitter date. No real family, saved event or booking is shown here."
                       if source in ("Something you saved", "A night out") else
                       "A made-up family (Maya, Luca, Leo 8, Ada 5). No real family is shown here.")
        elif kind == "auto":
            keys = [e.key for e in published if S.enough(S.SCORES[e.key]) and S.shown(S.SCORES[e.key]) >= 85]
            preview = family(title, sub, wide, sorted(keys, key=lambda x: -S.shown(S.SCORES[x])))
            caption = f"{len(keys)} events match over the next 7 days. Families see the ones on today that suit them."
        elif chosen:
            preview = family(title or "Untitled carousel", sub, wide, chosen)
            caption = "All chosen events. Families see the ones on today that suit them, from 3 events."
        else:
            preview = f'<p class="carousel__title">{title or "Untitled carousel"}</p><p class="text-muted adm-nomatch">Add events to see the carousel.</p>'
            caption = ""
        log = {"sunshine": [("AI proposed 1 event to add", "Today, 04:10", False), ("Priya Shah published", "11 Jun", True),
                            ("Priya Shah created it", "11 Jun", True)],
               "sea": [("AI suggested this carousel", "Today, 04:10", False)],
               "make": [("Tom Okafor created it", "12 Jun", True)],
               "collections": [("Priya Shah created it", "12 Jun", True)]}.get(key, [] if fresh else [("Priya Shah published", "9 Jun", True), ("Priya Shah created it", "9 Jun", True)])
        history = "".join(('<li class="adm-person">' if person else "<li>") + f"<b>{what}</b><span>· {when}</span></li>"
                          for what, when, person in log)
        side = (f'<aside class="adm-side"><section class="adm-previewbox" aria-labelledby="preview-title">'
                f'<div class="adm-pair"><h2 id="preview-title">As families see it</h2>{sample}</div>{preview}'
                + (f'<p class="text-caption">{caption}</p>' if caption else "") + "</section>"
                + (f'<section><h2>History</h2><ol class="adm-history">{history}</ol></section>' if history else "") + "</aside>")
        return k.shell("carousels", back + k.summary(heading, where, "", badges) + f'<div class="adm-editor">{form}{side}</div>')

    edit_states = ("default", "automatic", "personal", "faith", "saved", "night-out", "weekend", "collections", "live", "tags", "tags-unused",
                   "tags-invalid", "query", "query-error", "new", "suggested", "thin", "invalid", "unsaved", "stale", "loading", "error", "missing")
    k.group("carousel", "Carousel", "L2-412 L2-413 L2-414 L2-368 L2-114 L2-141 L2-142 L2-144 L2-147 L2-148 L2-150 L2-244 L2-245 L2-246 L2-331", {st: editor(st) for st in edit_states},
            route="/carousels/:id", na={"empty": "A carousel with no events is the “new” and “thin” states."})

    # ---- Add events ---------------------------------------------------------------------------
    import picker
    for home in (False, True):
        states = [st for st in picker.STATES if not home or st not in ("limit", "suggesting", "ai-failed")]
        k.group("home-events" if home else "carousel-events", "Choose event" if home else "Add events to a carousel",
                "L2-114 L2-248 L2-250 L2-251 L2-252 " + ("L2-117" if home else "L2-145 L2-148 L2-249"),
                {st: picker.render(k, st, k.home() if home else editor(), home) for st in states},
                origin="home-page" if home else "carousel", kind="dialog")

    # ---- Publish and delete -------------------------------------------------------------------
    no_input = {"invalid": "This confirmation has no editable fields."}

    def publish(state):
        return k.confirm("Put “By the sea” live?",
                         f'<p><b>By the sea</b> joins Today at position {len(CAROUSELS) + 1} of {len(CAROUSELS) + 1}, with 3 hand-picked events. '
                         "Families see it when at least 3 events qualify for their household.</p>",
                         editor("suggested"), path("carousel", "suggested"), "Put it live", notice("carousel-notice", "success"), state)

    k.group("publish-carousel", "Publish a carousel", "L2-114 L2-146", {st: publish(st) for st in ("default", "busy", "failed")},
            origin="carousel", kind="dialog", na=no_input)

    def delete(state):
        return k.confirm("Delete “Out in the sunshine”?",
                         "<p>Out in the sunshine and its 5 chosen events come off Today. The events themselves stay.</p>",
                         editor(), path("carousel"), "Delete carousel", notice("carousel-notice", "deleted"), state,
                         destructive=True, cancel="Keep it")

    k.group("delete-carousel", "Delete a carousel", "L2-114 L2-146", {st: delete(st) for st in ("default", "busy", "failed")},
            origin="carousel", kind="dialog", na=no_input)

    # ---- Messages -----------------------------------------------------------------------------
    def swap(rows, a, b):
        rows = list(rows)
        rows[a], rows[b] = rows[b], rows[a]
        return rows

    def with_status(key, status):
        return [(*c[:5], status, *c[6:]) if c[0] == key else c for c in CAROUSELS]

    sea_live = (*SUGGESTED[0][:5], "Live", *SUGGESTED[0][6:9], "")
    k.messages("carousel-notice", "Carousel feedback", "L2-143 L2-144 L2-146 L2-147 L2-148", "carousels", {
        "success": k.message(carousels(rows=[*CAROUSELS, sea_live], waiting=SUGGESTED[1:]),
                             "By the sea is live. Families see it when at least 3 events qualify for their household."),
        "saved": k.message(editor(), "Changes saved. Families see them on their next visit."),
        "moved": k.message(carousels(rows=swap(CAROUSELS, 3, 4)), f"Out in the sunshine, now 4 of {len(CAROUSELS)}.", "info"),
        "paused": k.message(carousels(rows=with_status("sunshine", "Paused")), "Out in the sunshine is paused.", "info", "Undo", path("carousels")),
        "deleted": k.message(carousels(rows=[c for c in CAROUSELS if c[0] != "sunshine"]), "Carousel deleted.", "info", "Undo", path("carousels")),
        "dismissed": k.message(carousels("suggested", waiting=SUGGESTED[1:]), "Suggestion dismissed.", "info", "Undo", path("carousels", "suggested")),
        "info": k.message(carousels(), "2 new suggestions.", "info", "Review", path("carousels", "suggested")),
        "warning": k.message(carousels(rows=with_status("make", "Live")), "Make something is live, but has 1 event. Families see it from 3.",
                             "warning", "Add events", path("carousel", "thin")),
        "danger": k.message(carousels(), "Couldn’t save the new order. It’s back as it was.", "danger", "Retry", notice("carousel-notice", "moved")),
    })
