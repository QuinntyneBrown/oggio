"""Static Import Events walkthrough. Only the example downloads contain file data."""
import csv
import json
from html import escape
from urllib.parse import quote
from pathlib import Path

from admin import TEAM, button, flag, modal, notice, path

STATES = """default loading empty error partial no-results long edge selected read-only forbidden offline
dragging live accepted unread uploading checking
upload-failed preview ready duplicates errors preview-next preview-empty sample
submitting stopped import-failed success clean multiple retrying undone expired filtered
preview-live corrected-preview retry-preview retry-success undo-clean cancelled live-success expired-parks expired-dome
expired-arts expired-library not-imported selected-undone clean-undone retry-undone stopped-undone remaining resumed resumed-undone sample-next live-next""".split()
FILE = "brighton-festival-kids-2025.json"
FAILED = "hove-library-summer.json"
TEMPLATE = "oggio-events-template.json"
EXAMPLE = dict(externalId="my-org-2025-06-21-rockpools", title="Rock pool rummage",
               start="2025-06-21T10:00:00+01:00", end="2025-06-21T11:30:00+01:00",
               venue="Hove Lagoon", area="Hove", organiser="Sussex Wildlife Trust",
               ageMin=4, ageMax=11, price=0, category="Nature", url="https://example.org/events/rockpools",
               image="https://example.org/images/rockpools.jpg")
FIELDS = [
    ("externalId", "String · optional", "Your ID. A match in this source updates the event."),
    ("title", "String", "Up to 120 characters."),
    ("start", "ISO date-time", "Include the offset, e.g. 2025-06-21T10:00:00+01:00."),
    ("end", "ISO date-time", "Include the offset. Must be after start."),
    ("venue", "String", "Name of the venue."),
    ("area", "String · optional", "For example, Hove or Kemptown."),
    ("organiser", "String", "Name of the organiser."),
    ("ageMin", "Number", "0–18."), ("ageMax", "Number", "From ageMin to 99. Use 99 for adults too."),
    ("price", "Number", "Per child in pounds. Use 0 for free."),
    ("category", "String", "Nature, Animals, Arts & crafts, Books, Museums, Music, Theatre, Film, Sport, Swimming or Festivals."),
    ("url", "HTTPS URL", "Booking or listing page."), ("image", "HTTPS URL · optional", "Cover image."),
]
ROWS = [
    ("Rock pool rummage", "21 Jun, 10:00", "Hove Lagoon", "New", "Ready"),
    ("Family print workshop", "14 Jun, 14:00", "Hove Museum", "Update", "Matches ID print-14"),
    ("Clay creatures workshop", "15 Jun, 11:00", "Phoenix Art Space", "Needs detail", "Price isn’t a number."),
    ("Pirate story walk", "15 Jun, 12:00", "Hove Seafront", "New", "Ready"),
    ("Rock pool rummage", "21 Jun, 10:00", "Hove Lagoon", "Possible duplicate", "Same title and start as row 1"),
    ("Mini Olympics", "16 Jun, 13:00", "Withdean Stadium", "New", "Ready"),
    ("Shadow puppet theatre", "17 Jun, 14:00", "The Old Market", "New", "Ready"),
    ("Bug hotel building", "18 Jun, 11:00", "Stanmer Park", "Needs detail", "No organiser. The listing isn’t HTTPS."),
    ("Silent disco for families", "19 Jun, 16:00", "Brighton Dome", "New", "Ready"),
    ("Fossil hunt", "20 Jun, 09:00", "Booth Museum", "New", "Ready"),
    ("Seaside cinema", "21 Jun, 18:00", "Hove Lawns", "New", "Ready"),
    ("Beach clean", "22 Jun, 10:00", "West Pier", "New", "Ready"),
]
ISSUES = [(3, "price", "“free” isn’t a number."), (8, "organiser", "No organiser."),
          (8, "url", "The listing link isn’t HTTPS.")]
NOTED = "brighton-noted.json"
REPORT = "brighton-notes.csv"
FIXED = "brighton-corrected.json"
SMALL = "btn btn--sm"


