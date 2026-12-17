"""One run of the sources in full, as run.html draws it (L2-360)."""
from admin import button, path

# Name, host, result, reason, new, updated, gone, checked, how long, and what was left out.
ROWS = [
    ("Bay Library", "baylibrary.example", "Failed", "Publisher unavailable", None, None, None, None, "30 s", None),
    ("Harbour Theatre", "harbourtheatre.example", "Failed", "Blocked by publisher policy", None, None, None, None, "2 s", None),
    ("City Farm", "cityfarm.example", "Partly read", "", 2, 4, None, 18, "21 s", 3),
    ("Park Museum", "parkmuseum.example", "Read", "", 3, 11, 1, 86, "4 s", 0),
    ("Beach Club", "beachclub.example", "Read", "", 1, 9, 0, 41, "3 s", 0),
    ("Town Arts", "townarts.example", "Skipped", "Not due", None, None, None, None, "0 s", None),
]
MARKS = {"Failed": ("bad", "alert-circle"), "Partly read": ("check", "alert-triangle"), "Read": ("good", "check-circle"), "Skipped": ("", "ban")}
WHEN = "Jun 14, 8:02 a.m. EDT"


def shown(value):
    return "—" if value is None else f"{value:,}"


def register(group, shell, skeleton, icon, empty, retry):
    def small(name):
        return icon(name, "icon icon--sm")

    back = f'<a class="adm-back" href="{path("sources")}">{small("arrow-left")}Sources</a>'

    def figures(pairs):
        return '<dl class="run-figures">' + "".join(f"<div><dt>{label}</dt><dd>{shown(value)}</dd></div>" for label, value in pairs) + "</dl>"

    def total(rows, column):
        known = [row[column] for row in rows if row[column] is not None]
        return sum(known) if known else None

    def listing(rows, chosen):
        counts = [("All", len(rows))] + [(name, sum(r[2] == name for r in rows)) for name in MARKS]
        filters = "".join(f'<button type="button" aria-pressed="{str(name == chosen).lower()}">{name} <span>{n}</span></button>' for name, n in counts if n)
        items = ""
        for name, host, result, reason, *numbers, took, _ in rows:
            if chosen not in ("All", result):
                continue
            tone, mark = MARKS[result]
            *numbers, checked = numbers
            cells = "".join(f'<p{" class=" + chr(34) + ("run-none" if n is None else "run-some") + chr(34) if n is None or word == "new" and n else ""}>{shown(n)}<span class="run-word"> {word}</span></p>'
                            for n, word in zip(numbers, ("new", "updated", "gone")))
            word = '<span class="run-word"> checked</span>'
            cells += f'<p class="run-none">—{word}</p>' if checked is None else f'<p><a href="{path("events")}">{checked}{word}</a></p>'
            items += f"""<li><span class="run-mark" data-result="{tone}">{icon(mark)}</span>
              <div class="run-name"><a href="{path("source", "failed" if name == "Bay Library" else "default", "dialogs")}">{name}</a><p>{host}</p></div>
              <p class="run-result"><b data-result="{tone}">{result}</b> <span>{reason}</span></p>
              <div class="run-counts">{cells}<p class="run-took">{took}</p></div></li>"""
        heads = "".join(f"<span>{head}</span>" for head in ("Source", "Result", "New", "Updated", "Gone", "Checked", "Took"))
        return f"""<section class="run-list" aria-labelledby="run-results"><h2 id="run-results">Sources in this run</h2>
          <div class="src-tabs" role="group" aria-label="Result">{filters}</div>
          <div class="run-heads" aria-hidden="true">{heads}</div><ul>{items}</ul></section>"""

    def details(rows, started, ended, opened, scoring=False):
        facts = [("Asked for", "Jun 14, 8:00 a.m. EDT"), ("Started", started), ("Ended", ended), ("Run", "4f0c81d2a97b4e35b6c1d80e2f7a9c14"),
                 ("Version", "2026.06.12.3"), ("Execution", "—" if started == "Never" else f"oggio-{'scoring' if scoring else 'discovery'}-x7k2p")]
        about = "".join(f"<div><dt>{a}</dt><dd>{b}</dd></div>" for a, b in facts)
        numbers = "".join(
            f'<tr><th scope="row">{r[0]}</th>' + "".join(f"<td>{cell}</td>" for cell in (
                shown(None if r[7] is None else r[7] - r[4] - r[5]), shown(r[9]), shown(None if r[7] is None else 0), 0 if r[2] == "Skipped" else 1,
                "0 B" if r[7] is None else f"{r[7] * 2} KB", "Jun 14, 12:00 p.m. EDT")) + "</tr>" for r in rows)
        heads = "".join(f'<th scope="col">{head}</th>' for head in ("Source", "Unchanged", "Left out", "Listed twice", "Requests", "Size", "Next due"))
        table = f"""<details{" open" if opened else ""}><summary>Every source’s numbers</summary>
          <div class="run-numbers" tabindex="0" role="group" aria-label="Every source’s numbers"><table><thead><tr>{heads}</tr></thead><tbody>{numbers}</tbody></table></div></details>""" if rows else ""
        return f"""<section class="run-details" aria-labelledby="run-details"><div class="src-line"><h2 id="run-details">Times and details</h2>
          <button type="button" class="src-text">Show UTC</button></div><dl>{about}</dl>{table}</section>"""

    def run(state):
        if state == "loading":
            return shell("sources", back + '<h1 class="sr-only">Run</h1>' + skeleton())
        if state == "error":
            return shell("sources", back + '<h1 class="sr-only">Run</h1>' + retry("this run", "run"))
        if state == "missing":
            return shell("sources", back + empty("This run isn’t here.", "Runs are kept for 90 days, or the link may be wrong.",
                                                 f'<a class="btn" href="{path("sources")}">Back to Sources</a>', "clock").replace("<h2", "<h1").replace("</h2", "</h1"))
        live = state in ("running", "joined")
        scoring = state == "scoring"
        rows = {"completed": [r for r in ROWS if r[2] == "Read"], "running": ROWS[2:5], "joined": ROWS[2:5], "stopped": ROWS[2:5],
                "not-started": [], "scoring": []}.get(state, ROWS)
        how = {"completed": "Asked for by you · 2 chosen sources", "running": "Asked for by you · all sources", "joined": "Asked for by an owner · all sources",
               "not-started": "Asked for by you · all sources", "scoring": "On schedule"}.get(state, "On schedule · all sources")
        headline, tone, about = {
            "completed": ("All 2 sources read", "good", "It took 7 s"),
            "running": ("Reading 3 of 6 sources", "", "Started 1 min ago. This page follows it."),
            "joined": ("Reading 3 of 6 sources", "", "Started 1 min ago. This page follows it."),
            "stopped": ("Stopped after 3 of 6 sources", "bad", "Worker interrupted or exceeded budget. The events it had read are kept. 2 read · 1 partly read · It took 8 min"),
            "not-started": ("The run didn’t start", "bad", "Queue unavailable. Nothing changed for families."),
            "scoring": ("739 events scored", "good", "It took 2 min 4 s"),
        }.get(state, ("2 of 6 sources failed", "bad", "2 read · 1 partly read · 1 skipped · It took 3 min 27 s"))
        again = sum(r[2] in ("Failed", "Partly read") for r in rows)
        question = path("run-sources", "one" if again == 1 else "retry", "dialogs")
        acts = f'<a class="btn" href="{path("events")}">{small("calendar")}See its events</a>' if rows else ""
        if again and not live:
            acts += button(small("rotate-ccw") + f"Retry {again} source{'' if again == 1 else 's'}", question, "btn btn--primary")
        note = f'<div class="alert alert--info" role="status">{icon("info")}<p>A run was already under way, so this page follows that one.</p></div>' if state == "joined" else ""
        bar = '<div class="run-bar" role="progressbar" aria-label="Sources read" aria-valuemin="0" aria-valuemax="6" aria-valuenow="3"><span style="width:50%"></span></div>' if live else ""
        sums = figures([("New scores", 12), ("Scored", 739), ("Unchanged", 701), ("Failed", 0)]) if scoring else figures(
            [("New events", total(rows, 4)), ("Updated", total(rows, 5)), ("No longer listed", total(rows, 6)), ("Events checked", total(rows, 7)),
             ("Live after the run", None if live or state == "stopped" else 739)]) if rows else ""
        started, ended = ("Never", "Jun 14, 8:00 a.m. EDT") if state == "not-started" else (WHEN, "Not yet" if live else "Jun 14, 8:05 a.m. EDT")
        title = f'{"Scoring" if scoring else "Run"} of {"Jun 14, 8:00 a.m. EDT" if state == "not-started" else WHEN}'
        return shell("sources", f"""{back}<div class="page-head adm-heading src-heading"><div><h1>{title}</h1><p class="text-muted">{how}</p></div>
          {f'<div class="src-actions">{acts}</div>' if acts else ""}</div>
          <div class="run-parts">{note}<section class="run-outcome" aria-label="How it went">
          <p class="src-headline" role="status"><span class="src-dot src-dot--{tone or "busy"}"></span>{headline}</p><p class="run-about">{about}</p>{bar}{sums}</section>
          {listing(rows, "Failed" if state == "failed-only" else "All") if rows else ""}{details(rows, started, ended, state == "numbers", scoring)}</div>""")

    group("run", "One run", "L2-360", {s: run(s) for s in
          ("default", "loading", "error", "completed", "running", "joined", "stopped", "not-started", "scoring", "failed-only", "numbers", "missing")},
          route="/jobs/runs/:id", origin="sources", na={"empty": "A run that read nothing is not-started."})
    return run("default")
