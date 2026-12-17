"""Share an event by email (L1-033, L2-285 to L2-292).

The Share screen and the Share Email come from the Magic Patterns project "Oggio". The Canadian cast and events replace the
design's UK examples. Derived here: the loading, empty, invalid, failed and ended states, the page that stops the emails, and the
Share button on carousels, Ahead and Explore. A film has no page of its own, so its email has no button (L2-289).
"""
from events import ADDRESS

PEOPLE = [("luca", "Luca", "Partner", "luca@example.com"), ("leo", "Leo", "8", ""), ("ada", "Ada", "5", "")]
OTHERS = [("rosa", "Nonna Rosa", "", "rosa@example.com"), ("priya", "Priya", "", "priya@example.com")]
LONG_PEOPLE = [("luca", "Bartholomew-Alexandre", "Partner", "bartholomew.alexandre.vanderberg-desrosiers@correspondence.example.com")]
LONG_OTHERS = [("rosa", "Nonna Rosa Maria and Nonno Giovanni from the lake", "", "rosa-maria.and.giovanni.from.the.lake@example.com"),
               ("old", "Priya", "", "priya@example.com")]
STORY = {"title": "Animal tales storytime", "when": "Sat 13 June · 11:00 AM – 11:45 AM", "where": "Rockcliffe Park branch, Ottawa Public Library", "price": "Free"}
LONG = {"title": "Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team and friends",
        "when": "Wed 30 September · 10:30 AM · end unlisted", "where": "St-Laurent branch, Ottawa Public Library, in the community room beside the arena", "price": "Check price"}
FILM = {"title": "The Lighthouse Fox", "when": "In theatres from Sat 13 June", "where": "Theatres near you", "price": "PG · 1h 34m", "fact": "Film"}
NOTE = "Ada would love this. Want to meet us there?"
IMAGE = "../../assets/carousels/crafts.jpg"  # the first photo of the event's own page


def button(g, title, *, small=False, film=False):
    """The Share button every event surface uses (L2-285)."""
    size = " btn--sm" if small else ""
    return (f'<a class="btn{size}" href="{g["P"]("share", "film" if film else "default")}">{g["icon"]("share")}Share'
            f'<span class="visually-hidden"> {g["esc"](title)}</span></a>')


def names(people):
    return people[0] if len(people) < 2 else ", ".join(people[:-1]) + " and " + people[-1]


