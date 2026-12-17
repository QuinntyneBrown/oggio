"""Adding a source in four steps, as source-wizard.html draws it (L2-356)."""
from admin import path, button

STEPS = ["Source address", "Preview events", "Review settings", "Approve"]
AT = {"preview": 1, "mapping": 2, "editing": 2, "approve": 3}
URL = "https://saltbaylido.example/events.ics"
# The samples: title, time, venue, ages, price.
EVENTS = [("Family Splash Session", "Jun 14, 1:00 p.m.", "Salt Bay Lido", "Ages 0–16", "$4.50"),
          ("Toddler Paddle", "Jun 16, 10:00 a.m.", "Salt Bay Lido", "Ages 0–4", "Free"),
          ("Lido Lates", "Jun 20, 6:30 p.m.", "Sun Terrace", "", ""),
          ("Junior Lifeguard Taster", "Jun 21, 11:00 a.m.", "Salt Bay Lido", "Ages 8–14", "$12.00"),
          ("Heritage Tour", "Jun 22, 2:00 p.m.", "Salt Bay Lido", "", "$4.50"),
          ("Family Splash Session", "Jun 28, 1:00 p.m.", "Salt Bay Lido", "Ages 0–16", "$4.50")]
# The settings: label, value once it is filled, what it does, result for the event under test.
SETTINGS = [("Type of feed", "iCal feed", "Oggio works this out from the address.", "24 events"),
            ("Time zone", "America/Toronto", "Used for times the feed gives without a zone.", "Jun 14, 1:00 p.m."),
            ("Source name", "Salt Bay Lido", "How the source is listed in Admin.", ""),
            ("Region", "Toronto", "The town or city that the events belong to.", ""),
            ("Credit", "Salt Bay Lido Trust", "Named beside each event that families see.", ""),
            ("Terms page", "https://saltbaylido.example/terms", "Where the publisher says how listings may be used.", ""),
            ("Intended use", "Hosted event listings", "What the publisher’s permission covers.", ""),
            ("Venue", "", "Only if the feed names a place without saying where it is. Copy the name exactly.", "Salt Bay Lido")]