def downloads():
    folder = Path(__file__).resolve().parents[1] / "assets" / "imports"
    folder.mkdir(exist_ok=True)
    bad = [dict(externalId="clay-15", title=ROWS[2][0], venue=ROWS[2][2], organiser="Phoenix Brighton",
                start="2025-06-15T11:00:00+01:00", end="2025-06-15T12:00:00+01:00", ageMin=5, ageMax=11,
                price="free", category="Arts & crafts", url="https://example.org/events/clay"),
           dict(externalId="bugs-18", title=ROWS[7][0], venue=ROWS[7][2], organiser="",
                start="2025-06-18T11:00:00+01:00", end="2025-06-18T12:30:00+01:00", ageMin=5, ageMax=12,
                price=3, category="Nature", url="http://example.org/events/bugs")]
    for name, records in [(TEMPLATE, [EXAMPLE]), (NOTED, bad)]:
        (folder / name).write_text(json.dumps(records, ensure_ascii=False, indent=2) + "\n", encoding="utf-8", newline="\n")
    with (folder / REPORT).open("w", encoding="utf-8", newline="") as f:
        writer = csv.writer(f, lineterminator="\n")
        writer.writerow(["row", "title", "field", "note"])
        for row, field, reason in ISSUES:
            writer.writerow([row, ROWS[row-1][0], field, reason])


def page(state="default"):
    return path("import", state)


def message(state):
    return notice("import-feedback", state)


def download(name, label):
    # A file: link opens JSON in Chromium even with download. Inline the same bytes for offline use.
    data = (Path(__file__).resolve().parents[1] / "assets" / "imports" / name).read_bytes()
    mime = "text/csv" if name.endswith(".csv") else "application/json"
    return f'<a class="{SMALL}" download="{name}" href="data:{mime};charset=utf-8,{quote(data)}">{label}</a>'


def note(text):
    return f'<p class="mock-note imp-note">{text}</p>'


def table(label, headers, rows, kind=""):
    head = "".join(f'<th scope="col">{name}</th>' for name in headers)
    body = ""
    for cells in rows:
        assert len(cells) == len(headers)
        body += "<tr>" + "".join(f'<td data-label="{name}">{cell}</td>' for name, cell in zip(headers, cells)) + "</tr>\n"
    return f'<table class="imp-table {kind}" aria-label="{label}"><thead><tr>{head}</tr></thead><tbody>{body}</tbody></table>'


def pager(start, end, count, back="", more="", label="uploads"):
    def link(text, target):
        return f'<a class="{SMALL}" href="{target}">{text}</a>' if target else button(text, "", SMALL)

    return f"""<nav class="imp-line imp-pager" aria-label="Page through {label}">
    <span>{start}–{end} of {count}</span>{link("Previous", back)}{link("Next", more)}</nav>"""


def badge(status):
    tone = {"Completed": "adm-success", "Accepted": "adm-success", "New": "adm-success", "Failed": "adm-danger",
            "Cancelled": "adm-muted", "Undone": "adm-muted"}.get(status, "")
    return flag(status, tone)


# Name, size, uploader, day in June 2025, time, result, (added, needing attention), detail.
HISTORY = [
    (FAILED, "6 KB", 1, 14, "07:30", "Failed", (0, 0), "upload-failed"),
    ("lewes-council.json", "86 KB", 1, 13, "16:20", "Completed", (126, 0), "selected"),
    ("stanmer-trust.json", "7 KB", 2, 12, "11:15", "Undone", (14, 0), "undo-clean"),
    ("parks-export.json", "403 KB", 2, 6, "10:04", "Failed", (0, 0), "expired-parks"),
    ("worthing-pier.json", "10 KB", 1, 5, "14:31", "With notes", (18, 3), "expired"),
    ("brighton-dome.json", "20 KB", 0, 4, "09:15", "Completed", (24, 0), "expired-dome"),
    ("hove-arts.json", "8 KB", 1, 3, "10:30", "Completed", (10, 0), "expired-arts"),
    ("library-june.json", "7 KB", 2, 2, "13:45", "Cancelled", (0, 0), "expired-library"),
]
# Added, updated (included in added), needing attention.
RESULTS = {
    "live-success": (FILE, "With notes", (12, 1, 2)),
    "success": (FILE, "With notes", (12, 1, 2)), "undone": (FILE, "Undone", (12, 1, 2)),
    "stopped": (FILE, "Cancelled", (4, 1, 1)), "cancelled": (FILE, "Cancelled", (0, 0, 0)),
    "clean": (FIXED, "Completed", (2, 0, 0)), "retry-success": (FAILED, "Completed", (2, 0, 0)),
    "resumed": (FILE, "With notes", (8, 0, 1)),
    "import-failed": (FILE, "Failed", (0, 0, 0)),
}