def register(g):
    screen, add, icon, note, esc = g["screen"], g["add"], g["icon"], g["note"], g["esc"]
    P, N, app, field, wordmark, frame = g["P"], g["N"], g["app"], g["field"], g["wordmark"], g["email"]
    welcome, page_error, status = g["welcome"], g["page_error"], g["status"]

    def row(person, chosen, *, editing="", stopped=False, once=False, family=False):
        pid, name, what, email = person
        ready = bool(email) and not stopped
        tick = (" checked" if pid in chosen else "") + ("" if ready else " disabled")
        line = "Doesn’t want these emails" if stopped else (email + (" · Just this once" if once else "") if email else "No email yet")
        label = "" if editing or once or stopped else "Change email" if family and email else "Add email" if family else "Edit"
        to = P("share", "family-email") if family else P("share", "editing")
        action = (f'<button class="settings__action" type="button" data-mock-href="{to}">{label}'
                  f'<span class="visually-hidden"> {"for " if family else ""}{esc(name)}</span></button>') if label else ""
        return f'''<li class="setting-row setting-row--stack share-person">
              <label class="choice share-person__pick"><input type="checkbox" aria-label="Share with {esc(name)}" aria-describedby="{pid}-line"{tick}></label>
              <span class="avatar" aria-hidden="true">{name.replace("Nonna ", "")[0]}</span>
              <span class="setting-row__text"><span><span class="setting-row__label">{esc(name)}</span>{f' <span class="share-person__what">· {what}</span>' if what else ""}</span>
                <span class="setting-row__hint" id="{pid}-line">{esc(line)}</span></span>
              {action}{editing}
            </li>'''

    def form(fields, go, extra="", *, disabled=False):
        return (f'<form class="share-form">{fields}{extra}<div class="cluster"><button class="btn btn--sm" type="button"{" disabled" if disabled else ""}'
                f' data-mock-href="{P("share")}">{go}</button><button class="btn btn--ghost btn--sm" type="button" data-mock-href="{P("share")}">Cancel</button></div></form>')

    def family_editor(error=""):
        return form(field("leo-email", "Leo’s email", "leo@example" if error else "", typ="email", error=error,
                          placeholder="name@example.com", attrs="" if error else " autofocus"), "Save", disabled=not error)

    def adding(error="", value="", name=""):
        pair = (field("new-name", "Name", name, placeholder="e.g. Auntie Jo", attrs="" if error else " autofocus")
                + field("new-email", "Email", value, typ="email", placeholder="jo@example.com", error=error))
        keep = '<label class="choice"><input type="checkbox" checked><span>Save for next time</span></label>'
        return f'<li>{form(f"""<div class="share-form__pair">{pair}</div>""", "Add", keep)}</li>'

    def editing():
        pair = field("rosa-name", "Name", "Nonna Rosa", attrs=" autofocus") + field("rosa-email", "Email", "rosa@example.com", typ="email")
        return form(f'<div class="share-form__pair">{pair}</div>', "Save",
                    f'<button class="link-danger" type="button" data-mock-href="{P("share", "empty")}">{icon("trash")}Remove Nonna Rosa</button>')

    def group(gid, title, hint, rows):
        return f'''<section class="settings" aria-labelledby="{gid}">
            <h2 class="settings__title" id="{gid}">{title}</h2>
            <p class="settings__text">{hint}</p>
            <ul class="settings__list">{rows}</ul>
          </section>'''

    def event_line(event, image=True):
        art = f'<img src="{IMAGE if event is not FILM else "../../assets/lighthouse-fox.jpg"}" alt="">' if image else ""
        return f'''<div class="share-event">{art}<div><p class="share-event__title">{esc(event["title"])}</p>
              <p class="share-event__facts">{event["when"]} · {event["where"]}</p></div></div>'''

    def message(event, *, text=NOTE, image=True, listing=True):
        """The small copy of the email beside the form."""
        said = f'<blockquote class="share-mail__note">“{esc(text)}”</blockquote>' if text else ""
        picture = f'<img class="share-mail__photo" src="{IMAGE}" alt="">' if image else ""
        go = f'<span class="btn btn--accent btn--sm">See the event{icon("arrow-up-right")}</span>' if listing else ""
        return f'''<div class="share-mail">{wordmark()}<p class="share-mail__title">Maya thought you’d like this</p>{said}{picture}
          <p class="share-mail__event">{esc(event["title"])}</p><p class="text-caption">{event["when"]} · {event["where"]}</p>{go}<p class="share-mail__close">Find your own good things at <strong>oggio.ca</strong></p></div>'''

    def preview(event, text, listing=True):
        return f'''<aside class="share-side" aria-labelledby="share-preview">
            <h2 class="share-side__title" id="share-preview">What they’ll get</h2>
            <div class="share-preview"><p class="share-preview__from"><strong>Maya via Oggio</strong> · hello@oggio.ca<br>Maya shared: {esc(event["title"])}</p>
              {message(event, text=text, listing=listing, image=event is not FILM)}</div>
          </aside>'''

    def page(*, event=STORY, chosen=("luca", "rosa"), people=PEOPLE, others=OTHERS, family_edit="", other_edit="", add_form="",
             text=NOTE, note_error="", busy=False, alert="", once=(), stopped=(), listing=True, solo=False):
        everyone = [*people, *others]
        picked = [p[1] for p in everyone if p[0] in chosen]
        fam = "".join(row(p, chosen, family=True, editing=family_edit if p[0] == "leo" else "", stopped=p[0] in stopped) for p in people)
        oth = "".join(row(p, chosen, once=p[0] in once, stopped=p[0] in stopped, editing=other_edit if p[0] == "rosa" else "") for p in others)
        oth += add_form or f'<li><button class="settings__action share-add" type="button" data-mock-href="{P("share", "adding")}">{icon("plus")}Add someone</button></li>'
        label = "Sending…" if busy else "Pick someone to share with" if not picked else f"Share with {len(picked)} {'person' if len(picked) == 1 else 'people'}"
        go = "" if busy or not picked else f' data-mock-href="{P("share", "sending")}"'
        off = ' aria-busy="true" disabled' if busy else "" if picked else " disabled"
        to = f'<p class="share-send__to">To {esc(names(picked))}</p>' if picked else ""
        err = f'<span class="field__error" id="note-error" role="alert">{icon("alert-circle")}{note_error}</span>' if note_error else ""
        bad = ' aria-invalid="true" aria-describedby="note-error"' if note_error else ""
        fieldset = " inert" if busy else ""
        return app("today", f'''      <div class="page page--wide">
        <a class="back-link" href="{P("today")}">{icon("arrow-left")}Back</a>
        <h1 class="page-title page-title--share" tabindex="-1">Share this</h1>
        {alert}
        <div class="share-grid">
          <div class="share-main">
            {event_line(event)}
            <div class="share-people"{fieldset}>
            {"" if solo else group("share-family", "Your family", "Add an email for anyone you’d like to send things to. It’s saved for next time.", fam)}
            {group("share-others", "Other people", "Grandparents, friends, anyone you often send plans to.", oth)}
            <div class="field"><label class="field__label" for="share-note">Add a note <span class="text-muted">(optional)</span></label>
              <textarea class="input textarea" id="share-note" rows="3" maxlength="500" placeholder="Fancy coming along?"{bad}>{esc(text)}</textarea>{err}</div>
            </div>
            <div class="share-send"><button class="btn btn--accent btn--lg" type="button"{off}{go}>{icon("loader", "icon spin") if busy else icon("send")}{label}</button>{to}</div>
          </div>
          {preview(event, text if not note_error else NOTE, listing)}
        </div>
      </div>''', signed_in=True)

    def outcome(title, text, actions, ic="check-circle"):
        return app("today", f'''      <div class="page page--wide">
        <a class="back-link" href="{P("today")}">{icon("arrow-left")}Back</a>
        <section class="empty share-done">{icon(ic, "icon share-done__icon")}
          <h1 class="page-title page-title--share" tabindex="-1">{title}</h1><p class="text-muted">{text}</p>
          <div class="cluster">{actions}</div></section>
      </div>''', signed_in=True)

    BACK = f'<a class="btn btn--primary" href="{P("today")}">Back to today</a>'
    MORE = f'<a class="btn btn--ghost" href="{P("share")}">Share with someone else</a>'
    states = ["default", "film", "loading", "empty", "solo", "family-email", "family-invalid", "adding", "invalid", "editing", "once", "stopped",
              "note-link", "sending", "sent", "sent-film", "error", "limit", "ended", "unlisted", "edge"]
    screen("share", "page", "Share", states, route="/share/event/:id", opens_from="today",
           reqs="L2-285 L2-286 L2-287 L2-288 L2-290 L2-291 L2-292 L2-078 L2-080 L2-085 L2-086 L2-087 L2-088 L2-089")
    add("share", "default", "Luca and Nonna Rosa are chosen, with a note. The preview beside the form shows the email.", page(),
        note("Nobody is chosen when the page opens (L2-286). This shows it after two people were ticked.", "bottom: 6rem; right: 1rem;"))
    add("share", "film", "A film has no page of its own, so the email carries only the oggio.ca link.", page(event=FILM, listing=False))
    add("share", "loading", "The event and the people are on their way.", app("today", f'''      <div class="page page--wide">
        <a class="back-link" href="{P("today")}">{icon("arrow-left")}Back</a>
        <h1 class="page-title page-title--share" tabindex="-1">Share this</h1>
        <div class="stack" aria-hidden="true"><span class="skeleton skeleton--card" style="height: 6rem;"></span><span class="skeleton skeleton--row"></span><span class="skeleton skeleton--row"></span><span class="skeleton skeleton--row"></span></div>
        {status("Opening…")}
      </div>''', signed_in=True))
    nobody = [(i, n, w, "") for i, n, w, _ in PEOPLE]
    add("share", "empty", "First visit: no email is saved and nobody is chosen, so the button says what to do.", page(chosen=(), people=nobody, others=[], text=""))
    add("share", "solo", "No household, or a household of one: only Other people shows.", page(chosen=("rosa",), people=[], solo=True))
    add("share", "family-email", "Adding Leo’s email. It is saved for next time.", page(family_edit=family_editor()))
    add("share", "family-invalid", "The address is not valid, so nothing is saved.", page(family_edit=family_editor("Check the email address")))
    add("share", "adding", "Adding someone outside the household. Save for next time starts ticked.", page(add_form=adding()))
    add("share", "invalid", "The email already belongs to someone in the list.", page(add_form=adding("Luca already has this email", "luca@example.com", "Lucas")))
    add("share", "editing", "Changing or removing a saved person.", page(other_edit=editing()))
    add("share", "once", "Someone added without saving: the address goes only with this share.",
        page(chosen=("luca", "jo"), others=[*OTHERS, ("jo", "Auntie Jo", "", "jo@example.com")], once=("jo",)))
    add("share", "stopped", "Priya stopped these emails, so she cannot be chosen.", page(stopped=("priya",)))
    add("share", "note-link", "A note cannot carry a web address.",
        page(text="Tickets at www.example.com", note_error="Leave links out of your note. The event’s link is already in the email."))
    add("share", "sending", "The share is on its way. A second press does nothing.", page(busy=True))
    LINE = "They’ll get an email about {} in the next minute, with a link to {}oggio.ca."
    add("share", "sent", "Done: who it went to and what they will get.",
        outcome("Shared with Luca and Nonna Rosa", LINE.format(STORY["title"], "the event and to "), BACK + MORE))
    add("share", "sent-film", "Done for a film, which has no page of its own to link to.",
        outcome("Shared with Luca", LINE.format(FILM["title"], ""), BACK + MORE))

    def problem(title, text):
        return f'<div class="alert alert--danger form-summary" role="alert">{icon("alert-circle")}<div class="alert__body"><p class="alert__title">{title}</p><p>{text}</p></div></div>'
    add("share", "error", "The share failed. The people and the note are kept.", page(alert=problem("Couldn’t share this. Please try again.", "Your choices and your note are still here.")))
    add("share", "limit", "Fifty share emails have left in a day.", page(alert=problem("You’ve shared a lot today.", "Try again tomorrow.")))
    add("share", "ended", "The event ended before it was shared.", outcome("This event is over.", "Today has what’s still on.", BACK, "calendar"))
    add("share", "unlisted", "The event left the listings.", outcome("This event is no longer listed.", "Today has what’s still on.", BACK, "calendar"))
    add("share", "edge", "Long names, addresses and titles wrap.", page(event=LONG, people=LONG_PEOPLE, others=LONG_OTHERS, text=NOTE * 4))

    # ---- The email ---------------------------------------------------------------------------------------------------
    na = {k: "A message someone receives. It has no outcome of its own." for k in ("info", "success", "warning", "danger")}
    screen("share-email", "notification", "Share email", ["default", "no-link", "plain"], opens_from="share", reqs="L2-289 L2-290 L2-291", na=na)

    def email(event, *, text=NOTE, image=True, listing=True):
        title, link = esc(event["title"]), f"https://{ADDRESS}"
        said = f'<blockquote class="email__note email__note--quote">“{esc(text)}”<cite>— Maya</cite></blockquote>' if text else ""
        picture = f'<img class="email__photo" src="{IMAGE}" alt="">' if image else ""
        facts = "".join(f'<tr><th scope="row">{k}</th><td>{v}</td></tr>' for k, v in
                        (("When", event["when"]), ("Where", event["where"]), (event.get("fact", "Cost"), event["price"])))
        go = f'<a class="btn btn--accent btn--block" href="{P("event")}">See the event</a><p class="email__address">{link}</p>' if listing else ""
        return frame("Share email", f"Maya shared: {title}", f'''<p class="email__hello">Hi Rosa,</p>
      <h2 class="email__title">Maya thought you’d like this</h2>
      {said}{picture}
      <h3 class="email__event">{title}</h3>
      <table class="email__facts"><tbody>{facts}</tbody></table>
      {go}
      <div class="email__about"><p>Oggio picks one good thing to do each day, chosen for your family and your plans.</p><a href="https://oggio.ca">Find yours at oggio.ca</a></div>''',
                     ("You got this because Maya added rosa@example.com to share events with.",
                      f'<a href="{P("unsubscribe", "share")}">Stop emails from Maya</a> · <a href="{P("unsubscribe", "share-all")}">Stop all Oggio emails</a>',
                      "Oggio · Mailing address from the deployment’s settings"),
                     to="rosa@example.com", sender="Maya via Oggio", address="hello@oggio.ca", light=True)
    add("share-email", "default", "The designed email: the sender, the note, the event with the way to its page, then oggio.ca.", email(STORY),
        note("Light in both themes, as designed (L2-289).", "top: 1rem; right: 1rem;"))
    add("share-email", "no-link", "A film has no page of its own: oggio.ca is the only link to visit.", email(FILM, image=False, listing=False))
    add("share-email", "plain", "No note, and no picture that Oggio hosts.", email(STORY, text="", image=False))

    # ---- Stopping the emails -----------------------------------------------------------------------------------------
    keep = f'<a class="btn btn--ghost btn--block" href="{P("welcome")}">Keep them</a>'

    def ask(title, lead, done):
        return welcome(f'<h1 class="welcome__title">{title}</h1><p class="welcome__lead">{lead}</p>',
                       f'<a class="btn btn--primary btn--lg btn--block" href="{P("unsubscribe", done)}">Stop emails</a>{keep}', sample=False)

    def done(lead):
        return welcome(f'<h1 class="welcome__title" tabindex="-1">You won’t get these any more</h1><p class="welcome__lead">{lead}</p>',
                       f'<a class="btn btn--primary btn--lg btn--block" href="{P("welcome")}">Open Oggio</a>', sample=False)
    ALL = "If you have an Oggio account, your morning email and Sunday look-ahead stay as they are in My Account."
    add("unsubscribe", "share", "Derived: one sender. Opening the page changes nothing.",
        ask("Stop emails from Maya?", "Maya won’t be able to share events with you by email. Other families still can.", "share-done"))
    add("unsubscribe", "share-all", "Derived: every family.", ask("Stop all Oggio emails?", f"Nobody will be able to share events with you by email, and collection updates stop. {ALL}", "share-all-done"))
    add("unsubscribe", "share-done", "Derived: that sender is stopped.", done("Maya can’t share events with this address."))
    add("unsubscribe", "share-all-done", "Derived: every sender is stopped.", done(f"Nobody can share events with this address, and collection updates to it have stopped. {ALL}"))
