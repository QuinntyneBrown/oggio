"""Offline admin walkthrough for #438. Sources follows L2-353 to L2-355."""
from admin import path, button, flag

KINDS = ("Web page", "iCal feed", "Open data", "RSS feed")
# Events read on each of the last 14 days, by kind, oldest first.
READ = [(51, 38, 14, 12), (47, 41, 18, 9), (62, 36, 11, 15), (58, 44, 16, 11), (66, 39, 13, 14), (71, 47, 19, 10),
        (74, 52, 21, 13), (63, 40, 17, 16), (69, 45, 15, 12), (78, 49, 20, 17), (72, 43, 18, 11), (81, 51, 9, 14),
        (84, 48, 12, 15), (46, 22, 6, 8)]
DAYS = [f"Jun {n}" for n in range(1, 15)]


# The list: name, host, icon, status, reason, schedule, next, last run, what it did, events, trend, health.
SOURCES = [
    ("Park Museum", "parkmuseum.example", "globe", "Healthy", "", "4 times a day", "Next in 3 h", "5 h ago", "+3 · 11 updated", 326, (14, 15, 15, 17, 18, 18, 19), 100),
    ("Beach Club", "beachclub.example", "rss", "Healthy", "", "4 times a day", "Next in 3 h", "5 h ago", "+1 · 9 updated", 413, (9, 10, 12, 12, 13, 14, 14), 98),
    ("Bay Library", "baylibrary.example", "calendar", "Failed", "Publisher unavailable", "4 times a day", "Next in 3 h", "5 h ago", "Failed after 30 s", 0, (18, 18, 12, 9, 9, 9, 9), 61),
    ("Salt Bay Lido", "saltbaylido.example", "calendar", "Awaiting approval", "", "Not yet", "", "never", "", None, (), None),
]
# The drawer each status opens.
OPENS = {"Healthy": "default", "Failed": "failed", "Awaiting approval": "awaiting-approval"}
TONES = {"Healthy": "good", "Failed": "bad", "Awaiting approval": "quiet"}


def spark(counts):
    """The last seven reads as a line, as source-table.ts draws it."""
    if not counts:
        return ""
    low, high = min(counts), max(counts)
    points = " ".join(f"{i / (len(counts) - 1) * 54 + 1:.1f},{18 - (n - low) / (high - low) * 16:.1f}" for i, n in enumerate(counts))
    return f'<svg width="56" height="20" viewBox="0 0 56 20" aria-hidden="true"><polyline points="{points}"/></svg>'


def chart():
    """The bars, their legend and the table that holds the same numbers."""
    most = max(map(sum, READ)) * 1.1
    bars = "".join(
        f'<span class="src-bar"><span style="height:{100 * sum(day) / most:.1f}%">'
        + "".join(f'<i class="src-kind-{k}" style="flex-grow:{n}"></i>' for k, n in enumerate(day))
        + f'</span><b class="src-tip">{DAYS[i]}: {sum(day)}</b></span>' for i, day in enumerate(READ))
    total = f"{sum(map(sum, READ)):,} events read"
    rows = "".join(f'<tr><th scope="row">{DAYS[i]}</th>' + "".join(f"<td>{n}</td>" for n in (*day, sum(day))) + "</tr>"
                   for i, day in enumerate(READ))
    return f"""<section class="src-trend" aria-label="Reading over time">
      <header><div><h2>Last 14 days</h2><p class="src-total">{total}</p>
      <p class="text-muted">Up 6% a day on the 14 days before · today is still running</p></div>
      <div class="src-controls"><select aria-label="Measure"><option>Events read</option><option>Failed reads</option><option>Run time</option></select>
      <div class="src-range"><button type="button" aria-pressed="false">7<span aria-hidden="true">d</span><span class="sr-only"> days</span></button>
      <button type="button" aria-pressed="true">14<span aria-hidden="true">d</span><span class="sr-only"> days</span></button></div>
      <label><input type="checkbox" checked>By type</label></div></header>
      <div class="src-bars" role="img" aria-label="{total} over the last 14 days">{bars}</div>
      <p class="src-ends"><span>Jun 1</span><span>Today</span></p>
      <ul class="src-legend">{"".join(f'<li><i class="src-kind-{k}"></i>{kind}</li>' for k, kind in enumerate(KINDS))}</ul>
      <details><summary>Every day’s numbers</summary><div class="src-numbers" tabindex="0" role="group" aria-label="Every day’s numbers"><table>
      <thead><tr><th scope="col">Day (UTC)</th>{"".join(f'<th scope="col">{kind}</th>' for kind in KINDS)}<th scope="col">All</th></tr></thead>
      <tbody>{rows}</tbody></table></div></details></section>"""