UNDO = {"resumed": ("resumed", "resumed-undone"), "success": ("default", "undone"), "live-success": ("live", "undone"),
        "selected": ("confirm", "selected-undone"), "clean": ("clean", "clean-undone"),
        "retry-success": ("retry", "retry-undone"), "stopped": ("stopped", "stopped-undone")}
for original, (_, outcome) in UNDO.items():
    if original != "selected":
        name, _, counts = RESULTS[original]
        RESULTS[outcome] = (name, "Undone", counts)


def history(state):
    query = {"filtered": "Tom", "no-results": "aquarium"}.get(state, "")
    status_filter = "Completed" if state == "filtered" else "All statuses"
    select = "".join(f'<option{" selected" if s == status_filter else ""}>{s}</option>' for s in ("All statuses", "Completed", "With notes", "Failed", "Cancelled", "Undone"))
    header = f"""<form class="imp-line imp-search" role="search" aria-label="Upload history" action="{page('filtered')}#history">
    <h2 id="history">Upload history</h2><select class="select" aria-label="Filter by status">{select}</select>
    <input class="input" aria-label="Search by file or uploader" type="search" placeholder="File or uploader" value="{query}">
    </form>"""
    if state == "empty":
        return '<h2>Upload history</h2><p>No uploads yet. Choose a file above to check your first batch.</p>'
    if state == "partial":
        return header + f'<p role="alert">Couldn’t load history. You can still upload a file.</p>{button("Retry", page(), SMALL)}'
    if state == "no-results":
        return header + f'<p role="status">No uploads match “aquarium”.</p><a href="{page()}#history">Clear filters</a>'
    if state == "not-imported":
        # What a list of uploads shows before any of them is imported (L2-274 criterion 4).
        found = [(FILE, "31 KB", 0, "Today, 8:52 a.m.", "Accepted", "41"), (FAILED, "6 KB", 1, "Today, 7:30 a.m.", "Unfinished", "–"),
                 ("lewes-council.json", "86 KB", 1, "Jun 13, 4:20 p.m.", "Accepted", "126"),
                 ("stanmer-trust.xlsx", "7 KB · No events could be read", 2, "Jun 12, 11:15 a.m.", "Accepted", "–"),
                 ("parks-export.json", "403 KB", None, "Jun 6, 10:04 a.m.", "Cancelled", "–")]
        rows = [[f"<b>{name}</b><small>{detail}</small>", "Former admin" if who is None else TEAM[who][0], at, badge(status), events]
                for name, detail, who, at, status, events in found]
        listed = table("Upload history", ["File", "Uploaded by", "Date", "Status", "Events found"], rows, "imp-history imp-found")
        return header.replace("<option>Completed</option><option>With notes</option><option>Failed</option>", "<option>Accepted</option><option>Unfinished</option>").replace(
            "<option>Undone</option>", "") + '<div class="imp-box">' + listed + pager(1, 5, 5) + "</div>"
    entries = list(HISTORY)
    if state == "selected-undone":
        entries[1] = (*entries[1][:5], "Undone", (126, 0), state)
    if state.startswith("resumed"):
        entries.insert(0, (FILE, "31 KB", 0, 14, "08:49", "Cancelled", (4, 1), "stopped"))
    if state in RESULTS:
        name, status, counts = RESULTS[state]
        entries.insert(0, (name, "6 KB" if name != FILE else "31 KB", 0, 14, "08:52", status, (counts[0], counts[2]), state))
    if state == "edge":
        entries[0] = ("brighton-and-hove-summer-programme-for-children-and-families-2025-final-revision.json",
                      "9.8 MB", 0, 14, "08:15", "Completed", (5000, 0), "expired")
    if query:
        entries = [entry for entry in entries if entry[5] == status_filter and query.lower() in (entry[0] + TEAM[entry[2]][0]).lower()]
        header += f'<a href="{page()}#history">Clear filters</a>'
    start = 6 if state == "long" else 0
    rows = []
    for name, size, who, day, time, status, counts, detail in entries[start:start+6]:
        action = ""
        if state not in ("read-only", "offline", "edge"):
            if status != "Undone" and counts[0] and day >= 7:
                target = UNDO[detail][0]
                action = button("Undo", modal("import-undo", target), SMALL, f' aria-label="Undo {name}"')
            elif detail in ("upload-failed", "import-failed"):
                action = button("Retry", page("retrying" if name == FAILED else "preview"), SMALL, f' aria-label="Retry {name}"')
        extra = " · Connection lost at 72%" if detail == "upload-failed" else ""
        date = f'<time datetime="2025-06-{day:02d}T{time}:00+01:00">{"Today" if day == 14 else str(day)+" Jun"}, {time}</time>'
        link = escape(name) if state in ("edge", "offline", "read-only") else f'<a href="{page(detail)}">{name}</a>'
        file = f'{link}<small>{size}{extra}</small>'
        rows.append([file, TEAM[who][0], date, badge(status), *(f"{n:,}" for n in counts), action])
    if state == "loading":
        rows = [['<span class="skeleton skeleton--text"></span>'] * 7 for _ in rows]
    grid = table("Upload history", ["File", "Uploaded by", "Date", "Status", "Added", "Needing attention", "Actions"], rows, "imp-history")
    return header + '<div class="imp-box">' + grid + pager(start+1, start+len(rows), len(entries),
        page()+"#history" if start else "", page("long")+"#history" if start+6 < len(entries) else "") + '</div>'


