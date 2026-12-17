"""Offline admin walkthrough for #438."""
from admin import path, button, summary, flag


def register(group, shell, skeleton):
    import films
    films.feed(group, shell, skeleton)
    home = path("sources")
    run = path("sources", "running")
    steps = ["Calendar address", "Preview events", "Review mappings", "Approve"]
    states = ["default", "preview", "mapping", "approve"]

    def wizard(state):
        index = states.index(state) if state in states else 0
        trail = "".join(f'<span class="{"btn btn--primary" if index == j else ""}">{j+1} · {s}</span>'
                        for j, s in enumerate(steps))
        content = f"""<h2>Where’s the calendar?</h2><p>Paste a public HTTPS calendar or events page.</p>
        <div class="src-line"><input aria-label="Calendar address" class="input" type="url" value="https://lido.example/events.ics">
        {button("Read calendar", path("add-source"))}</div>"""
        sample = '<article class="src-card"><h3>Family swim</h3>14 June · 10 am EDT · Salt Bay Lido · All ages · $4</article>'
        if index == 0:
            content += button("Films from TMDB", path("film-feed", "no-key"), "btn")
            content += {"loading": '<p role="status">Reading calendar…</p>', "empty": "<p>Valid feed, no events. Try a different address.</p>",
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

    def sources(state):
        body = summary("Sources", "Production · Updated at 8:40 am EDT", '<div class="src-line">' +
                       button("Import events", path("import"), "btn") + button("▷ Run all", run, "btn") + button("+ Add source", path("add-source"), "btn btn--accent") + "</div>")
        if state in ("loading", "empty", "error"):
            return shell("sources", body + {"loading": skeleton(), "empty": "<h2>No calendars yet</h2>",
                "error": '<p role="alert">Couldn’t load sources.</p>' + button("Retry", home)}[state])
        if state == "default":
            body += button("Family films, Canada · TMDB · Anywhere", path("film-feed"), "btn")
        bars = "".join(f'<span style="height:{h}%"></span>' for h in [62, 67, 80, 78, 97, 89, 48])
        body += f"""<h2>{"↻ Running · 2 of 4" if state == "running" else "⚠ 1 failing, 1 awaiting approval"}</h2>
        <p>739 live events · Next run at noon EDT</p>
        <div class="src-grid"><section class="src-card"><p>Last 7 days</p><h2>1,903 events read</h2>
        <div class="src-bars" role="img" aria-label="Events read peaked on Thursday">{bars}</div>iCalendar · RSS · Web page</section>
        <aside class="src-card"><h3>Needs attention</h3><p>Bay Library · Timed out</p>{button("Retry", run, "btn")}
        <p>Salt Bay Lido · Awaiting approval</p>{button("Review", path("add-source", "approve"))}</aside></div>
        <div class="src-line"><h2>All sources</h2><details><summary>Saved queries</summary><a href="failed.html">Failures</a></details>
        {button("Run selected", run)}</div><div class="src-line"><a href="default.html">All</a>
        <a href="failed.html">Failed</a><a href="awaiting-approval.html">Awaiting approval</a></div>
        <input class="input" aria-label="Query" value="Sources">"""
        for name, status, count in [("Bay Library", "Failed", 0), ("Salt Bay Lido", "Awaiting approval", 0),
                                    ("Park Museum", "Healthy", 326), ("Beach Club", "Running", 413)]:
            if state in ("failed", "awaiting-approval") and state != status.lower().replace(" ", "-"):
                continue
            body += f"""<div class="src-line src-card"><label><input type="checkbox"> {name}</label>
            {flag(status)}<span>{count} live</span>{button("Run", run if status in ("Failed", "Healthy") else "", "btn")}</div>"""
        return shell("sources", '<div class="src-stack">' + body + '</div>')

    group("sources", "Sources", "GH-438 L2-265 L2-280", {s: sources(s) for s in
          ("default", "loading", "empty", "error", "failed", "running", "awaiting-approval")}, route="/jobs")
    group("add-source", "Add a source", "GH-438 L2-280", {s: wizard(s) for s in states + ["empty", "loading", "error"]},
          route="/jobs/new", origin="sources")
