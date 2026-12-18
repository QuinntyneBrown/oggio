"""Theatrical subset of the five Oggio film frames. The poster belongs to the design fixture."""
from admin import path, button

poster = '<img src="../../assets/lighthouse-fox.jpg" alt="" width="48" height="72">'
credit = '''<footer class="film-credit"><img src="../../assets/tmdb.svg" alt="TMDB" width="77" height="10">
Film credits · This product uses the TMDB API but is not endorsed or certified by TMDB.</footer>'''
card = f'''{poster}<span><span class="film-row__opening">In theatres · 13 June 2026</span><strong>The Lighthouse Fox</strong>
PG · 1h 34m<br>Playing at theatres near you</span>'''


def bar(P, icon, actions=""):
    back = f'<a class="back-link" href="{P("today", "films")}">{icon("arrow-left")}Today</a>'
    return f'<div class="film-page__bar">{back}{actions}</div>'


def register(screen, add, page, P, why, icon, share):
    """Film follows the Film screen of the Magic Patterns design "Landing": the film at 8 of 12 columns, where to watch at 4."""
    screen("film", "page", "Film", ["default", "loading", "empty", "error", "no-search"],
           route="/today/films/:id", opens_from="today", reqs="L2-278 L2-279 L2-285 L2-311")
    add("today", "films", "A film opens on a day with no local picks.",
        page('<h1 class="page-title">Today in theatres</h1>', f'''<section class="film-list">
        <h2>Out today, wherever you watch</h2><a class="film-row" href="{P("film")}">{card} {icon("chevron-right")}</a>{credit}</section>
        <a class="today-coming" href="{P("films")}">See what’s coming to theatres</a>'''))
    ahead(screen, add, page, P, icon)
    hide = (f'<button class="btn btn--ghost btn--sm" type="button" data-mock-href="../../dialogs/not-interested/default.html">'
            f'{icon("eye-off")}Not interested<span class="visually-hidden">: The Lighthouse Fox</span></button>')
    actions = f'<div class="film-page__actions">{hide}{share("The Lighthouse Fox")}</div>'
    search = f'''<div class="field"><label class="field__label" for="near">Near (optional)</label>
            <div class="search">{icon("map-pin")}<input class="input" id="near" type="text" aria-describedby="near-help"></div>
            <p class="field__help" id="near-help">Google will receive the film title and any place you enter when you open the search.</p></div>
            <a href="https://www.google.com/search?q=The+Lighthouse+Fox+showtimes+near+me" class="btn btn--accent btn--block"
            target="_blank" rel="noopener noreferrer">Find showtimes{icon("arrow-up-right")}<span class="visually-hidden"> (opens in a new tab)</span></a>'''
    for state in ("default", "no-search"):
        add("film", state, "The family chooses the cinema.", page("", f'''<div class="film-page">{bar(P, icon, actions)}
        <div class="film-columns"><div class="film-about">
          <article class="film-detail"><img class="film-detail__poster" src="../../assets/lighthouse-fox.jpg" alt="" width="160" height="240">
            <div><p class="film-detail__opening">In theatres · 13 June 2026</p><h1>The Lighthouse Fox</h1>
            <p class="film-detail__facts"><b>PG</b><span>1h 34m</span><span>Animation, Adventure</span></p></div>
            <p class="film-detail__overview">A young fox keeps a lighthouse burning through one stormy night while the keeper is away.</p></article>
          {why("Your family chose Films and this rating fits everyone.")}
          <p class="film-travel">{icon("globe")}Your travel limit doesn’t apply to films. You choose where to watch.</p>
        </div><div class="film-side">
          <section class="film-where" aria-labelledby="where"><h2 id="where">Where to watch</h2>
            {search if state == "default" else ""}
            <p>Check times and prices with the cinema.</p></section>
          {credit}
        </div></div></div>'''))
    for state, message in [("loading", "Checking today’s films…"), ("empty", "This film is no longer on Today."),
                           ("error", "We couldn’t load this film.")]:
        if state == "loading":
            inner = (f'''<h1 class="visually-hidden">Film</h1><div class="film-columns" aria-hidden="true"><div class="film-about">
            <div class="skeleton skeleton--title"></div><div class="skeleton skeleton--art"></div></div>
            <div class="film-side"><div class="skeleton skeleton--art"></div></div></div><p role="status">{message}</p>''')
        elif state == "empty":
            inner = f'<h1 class="page-title">{message}</h1><p><a href="{P("personalisation")}">Change personalisation</a></p>'
        else:
            inner = f'<h1 class="page-title">Film</h1><p role="alert">{message}</p><p>{button("Try again", P("film"))}</p>'
        add("film", state, message, page("", f'<div class="film-page">{bar(P, icon)}{inner}</div>'))