ACCEPTED = {
    "accepted": [(FILE, "12 events found")],
    "multiple": [(FILE, "12 events found"), (FAILED, "2 events found")],
    "unread": [("summer-events.xlsx", "It’s kept, but no events could be read from it.")],
}


def picker(label, disabled=False):
    return f"""<label class="btn btn--primary imp-picker">{label}
    <input id="file" class="sr-only" type="file" multiple{" disabled" if disabled else ""}></label>"""


def upload(state, icon):
    over, live, offline = state == "dragging", state == "live", state == "offline"
    error = ""
    choices = ""
    for active, title, text in [(not live, "Arrive as drafts", "Check them in Events before families see them."),
                                (live, "Go live straight away", "For files from trusted organisers.")]:
        disabled = offline or state in ACCEPTED or (state == "read-only" and title.startswith("Go"))
        if state == "read-only" and title.startswith("Go"):
            text = "Only owners can publish live events."
        choices += f"""<label class="imp-box"><input type="radio" name="destination"{" checked" if active else ""}{" disabled" if disabled else ""}>
        <span><b>{title}</b><small>{text}</small></span></label>"""
    checks = [("Every file is accepted", "Any name or size, one file or many"),
              ("Events are counted", 'From an array, or { "events": […] }')]
    checklist = "".join(f'<li>{icon("check-circle", "icon icon--sm")}<span><b>{a}</b><small>{b}</small></span></li>' for a, b in checks)
    intro = "Drop to upload" if over else "Drop event files here"
    if offline:
        error = f'<p class="adm-alert" role="alert">You’re offline. Reconnect to upload or change events. {button("Retry", page(), SMALL)}</p>'
    box = f"""<div class="imp-drop imp-box{" imp-over" if over else ""}">
      <span class="imp-symbol">{icon("cloud-upload", "icon icon--lg")}</span>
      <h2>{intro}</h2><p class="text-muted">JSON works best. Every file is accepted.</p>
      <div class="imp-line">{picker("Choose files", offline)}
      {button("Try with a sample file", "" if offline else page("sample"), "btn btn--link btn--sm")}</div></div>"""
    if state == "loading":
        box = '<div class="imp-drop imp-box" role="status"><span class="sr-only">Loading uploads…</span><span class="skeleton skeleton--title"></span><span class="skeleton skeleton--text"></span></div>'
    if state in ACCEPTED:
        files = ACCEPTED[state]
        heading = "File accepted" if len(files) == 1 else f"{len(files)} files accepted"
        listed = "".join(f"<li><b>{name}</b> {found}</li>" for name, found in files)
        box = f"""<div class="imp-box imp-panel"><h2>{heading}</h2><ul>{listed}</ul>
      <p>Nothing has been imported.</p><div class="imp-line">{button("Review rows", page("preview")) if state != "unread" else ""}
      {button("Choose more files", page(), "btn")}</div></div>"""
    return f"""{error}<div class="imp-grid"><section>{box}
      <fieldset><legend>Imported events</legend>{choices}</fieldset></section>
      <aside class="imp-checks"><h2>What happens</h2><ul>{checklist}</ul>
      <p>Nothing is imported until you’ve seen the preview.</p></aside></div>"""


