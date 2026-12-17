"""Offline admin walkthrough for #438. The top of Sources follows L2-353."""
from admin import path, button, flag

KINDS = ("Web page", "iCal feed", "Open data", "RSS feed")
# Events read on each of the last 14 days, by kind, oldest first.
READ = [(51, 38, 14, 12), (47, 41, 18, 9), (62, 36, 11, 15), (58, 44, 16, 11), (66, 39, 13, 14), (71, 47, 19, 10),
        (74, 52, 21, 13), (63, 40, 17, 16), (69, 45, 15, 12), (78, 49, 20, 17), (72, 43, 18, 11), (81, 51, 9, 14),
        (84, 48, 12, 15), (46, 22, 6, 8)]
DAYS = [f"Jun {n}" for n in range(1, 15)]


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


def register(group, shell, skeleton, icon, empty, retry):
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
        rows = "".join(f"""<li><span class="src-failed">{small("alert-circle")}</span><div><a href="#">{name}</a><p>{why}</p><p class="src-count">{often}</p></div>
            <button type="button" class="src-action" data-mock-href="{run}">{small("rotate-ccw")}Retry<span class="sr-only"> {name}</span></button></li>"""
                       for name, why, often in failed)
        rows += "".join(f"""<li>{small("shield")}<div><a href="#">{name}</a><p>Awaiting approval</p></div>
            <a class="src-action src-action--review" href="{path("add-source", "approve")}">Review<span class="sr-only"> {name}</span></a></li>"""
                        for name in waiting)
        rows = rows or "<li>Nothing right now. Failed runs and new sources show up here.</li>"
        return f'<section class="src-attention" aria-labelledby="attention"><h2 id="attention">Needs attention</h2><ul>{rows}</ul></section>'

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
        <a class="src-films" href="{path("film-feed")}"><span class="src-symbol">{small("ticket")}</span><span><b>Films from TMDB</b><small>Canadian theatres · Healthy</small></span>
        {flag("Anywhere")}{small("chevron-right")}</a>
        <div class="src-line"><h2>All sources</h2><details><summary>Saved queries</summary><a href="failed.html">Failures</a></details>
        {button("Run selected", run)}</div><div class="src-line"><a href="default.html">All</a>
        <a href="failed.html">Failed</a><a href="awaiting-approval.html">Awaiting approval</a></div>
        <input class="input" aria-label="Query" value="Sources">"""
        for name, status, count in [("Bay Library", "Failed", 0), ("Salt Bay Lido", "Awaiting approval", 0),
                                    ("Park Museum", "Healthy", 326), ("Beach Club", "Running", 413)]:
            if state == "healthy" and status != "Healthy":
                continue
            if state in ("failed", "awaiting-approval") and state != status.lower().replace(" ", "-"):
                continue
            body += f"""<div class="src-line src-card"><label><input type="checkbox"> {name}</label>
            {flag(status)}<span>{count} live</span>{button("Run", run if status in ("Failed", "Healthy") else "", "btn")}</div>"""
        return shell("sources", '<div class="src-stack">' + body + '</div>')

    group("sources", "Sources", "GH-438 L2-265 L2-280 L2-353", {s: sources(s) for s in
          ("default", "loading", "empty", "error", "failed", "running", "awaiting-approval", "healthy")}, route="/jobs")
    group("add-source", "Add a source", "GH-438 L2-280", {s: wizard(s) for s in states + ["empty", "loading", "error"]},
          route="/jobs/new", origin="sources")
