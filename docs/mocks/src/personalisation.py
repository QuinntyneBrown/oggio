"""Personalisation and Not interested (L1-035, L2-305 to L2-316).

The Personalisation screen and its shared Not interested sheet come from the Magic Patterns project "Oggio"
(screen "Personalisation" of the Landing design). The Canadian cast and dollar prices replace the design's UK examples.
"Needs", quieter times, film certificates and streaming are in the design but not built (see the L2 Decisions), so they are
left out here. Derived here: loading, error, saving and failed states, and the toast's failure.
"""
ACTIVITIES = [
    ("films", "Films", "In cinemas"),
    ("nature", "Nature", "Trails, ravines, wildlife"),
    ("animals", "Animals", "Farms, zoos, feeding time"),
    ("arts", "Arts & crafts", "Making things"),
    ("books", "Books & stories", "Story times, libraries"),
    ("museums", "Museums", "Exhibitions, fossil digs"),
    ("music", "Music & dance", "Concerts, workshops"),
    ("theatre", "Theatre", "Plays, puppets, shows"),
    ("sport", "Sport", "Tasters and open days"),
    ("swimming", "Swimming", "Pools, splash pads"),
    ("festivals", "Festivals", "Parades, fairs, markets"),
]
LEVELS = {"films": "like", "nature": "love", "animals": "love", "arts": "like", "museums": "like", "swimming": "like"}
HIDDEN = [("Ukulele for beginners", "Not the right ages", "Jul 10"), ("Bug hunt in the ravine", "Just not this one", "Jul 8")]
MUTED = ["Riverdale Farm"]
REQS = "L2-305 L2-306 L2-307 L2-308 L2-309 L2-310 L2-313 L2-314 L2-316 L2-078 L2-080 L2-085 L2-086 L2-087 L2-088 L2-089"