def progress(state, icon):
    importing = state == "submitting"
    retry = state == "retrying"
    name = FAILED if retry else FILE
    phase = {"checking": "Checking every row…", "submitting": "Importing drafts…", "retrying": "Retrying upload…"}.get(state, "Uploading…")
    value, detail = ("4", "4 of 12 events") if importing else ("50", "3 of 6 KB") if retry else ("46", "14 of 31 KB")
    attrs = f'max="{12 if importing else 100}" value="{value}"'
    if state == "checking":
        attrs, detail = "", "Upload complete · 31 KB"
    cancel = message("warning" if importing else "info")
    percent = "" if state == "checking" else "33%" if importing else f"{value}%"
    after = ("Cancelling keeps the events already imported. You can undo them from the history." if importing
             else "Every event is counted next. Cancelling now imports nothing.")
    return f"""<section class="imp-box imp-panel imp-flight"><div class="imp-file"><span class="imp-tile">{icon("file-json")}</span>
    <div><small>{phase}</small><h2>{name}</h2></div>{button("Cancel", cancel, "btn btn--ghost btn--sm")}</div>
    <progress aria-label="{phase}" {attrs}></progress><p class="imp-figures"><span role="status">{detail}</span><b>{percent}</b></p>
    <small>{after}</small></section>"""