def register(group, icon):
    home = path("sources")
    here = lambda state: path("add-source", state)  # noqa: E731

    def small(name):
        return icon(name, "icon icon--sm")

    def wrong(title, text, more=""):
        return f'<div class="src-wrong" role="alert">{icon("alert-circle")}<div><p class="src-strong">{title}</p>{text and f"<p>{text}</p>"}{more}</div></div>'

    def address(state):
        value = {"error": "https://saltbaylido.example/whats-on", "duplicate": "https://parkmuseum.example/events"}.get(state, URL)
        bad = state in ("error", "empty")
        outcome = {
            "loading": "",
            "duplicate": wrong("Oggio already has this source.", "", f'<a href="{path("source", "default", "dialogs")}">Open it</a>'),
            "error": wrong("No supported event data was found.", "The page links to these feeds. One of them may work.",
                           f'<button type="button" class="src-text" data-mock-href="{here("default")}">Read {URL}</button>'),
            "empty": wrong("No usable upcoming events were found.", "24 events were left out. They may be over, or at a place the feed doesn’t locate.",
                           f'<button type="button" class="src-text" data-mock-href="{here("mapping")}">Set the venue</button>'),
        }.get(state, f"""<div class="src-found"><p class="src-strong">{icon("check-circle")}Found 24 events</p>
          <dl><div><dt>Publisher</dt><dd>saltbaylido.example</dd></div><div><dt>Type</dt><dd>iCal feed</dd></div><div><dt>Left out</dt><dd>2</dd></div></dl></div>""")
        read = ('<button type="button" class="btn btn--primary" aria-busy="true" disabled>Reading…</button>' if state == "loading"
                else button("Read events", here("default")))
        return f"""<div class="src-address"><form action="{here("default")}"><label class="src-link"><span class="sr-only">Source address</span>{small("link")}
          <input class="input" type="url" value="{value}"{' aria-invalid="true"' if bad else ""}></label>{read}</form>{outcome}
          <a class="src-films" href="{path("film-feed", "no-key")}"><span class="src-symbol">{icon("clapperboard")}</span>
          <span><strong>Films from TMDB</strong><span>Canadian cinema releases. Families choose where to watch.</span></span>{icon("chevron-right")}</a></div>"""

    def events():
        def card(title, when, where, ages, price):
            facts = [("clock", when), ("map-pin", where), ("users", ages), ("ticket", price)]
            gaps = [("No ages given", ages), ("No price given", price)]
            return (f"<li><h3>{title}</h3>" + "".join(f"<p>{small(i)}{text}</p>" for i, text in facts if text)
                    + f'<p><a href="#">Original listing<span class="sr-only"> of {title} (opens in a new tab)</span></a></p>'
                    + "".join(f'<p class="src-gap">{small("alert-triangle")}{text}</p>' for text, given in gaps if not given) + "</li>")
        return f"""<ul class="src-events" aria-label="Events">{"".join(card(*e) for e in EVENTS)}</ul>
          <p class="src-count">2 left out, because they are over, unavailable or have no place Oggio can find. 1 listed twice.</p>"""

    def settings(state):
        done = state == "editing"

        def row(label, value, how, result):
            empty = not done and label in ("Source name", "Region", "Credit", "Terms page")
            word = {"Type of feed": "Found", "Venue": "Optional"}.get(label, "Needed" if empty else "Check" if label == "Time zone" and not done else "Filled")
            tone = {"Found": " src-status--good", "Filled": " src-status--good", "Optional": " src-status--quiet"}.get(word, "")
            shown = "" if empty else value
            field = (f'<p class="src-strong">{value}</p>' if label == "Type of feed" else f'<input class="input" aria-label="{label}" value="{shown}">')
            if label == "Venue":
                field += '<div class="src-pair"><label>Latitude<input class="input" type="number"></label><label>Longitude<input class="input" type="number"></label></div>'
            return f"""<li{' class="src-needed"' if empty else ""}><div class="src-what"><p class="src-strong">{label}</p><p class="src-count">{"Optional" if label == "Venue" else "Required"}</p></div>
              <div class="src-value">{field}</div><p class="src-how">{how}</p>{f'<p class="src-result"><span class="sr-only">For this event: </span>→ {result}</p>' if result else ""}
              <span class="src-status{tone}">{word}</span></li>"""
        options = "".join(f"<option>{e[0]}</option>" for e in EVENTS)
        history = """<details class="src-history" open><summary>History</summary><ul><li>Version 2 · Approved · Jun 10, 2026, 9:14 a.m.</li><li>Version 1 · Saved as a draft · Jun 9, 2026, 4:02 p.m.</li></ul>
          <button type="button" class="src-text">Restore the version before</button></details>""" if done else ""
        return f"""<div class="src-check"><p><strong>{8 if done else 4} of 8 ready</strong></p><label>Test with<select class="input">{options}</select></label>
          <button type="button" class="btn btn--sm" data-mock-href="{here(state)}">{small("refresh")}Check again</button></div>
          <div class="src-names" aria-hidden="true"><span>Setting</span><span>Value</span><span>What it does</span><span>Result for this event</span><span>Status</span></div>
          <ul class="src-settings" aria-label="Settings">{"".join(row(*s) for s in SETTINGS)}</ul>
          <section class="src-suggest" aria-labelledby="suggest"><div><h3 id="suggest">Suggest settings</h3>
          <fieldset><legend class="sr-only">Suggest with</legend><label><input type="radio" name="model" checked>Gemini Nano</label><label><input type="radio" name="model">Gemma</label></fieldset></div>
          <p class="src-count">{small("lock")}Runs on this device. Nothing is sent anywhere.</p><p>Ready to use.</p>
          <label class="src-agree"><input type="checkbox">Allow local model loading and inference on the events’ dates, prices and ages. Chrome may download several GB first.</label>
          <button type="button" class="btn" disabled>{small("sparkles")}Suggest settings</button></section>{history}"""

    def approval():
        checks = [("check-circle", "The source can be read", "24 events read from saltbaylido.example"),
                  ("check-circle", "Every setting is filled", "Toronto · America/Toronto · credit to Salt Bay Lido Trust"),
                  ("alert-triangle", "What is left out", "2 events Oggio can’t use and 1 listed twice")]
        facts = [("Reads", "With every other source, several times a day"), ("New events", "Go live as they are read"),
                 ("Use", "Hosted event listings"), ("Terms", "https://saltbaylido.example/terms")]
        return f"""<div class="src-approve"><ul aria-label="Checked">{"".join(f'<li data-result="{"check" if i == "alert-triangle" else "good"}">{icon(i)}<div><p class="src-strong">{a}</p><p>{b}</p></div></li>' for i, a, b in checks)}</ul>
          <section aria-label="What approval does"><dl>{"".join(f"<div><dt>{a}</dt><dd>{b}</dd></div>" for a, b in facts)}</dl>
          <label class="src-permit"><input required type="checkbox" checked>I confirm publisher permission for hosted use, this scope and attribution.</label>
          <p class="src-count">Approved by Priya Shah (Owner). Logged with the time and these settings.</p></section></div>"""

    def wizard(state):
        at = AT.get(state, 0)
        editing = state == "editing"
        title = "Edit Salt Bay Lido" if editing else "Add a source"
        promise = "Check the events and the settings, then approve." if editing else "Owners only. Nothing is published until you approve it."
        close = f'<a class="src-close" href="{home}" aria-label="Close">{icon("x")}</a>'
        if state == "forbidden":
            return f"""<div class="src-wizard"><header><div class="src-top">{close}<div><h1>{title}</h1><p>{promise}</p></div></div></header>
              <main id="main"><p>Only owners can add or edit a source.</p><a class="btn" href="{home}">Back to Sources</a></main></div>"""
        reached = {"loading": 0, "error": 0, "duplicate": 0, "empty": 0, "default": 1, "approve": 3, "editing": 3}.get(state, at)

        def step(n, label):
            mark = f'{small("check")}<span class="sr-only">Done</span>' if n < at else n + 1
            states = ["default", "preview", "editing" if editing else "mapping", "approve"]
            return (f'<li><button type="button"{" aria-current=" + chr(34) + "step" + chr(34) if n == at else ""}'
                    f'{"" if n <= reached else " disabled"} data-mock-href="{here(states[n])}"><span class="src-mark{" src-mark--done" if n < at else ""}">{mark}</span>{label}</button></li>')
        question, intro, content = [
            lambda: ("Where are the events?", "Paste an iCal or RSS feed, or a web page that lists events. Reading it changes nothing.", address(state)),
            lambda: ("Do these look right?", "The first 6 of 24 events, as families would see them. Anything missing is flagged.", events()),
            lambda: ("How should it be read?", "Fill in what the feed doesn’t say, and check the rest against the publisher’s page.", settings(state)),
            lambda: ("Approve Salt Bay Lido?", "Once approved, Oggio reads this source on its schedule and keeps its events up to date.", approval()),
        ][at]()
        back = (f'<a class="btn btn--ghost" href="{here(["default", "default", "preview", "mapping"][at])}">{small("arrow-left")}Back</a>' if at
                else f'<a class="btn btn--ghost" href="{home}">Cancel</a>')
        hint = {"mapping": "4 settings needed", "editing": "All settings filled"}.get(state, "")
        action = [button("Preview events", here("preview") if state == "default" else ""), button("Review settings", here("mapping")),
                  button("Continue to approval", here("approve") if editing else ""),
                  button("Approve for the next run", path("source", "default", "dialogs"), "btn")
                  + button(small("check") + "Approve and run now", path("sources", "running"), "btn btn--accent")][at]
        draft = "Save draft and stop reading" if editing else "Save draft"
        return f"""<div class="src-wizard"><header><div class="src-top">{close}<div><h1>{title}</h1><p>{promise}</p></div>
          <button type="button" class="src-text">{draft}</button></div><ol aria-label="Steps">{"".join(step(n, s) for n, s in enumerate(STEPS))}</ol></header>
          <main id="main"><div class="src-question"><h2>{question}</h2><p>{intro}</p></div>{content}</main>
          <footer>{back}<p>{hint}</p><div class="src-next">{action}</div></footer></div>"""

    group("add-source", "Add a source", "GH-438 L2-280 L2-356", {s: wizard(s) for s in
          ("default", "preview", "mapping", "approve", "editing", "empty", "loading", "error", "duplicate", "forbidden")},
          route="/jobs/new", origin="sources")
