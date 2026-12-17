"""Grouped onboarding: About you, Your partner, Children, Getting about, and an answer edited from Household (L2-005, L2-012 to L2-016, L2-022 to L2-023, L2-224 to L2-231).

Source: Magic Patterns project Oggio, design "Landing", screens About You (oNFKWwjS9vB1hXnb7dJ1kg), Partner (a7snSgx9NDcTAVrhXpGz55),
Children (v8fvTPW9z3BEYfgEpNA5Ae), Driving (nRrLyKbnUvZKnFMLPrrncP), Faith, Location, Regular Plans, Edit Answer (dVewJUAYF7XAvWck4mk53x) and Household,
with the shared OnboardingShell and answers. This module replaces the one-question-per-screen pages (setup-name, setup-home, setup-partner-*,
setup-child-*, setup-cars and setup-travel). Faith, Where you live and Weekly plans stay in build.py with their new links and footer.

The design draws every state on this list as a value of its `state` control: `refused` is `invalid` here, and `failed` is `error`.
"""


def register(g):
    screen, add, icon, P, note, esc = g["screen"], g["add"], g["icon"], g["P"], g["note"], g["esc"]
    onboard, field, toggle_chip, save_failed, server_error = g["onboard"], g["field"], g["toggle_chip"], g["save_failed"], g["server_error"]
    setup_states, app, toast, toast_region, status = g["setup_states"], g["app"], g["toast"], g["toast_region"], g["status"]
    YOU, INTERESTS, LUCA, LEO, ADA, R_SETUP = g["YOU"], g["INTERESTS"], g["LUCA"], g["LEO"], g["ADA"], g["R_SETUP"]
    ONLY_PARTNER, ONLY_KIDS, SOLO, NO_COLLECTION = g["ONLY_PARTNER"], g["ONLY_KIDS"], g["SOLO"], g["NO_COLLECTION"]
    faith_body, loc_body, page_error = g["faith_body"], g["loc_body"], g["page_error"]
    D, dialog, failed, DEL_DESC, R_DIALOG = g["D"], g["dialog"], g["failed"], g["DEL_DESC"], g["R_DIALOG"]

    # ---- shared pieces ------------------------------------------------------------------------------------------
    def age_stepper(fid, label, value, *, lo, hi, disabled=False, error=""):
        shown = str(value) if value else ""
        dis = " disabled" if disabled else ""
        minus = " disabled" if disabled or not value or value <= lo else ""
        plus = " disabled" if disabled or (value or 0) >= hi else ""
        desc = f' aria-describedby="{fid}-error"' if error else ""
        inv = ' aria-invalid="true"' if error else ""
        err = f'<span class="field__error" id="{fid}-error" role="alert">{icon("alert-circle")}{error}</span>' if error else ""
        return (f'<div class="age-stepper"{" data-invalid" if error else ""}><label class="age-stepper__label" for="{fid}">{label}</label>'
                f'<div class="age-stepper__control">'
                f'<button class="age-stepper__btn" type="button" aria-label="One year younger"{minus}>{icon("minus")}</button>'
                f'<input class="age-stepper__input" id="{fid}" name="{fid}" type="text" inputmode="numeric" pattern="[0-9]*" maxlength="3" value="{shown}" placeholder="–"{desc}{inv}{dis}>'
                f'<button class="age-stepper__btn" type="button" aria-label="One year older"{plus}>{icon("plus")}</button></div>{err}</div>')

    def interests(fid, name, picked, disabled=False):
        n = len(picked)
        label = f"What {name} enjoys" if name else "What they enjoy"
        chips = "".join(toggle_chip(i, i in picked, disabled) for i in INTERESTS)
        return (f'<div class="person-fields__interests" role="group" aria-labelledby="{fid}-label"><div class="label-row">'
                f'<span class="field__label" id="{fid}-label">{label}</span><span class="person-fields__count">{f"{n} picked" if n else "Pick any"}</span></div>'
                f'<div class="chip-group">{chips}</div></div>')

    def person_fields(fid, name, age, picked, *, kind, ph, disabled=False, name_error="", age_error=""):
        lo, hi = (18, 120) if kind == "partner" else (0, 17)
        who = name or ("your partner" if kind == "partner" else "this child")
        return (f'<div class="person-fields"><span class="visually-hidden" aria-live="polite"></span><div class="person-fields__row">'
                f'{field(fid + "-name", "First name", name, placeholder=ph, error=name_error, attrs=" enterkeyhint=" + chr(34) + "next" + chr(34) + (" autocomplete=" + chr(34) + "off" + chr(34)), disabled=disabled)}'
                f'{age_stepper(fid + "-age", f"How old is {who}?", age, lo=lo, hi=hi, disabled=disabled, error=age_error)}</div>'
                f'{interests(fid, name, picked, disabled)}</div>')

    HOME = [("solo", "Just me", "user"), ("partner", "Me and a partner", "users"), ("kids", "Me and my kids", "baby"), ("family", "Me, a partner and kids", "home")]

    def home_cards(selected, disabled=False, error="", leaving=""):
        cards = "".join(
            f'<label class="choice-card"><input type="radio" name="home" value="{v}"{" checked" if v == selected else ""}{" disabled" if disabled else ""}>'
            f'<span class="choice-card__icon">{icon(ic)}</span><span class="choice-card__text"><span class="choice-card__label">{label}</span></span>'
            f'<span class="choice-card__tick">{icon("check")}</span></label>' for v, label, ic in HOME)
        err = f'<p class="field__error" id="home-error" role="alert" style="margin-top: var(--space-3);">{icon("alert-circle")}{error}</p>' if error else ""
        return (f'<fieldset class="form-group"><legend class="form-group__legend" id="home-legend">Who’s at home?</legend>'
                f'<div class="form-group__body"><div class="choice-grid" role="radiogroup" aria-labelledby="home-legend"{" aria-describedby=" + chr(34) + "home-error" + chr(34) if error else ""}>{cards}</div>{err}{leaving}</div></fieldset>')

    # ---- About you (L2-012, L2-013) ------------------------------------------------------------------------------
    ABOUT_T, ABOUT_L = "First, who’s this for?", "We’ll use your name and who’s at home to shape every pick."
    screen("setup-about", "page", "Setup · About you",
           ["default", "empty", "invalid", "solo", "with-partner", "with-kids", "removes", "loading", "error", "submitting"],
           route="/setup/about", opens_from="welcome",
           reqs="L2-005 L2-012 L2-013 L2-224 " + R_SETUP)

    def leaving(act):
        """What a smaller household takes with it, said before it is saved (L2-007, L2-229)."""
        return (f'<div class="alert alert--warning" role="status">{icon("alert-triangle")}<div class="alert__body">{act} removes the saved answers for '
                'your partner and children. We’ll keep their weekly plans under Everyone.</div></div>')

    def about_body(name=YOU, home="family", name_error="", home_error="", disabled=False, note=""):
        f = field("first-name", "Your first name", name, placeholder="e.g. Maya", error=name_error, extra=" field--narrow",
                  attrs=' autocomplete="given-name" enterkeyhint="next"', disabled=disabled)
        return f"        {f}\n        {home_cards(home, disabled, home_error, note)}"

    setup_states("setup-about", "about", P("welcome"), ABOUT_T, ABOUT_L, lambda d=False: about_body(disabled=d), next_href=P("setup-partner"),
                 invalid=("Continue with no name and nothing chosen: no request is sent, each message sits under its field and focus moves to the first.",
                          about_body("", None, "Add your first name so we know what to call you.", "Choose who’s at home."), ""))
    add("setup-about", "empty", "A new household: no name and nothing chosen. Continue checks both in the browser.",
        onboard("about", P("welcome"), ABOUT_T, ABOUT_L, about_body("", None), next_href=P("setup-about", "invalid")))
    for state, home, groups, nxt, desc in (
            ("solo", "solo", SOLO, P("setup-faith"), "Just me: the partner and children groups drop out of the list and the count reads 1/5."),
            ("with-partner", "partner", ONLY_PARTNER, P("setup-partner"), "Me and a partner: only the children group drops out."),
            ("with-kids", "kids", ONLY_KIDS, P("setup-children"), "Me and my kids: only the partner group drops out.")):
        add("setup-about", state, desc, onboard("about", P("welcome"), ABOUT_T, ABOUT_L, about_body(home=home), next_href=nxt, groups=groups),
            note("The choice decides which groups follow (L2-005). Changing it later deletes the partner or children answers (L2-007).", "bottom: 8rem; right: 1rem;"))

    add("setup-about", "removes", "Back from a later question, with fewer people chosen: a notice says whose saved answers go, before Continue does it.",
        onboard("about", P("welcome"), ABOUT_T, ABOUT_L, about_body(home="solo", note=leaving("Continuing")), next_href=P("setup-faith"), groups=SOLO))

    # ---- Your partner (L2-014, L2-015, L2-227) --------------------------------------------------------------------
    PARTNER_T, PARTNER_L = "Tell us about your partner", "Picks should be fun for both of you, not just the kids."
    screen("setup-partner", "page", "Setup · Your partner", ["default", "empty", "invalid", "loading", "error", "submitting"],
           route="/setup/partner", opens_from="setup-about",
           reqs="L2-005 L2-012 L2-014 L2-015 L2-224 L2-227 " + R_SETUP)

    def partner_body(name="Luca", age=38, picked=LUCA, disabled=False, age_error=""):
        return "        " + person_fields("partner", name, age, picked, kind="partner", ph="e.g. Luca", disabled=disabled, age_error=age_error)

    setup_states("setup-partner", "partner", P("setup-about"), PARTNER_T, PARTNER_L, lambda d=False: partner_body(disabled=d), next_href=P("setup-children"),
                 live="3 interests picked for Luca",
                 invalid=("The server rejected an age of 121: the message sits under the age control, an alert heads the form and nothing typed is lost.",
                          partner_body(age=121, age_error="Enter an age from 18 to 120."),
                          server_error("Some answers need another look.")))
    add("setup-partner", "empty", "A new partner: no name and no age, so Continue is disabled until both are set.",
        onboard("partner", P("setup-about"), PARTNER_T, PARTNER_L, partner_body("", 0, []), disabled=True))

    # ---- Children (L2-016, L2-227) --------------------------------------------------------------------------------
    CHILD_T, CHILD_L = "And the children?", "Ages keep picks safe and suitable. Interests make them good."
    screen("setup-children", "page", "Setup · Children", ["default", "empty", "limit", "invalid", "loading", "error", "submitting"],
           route="/setup/children", opens_from="setup-partner",
           reqs="L2-005 L2-014 L2-015 L2-016 L2-224 L2-227 " + R_SETUP)
    KIDS = [{"name": "Leo", "age": 8, "interests": LEO}, {"name": "Ada", "age": 5, "interests": ADA}]

    def remove_link(k, many, disabled):
        if not many:
            return ""
        who = esc(k["name"]) if k["name"] else "this child"
        return f'<button class="link-danger child-card__remove" type="button"{" disabled" if disabled else ""}>{icon("trash")}Remove {who}</button>'

    def card_links(i, k, many, disabled, saved):
        if not saved:
            return remove_link(k, many, disabled)
        rename = f'<a class="child-card__rename" href="{P("household-edit", "child-name")}"{" aria-disabled=" + chr(34) + "true" + chr(34) if disabled else ""}>{icon("pencil")}Edit {esc(KIDS[i]["name"])}’s name</a>'
        return f'<div class="child-card__links">{rename}{remove_link(k, many, disabled)}</div>'

    def child_card(i, k, is_open, many, disabled, errs, saved=False):
        name = k["name"]
        fid = f"child{i + 1}"
        age = f'<span class="child-card__age">, {k["age"]}</span>' if k["age"] else ""
        sub = ", ".join(k["interests"]) or "No interests yet"
        form = (f'<div class="child-card__form" id="{fid}-form"{"" if is_open else " hidden"}>'
                f'{person_fields(fid, name, k["age"], k["interests"], kind="child", ph="e.g. Leo", disabled=disabled, name_error=errs.get("name", ""), age_error=errs.get("age", ""))}'
                f'{card_links(i, k, many, disabled, saved)}</div>')
        return (f'<li class="child-card"{" data-open" if is_open else ""}><button class="child-card__summary" type="button" aria-expanded="{"true" if is_open else "false"}" aria-controls="{fid}-form"{" disabled" if disabled else ""}>'
                f'<span class="child-card__initial" aria-hidden="true">{esc((name or "?")[0])}</span>'
                f'<span class="child-card__text"><span class="child-card__name">{esc(name) if name else "New child"}{age}</span><span class="child-card__sub">{esc(sub)}</span></span>'
                f'{icon("chevron-down", "icon child-card__chevron")}</button>{form}</li>')

    def children_body(kids=KIDS, open_i=None, disabled=False, errors=None, saved=False):
        errors = errors or {}
        open_i = len(kids) - 1 if open_i is None else open_i
        many = len(kids) > 1
        cards = "".join(child_card(i, k, i == open_i, many, disabled, errors.get(i, {}), saved) for i, k in enumerate(kids))
        full = len(kids) >= 10
        add_btn = (f'<button class="add-dashed child-add" type="button"{" disabled" if disabled or full else ""}>{icon("plus")}Add another child</button>'
                   + ('<p class="child-add__limit">You can add up to 10 children.</p>' if full else ""))
        if 0 <= open_i < len(kids):
            k = kids[open_i]
            e = errors.get(open_i, {})
            pane = (f'<div class="children-pane__card">{person_fields(f"child{open_i + 1}-xl", k["name"], k["age"], k["interests"], kind="child", ph="e.g. Leo", disabled=disabled, name_error=e.get("name", ""), age_error=e.get("age", ""))}'
                    f'{card_links(open_i, k, many, disabled, saved)}</div>')
        else:
            pane = '<p class="well children-pane__empty">Pick a child to change their answers.</p>'
        return f'''        <div class="children-layout">
          <div><ul class="child-list">{cards}</ul>{add_btn}</div>
          <div class="children-pane">{pane}</div>
        </div>'''

    def added(kids):
        named = [k for k in kids if k["name"]]
        return "Added so far: " + " · ".join(f'{k["name"]}, {k["age"]}' if k["age"] else k["name"] for k in named) if named else ""

    live = added(KIDS)
    setup_states("setup-children", "children", P("setup-partner"), CHILD_T, CHILD_L, lambda d=False: children_body(disabled=d), next_href=P("setup-faith"), live=live,
                 invalid=("The server rejected “Ada Rose” as a name: the card with the error opens, its message sits under the field and an alert heads the form.",
                          children_body([KIDS[0], {"name": "Ada Rose", "age": 5, "interests": ADA}], 1, errors={1: {"name": "Enter just a first name."}}),
                          server_error("Some answers need another look.")))
    add("setup-children", "empty", "A new household with kids: one blank card is open and Continue is disabled until it has a name.",
        onboard("children", P("setup-partner"), CHILD_T, CHILD_L, children_body([{"name": "", "age": 0, "interests": []}]), disabled=True))
    TEN = [{"name": n, "age": a, "interests": []} for n, a in
           (("Leo", 8), ("Ada", 5), ("Max", 2), ("Zoe", 11), ("Eli", 4), ("Mia", 7), ("Sam", 9), ("Ivy", 3), ("Ben", 12), ("Amy", 6))]
    add("setup-children", "limit", "Ten children: “Add another child” is disabled and says why.",
        onboard("children", P("setup-partner"), CHILD_T, CHILD_L, children_body(TEN, 9), next_href=P("setup-faith"), live=added(TEN)),
        note("From XL the cards form a list on the left and the open child sits beside it; below XL each card opens in place (L2-016.7).", "bottom: 8rem; right: 1rem;"))

    # ---- Getting about (L2-022, L2-023, L2-228) ---------------------------------------------------------------------
    DRIVE_T = "How do you get about?"
    DRIVE_L = "So we never pick something you can’t reach, or that has you driving all afternoon."
    screen("setup-driving", "page", "Setup · Getting about", ["default", "walk", "two", "loading", "error", "submitting"],
           route="/setup/driving", opens_from="setup-location",
           reqs="L2-005 L2-022 L2-023 L2-024 L2-228 " + R_SETUP, na={"empty": NO_COLLECTION, "invalid": "The cards and the slider only offer valid values, so the browser cannot send an invalid one."})
    CARS = [(0, "None", "Walk, bike or bus", "bike"), (1, "One", "One driver at a time", "car"), (2, "Two or more", "Can split up", "car-front")]
    TICKS = (5, 15, 30, 45, 60)

    def reach_km(cars, minutes):
        km = (((minutes - 1) / 60 * 4.5) if cars == 0 else ((minutes - 4) / 60 * 35)) / 1.25
        return max(1, round(km))

    def driving_body(cars=1, minutes=25, disabled=False):
        cards = "".join(
            f'<label class="choice-card choice-card--solid"><input type="radio" name="cars" value="{v}"{" checked" if v == cars else ""}{" disabled" if disabled else ""}>'
            f'<span class="choice-card__icon">{icon(ic)}</span><span class="choice-card__text"><span class="choice-card__label">{label}</span><span class="choice-card__desc">{desc}</span></span></label>'
            for v, label, desc, ic in CARS)
        label = "Furthest you’ll travel" if cars == 0 else "Furthest you’ll drive"
        km = reach_km(cars, minutes)
        helper = (f"We’ll stick to places you can walk to or reach by bus within {minutes} minutes." if cars == 0 else
                  f"About {km} km each way. We also leave time to get back for your regular plans.")
        scale = "".join(f'<span style="--at: {(t - 5) / 55:.4f}"{" aria-current=" + chr(34) + "true" + chr(34) if t == minutes else ""}>{"1 hr" if t == 60 else f"{t} min"}</span>' for t in TICKS)
        r = max(10, minutes / 60 * 74)
        return f'''        <fieldset class="form-group" style="margin-top: 0;"><legend class="form-group__legend" id="cars-legend">Cars in the household</legend>
          <div class="form-group__body"><div class="choice-grid choice-grid--3" role="radiogroup" aria-labelledby="cars-legend">{cards}</div></div></fieldset>
        <div class="reach-layout">
          <div class="range-field">
            <div class="range-field__head"><label class="field__label" for="travel">{label}</label><output class="range-field__value" for="travel" aria-hidden="true">{minutes} min</output></div>
            <input class="range" id="travel" name="travel" type="range" min="5" max="60" step="5" value="{minutes}" aria-valuetext="{minutes} minutes" aria-describedby="travel-help" list="travel-ticks"{" disabled" if disabled else ""}>
            <datalist id="travel-ticks">{"".join(f'<option value="{t}"></option>' for t in TICKS)}</datalist>
            <div class="range-scale" aria-hidden="true">{scale}</div>
            <p class="well range-field__help" id="travel-help">{helper}</p>
          </div>
          <figure class="reach" aria-label="Reach: about {km} km">
            <svg class="reach__svg" viewBox="0 0 160 160" aria-hidden="true"><circle class="reach__ring" cx="80" cy="80" r="74"/><circle class="reach__area" cx="80" cy="80" r="{r:.1f}"/><circle class="reach__dot" cx="80" cy="80" r="5"/></svg>
            <figcaption class="reach__caption">Home · <strong>~{km} km</strong> reach</figcaption>
          </figure>
        </div>'''

    setup_states("setup-driving", "driving", P("setup-location"), DRIVE_T, DRIVE_L, lambda d=False: driving_body(disabled=d), next_href=P("setup-plans"),
                 extra={
                     "walk": ("No car: the label and the helper talk about walking, and the reach is the walking distance.",
                              onboard("driving", P("setup-location"), DRIVE_T, DRIVE_L, driving_body(0, 20), next_href=P("setup-plans")),
                              note("Arrow keys move 5 minutes and announce the new value (L2-023.6).", "bottom: 8rem; right: 1rem;")),
                     "two": ("Two or more cars at 40 minutes: the filled card and the larger reach.",
                             onboard("driving", P("setup-location"), DRIVE_T, DRIVE_L, driving_body(2, 40), next_href=P("setup-plans")), ""),
                 })

    # ---- Privacy, at the end of setup's header row (L2-226, L2-071) ---------------------------------------------------------
    screen("privacy", "dialog", "Your family’s privacy", ["default", "busy", "failed"], opens_from="setup-partner",
           reqs="L2-226 L2-071 " + R_DIALOG, na={"invalid": "Two buttons and no inputs."})
    under = onboard("partner", P("setup-about"), PARTNER_T, PARTNER_L, partner_body(), next_href=P("setup-children"), live="3 interests picked for Luca")
    close = P("setup-partner")
    privacy_body = ("<p>Anyone using this browser can see your answers. A cookie connects you to them. We keep only a rough location.</p>"
                    f"<p>{DEL_DESC}</p>")
    cancel = f'<button class="btn" type="button" data-mock-href="{close}">Cancel</button>'
    add("privacy", "default", "What Oggio keeps, and deleting it all before setup is finished. Closing it returns to the question, with focus on Privacy.", dialog(
        "Your family’s privacy", privacy_body,
        cancel + f'<button class="btn btn--danger" type="button" data-mock-href="{D("privacy", "busy")}">Delete everything</button>',
        under=under, close_href=close))
    add("privacy", "busy", "Deleting…: both buttons disabled; Escape and outside clicks do nothing.", dialog(
        "Your family’s privacy", privacy_body,
        f'<button class="btn" type="button" disabled>Cancel</button><button class="btn btn--danger" type="button" disabled data-mock-href="{P("welcome", "deleted")}">Deleting…</button>',
        under=under, close_href=close, busy=True))
    add("privacy", "failed", "Deleting failed: every answer is still there.", dialog(
        "Your family’s privacy", privacy_body,
        cancel + '<button class="btn btn--danger" type="button" autofocus>Delete everything</button>',
        under=under, close_href=close, top=failed("Couldn’t delete. Please try again.", "Nothing was erased.")))

    # ---- An answer edited from Household (L2-064, L2-065, L2-229) ---------------------------------------------------------
    ROWS = [("about", "You", "We’ll use your name and who’s at home to shape every pick.", "about"),
            ("partner", "Partner", PARTNER_L, "partner"),
            ("children", "Children", CHILD_L, "default"),
            ("faith", "Faith", "It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional.", "faith"),
            ("location", "Where you live", "We only need a rough area to find what’s near. A city or the start of your postal code is plenty.", "location"),
            ("driving", "Getting about", DRIVE_L, "driving")]
    SUMMARY = {"about": YOU, "partner": "Luca, 38 · Live music, Cooking, Cycling", "children": "Leo, 8 · Ada, 5", "faith": "Catholic",
               "location": "Ottawa", "driving": "One car · up to 25 min"}
    screen("household-edit", "page", "Household · Edit an answer",
           ["default", "about", "partner", "child-name", "faith", "location", "driving", "removes", "invalid", "refused", "loading", "error", "saving"],
           route="/household/edit/{section}", opens_from="household",
           reqs="L2-007 L2-012 L2-013 L2-014 L2-015 L2-016 L2-022 L2-023 L2-064 L2-065 L2-224 L2-227 L2-229 L2-231 L2-082 L2-083 L2-084 L2-085 L2-087 L2-088 L2-089",
           na={"empty": "An edit always opens on saved answers, so there is nothing empty to show."})
    BACK, SAVED = P("household"), P("household", "saved")

    def others(skip, child=False, blank=False):
        if child:
            rows = [("Age", "8", "default"), ("Interests", ", ".join(LEO), "default"), ("Other children", "Ada, 5", "default"), ("Who’s at home", "Me, a partner and kids", "about")]
            title = "Leo’s other answers"
        else:
            rows = [(label, SUMMARY[key], state) for key, label, _, state in ROWS if key != skip]
            title = "Your other answers"
        if blank:
            row = '<li class="edit-other__blank"><span class="skeleton"></span><span class="skeleton"></span></li>'
            items = f'<ul class="rows rows--inner" aria-hidden="true">{row * len(rows)}</ul>'
        else:
            items = '<ul class="rows rows--inner">' + "".join(
                f'<li><a class="row-link row-link--compact" href="{P("household-edit", st)}"><span class="row-link__text"><span class="row-link__label">{lab}</span>'
                f'<span class="row-link__value">{val}</span></span>{icon("chevron-right")}</a></li>' for lab, val, st in rows) + "</ul>"
        return (f'<nav class="page-grid__side" aria-labelledby="other-answers"><div class="edit-other"><h2 id="other-answers">{title}</h2>{items}</div>'
                f'<p class="edit-note">{icon("calendar-clock")}<span><strong>Changes apply from tomorrow’s picks.</strong> Today’s stay as they are.</span></p></nav>')

    def edit_page(label, lead, body, *, skip, top="", save="Save changes", disabled=False, busy=False, child=False, loading=False):
        go = f' data-mock-href="{SAVED}"' if not (disabled or busy) else ""
        state = ' aria-busy="true" disabled' if busy else (" disabled" if disabled else "")
        return app("household", f'''      <div class="edit-answer">
        <div class="page">
          <a class="edit-answer__link" href="{BACK}">{icon("arrow-left")}Your household</a>
          <header class="edit-answer__head">
            <a class="edit-answer__back" href="{BACK}" aria-label="Back to your household">{icon("arrow-left")}</a>
            <h1 class="page-title" tabindex="-1"><span class="edit-answer__crumb"><a href="{BACK}">Your household</a><span aria-hidden="true">›</span><span class="visually-hidden">–</span></span>{label}</h1>
          </header>
          <p class="edit-answer__lead lead">{lead}</p>
          <div class="page-grid edit-answer__layout">
            <section class="page-grid__main" aria-label="Edit {label}">
              {top}
              <form id="step" novalidate>
{body}
              </form>
            </section>
            {others(skip, child, loading)}
          </div>
        </div>
        <footer class="edit-answer__footer">
          <div class="edit-answer__bar">
            <a class="btn btn--secondary btn--lg" href="{BACK}"{" aria-disabled=" + chr(34) + "true" + chr(34) if busy else ""}>Cancel</a>
            <button class="btn btn--primary btn--lg" type="submit" form="step"{go}{state}>{save if not busy else "Saving…"}</button>
          </div>
        </footer>
      </div>''')

    def section_page(key, body, **kw):
        _, label, lead, _s = next(r for r in ROWS if r[0] == key)
        return edit_page(label, lead, body, skip=key, **kw)

    add("household-edit", "default", "Children opened from Household: the cards, a back link, Cancel and Save changes, and “Your other answers” beside them from LG.",
        section_page("children", children_body(saved=True)),
        note("Save changes returns to Household with a toast (L2-065.2). Cancel and Back discard the edit without asking.", "top: 5rem; right: 1rem;"))
    add("household-edit", "about", "You: the name and who’s at home, the same form as setup.", section_page("about", about_body()))
    add("household-edit", "partner", "Partner: name, age and interests in one block.", section_page("partner", partner_body()))
    add("household-edit", "faith", "Faith: the same tiles; pressing the chosen one again clears it, and Save changes stays enabled.",
        section_page("faith", faith_body()))
    add("household-edit", "location", "Where you live: the field says “Saved location” and Save changes keeps the saved point (L2-021).",
        section_page("location", loc_body("", placeholder="Saved location")))
    add("household-edit", "driving", "Getting about: the cars and the slider with the reach figure.", section_page("driving", driving_body()))
    add("household-edit", "child-name", "One child’s name on its own, opened from “Edit Leo’s name” in Leo’s card: the title is Leo’s name and the side list is Leo’s other answers (L2-229.7).",
        edit_page("Leo’s name", "What we call Leo in picks and reminders. Nothing else about Leo changes.",
                  "        " + field("child-name", "First name", "Leo", extra=" field--narrow", attrs=' autocomplete="off"'), skip="children", child=True, save="Save"))
    add("household-edit", "removes", "You, with fewer people chosen: a notice says whose saved answers go, before Save changes does it (L2-229.8).",
        section_page("about", about_body(home="solo", note=leaving("Saving"))))
    add("household-edit", "invalid", "A blank name: the message sits under the field and Save changes is disabled.",
        section_page("about", about_body("", "family", "Add your first name so we know what to call you."), disabled=True))
    add("household-edit", "refused", "The server refused “Ada Rose”: the card with the error is open, its message sits under the field and an alert heads the form. Save changes waits for a correction.",
        section_page("children", children_body([KIDS[0], {"name": "Ada Rose", "age": 5, "interests": ADA}], 1, errors={1: {"name": "Enter just a first name."}}, saved=True),
                     top=server_error("Some answers need another look."), disabled=True))
    add("household-edit", "loading", "While the saved answers open: the words that are known stay, and the answers are blank.",
        section_page("children", '<div class="edit-answer__blanks" aria-hidden="true">' + '<span class="skeleton"></span>' * 3 + f'</div>{status("Loading your answers…")}',
                     disabled=True, loading=True))
    add("household-edit", "error", "The network failed while saving: the message is announced, the answers are kept and Save changes can be pressed again.",
        section_page("children", children_body(saved=True), top=save_failed()))
    add("household-edit", "saving", "Saving: the button is busy, Cancel waits and every answer is disabled.",
        section_page("children", children_body(disabled=True, saved=True), busy=True))

    # keep the helpers for anything built later in build.py
    g["about_body"], g["driving_body"], g["children_body"], g["partner_body"] = about_body, driving_body, children_body, partner_body
