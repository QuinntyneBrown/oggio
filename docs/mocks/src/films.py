"""Theatrical subset of the five Oggio film frames. The poster belongs to the design fixture."""
from admin import path, button, summary

poster = '<img src="../../assets/lighthouse-fox.jpg" alt="" width="48" height="72">'
credit = '''<footer class="film-credit"><img src="../../assets/tmdb.svg" alt="TMDB" width="77" height="10">
Film credits · This product uses the TMDB API but is not endorsed or certified by TMDB.</footer>'''
card = f'''{poster}<span>In theatres · 13 June 2026<strong>The Lighthouse Fox</strong>
PG · 1h 34m<br>Playing at theatres near you</span>'''


def register(screen, add, page, P, why, share):
    screen("film", "page", "Film", ["default", "loading", "empty", "error", "no-search"],
           route="/today/films/:id", opens_from="today", reqs="L2-278 L2-279 L2-285 L2-311")
    add("today", "films", "A film opens on a day with no local picks.",
        page('<h1 class="page-title">Today in theatres</h1>', f'''<section class="film-list">
        <h2>Out today, wherever you watch</h2><a class="film-row" href="{P("film")}">{card} ›</a>{credit}</section>
        <p><a href="{P("films")}">See what’s coming to theatres ›</a></p>'''))
    ahead(screen, add, page, P)
    back = f'<a class="back-link" href="{P("today", "films")}">← Today</a>'
    search = '''<label>Near (optional)<input class="input" type="text" value="Ottawa"></label>
        <p>Only the place typed here goes into your search.</p>
        <a href="https://www.google.com/search?q=The+Lighthouse+Fox+showtimes+Ottawa" class="btn btn--primary"
        target="_blank" rel="noreferrer">Find showtimes ↗</a>'''
    for state in ("default", "no-search"):
        add("film", state, "The family chooses the cinema.", page(back, f'''<article class="film-detail">
        <div class="film-row">{poster}<div>In theatres · 13 June 2026
        <h1 class="page-title">The Lighthouse Fox</h1>PG · 1h 34m · Animation, Adventure</div></div>
        <p>A young fox keeps a lighthouse burning through one stormy night while the keeper is away.</p>
        {why("Your family chose Films and this rating fits everyone.")}
        <p>Films are outside your travel limit. You choose where to watch.</p>
        <p>{share("The Lighthouse Fox")}</p>
        <p><button class="btn btn--ghost btn--sm" type="button" data-mock-href="../../dialogs/not-interested/default.html"><svg class="icon" aria-hidden="true" viewBox="0 0 24 24"><path d="M10.7 5.1A10.4 10.4 0 0 1 12 5c6.5 0 10 7 10 7a17.6 17.6 0 0 1-2.2 3.2"/><path d="M6.6 6.6C3.9 8.4 2 12 2 12s3.5 7 10 7a9.7 9.7 0 0 0 5.4-1.6"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/><path d="m2 2 20 20"/></svg>Not interested<span class="visually-hidden">: The Lighthouse Fox</span></button></p>
        <h2>Where to watch</h2>{search if state == 'default' else ''}
        <p>Check times and prices with the cinema.</p>{credit}</article>'''))
    for state, message in [("loading", "Checking today’s films…"), ("empty", "This film is no longer on Today."),
                           ("error", "We couldn’t load this film.")]:
        retry = button("Try again", P("film")) if state == "error" else ""
        add("film", state, message, page(back, f'<h1 class="page-title">Film</h1><p role="status">{message}</p>{retry}'))



def ahead(screen, add, page, P):
    screen("films", "page", "Coming to theatres", ["default", "loading", "empty", "error"],
           route="/films", opens_from="today", reqs="L2-317")
    head = f'''<a class="back-link" href="{P("today", "films")}">← Today</a><h1 class="page-title">Coming to theatres</h1>
        <p>Films opening in the next year. Dates can change.</p>'''
    def row(when, title, facts):
        return f'''<div class="film-row">{poster}<span>{when}<strong>{title}</strong>{facts}</span></div>'''
    add("films", "default", "Films months away, before they have a rating.", page(head, f'''
        <p><a href="#july">July 2026</a> · <a href="#june">June 2027</a></p>
        <section class="film-list"><h2 id="july">July 2026</h2>
        {row("Opens 17 July 2026", "The Kite Makers", "G · 1h 28m · Family")}</section>
        <section class="film-list"><h2 id="june">June 2027</h2>
        {row("Expected 4 June 2027", "The Lighthouse Fox 2", "Not yet rated · Animation, Adventure")}</section>
        <p>“Expected” means only a United States date is listed. Check the rating before you book.</p>{credit}'''))
    for state, message in [("loading", "Finding films…"), ("empty", "No films to show yet. Check back tomorrow."),
                           ("error", "We couldn’t load the films.")]:
        retry = button("Try again", P("films")) if state == "error" else ""
        add("films", state, message, page(head, f'<p role="status">{message}</p>{retry}'))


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