def preview(state):
    sample, live = state in ("sample", "sample-next"), state in ("preview-live", "live-next")
    name = {"corrected-preview": FIXED, "retry-preview": FAILED}.get(state, FILE)
    data = list(enumerate(ROWS, 1))
    if state == "remaining":
        data = [r for r in data if r[0] >= 5]
    elif state == "corrected-preview":
        data = [(i, (*ROWS[j][:3], "New", "Ready")) for i, j in [(1, 2), (2, 7)]]
    elif state == "retry-preview":
        data = [(1, ("Animal tales", "19 Jun, 10:00", "Hove Library", "New", "Ready")),
                (2, ("Lego club", "20 Jun, 11:00", "Hove Library", "New", "Ready"))]
    groups = {"All": data, "Ready": [r for r in data if r[1][3] in ("New", "Update")],
              "Duplicates": [r for r in data if r[1][3] == "Possible duplicate"], "Errors": [r for r in data if r[1][3] == "Needs detail"]}
    total = len(data)
    updates = sum(row[3] == "Update" for _, row in data)
    selected = state.title() if state.title() in groups else "All"
    tabs = ""
    if name == FILE and not live and not sample and state != "remaining":
        for title, subset in groups.items():
            current = ' aria-current="true"' if title == selected else ""
            target = page("preview" if title == "All" else title.lower())
            label = {"Duplicates": "Possible duplicates", "Errors": "With notes"}.get(title, title)
            tabs += f'<a href="{target}" class="{SMALL}"{current}>{label} {len(subset)}</a>'
        q = "aquarium" if state == "preview-empty" else ""
        tabs = f"""<form class="imp-line imp-search" role="search" aria-label="Preview" action="{page("preview-empty")}">
        {tabs}<input class="input" type="search" aria-label="Find a row" placeholder="Title or row" value="{q}"></form>"""
    start = 10 if state.endswith("-next") else 0
    rows = [[idx, escape(title), date, venue, badge(status), notes]
            for idx, (title, date, venue, status, notes) in groups[selected][start:start+10]]
    grid = table("Row validation", ["Row", "Title", "Starts", "Venue", "Status", "Notes"], rows)
    if state == "preview-empty":
        grid = f'<p role="status">No rows match. <a href="{page("preview")}">Clear filters</a></p>'
    elif len(groups[selected]) > 10:
        first, second = ("sample", "sample-next") if sample else ("preview-live", "live-next") if live else ("preview", "preview-next")
        grid += pager(start+1, start+len(rows), len(data), page(first) if start else "",
                      "" if start else page(second), "preview rows")
    destination = "live" if live else "as drafts"
    target = {"remaining": page("resumed"), "live-next": page("live-success"), "corrected-preview": page("clean"), "retry-preview": page("retry-success"),
              "preview-live": page("live-success")}.get(state, page("submitting"))
    action = button(f"Import {total} events {destination}", target)
    if sample:
        action = button("Use my own file", page())
    subtitle = "Sample preview · no changes will be made" if sample else "Preview · nothing imported yet"
    return f"""<section class="imp-box imp-panel"><small>{subtitle}</small><h2>{name}</h2>
    <p><b class="imp-good">{total} events</b> ({updates} to update) · {len(groups["Duplicates"])} possible duplicates ·
    <b>{len(groups["Errors"])} with notes</b></p>{tabs}{grid}
    <div class="imp-line">{button("Choose a different file", page(), "btn btn--ghost") if not sample else ""}{action}</div></section>"""


def result(state, icon):
    details = ""
    if state in RESULTS:
        name, status, counts = RESULTS[state]
        heading = "Import finished" if status in ("Completed", "With notes") else "Import summary"
    elif state == "selected-undone":
        name, status, counts = HISTORY[1][0], "Undone", (126, 0, 0)
        heading = "Earlier import"
    else:
        name, _, _, _, _, status, (added, attention), _ = next(row for row in HISTORY if row[-1] == state)
        counts = (added, 0, attention)
        heading = "Earlier import"
    if state == "upload-failed" or state == "import-failed":
        reason = "Connection lost at 72%." if state == "upload-failed" else "The import stopped before the first write."
        return f"""<section class="imp-box imp-panel imp-flight imp-failed"><div class="imp-file"><span class="imp-tile">{icon("alert-circle")}</span>
          <div><h2>{name}</h2><p role="alert">{reason} Nothing was imported.</p></div></div>
          <div class="imp-line">{button("Retry", page("retrying" if state == "upload-failed" else "preview"))}
          {button("Choose a different file", page(), "btn")}</div></section>"""
    if state.startswith("expired"):
        details = "<p>Row details expired after 7 days. You can still see the original counts.</p>"
    elif status == "Undone":
        details = "<p>This import was undone. The counts below show the original import.</p>"
    elif state == "cancelled":
        details = "<p>Upload cancelled. Nothing was imported.</p>"
    else:
        dest = "live" if state == "live-success" else "saved as drafts"
        details = f'<p>{counts[0]} events {dest}. Review them in <a href="{path("events")}">Events</a>.</p>'
    info = [f"{counts[0]-counts[1]} new · {counts[1]} updated", "Existing events", "Drafts with notes"]
    metrics = "".join(f'<div><dt>{label}</dt><dd>{n}</dd><dd>{sub}</dd></div>'
                      for label, n, sub in zip(("Added", "Updated", "Needing attention"), counts, info))
    actions = button("Upload a file", page(), "btn")
    if state in UNDO:
        actions += button("Undo import", modal("import-undo", UNDO[state][0]), "btn btn--danger-quiet")
    stopped = state in ("stopped", "stopped-undone")
    count = "12 rows · 8 unprocessed" if stopped else f"{counts[0]} rows"
    if state == "stopped":
        actions += button("Retry 8 remaining", page("remaining"))
    body = f"""<section class="imp-box imp-panel"><small>{heading} · {status}</small><h2>{name}</h2>
    {details}<dl class="imp-stats">{metrics}</dl><small>{count}</small><div class="imp-line">{actions}</div></section>"""
    if name != FILE or not counts[2] or status == "Undone":
        return body
    listed = table("Rows with notes", ["Row", "Event", "Field", "Note"],
                   [(row, ROWS[row-1][0], field, reason) for row, field, reason in ISSUES])
    return body + f"""<section class="imp-panel imp-box"><h2>Rows with notes</h2>
      <p>These events are imported as drafts. Complete them in Events, or upload these rows again.</p>
      <div class="imp-line">{download(NOTED, "Rows as JSON")}{download(REPORT, "Notes CSV")}</div>
      {listed}<div class="imp-line">{picker("Upload completed rows")}</div>
      <h3>Possible duplicates</h3><p>Row 5 · Rock pool rummage · same title and start as row 1.</p></section>"""