def register(g):
    screen, add, icon, note, esc = g["screen"], g["add"], g["icon"], g["note"], g["esc"]
    P, D, N, app, dialog = g["P"], g["D"], g["N"], g["app"], g["dialog"]
    toast_region, toast, inert = g["toast_region"], g["toast"], g["inert"]

    def radios(label, items, chosen, cls):
        cards = "".join(
            f'<button type="button" role="radio" class="mode-card" aria-checked="{"true" if i == chosen else "false"}" '
            f'tabindex="{0 if i == chosen else -1}"><span class="mode-card__label">{t}</span><span class="mode-card__note">{n}</span></button>'
            for i, t, n in items)
        return f'<div class="mode-cards {cls}" role="radiogroup" aria-label="{label}">{cards}</div>'

    def mix(levels):
        rows = []
        for aid, name, hint in ACTIVITIES:
            level = levels.get(aid, "neutral")
            buttons = "".join(
                f'<button type="button" role="radio" class="level-picker__option level-picker__option--{lid}" '
                f'aria-checked="{"true" if level == lid else "false"}">{lab}</button>'
                for lid, lab in (("love", "Love"), ("like", "Like"), ("never", "Never")))
            rows.append(f'''<li class="activity-card activity-card--{level}"><p class="activity-card__name">{name}</p>
              <p class="activity-card__hint">{hint}</p>
              <div class="level-picker" role="radiogroup" aria-label="{name}: how much">{buttons}</div></li>''')
        return f'<ul class="activity-grid activity-grid--mix">{"".join(rows)}</ul>'

    def only(chosen):
        rows = "".join(
            f'''<li><button type="button" class="activity-toggle" aria-pressed="{"true" if aid in chosen else "false"}">
              <span class="activity-toggle__box" aria-hidden="true">{icon("check") if aid in chosen else ""}</span>
              <span><span class="activity-card__name">{name}</span><span class="activity-card__hint">{hint}</span></span></button></li>'''
            for aid, name, hint in ACTIVITIES)
        warn = ('<p class="personalise__warning" role="alert">'
                'Choose at least one activity, or only the featured pick will show.</p>') if not chosen else ""
        return f'<ul class="activity-grid activity-grid--only">{rows}</ul>{warn}'

    def pills(label, items, pressed, check=False):
        buttons = "".join(
            f'<button type="button" class="chip" aria-pressed="{"true" if t in pressed else "false"}">'
            f'{icon("check") if check and t in pressed else ""}{t}</button>' for t in items)
        lid = label.lower().replace(" ", "-")
        return f'<div class="personalise__row" role="group" aria-labelledby="{lid}"><p class="personalise__row-head" id="{lid}">{label}</p><div class="cluster">{buttons}</div></div>'

    def hidden(empty):
        if empty:
            return '<p class="empty-note">Nothing hidden. Tap ⋯ on any event or film and choose “Not interested”.</p>'
        chips = "".join(f'<button type="button" class="chip chip--removable" aria-label="Unmute {m}">{m}{icon("x")}</button>' for m in MUTED)
        rows = "".join(f'''<li class="hidden-row"><div><p class="hidden-row__title">{t}</p><p class="text-caption">{d} · {when}</p></div>
              <button type="button" class="btn btn--secondary btn--sm">{icon("rotate-ccw")}Bring back<span class="visually-hidden">: {t}</span></button></li>'''
                       for t, d, when in HIDDEN)
        return (f'<p class="personalise__muted">Muted organisers</p><div class="cluster">{chips}</div>'
                f'<ul class="hidden-list">{rows}</ul>')

    def page(*, mode="mix", levels=LEVELS, chosen=("films",), empty=False, saved="Saved", body=None):
        state = {"Saved": f'{icon("check")}Saved', "Saving": "Saving…",
                 "Failed": 'Couldn’t save. <button class="btn btn--link" type="button">Try again</button>'}[saved]
        hidden_attr = "" if saved == "Failed" else ' aria-hidden="true"'
        failed = " personalise__status--failed" if saved == "Failed" else ""
        into = mix(levels) if mode == "mix" else only(chosen)
        examples = [("Animal tales storytime", "11:00 AM · Rockcliffe Park branch", "toddler"),
                    ("River walk with a ranger", "10:00 AM · Gatineau Park", "outdoors"),
                    ("Family splash session", "1:00 PM · Plant Bath", "swim"),
                    ("Print a poster", "2:30 PM · Ottawa Art Gallery", "crafts"),
                    ("Fossil dig morning", "9:30 AM · Museum of Nature", "museum"),
                    ("Ball hockey for beginners", "4:00 PM · Jules Morin Park", "hockey")]
        count = 33
        if mode == "only":
            examples = [("Lighthouse Fox", "In cinemas · G", "")] if chosen else []
            count = len(examples)
        picture = lambda name: f"../../assets/carousels/{name}.jpg" if name else "../../assets/lighthouse-fox.jpg"
        rows = "".join(f'''<li><img src="{picture(image)}" alt="" width="44" height="44">
              <a class="preview-panel__pick" href="#"><strong>{title}</strong><small>{detail}</small></a>
              <button class="ni-button" type="button" aria-label="Not interested: {title}">{icon("more")}</button></li>''' for title, detail, image in examples)
        more = f"<p><small>and {count - len(examples)} more</small></p>" if count > len(examples) else ""
        preview = f"<ol>{rows}</ol>{more}" if rows else "<p>Nothing fits all of these at once. Loosen a limit or add an activity.</p>"
        reason = "Outside your chosen activities" if mode == "only" else "Over your price"
        form = body or f'''<div class="personalise__form">
            <section aria-labelledby="into"><h2 class="section-title" id="into">What you’re into</h2>
              {radios("How to use your activities", [("mix", "A mix, led by what you love", "Loves come first, the rest fills in. Never means never."),
                                                    ("only", "Only the activities I choose", "Pick films, and all you’ll see is films.")], mode, "mode-cards--2")}
              <p class="hint">{icon("info")}Today’s featured pick is the same for every family, so it always shows.</p>
              {into}
            </section>
            <section aria-labelledby="limits" class="personalise__limits"><h2 class="section-title" id="limits">Your limits</h2>
              <div class="personalise__row"><div class="personalise__row-head"><label for="travel">How far you’ll travel</label><span class="text-muted">Up to 25 min</span></div>
                <input class="range" id="travel" type="range" min="5" max="60" step="5" value="25" aria-valuetext="25 minutes"></div>
              {pills("Price per child", ["Free only", "Up to $5", "Up to $10", "Up to $20", "Any"], ["Up to $10"])}
              {pills("Times of day", ["Morning", "Afternoon", "Evening"], ["Morning", "Afternoon", "Evening"], check=True)}
              {pills("Indoors or out", ["Either", "Indoors", "Outdoors"], ["Either"])}
            </section>
            <section aria-labelledby="discovery"><h2 class="section-title" id="discovery">Something new?</h2>
              {radios("How adventurous", [("familiar", "Stick to favourites", "Mostly what you love"), ("balanced", "Balanced", "Favourites, plus a few others"),
                                          ("adventurous", "Surprise us", "More things you haven’t tried")], "balanced", "mode-cards--3")}
            </section>
            <section aria-labelledby="hidden-title"><h2 class="section-title" id="hidden-title" tabindex="-1">Not interested</h2>
              <p class="text-muted">Everything you’ve hidden from anywhere in Oggio. Bring any of it back.</p>
              {hidden(empty)}
              <button class="link-danger" type="button" data-mock-href="{P("personalisation", "reset")}">Start personalisation again</button>
            </section>
          </div>
          <aside class="preview-panel" aria-labelledby="preview-title"><h2 id="preview-title">What you’ll see</h2>
            <div class="preview-panel__featured"><img src="../../assets/charlie-brown-christmas.jpg" alt="" width="48" height="48">
              <div><small>Featured pick · always shows</small><strong>Charlie Brown Christmas</strong></div></div>
            <h3>{count} {"suggestion" if count == 1 else "suggestions"} for you</h3>{preview}
            <details><summary>3 left out{icon("chevron-down")}</summary><ul><li>{reason}<span>2</span></li><li>Too far<span>1</span></li></ul></details></aside>'''
        return app("household", f'''      <div class="page page--wide personalise">
        <a class="back-link" href="{P("household")}">{icon("arrow-left")}Household</a>
        <div class="personalise__top"><div><h1 class="page-title" tabindex="-1">Personalisation</h1>
          <p class="text-muted">What you’re into decides your For You row and every suggestion. Changes save as you make them.</p></div>
          <p class="personalise__status{failed}"{hidden_attr}>{state}</p></div>
        <p class="visually-hidden" role="status">{"" if saved == "Saving" else "Couldn’t save. Try again." if saved == "Failed" else "Saved"}</p>
        <div class="personalise__grid">{form}</div>
      </div>''', signed_in=True)

    screen("personalisation", "page", "Personalisation",
           ["default", "films-only", "nothing-chosen", "empty", "loading", "error", "saving", "failed", "reset"],
           route="/personalisation", opens_from="household", reqs=REQS)
    add("personalisation", "default", "A mix: Nature and Animals loved, five liked, the rest neutral. Two hidden events and one muted organiser.", page(),
        note("The live preview follows the form on small screens (L2-316).", "bottom: 6rem; right: 1rem;"))
    add("personalisation", "films-only", "Only the activities I choose, with Films picked: all they will see is films.", page(mode="only"))
    add("personalisation", "nothing-chosen", "Only, with nothing picked: a warning says only the featured pick will show.", page(mode="only", chosen=()))
    add("personalisation", "empty", "A first visit, or after Start again: every activity neutral and nothing hidden.", page(levels={}, empty=True))
    add("personalisation", "loading", "The household's choices are on their way.", page(body='''<div class="stack" aria-busy="true" aria-label="Loading your personalisation">
          <span class="skeleton skeleton--card" style="height: 10rem;"></span><span class="skeleton skeleton--card" style="height: 10rem;"></span>
          <span class="skeleton skeleton--card" style="height: 10rem;"></span></div>'''))
    add("personalisation", "error", "The choices could not be read.", page(body=f'''<div><p role="alert">We couldn’t load your personalisation.</p>
          <a class="btn btn--secondary" href="{P("personalisation")}">Try again</a></div>'''))
    add("personalisation", "saving", "A change is on its way to the server.", page(saved="Saving"))
    add("personalisation", "failed", "The last change did not save. The controls keep it, and Try again resends it.", page(saved="Failed"))
    add("personalisation", "reset", "Start again asks first. Keep it changes nothing.", dialog(
        "Start personalisation again?", "",
        f'<a class="btn btn--secondary" href="{P("personalisation")}" autofocus>Keep it</a>'
        f'<a class="btn btn--danger" href="{P("personalisation", "empty")}">Start again</a>',
        under=page(), close_href=P("personalisation"), sm=True, alert=True,
        desc="Every interest goes back to neutral and everything you hid comes back. Your household and weekly plans stay as they are."))

    # ---- Not interested sheet (L2-311) ----------------------------------------------------------------------------------
    screen("not-interested", "dialog", "Not interested", ["default", "reason", "busy", "invalid"], opens_from="today",
           reqs="L2-311 L2-312 L2-081 L2-087 L2-088 L2-089")
    # Effect lines use the app's wording (ReasonsFor in backend/src/Oggio.Domain/Personalisation.cs) and L2-311's limits:
    # 27 − 5 = 22 min, and a dollar below $12 stays at the household's $10 because a limit never rises (criteria 5 and 6).
    choices = [("once", "Just not this one", "Hides this only"), ("activity", "Not into animals", "Stops suggesting animals"),
               ("far", "Too far (27 min)", "Keeps trips to 22 min or less"), ("price", "Too expensive ($12)", "Keeps suggestions at $10 or less"),
               ("age", "Not right for our ages (2–8)", "Hides this and learns from it"), ("organiser", "Not Riverdale Farm", "Mutes everything from Riverdale Farm")]

    def sheet(chosen="once", busy=False, error=""):
        rows = "".join(f'''<label class="reason-option{" reason-option--on" if cid == chosen else ""}"><input type="radio" name="why"{" checked" if cid == chosen else ""}{" disabled" if busy else ""}>
            <span><span class="reason-option__label">{label}</span><span class="reason-option__effect">{effect}</span></span></label>''' for cid, label, effect in choices)
        alert = f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}<div class="alert__body"><p>{error}</p></div></div>' if error else ""
        body = f'''<div class="ni-event"><img src="../../assets/carousels/toddler.jpg" alt=""><div><p class="ni-event__title">Farm feeding time</p>
            <p class="text-caption">Sat, Jul 11 · 2:00 PM</p></div></div>
          <fieldset class="reason-list"><legend>Tell us why, and we’ll get it right next time</legend>{rows}</fieldset>{alert}'''
        go = (f'<button class="btn btn--primary" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Hiding…</button>' if busy else
              f'<a class="btn btn--primary" href="{N("not-interested-toast", "success")}">{icon("eye-off")}Hide it</a>')
        cancel = (f'<button class="btn btn--ghost" type="button" disabled>Cancel</button>' if busy else
                  f'<a class="btn btn--ghost" href="{P("today")}">Cancel</a>')
        return dialog("Not interested?", body, cancel + go, under=app("today", '<div class="page"><h1>Today</h1></div>'),
                      close_href=P("today"), sm=True, busy=busy)

    add("not-interested", "default", "Opened from ⋯ on a card. Just not this one is chosen.", sheet())
    add("not-interested", "reason", "Not Riverdale Farm is chosen, which mutes the organiser.", sheet("organiser"))
    add("not-interested", "busy", "Hiding: the choices and both buttons wait.", sheet("organiser", busy=True))
    add("not-interested", "invalid", "Hiding failed. The sheet stays open with the reason kept.", sheet("organiser", error="We couldn’t hide this. Try again."))

    # ---- Toast (L2-312) -------------------------------------------------------------------------------------------------
    screen("not-interested-toast", "notification", "Not interested toast", ["success", "danger"], opens_from="not-interested",
           reqs="L2-312", na={"info": "Hiding always confirms what changed.", "warning": "There is nothing to warn about after a hide."})
    link = f' <a href="{P("personalisation")}">Personalisation</a>'
    add("not-interested-toast", "success", "Muted the organiser. Undo puts it back. The link opens Personalisation.",
        app("today", '<div class="page"><h1>Today</h1></div>') + toast_region(toast("success", "Muted Riverdale Farm." + link, "Undo", P("today"))))
    add("not-interested-toast", "danger", "Undo failed because something else changed since.",
        app("today", '<div class="page"><h1>Today</h1></div>') + toast_region(toast("danger", "Couldn’t undo. Your latest change is kept."), alert=True))