def ahead(screen, add, page, P, icon):
    """Coming to theatres. The design has no such screen, so it reuses the film row and the shell's grid (L2-317)."""
    screen("films", "page", "Coming to theatres", ["default", "loading", "empty", "error"],
           route="/films", opens_from="today", reqs="L2-317")
    head = f'''{bar(P, icon)}<header><h1 class="page-title">Coming to theatres</h1>
        <p class="film-lead">Films opening in the next year. Dates can change.</p></header>'''

    def row(when, title, facts):
        return (f'<li class="film-row">{poster}<span><span class="film-row__opening">{when}</span>'
                f'<strong>{title}</strong>{facts}</span></li>')

    def month(key, name, *rows):
        return f'<section class="film-month" aria-labelledby="{key}"><h2 id="{key}">{name}</h2><ul>{"".join(rows)}</ul></section>'
    july = month("july", "July 2026", row("Opens 3 July 2026", "Harbour Mice", "G · 1h 22m · Animation, Family"),
                 row("Opens 17 July 2026", "The Kite Makers", "G · 1h 28m · Family"),
                 row("Opens 24 July 2026", "Night Train to Gander", "PG · 1h 41m · Adventure"),
                 row("Opens 31 July 2026", "Moss and the Moon", "Not yet rated · Animation"))
    june = month("june", "June 2027", row("Expected 4 June 2027", "The Lighthouse Fox 2", "Not yet rated · Animation, Adventure"))
    add("films", "default", "Films months away, before they have a rating.", page("", f'''<div class="film-page">{head}
        <nav class="film-months" aria-label="Months"><a href="#july">July 2026</a><a href="#june">June 2027</a></nav>
        {july}{june}
        <p class="film-note">“Expected” means only a United States date is listed. Check the rating before you book.</p>{credit}</div>'''))
    for state, message in [("loading", "Finding films…"), ("empty", "No films to show yet. Check back tomorrow."),
                           ("error", "We couldn’t load the films.")]:
        retry = f'<p>{button("Try again", P("films"))}</p>' if state == "error" else ""
        role = "alert" if state == "error" else "status"
        add("films", state, message, page("", f'<div class="film-page">{head}<p role="{role}">{message}</p>{retry}</div>'))