def register(group, shell, skeleton, icon, empty, retry, dialog):
    import films
    films.feed(group, shell, skeleton)
    home = path("sources")
    run = path("sources", "running")
    steps = ["Source address", "Preview events", "Review mappings", "Approve"]
    states = ["default", "preview", "mapping", "approve"]

    def wizard(state):
        index = states.index(state) if state in states else 0
        trail = "".join(f'<span class="{"btn btn--primary" if index == j else ""}">{j+1} · {s}</span>'
                        for j, s in enumerate(steps))
        content = f"""<h2>Where are the events?</h2><p>Paste a public HTTPS feed or events page.</p>
        <div class="src-line"><input aria-label="Source address" class="input" type="url" value="https://lido.example/events.ics">
        {button("Read events", path("add-source"))}</div>"""
        sample = '<article class="src-card"><h3>Family swim</h3>14 June · 10 am EDT · Salt Bay Lido · All ages · $4</article>'
        if index == 0:
            content += button("Films from TMDB", path("film-feed", "no-key"), "btn")
            content += {"loading": '<p role="status">Reading events…</p>', "empty": "<p>Valid feed, no events. Try a different address.</p>",
                        "error": '<p role="alert">Publisher unavailable. Try again later.</p>'}.get(state,
                        '<div class="src-card"><h3>✓ Found 24 events</h3>Salt Bay Lido Trust · iCalendar · 18 in the next 60 days</div>')
        elif index == 1:
            content = "<h2>Preview events</h2>24 accepted · 1 skipped (missing date)" + sample
        elif index == 2:
            content = "<h2>Review mappings</h2>Suggested from iCalendar · Confirm the missing time zone." + "".join(
                f'<label>{key}<input class="input" value="{val}"></label>' for key, val in
                [("Name", "Salt Bay Lido Trust"), ("Region", "Ottawa"), ("Time zone", "America/Toronto"), ("Venue", "Salt Bay Lido")])
        else:
            content = "<h2>Approve Salt Bay Lido Trust</h2>" + sample + '<label><input required type="checkbox"> I confirm permission for hosted listings and credit to Salt Bay Lido Trust.</label>'
        back = button("Back", path("add-source", states[index-1]), "btn") if index else ""
        action = button(steps[index+1], path("add-source", states[index+1]) if state in states else "") if index < 3 else '<button class="btn btn--primary">Approve and run</button>'
        return f"""<main id="main" class="src-wizard"><header class="src-card"><h1>Add a source</h1>
        <p>Owners only. Nothing is published until you approve it.</p><div class="src-line">{trail}</div></header>
        <form action="{run}"><section>{content}</section><footer class="src-line src-card"><a href="{home}">Cancel</a>{back}{action}</footer></form></main>"""

    def small(name):
        return icon(name, "icon icon--sm")

    def attention(state):
        failed = [] if state in ("healthy", "awaiting-approval") else [
            ("Bay Library", "Publisher unavailable", "3 runs in a row")]
        waiting = [] if state in ("healthy", "failed") else ["Salt Bay Lido"]
        rows = "".join(f"""<li><span class="src-failed">{small("alert-circle")}</span><div><a href="{path("source", "failed", "dialogs")}">{name}</a><p>{why}</p><p class="src-count">{often}</p></div>
            <button type="button" class="src-action" data-mock-href="{run}">{small("rotate-ccw")}Retry<span class="sr-only"> {name}</span></button></li>"""
                       for name, why, often in failed)
        rows += "".join(f"""<li>{small("shield")}<div><a href="{path("source", "awaiting-approval", "dialogs")}">{name}</a><p>Awaiting approval</p></div>
            <a class="src-action src-action--review" href="{path("add-source", "approve")}">Review<span class="sr-only"> {name}</span></a></li>"""
                        for name in waiting)
        rows = rows or "<li>Nothing right now. Failed runs and new sources show up here.</li>"
        return f'<section class="src-attention" aria-labelledby="attention"><h2 id="attention">Needs attention</h2><ul>{rows}</ul></section>'

    def row(source, chosen):
        name, host, kind, status, reason, often, later, last, did, events, trend, health = source
        again = status == "Failed"
        go = (f'<a class="src-go" href="{path("source", "awaiting-approval", "dialogs")}">Open<span class="sr-only"> {name}</span></a>' if status == "Awaiting approval" else
              f'<button type="button" class="src-go" data-mock-href="{path("run-sources", "default", "dialogs")}">{small("rotate-ccw" if again else "play")}{"Retry" if again else "Run"}<span class="sr-only"> {name}</span></button>')
        level = "" if health is None or health >= 95 else "bad" if health < 80 else "fair"
        percent = '<span class="src-word">health </span>—' if health is None else f'<b>{health}%</b><span class="src-word"> healthy</span>'
        return f"""<article class="src-row{" src-row--chosen" if chosen else ""}{" src-row--reasoned" if reason else ""}">
          <label class="src-pick"><input type="checkbox" aria-label="Select {name}"{" checked" if chosen else ""}></label>
          <div class="src-name"><span class="src-symbol">{small(kind)}</span><div><a href="{path("source", OPENS[status], "dialogs")}">{name}</a><p>{host}</p></div></div>
          <span class="src-status src-status--{TONES[status]}">{status}</span>
          <div class="src-facts"><p class="src-often">{often}<small>{later}</small></p>
          <p class="src-last"><span class="src-word">Last run </span>{last}<small>{did}</small></p>
          <p class="src-live"><b>{"—" if events is None else events}</b><span class="src-word"> live events</span>{spark(trend)}</p>
          <p class="src-health"{f' data-level="{level}"' if level else ""}>{percent}</p>{f'<p class="src-reason">{reason}</p>' if reason else ""}</div>
          {go}</article>"""

    def listing(state):
        shown = [s for s in SOURCES if state != "healthy" or s[3] == "Healthy"]
        counts = [("All", len(shown)), ("Failing", sum(s[3] == "Failed" for s in shown)), ("To check", 0),
                  ("Healthy", sum(s[3] == "Healthy" for s in shown)), ("Paused", 0), ("Awaiting approval", sum(s[3] == "Awaiting approval" for s in shown))]
        pressed = {"failed": "Failing", "awaiting-approval": "Awaiting approval"}.get(state, "All")
        tabs = "".join(f'<button type="button" aria-pressed="{str(name == pressed).lower()}">{name} <span>{n}</span></button>' for name, n in counts)
        query = {"no-match": 'name ~ "zoo"', "query-error": "status = Failed"}.get(state, "")
        rows = [s for s in shown if pressed == "All" or s[3] == {"Failing": "Failed"}.get(pressed, pressed)]
        if state == "no-match":
            rows = []
        chosen = ("Bay Library", "Park Museum") if state == "selected" else ()
        menu = f"""<section class="src-menu" aria-label="Saved queries"><h3>Saved queries</h3>""" + "".join(
            f"""<div><button type="button" class="src-use"><span class="sr-only">Use </span><b>{name}</b><code>{text}</code></button>
            <button type="button" class="src-text">Rename<span class="sr-only"> {name}</span></button>
            <button type="button" class="src-text">Delete<span class="sr-only"> {name}</span></button></div>""" for name, text in
            [("Poor health", "health &lt; 80 | order by health"), ("Not read in a day", "lastAttempt &lt; ago(1d)")]) + "</section>" if state == "saved-queries" else ""
        films = "" if rows == [] or pressed != "All" else f"""<div class="src-row"><span></span><div class="src-name"><span class="src-symbol">{small("ticket")}</span>
          <div><a href="{path("film-feed")}">Films from TMDB</a><p>Canadian theatres <span class="src-anywhere">Anywhere</span></p></div></div>
          <span class="src-status src-status--good">Healthy</span></div>"""
        mistake = '<p class="src-mistake" id="mistake" role="alert">Put text in double quotes.</p>' if state == "query-error" else ""
        bar = f"""<section class="src-selection" aria-label="Selected sources"><p><b>2 selected</b><button type="button" class="src-text" data-mock-href="{path("sources")}">Clear</button></p>
          <div class="src-actions"><button type="button" class="btn" data-mock-href="{path("run-sources", "default", "dialogs")}">{small("rotate-ccw")}Retry failed (1)</button>
          <button type="button" class="btn btn--primary" data-mock-href="{path("run-sources", "default", "dialogs")}">{small("play")}Run selected</button></div></section>""" if chosen else ""
        return f"""<section class="src-list" aria-labelledby="all-sources"><div class="src-line"><h2 id="all-sources">All sources</h2>
          <div class="src-tools"><button type="button" aria-expanded="{str(bool(menu)).lower()}" data-mock-href="{path("sources", "default" if menu else "saved-queries")}">{small("bookmark")}Saved queries</button>
          <button type="button" data-mock-href="{path("save-query", "default", "dialogs")}">{small("bookmark-plus")}Save query</button>{menu}</div></div>
          <div class="src-tabs" role="group" aria-label="Status">{tabs}</div>
          <div class="src-query{" src-query--wrong" if mistake else ""}"><textarea aria-label="Query" rows="1" spellcheck="false" placeholder='Filter with a query, e.g. status = "Failed"'{' aria-invalid="true" aria-describedby="mistake"' if mistake else ""}>{query}</textarea>
          {f'<button type="button" class="src-clear" aria-label="Clear query" data-mock-href="{path("sources")}">{small("x")}</button>' if query else ""}<button type="button" class="btn">Apply</button></div>{mistake}
          <details><summary>More ways to search</summary><p>Build a filter, ask on this device, sort, or search the runs and source attempts of the last 90 days.</p></details>
          <div class="src-table"><div class="src-heads"><label><input type="checkbox"{"" if rows else " disabled"}><span class="src-all">Select all</span></label><span>Source</span><span>Schedule</span><span>Last run</span><span>Status</span><span>Live events</span><span>Health</span></div>
          {films}{"".join(row(s, s[0] in chosen) for s in rows)}</div>
          {"" if rows else '<p class="src-none">No matches. Clear filters or try another query.</p>'}</section>{bar}"""

    def sources(state):
        body = f"""<div class="page-head adm-heading src-heading"><div><h1>Sources</h1>
        <p class="text-muted">Where Oggio’s events come from. Each one is read on a schedule and checked on every run.</p></div>
        <div class="src-actions">{button(small("upload") + "Import events", path("import"), "btn btn--ghost")}
        {button(small("play") + "Run all", run, "btn")}{button(small("plus") + "Add source", path("add-source"), "btn btn--accent")}</div></div>"""
        if state in ("loading", "empty", "error"):
            return shell("sources", body + {
                "loading": skeleton(), "error": retry("sources", "sources"),
                "empty": empty("No sources yet", "Add a feed or an events page, and Oggio reads it on a schedule.", "", "refresh")}[state])
        good = state in ("healthy", "awaiting-approval")
        counts = {"healthy": "2 healthy · 0 awaiting approval", "failed": "2 healthy · 0 awaiting approval",
                  "awaiting-approval": "2 healthy · 1 awaiting approval"}.get(state, "2 healthy · 1 awaiting approval")
        live = f'<p><a href="{run}">Reading 2 of 4 sources now</a></p>' if state == "running" else ""
        body += f"""<section class="src-state" aria-label="How reading is going"><p class="src-headline"><span class="src-dot{" src-dot--good" if good else ""}"></span>{"Everything’s running" if good else "1 failing"}</p>
        <p>{counts} · 0 paused · <b>739 live events</b></p>{live}
        <p class="src-when">Last run Jun 14, 8:02 a.m. EDT · Next Jun 14, 12:00 p.m. EDT · Updated Jun 14, 8:40 a.m. EDT
        <button type="button">{small("refresh")}Refresh</button><button type="button">Run history</button></p></section>
        <div class="src-overview">{chart()}{attention(state)}</div>
        {listing(state)}"""
        return shell("sources", '<div class="src-stack">' + body + '</div>')

    group("sources", "Sources", "GH-438 L2-265 L2-280 L2-353 L2-354", {s: sources(s) for s in
          ("default", "loading", "empty", "error", "failed", "running", "awaiting-approval", "healthy",
           "selected", "saved-queries", "no-match", "query-error")}, route="/jobs")
    behind = sources("selected")

    def question(title, count, names, busy=False):
        rows = "".join(f"<li><b>{name}</b><span>{host}</span></li>" for name, host in names)
        return dialog(title, f'<p>{count}</p><ul class="src-due">{rows}</ul>',
                      button("Cancel", "" if busy else path("sources"), "btn") + button("Run now", "" if busy else run), under=behind, close_href=path("sources"), busy=busy)

    def save(state):
        wrong = state == "invalid"
        body = f"""<label class="src-field">Name<input class="input" maxlength="60" value="{"" if wrong else "Poor health"}"{' aria-invalid="true" aria-describedby="name-error"' if wrong else ""}></label>
        <code class="src-code">health &lt; 80 | order by health</code>{'<p class="src-mistake" id="name-error" role="alert">Enter a unique name of 1 to 60 characters.</p>' if wrong else ""}"""
        return dialog("Save this query", body, button("Cancel", path("sources"), "btn btn--ghost") + button("Save", path("sources", "saved-queries")),
                      under=sources("default"), close_href=path("sources"))

    group("run-sources", "Run sources", "L2-354", {
        "default": question("Run 2 sources now?", "2 due now", [(s[0], s[1]) for s in SOURCES if s[0] in ("Park Museum", "Bay Library")]),
        "busy": question("Run 2 sources now?", "2 due now", [(s[0], s[1]) for s in SOURCES if s[0] in ("Park Museum", "Bay Library")], True),
        "one": question("Run Bay Library now?", "1 due now", [("Bay Library", "baylibrary.example")]),
        "skips": question("Run 3 sources now?", "2 due now · 1 expected to be skipped", [("Park Museum", "parkmuseum.example"), ("Bay Library", "baylibrary.example"), ("Beach Club", "Not due Jun 14, 12:00 p.m. EDT")]),
    }, kind="dialog", origin="sources", na={"invalid": "A question with no inputs."})
    group("save-query", "Save a query", "L2-251 L2-354", {s: save(s) for s in ("default", "invalid")}, kind="dialog", origin="sources",
          na={"busy": "Saving in this browser is immediate."})
    def drawer(state):
        """One source over the list, as source-drawer.html draws it (L2-355)."""
        sent = state == "busy"
        name, host, kind, often = {"awaiting-approval": ("Salt Bay Lido", "saltbaylido.example/events.ics", "iCal feed", "Not yet"),
                                   "default": ("Park Museum", "parkmuseum.example/events", "Web page", "4 times a day")}.get(
            state, ("Bay Library", "baylibrary.example/calendar.ics", "iCal feed", "Paused" if state == "paused" else "4 times a day"))
        if state == "gone":
            return dialog("Source unavailable", "<p>Oggio no longer reads this source. Its past runs are still under Run history.</p>", "",
                          under=behind_drawer, close_href=path("sources")).replace('class="dialog"', 'class="dialog dialog--drawer"', 1)
        status, tone = {"default": ("Healthy", "good"), "awaiting-approval": ("Awaiting approval", "quiet"), "paused": ("Paused", "quiet"),
                        "degraded": ("Degraded", "")}.get(state, ("Failed", "bad"))
        waiting = state == "awaiting-approval"
        facts = [("Type", kind), ("Credit", name), ("Schedule", often), ("Next run", "—" if waiting or state == "paused" else "in 3 h"),
                 ("Live events", "—" if waiting else "326" if state == "default" else "0"), ("Health, 30 days", "—" if waiting else "100% of reads worked" if state == "default" else "61% of reads worked"),
                 ("Last run", "Never" if waiting else "5 h ago · 30 s"), ("Region", "Toronto")]
        about = "".join(f"<div><dt>{a}</dt><dd>{b}</dd></div>" for a, b in facts)
        edit = path("add-source", "mapping")
        notice = {"awaiting-approval": f"""<div class="src-notice"><h3>Awaiting approval</h3><p>An owner checks the preview and the field mappings before it runs.</p>{button("Review and approve", path("add-source", "approve"))}</div>""",
                  "degraded": f"""<div class="src-notice src-notice--check"><h3>{small("alert-triangle")}Some events were left out</h3><p>Last read well 5 h ago.</p></div>"""}.get(
            state, "" if status in ("Healthy", "Paused") else f"""<div class="src-notice src-notice--bad"><h3>{small("alert-circle")}Publisher unavailable</h3><p>Last read well 29 h ago.</p><p class="src-count">3 runs in a row</p></div>""")
        said = '<p class="src-said" role="status">Paused. Oggio will not read it until you resume it.</p>' if state == "paused" else ""
        marks = {"good": "check-circle", "check": "alert-triangle", "bad": "alert-circle"}
        worked = [("good", "+3 new · 11 updated"), ("good", "+0 new · 8 updated"), ("good", "+1 new · 5 updated · 1 removed")]
        before = {"default": worked, "degraded": [("check", "+2 new · 6 updated · 3 rejected")] + worked[:2]}.get(state, [("bad", "Publisher unavailable")] * 3)
        past = "".join(f"""<li><span data-result="{how}">{small(marks[how])}</span><div><a href="{run}">Jun {14 - i}, 4:00 a.m. EDT</a><p>{what}</p></div><span class="src-length">{30 if how == "bad" else 12} s</span></li>"""
                       for i, (how, what) in enumerate(before + worked))
        past = {"loading": '<p role="status">Loading its runs…</p>', "error": '<p role="alert">Couldn’t load its runs. <button type="button" class="src-text">Try again</button></p>'}.get(
            state, f'<ul>{past}</ul><button type="button" class="src-text">All its runs</button>')
        recent = "" if waiting else f'<section class="src-past" aria-labelledby="recent"><h3 id="recent">Recent runs</h3>{past}</section>'
        off = " disabled" if sent else ""
        quiet = f'<button type="button" class="btn btn--ghost"{off} data-mock-href="{path("source", "paused", "dialogs")}">{small("pause")}Pause</button>' if state != "paused" else ""
        again = status in ("Failed", "Degraded")
        act = (f'<button type="button" class="btn btn--primary" data-mock-href="{path("source", "default", "dialogs")}">{small("play")}Resume</button>' if state == "paused" else
               f'<button type="button" class="btn btn--primary"{off} data-mock-href="{path("run-sources", "one", "dialogs")}">{small("rotate-ccw" if again else "play")}{"Retry" if again else "Run"} now</button>')
        page = dialog(f'{name}<span class="src-status{f" src-status--{tone}" if tone else ""}">{status}</span>',
                      f"""{said}{notice}<dl class="src-about">{about}</dl>{recent}<details class="src-more"><summary>More about this source</summary>
                      <p>Its counts for 7 and 30 days, last good data, format, time zone, terms and ID.</p></details>""",
                      "" if waiting else f'{quiet}<a class="btn btn--ghost" href="{edit}">Edit</a>{act}', under=behind_drawer, close_href=path("sources"), busy=sent)
        link = f'<div class="src-one"><a href="#">https://{host}{small("external-link")}<span class="sr-only"> (opens in a new tab)</span></a></div>'
        return page.replace('class="dialog"', 'class="dialog dialog--drawer"', 1).replace('</div>\n    <div class="dialog__body">', link + '</div>\n    <div class="dialog__body">', 1)

    behind_drawer = sources("default")
    group("source", "One source", "L2-355 L2-085 L2-087 L2-089", {s: drawer(s) for s in
          ("default", "failed", "degraded", "awaiting-approval", "paused", "loading", "error", "busy", "gone")},
          kind="dialog", origin="sources", na={"invalid": "The drawer has no inputs."})
    group("add-source", "Add a source", "GH-438 L2-280", {s: wizard(s) for s in states + ["empty", "loading", "error"]},
          route="/jobs/new", origin="sources")