def register(group, shell, icon, dialog, toast_region, toast):
    downloads()
    template = download(TEMPLATE, icon("download", "icon icon--sm") + "Download template")
    back = f'<a class="adm-back" href="{path("sources")}">{icon("arrow-left")}Sources</a>'
    header = f"""{back}<header><div><h1>Import events</h1>
      <p>Upload event files. Every file is accepted, and nothing is imported until you’ve checked it.</p></div>
      <div class="imp-line">{button(icon("file-json", "icon icon--sm") + "Format", modal("import-format"), "btn btn--ghost btn--sm")}{template}</div></header>"""

    def render(state):
        if state in ("error", "forbidden"):
            action = button("Retry", page()) if state == "error" else button("Switch account", path("sign-in"))
            reason = ("Couldn’t load imports. Check your connection." if state == "error"
                      else "Ask an owner for access or sign in with an invited account.")
            return shell("sources", f'{back}<h1>Import events</h1><p role="alert">{reason}</p>{action}')
        annotation = ""
        if state in ("uploading", "checking", "submitting", "retrying"):
            content = progress(state, icon)
            next_page = {"submitting": "success", "retrying": "retry-preview", "checking": "preview", "uploading": "checking"}[state]
            annotation = f'Progress is paused. <a href="{page(next_page)}">Continue the walkthrough</a>.'
        elif state in ("preview", "preview-live", "live-next", "sample-next", "preview-next", "preview-empty", "ready", "duplicates",
                       "errors", "corrected-preview", "retry-preview", "sample", "remaining"):
            content = preview(state)
        elif state in RESULTS or state == "selected-undone" or any(state == h[-1] for h in HISTORY):
            content = result(state, icon)
            if state == "success":
                annotation = f'<a href="{page("corrected-preview")}">Preview corrected rows</a>. The picker keeps files on this device.'
        else:
            content = upload(state, icon)
            annotation = f'Files stay on this device. <a href="{page("uploading")}">Simulate an upload</a> or <a href="{page("preview")}">review a file</a>.'
        if state == "live":
            annotation = f'<a href="{page("preview-live")}">Review live events</a> before publishing.'
        if state == "default":
            annotation += ' History search shows a fixed example for Tom’s completed uploads.'
        if state in ("offline", "read-only", "loading"):
            annotation = ""
        body = f'<div class="imp">{header}{content}</div>'
        body += note(annotation) if annotation else ""
        body += f'<section class="imp imp-list">{history(state)}</section>'
        return shell("sources", body, editor=state == "read-only")

    pages = {s: render(s) for s in STATES}
    group("import", "Import events", " ".join(f"L2-{n}" for n in range(265, 277)), pages,
          route="/jobs/import", origin="sources")
    fields = "".join(f'<li><code>{field}</code> · {kind}{" · expected" if "optional" not in kind else ""}<p>{escape(help_text)}</p></li>'
                     for field, kind, help_text in FIELDS)
    example = escape(json.dumps([EXAMPLE], indent=2))
    guide = f"""<p>A JSON array, or an object with an <code>events</code> array, is read best. These fields are recognised. A file that differs is still accepted.</p>
      <ul class="imp-fields">{fields}</ul><h3 id="example">Example</h3><pre class="imp-example">{example}</pre>"""
    formats = {}
    for state in ("default", "scroll"):
        body = guide.replace('id="example"', 'id="example" tabindex="-1" autofocus') if state == "scroll" else guide
        formats[state] = dialog("File format", body, template + button("Done", page(), "btn", "" if state == "scroll" else " autofocus"),
                                under=pages["default"], close_href=page())
    group("import-format", "File format", "L2-266 L2-269 L2-276", formats, kind="dialog", origin="import",
          na={"busy": "The field list and example are local.", "invalid": "Read-only reference with no inputs."})

    undo = {}
    for source, (variant, outcome) in UNDO.items():
        name, _, (added, updated, _) = RESULTS[source] if source in RESULTS else (HISTORY[1][0], "", (HISTORY[1][6][0], 0, 0))
        text = f"Remove the {added-updated} new events from {name}"
        text += " and restore the previous version of the event it updated." if updated else "."
        for state in ([variant, "busy", "failed", "conflict"] if variant == "default" else [variant]):
            busy, conflict = state == "busy", state == "conflict"
            error = {"failed": "Couldn’t undo this import. Nothing changed. Try again.",
                     "conflict": "An event changed after this import. Nothing was undone. Review the event in Events."}.get(state, "")
            top = f'<p role="alert" class="adm-alert">{error}</p>' if error else ""
            keep = button("Keep it", "" if busy else page(source), "btn", "" if busy else " autofocus")
            target = message("undone") if outcome == "undone" else page(outcome)
            confirm = button("Undo import", "" if busy or conflict else target, "btn btn--danger",
                             ' aria-busy="true"' if busy else "")
            undo[state] = dialog("Undo this import?", '<p role="status" tabindex="-1" autofocus>Undoing import…</p>' if busy else "",
                                 keep + confirm, desc=text, top=top, under=pages[source], close_href=page(source), busy=busy)
    group("import-undo", "Undo import", "L2-275 L2-276", undo, kind="dialog", origin="import",
          na={"invalid": "Confirmation has no editable fields. Conflicts have their own state."})

    notices = {
        "info": ("cancelled", "info", "Upload cancelled. Nothing was imported.", "", ""),
        "success": ("success", "success", "12 events added as drafts.", "Undo", modal("import-undo")),
        "warning": ("stopped", "warning", "Import stopped. 4 added, 8 unprocessed.", "Review", page("stopped")),
        "danger": ("upload-failed", "danger", "Connection lost. Nothing was imported.", "Retry", page("retrying")),
        "with-action": ("success", "warning", "2 rows have notes.", "Review", page("errors")),
        "undone": ("undone", "success", "Import undone. 11 removed, 1 restored.", "", ""),
        "persistent": ("success", "danger", "Couldn’t download the notes report.", "Retry", page("success")),
    }
    feedback = {}
    for key, (under, tone, text, label, target) in notices.items():
        feedback[key] = pages[under] + toast_region(toast(tone, text, label, target), alert=tone == "danger")
    feedback["stacked"] = pages["success"] + toast_region(toast("info", "12 rows checked."),
        toast("success", "12 events added as drafts.", "Undo", modal("import-undo")),
        toast("warning", "2 rows have notes."))
    for key in feedback:
        feedback[key] += note("Dismiss messages individually. Success pauses on hover or focus. Errors remain until dismissed.")
    group("import-feedback", "Import feedback", "L2-268 L2-271 L2-272 L2-273 L2-275 L2-276",
          feedback, kind="notification", origin="import")