def feed(group, shell, skeleton, icon, toasts):
    """Admin · Film feed, as film-feed.html draws it (L2-280). Each film shows its tags (L2-393, L2-394)."""
    from tags import FILM_TAGS, tag_field, tag_filter, tag_list
    here = lambda state: path("film-feed", state)  # noqa: E731
    # The film, its opening day, its facts and its poster.
    films = [("Harbour Mice", "Sat, Jun 13", "G · 1h 22m · Animation, Family", ""),
             ("The Lighthouse Fox", "Sat, Jun 13", "PG · 1h 34m · Animation, Adventure", '<img src="../../assets/lighthouse-fox.jpg" alt="" width="64" height="96">'),
             ("The Kite Makers", "Fri, Jun 26", "G · 1h 28m · Family", "")]
    windows = [("Release day only", "Opening day in theatres."), ("Release day and its first weekend", "Most families go at the weekend."),
               ("Every day for three weeks", "Good for quiet weeks. It can crowd out local events.")]

    def small(name):
        return icon(name, "icon icon--sm")

    def wrong(title, text=""):
        return f'<div class="feed-wrong" role="alert">{icon("alert-circle")}<div><p>{title}</p>{text and f"<p>{text}</p>"}</div></div>'

    def switch(name, label, hint, on, off):
        return f"""<div class="feed-toggle"><div><p id="{name}">{label}</p><p class="feed-hint" id="{name}-hint">{hint}</p></div>
          <label class="switch"><input type="checkbox" role="switch" aria-labelledby="{name}" aria-describedby="{name}-hint"{" checked" if on else ""}{off}></label></div>"""

    def view(state):
        connected = state not in ("no-key", "checking")
        owner = state != "read-only"
        running = state == "running"
        paused = state == "paused"
        off = "" if owner and not running else " disabled"
        stands = "Not connected yet" if not connected else f'{"Paused" if paused else "Daily"} · last read {"29" if state == "failed" else "7"} h ago'
        unread = state in ("loading", "error")
        run = ('<button type="button" class="btn" aria-busy="true" disabled>' if running else f'<button type="button" class="btn" data-mock-href="{here("running")}">') + small("play") + "Run now</button>"
        save = (f'<button type="button" class="btn btn--accent" data-mock-href="{here("saved")}">' if state == "changed" else '<button type="button" class="btn btn--accent" disabled>') + small("check") + "Save changes</button>"
        if state == "changed":
            run = run.replace(f' data-mock-href="{here("running")}"', " disabled")
        head = f"""<a class="adm-back" href="{path("sources")}">{icon("arrow-left")}Sources</a>
          <header class="feed-head"><span class="feed-tile">{icon("clapperboard")}</span><div><h1>Family films, Canada</h1><p>From TMDB{"" if unread else " · " + stands}</p></div>
          {f'<div class="feed-actions">{run}{save}</div>' if connected and owner and not unread else ""}</header>
          <div class="feed-note">{icon("globe")}<p><strong>Films aren’t tied to a place.</strong> They skip the travel check, so every family can get them wherever they live.
          Oggio says the day a film opens, and the family picks where to watch.</p></div>"""
        if state == "loading":
            return shell("sources", head + '<p role="status">Loading the film feed…</p>' + skeleton())
        if state == "error":
            return shell("sources", head + wrong("Couldn’t load the film feed.") + button("Try again", here("default")))
        replace = f'<button type="button" class="feed-text" data-mock-href="{here("no-key")}">Replace token</button>' if owner else ""
        checking = state == "checking"
        go = '<button type="button" class="btn btn--primary" aria-busy="true" disabled>Checking…</button>' if checking else button("Connect", here("checking"))
        connection = (f"""<div class="feed-connected"><p><span class="feed-dot"></span>Connected with a read access token ending <span class="feed-code">••••3f9a</span></p>{replace}</div>""" if connected else
                      f"""<form class="feed-token" action="{here("default")}"><label for="token">TMDB read access token</label>
                      <span class="feed-key">{small("lock")}<input class="input" id="token" type="password" aria-describedby="token-help"{' value="0000000000000000" disabled' if checking else ""}></span>
                      <p class="feed-hint" id="token-help">From your TMDB account settings, under API. Read access is enough. Connecting publishes matching releases. Commercial use requires a licence.</p>{go}</form>""")
        if state == "failed":
            connection = wrong("The last refresh failed", "These films stay until the next good read. Run it again, or replace the token.") + connection
        if not owner:
            connection += '<p class="feed-hint">An owner can manage this connection.</p>'
        ceiling = "G" if state == "changed" else "PG"
        ratings = "".join(f'<label><input type="radio" name="ceiling"{" checked" if r == ceiling else ""}>{r}</label>' for r in ("G", "PG", "14A", "18A"))
        days = "".join(f'<label><input type="radio" name="window"{"" if n else " checked"}><span>{label}<small>{hint}</small></span></label>' for n, (label, hint) in enumerate(windows))
        settings = f"""<section><h2>What to bring in</h2>{switch("feeding", "Bring in new films", "Canadian cinema releases. Turn this off to pause the feed.", not paused, off)}
          <fieldset class="feed-rating"{off}><legend>Highest certificate</legend><div>{ratings}</div></fieldset>
          <p class="feed-hint">Canadian ratings from TMDB. Films with no rating are left out, and each family’s ages can narrow the list further.</p></section>
          <section><fieldset class="feed-days"{off}><legend><h2>Which days it’s a pick</h2></legend>{days}</fieldset></section>
          <section><h2>Helping families find where to watch</h2>{switch("showtimes", "Link to showtimes near the family", "Opens a search for the film near a place the family enters. Oggio doesn’t list times or check seats.", True, off)}</section>""" if connected else ""
        shown = [] if state == "empty" else [f for f in films if (state != "changed" or f[2].startswith("G ")) and (state != "tags" or "Rainy day" in FILM_TAGS[f[0]])]
        total = 0 if state == "empty" else len(films)

        def film_tags(title, n):
            if state == "tags" and n == 0:
                return f'<div class="adm-tagedit" role="group" aria-label="Tags of {title}">{tag_field(FILM_TAGS[title], fid="film-tags", state="suggestions")}</div>'
            edit = f'<button type="button" class="feed-text" data-mock-href="{here("tags")}" aria-label="Edit tags of {title}">Edit tags</button>' if owner else ""
            return f'<p class="feed-tags">{tag_list(FILM_TAGS[title], 3, ("Rainy day",) if state == "tags" else ())}{edit}</p>'
        rows = "".join(f"""<li>{image or f'<span class="feed-blank">{icon("clapperboard")}</span>'}<div><p class="feed-opens">{day} · In theatres</p><h3>{title}</h3>
          <p class="feed-hint">{facts}</p><p class="feed-where">{small("globe")}Anywhere</p>{film_tags(title, n)}</div></li>""" for n, (title, day, facts, image) in enumerate(shown))
        listed = (f'<ul aria-labelledby="coming">{rows}</ul>' if rows else '<p class="feed-none">No films match. Try a higher certificate, or check again after a run.</p>')
        preview = ('<p class="feed-none">Connect TMDB to preview films. Connecting replaces Oggio’s reviewed releases on Today.</p>' if not connected
                   else ('<p class="feed-none">Paused films stay off Today.</p>' if paused else "") + listed)
        count = f'<p class="feed-hint">{len(shown)} of {total} films</p>' if connected else ""
        narrow = ""
        if state == "tags":
            narrow = tag_filter([("Rainy day", 2), ("18+", 1), ("Date Night", 1), ("Toddler-friendly", 1)], "film-feed", need=("Rainy day",))
        body = f"""{head}<div class="feed-layout"><div class="feed-settings"><section><h2>Connection</h2>{connection}</section>{settings}{credit}</div>
          <aside class="feed-films" aria-labelledby="coming"><div><h2 id="coming">Next 30 days</h2>{count}</div>{narrow}{preview}</aside></div>"""
        return shell("sources", body) + (toasts("Saved. The next run uses these settings.") if state == "saved" else "")
    group("film-feed", "Film feed", "L2-277 L2-280 L2-393 L2-394", {s: view(s) for s in
          ("default", "loading", "empty", "error", "no-key", "checking", "changed", "saved", "running", "failed", "paused", "read-only", "tags")}, route="/jobs/films", origin="sources")
