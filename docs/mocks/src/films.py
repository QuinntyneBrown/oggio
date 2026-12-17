"""Theatrical subset of the five Oggio film frames. The poster belongs to the design fixture."""
from admin import path, button, summary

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


def feed(group, shell, skeleton):
    def view(state):
        connected = state not in ("no-key", "checking")
        home = path("film-feed")
        head = button("← Sources", path("sources"), "btn") + summary("Family films, Canada", "From TMDB · Daily")
        if state == "loading":
            return shell("sources", head + skeleton())
        status = {"error": '<p role="alert">Couldn’t refresh TMDB. Try again.</p>',
                  "saved": '<p role="status">Settings saved.</p>', "running": '<p role="status">Refreshing films…</p>'}.get(state, "")
        connect = ('Connected · ••••3f9a ' + button("Replace token", path("film-feed", "no-key"), "btn") if connected else
                   '<label>TMDB read access token<input class="input" type="password"></label>' +
                   (button("Connect", path("film-feed", "checking")) if state == "no-key" else '<p role="status">Checking…</p>'))
        def radios(title, options):
            return f'<fieldset><legend>{title}</legend>' + "".join(
                f'<label><input type="radio" name="{title}" {"checked" if not i else ""}> {opt}</label> '
                for i, opt in enumerate(options)) + '</fieldset>'
        settings = (radios("Highest certificate", ["14A", "G", "PG", "18A"]) +
                    radios("Which days it’s a pick", ["Release day only", "Release day and its first weekend", "Every day for three weeks"]) +
                    '<label><input type="checkbox" checked> Show a link to find showtimes</label><label><input type="checkbox" checked> Enable film feed</label>' +
                    button("Save changes", path("film-feed", "saved")) + button("Run now", path("film-feed", "running"), "btn"))
        preview = ("Connect TMDB to preview films. Connecting replaces Oggio’s reviewed releases on Today." if not connected else "No matching films." if state == "empty"
                   else f'<div class="film-row">{card}</div>')
        return shell("sources", head + status + f'''<div class="src-stack"><p>Canadian cinema releases skip the travel check.
        Families choose where to watch.</p><div class="src-grid"><section class="src-card src-stack"><h2>Connection</h2>
        {connect}{settings if connected else ""}</section><aside class="src-card"><h2>Next 30 days</h2>{preview}</aside></div>{credit}</div>''')
    group("film-feed", "Film feed", "L2-277 L2-280", {s: view(s) for s in
          ("default", "loading", "empty", "error", "no-key", "checking", "saved", "running")}, route="/jobs/films", origin="sources")
