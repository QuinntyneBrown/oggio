"""Components extracted from the Admin event import mocks: the file picker, the file panel, its counts and tables.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
import re

from mockparts import clean, part, raw

DEF = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')
RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")]
TEXT = ("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5)
MUTED = ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5)
ON_SURFACE = ("Text on surface", "--color-fg-default", "--color-bg-surface", 4.5)
MUTED_SURFACE = ("Muted text on surface", "--color-fg-muted", "--color-bg-surface", 4.5)
GOOD = ("Success text on surface", "--color-success-fg", "--color-bg-surface", 4.5)
BAD = ("Error text on surface", "--color-danger-fg", "--color-bg-surface", 4.5)
RING_PAGE = ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)
PAGE = "pages/admin-import/"


def a11y(role, labelling, contrast, keys=(), focus="Nothing here takes focus; controls placed inside keep their own focus ring.",
         motion="No motion of its own.", touch="Not a target of its own; controls placed inside keep their own target size."):
    return {"role": role, "keys": list(keys), "focus": focus, "labelling": labelling, "contrast": contrast, "motion": motion, "touch": touch}


def adm(markup):
    """Admin rules are scoped to .adm. On a page that class is the app grid, so a specimen switches the grid off."""
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%"><div class="imp">{markup}</div></div>'


def of(state, cls, nth=0):
    """A part of an import state. In-page links have no target on a documentation page, so they become '#'."""
    return part(PAGE + state, cls, nth).replace('href="#file"', 'href="#"')


def element(state, tag):
    """The first <tag> of a state, for elements the mocks give no class."""
    text = (raw(PAGE + state, "imp-grid") if tag == "fieldset" else raw(PAGE + state, "imp-panel"))
    return clean(re.search(rf"<{tag}\b.*?</{tag}>", text, re.S).group(0))


# ----------------------------------------------------------- file upload ----
DROP, DRAGGING = of("default", "imp-drop"), of("dragging", "imp-drop")
ACCEPTED, UNREAD = of("accepted", "imp-panel"), of("unread", "imp-panel")
PICKER = ('<label class="btn btn--primary imp-picker" {s}>Choose files'
          '<input class="sr-only" type="file" multiple></label>')
UNAVAILABLE = ('<label class="btn btn--primary imp-picker">Choose files'
               '<input class="sr-only" type="file" multiple disabled></label>')
UPLOAD_CODE = """<div class="imp-drop imp-box">            <!-- add .imp-over while a file is dragged over -->
  <span class="imp-symbol"><svg class="icon icon--lg" aria-hidden="true">…</svg></span>
  <h2>Drop event files here</h2>
  <p class="text-muted">JSON works best. Every file is accepted.</p>
  <label class="btn btn--primary imp-picker">Choose files
    <input id="file" class="sr-only" type="file" multiple>
  </label>
</div>"""

file_upload = {
    "slug": "file-upload",
    "name": "File upload",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Choose event files, by button or by dropping them on the zone. Every file is accepted.",
    "native": '<code>&lt;input type="file"&gt;</code> inside its <code>&lt;label&gt;</code>',
    "overview": '<p>Use to start an <a href="../patterns/imports.html">event import</a>. The file input is the control; the drop zone is an '
                "enhancement for pointer users and adds nothing a keyboard user needs.</p>",
    "anatomy": {
        "figure": adm(DROP),
        "parts": [("Zone", "A dashed border on the surface."), ("Symbol", "Decorative upload icon."), ("Heading", "Says what to drop."),
                  ("Promise", "Every file is accepted."), ("Choose files", "A label styled as the primary button."),
                  ("Sample", "A link button that loads a sample file.")],
    },
    "variants": [
        {"html": adm(DROP), "caption": "Ready for a file.", "code": UPLOAD_CODE},
        {"title": "Dragging", "html": adm(DRAGGING), "caption": "A file is over the zone: accent border and accent surface."},
        {"title": "Accepted", "html": adm(ACCEPTED), "caption": "Each file is listed with the events found in it."},
        {"title": "Nothing to read", "html": adm(UNREAD), "caption": "The file is kept and accepted. This is not an error."},
        {"title": "Unavailable", "html": adm(UNAVAILABLE), "caption": "A disabled input turns the whole label grey."},
        {"title": "Photos", "html": adm(part("dialogs/admin-upload/default", "adm-drop")),
         "caption": "Event images use one large button in a dialog; several files may be chosen."},
        {"title": "Photo queue", "html": adm(part("dialogs/admin-upload/mixed", "adm-queue")),
         "caption": "Each file has its own progress, result and Retry."},
    ],
    "sizes": {"na": "One size. The zone fills its column and is taller from 576px."},
    "states": {"note": "Forced with <code>data-state</code> on the label. Focus on the hidden input outlines the label.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Choose files", adm(PICKER))]},
    "responsive": ["Below 576px the zone is as tall as its contents.", "From 576px it has a fixed minimum height, so a message does not move the choices below.",
                   "The button and the sample link wrap onto two lines in a narrow column.", "Touch devices keep the button; dragging is never required."],
    "theming": "The zone uses <code>--color-bg-surface</code> with <code>--color-border-default</code>; dragging swaps both for the accent in either theme.",
    "themes": adm(DROP),
    "a11y": a11y("A native file input, named by its label. The drop zone has no role.",
                 "The name is “Choose files”. Nothing is refused, so the input is never marked invalid.",
                 [ON_SURFACE, MUTED_SURFACE, ("Focus ring on surface", "--color-focus-ring", "--color-bg-surface", 3)],
                 keys=BUTTON_KEYS, focus=RING,
                 touch="The button is 48px tall."),
    "content": ["Heading: “Drop event files here”.", "Say that every file is accepted before the choice is made.",
                "A file with nothing to read says so plainly: “It’s kept, but no events could be read from it.”"],
    "dos": [
        (adm(UNREAD), "Say what happened to the file.",
         adm(UNREAD.replace("It’s kept, but no events could be read from it.", "Invalid file.")), "“Invalid file” reads as a refusal."),
        (adm(DROP), "Keep a button inside the zone.",
         adm(re.sub(r'<div class="imp-line">.*?</div>', "", DROP, flags=re.S)), "Drop only: a keyboard user cannot choose a file."),
    ],
    "code": UPLOAD_CODE,
    "tokens": ["--admin-drop", "--color-success-solid", "--color-brand-accent"],
    "classes": [(".adm-drop.adm-picker", "The photo drop button."), (".adm-queue", "Files and their progress."), (".imp-drop", "The zone."), (".imp-over", "A file is over the zone."), (".imp-symbol", "The icon tile."),
                (".imp-picker", "The label that wraps the file input.")],
    "sources": [PAGE + s for s in ("default", "dragging", "accepted", "multiple", "unread")]
               + ["dialogs/admin-upload/default", "dialogs/admin-upload/mixed"],
}

# ------------------------------------------------------- import progress ----
UPLOADING, CHECKING = of("uploading", "imp-panel"), of("checking", "imp-panel")
SUBMITTING, FAILED = of("submitting", "imp-panel"), of("upload-failed", "imp-panel")
NOT_IMPORTED = of("import-failed", "imp-panel")
PREVIEW = of("errors", "imp-panel")
PANEL_CODE = """<section class="imp-box imp-panel">
  <p>brighton-festival-kids-2025.json</p>
  <h2>Uploading…</h2>
  <progress aria-label="Uploading…" max="100" value="46"></progress>
  <div class="imp-line"><span role="status">46% · 14 of 31 KB</span>
    <button type="button" class="btn btn--sm">Cancel</button></div>
</section>"""

import_progress = {
    "slug": "import-progress",
    "name": "Import progress",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The one panel that follows a file from upload to outcome: its name, what is happening and what can be done.",
    "native": "<code>&lt;section&gt;</code> with a <code>&lt;progress&gt;</code> while work runs",
    "overview": "<p>The panel replaces the drop zone once a file is chosen. It keeps the file's name in view through uploading, checking, "
                'preview, importing and the outcome. See <a href="../patterns/imports.html">Importing events</a>.</p>',
    "anatomy": {
        "figure": adm(UPLOADING),
        "parts": [("File", "The file's name."), ("Heading", "What is happening now."), ("Bar", "Determinate when the amount is known."),
                  ("Status", "Percentage and size, announced politely."), ("Action", "Cancel while running; Retry after a failure.")],
    },
    "variants": [
        {"html": adm(UPLOADING), "caption": "Uploading: the bar has a value.", "code": PANEL_CODE},
        {"title": "Checking", "html": adm(CHECKING), "caption": "No value: the bar is indeterminate."},
        {"title": "Importing", "html": adm(SUBMITTING), "caption": "Rows are being written."},
        {"title": "Preview", "html": adm(PREVIEW),
         "caption": 'Totals, filters and the <a href="import-table.html">row table</a>, then the choice to import.'},
        {"title": "Upload failed", "html": adm(FAILED), "caption": "Says where it stopped and that nothing was imported."},
        {"title": "Import failed", "html": adm(NOT_IMPORTED), "caption": "Retry, or choose a different file."},
    ],
    "sizes": {"na": "One size. The panel fills its column."},
    "states": {"na": "The panel is static. Its buttons have the states on the Button page."},
    "responsive": ["The panel is one column at every width; padding grows at 576px and again at 992px.",
                   "Buttons wrap rather than truncate their labels.", "The bar always spans the panel."],
    "theming": "The panel is a bordered box on <code>--color-bg-surface</code>. The bar's fill is <code>--color-brand-accent</code>.",
    "themes": adm(UPLOADING),
    "a11y": a11y("A section headed by what is happening. The bar is a native <code>&lt;progress&gt;</code>.",
                 "The bar is named with the heading. The percentage is <code>role=\"status\"</code>. A failure is <code>role=\"alert\"</code>.",
                 [ON_SURFACE, MUTED_SURFACE, BAD, GOOD], keys=BUTTON_KEYS, focus=RING,
                 motion="The indeterminate bar is the browser's own.", touch="Buttons are at least 44px tall."),
    "content": ["Headings end with an ellipsis while work runs: “Uploading…”, “Checking every row…”.",
                "A failure says what happened to the data: “Connection lost at 72%. Nothing was imported.”",
                "Before importing, say so: “Preview · nothing imported yet”."],
    "dos": [
        (adm(FAILED), "Say whether anything was imported.",
         adm(FAILED.replace("Connection lost at 72%. Nothing was imported.", "Something went wrong.")), "The admin cannot tell whether to run it again."),
        (adm(UPLOADING), "Offer Cancel while work runs.",
         adm(re.sub(r"<button\b.*?</button>", "", UPLOADING, flags=re.S)), "A long upload with no way out."),
    ],
    "code": PANEL_CODE,
    "classes": [(".imp-panel.imp-box", "The panel."), (".imp-line", "A wrapping row of status and buttons."),
                (".imp-good / .imp-danger", "Ready and error totals.")],
    "tokens": ["--color-brand-accent", "--space-4", "--space-5", "--space-6"],
    "sources": [PAGE + s for s in ("uploading", "checking", "preview", "errors", "submitting", "upload-failed", "import-failed",
                                   "retrying", "resumed", "stopped")],
}

# ---------------------------------------------------------- import stats ----
STATS = of("success", "imp-stats")
STOPPED = of("stopped", "imp-stats")
STATS_CODE = """<dl class="imp-stats">
  <div><dt>Added</dt><dd>12</dd><dd>11 new · 1 updated</dd></div>
  <div><dt>Updated</dt><dd>1</dd><dd>Existing events</dd></div>
  <div><dt>Needing attention</dt><dd>2</dd><dd>Drafts with notes</dd></div>
</dl>"""

import_stats = {
    "slug": "import-stats",
    "name": "Import stats",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Added, Updated and Needing attention: the counts of a finished import.",
    "native": "<code>&lt;dl&gt;</code>",
    "overview": "<p>Use at the top of a finished or cancelled import. Added, plus any unprocessed rows named under the tiles, "
                "accounts for every row of the file.</p>",
    "anatomy": {"figure": adm(STATS),
                "parts": [("Label", "Added, Updated or Needing attention."), ("Count", "Large, tabular figures."), ("Note", "What the count is made of.")]},
    "variants": [
        {"html": adm(STATS), "caption": "Finished: Added on the success tint, Needing attention on the danger tint.", "code": STATS_CODE},
        {"title": "Cancelled", "html": adm(STOPPED), "caption": "The same three counts for what ran before Cancel."},
    ],
    "sizes": {"na": "One size. Three equal columns."},
    "states": {"na": "Static figures with no states."},
    "responsive": ["Three columns at every width, down to 320px.", "Padding grows from 576px."],
    "theming": "Each tile pairs a tint with its own foreground, so both themes keep contrast.",
    "themes": adm(STATS),
    "a11y": a11y("A description list: each label is a term and its figures are descriptions.",
                 "Labels are words, so colour is never the only difference.",
                 [("Added on success tint", "--color-success-fg", "--color-success-bg", 4.5),
                  ("Needing attention on danger tint", "--color-danger-fg", "--color-danger-bg", 4.5),
                  ("Updated on subtle", "--color-fg-default", "--color-bg-subtle", 4.5)]),
    "content": ["Always the same three, in the same order, including zeros.", "Notes are short: “11 new · 1 updated”, “Existing events”, “Drafts with notes”."],
    "dos": [
        (adm(STATS), "Show all three counts.",
         adm(re.sub(r"<div><dt>Updated</dt>.*?</div>", "", STATS, flags=re.S)), "A missing count leaves the person guessing what changed."),
        (adm(STATS), "Explain what a count is made of.",
         adm(re.sub(r"<dd>(11 new · 1 updated|Existing events|Drafts with notes)</dd>", "", STATS)), "Bare numbers do not say what they count."),
    ],
    "code": STATS_CODE,
    "classes": [(".imp-stats", "The three tiles. The first takes the success tint and the last the danger tint.")],
    "sources": [PAGE + s for s in ("success", "live-success", "clean", "stopped", "resumed", "undone")],
}

# ---------------------------------------------------------- import table ----
HISTORY = of("default", "imp-list")
ROWS = element("errors", "table")
TABLE_CODE = """<div class="imp-box">
  <table class="imp-table imp-history" aria-label="Upload history">
    <thead><tr><th scope="col">File</th>…</tr></thead>
    <tbody>
      <tr><td data-label="File"><a href="…">lewes-council.json</a><small>86 KB</small></td>
          <td data-label="Status"><span class="adm-flag adm-success">Completed</span></td>…</tr>
    </tbody>
  </table>
</div>"""

import_table = {
    "slug": "import-table",
    "name": "Import table",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Upload history and row-by-row validation: a table on wide screens, stacked cards below 992px.",
    "native": "<code>&lt;table&gt;</code>",
    "overview": "<p>Two tables share one style. Upload history lists every file with its status and counts; the preview lists every row "
                "with its status and reason. Both use a real table because people compare columns. See "
                '<a href="../patterns/tables.html">Data tables and lists</a>.</p>',
    "anatomy": {"figure": adm(HISTORY),
                "parts": [("Heading and filters", "Status select and a search for file or uploader."), ("Column labels", "Repeated per cell when stacked."),
                          ("File", "A link to the upload, with its size and any note."), ("Status", "A flag: green completed, red failed, neutral otherwise."),
                          ("Counts", "Right-aligned tabular figures."), ("Actions", "Undo or Retry, where the upload allows it."), ("Pager", "Range, Previous and Next.")]},
    "variants": [
        {"title": "Upload history", "html": adm(HISTORY), "caption": "Newest first.", "code": TABLE_CODE},
        {"title": "Row validation", "html": adm(f'<div class="imp-box">{ROWS}</div>'), "caption": "Each row with a note says what is missing."},
    ],
    "sizes": {"na": "One density."},
    "states": {"na": "Rows are not clickable. Links, buttons, selects and inputs inside keep their own states."},
    "responsive": ["From 992px: columns, with counts right-aligned.",
                   "Below 992px each row is a card and the header row is hidden from sight; cells carry their label from <code>data-label</code>.",
                   "History cards put the file on the first line, then date and status, then the three counts.",
                   "Empty cells are dropped from a card."],
    "theming": "Hairlines separate rows inside a bordered surface; status flags use the success and danger roles.",
    "themes": adm(f'<div class="imp-box">{ROWS}</div>'),
    "a11y": a11y("A table with a name, column headers with <code>scope=\"col\"</code>. The filters are a <code>search</code> landmark.",
                 "Row actions name their file: “Undo lewes-council.json”. The pager says the range: “1–6 of 8”. "
                 "Below 992px the cells become grids, which some screen readers no longer announce as a table; the visible labels keep each value named.",
                 [ON_SURFACE, MUTED_SURFACE, BAD, ("Completed flag", "--color-success-fg", "--color-success-bg", 4.5)],
                 keys=BUTTON_KEYS, focus=RING, touch="Row buttons are at least 44px tall."),
    "content": ["Statuses: Completed, With notes, Failed, Cancelled, Undone. Rows: New, Update, Possible duplicate, Needs detail.",
                "A note names what is missing: “Price isn’t a number.”", "Dates within the day read “Today, 07:30”."],
    "dos": [
        (adm(f'<div class="imp-box">{ROWS}</div>'), "Say what each noted row is missing.",
         adm('<div class="imp-box">' + re.sub(r'(data-label="Notes">).*?</td>', r"\1Error</td>", ROWS) + "</div>"), "“Error” cannot be acted on."),
        (adm(HISTORY), "Name the file in each row's action.",
         adm(re.sub(r' aria-label="(Undo|Retry) [^"]*"', "", HISTORY)), "Six buttons all called “Undo” cannot be told apart."),
    ],
    "code": TABLE_CODE,
    "classes": [(".imp-table", "Either table."), (".imp-history", "The stacked layout for upload history."),
                (".imp-search", "Heading and filters above a table."), (".imp-pager", "Range and Previous / Next."),
                (".imp-list", "The history section.")],
    "sources": [PAGE + s for s in ("default", "long", "filtered", "no-results", "preview", "errors", "duplicates")],
    "drift": "the pale “With notes” and “Possible duplicate” flags carry no tone class. That is the flag's neutral style, and it is documented as such.",
}

# --------------------------------------------------------- import checks ----
CHOICES = element("default", "fieldset")
CHECKS = of("default", "imp-checks")
CHECKS_CODE = """<fieldset>
  <legend>Imported events</legend>
  <label class="imp-box"><input type="radio" name="destination" checked>
    <span><b>Arrive as drafts</b><small>Check them in Events before families see them.</small></span></label>
  <label class="imp-box"><input type="radio" name="destination">
    <span><b>Go live straight away</b><small>For files from trusted organisers.</small></span></label>
</fieldset>
<aside class="imp-checks"><h2>What happens</h2><ul>…</ul><p>Nothing is imported until you’ve seen the preview.</p></aside>"""

import_checks = {
    "slug": "import-checks",
    "name": "Import checks",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "What the person decides before choosing files, and what happens to them.",
    "native": "<code>&lt;fieldset&gt;</code> of radios and an <code>&lt;aside&gt;</code>",
    "overview": "<p>Both sit beside the file picker. The destination choice says whether events arrive as drafts or go live; the list beside it "
                "says that every file is accepted and how events are counted.</p>",
    "anatomy": {"figure": adm(CHECKS),
                "parts": [("Heading", "“What happens”."), ("Point", "A tick, a short name and one line."), ("Promise", "Nothing is imported before the preview.")]},
    "variants": [
        {"title": "Destination", "html": adm(CHOICES), "caption": "Drafts is preselected. The chosen card has a ring.", "code": CHECKS_CODE},
        {"title": "Checks", "html": adm(CHECKS), "caption": "On a subtle surface, so it reads as help."},
    ],
    "sizes": {"na": "One size."},
    "states": {"na": "The radios are native: checked, focus and disabled are the browser's, tinted with the brand accent."},
    "responsive": ["The two choices stack below 576px and sit side by side above it.",
                   "The checks sit under the picker below 992px and beside it from 992px."],
    "theming": "Choice cards use the surface; the checks use <code>--color-bg-subtle</code> with success-coloured ticks.",
    "themes": adm(CHOICES),
    "a11y": a11y("A fieldset with the legend “Imported events”, then a complementary region.",
                 "Each radio is named by its card's title and hint. Ticks are decorative.",
                 [ON_SURFACE, MUTED_SURFACE, ("Muted text on subtle", "--color-fg-muted", "--color-bg-subtle", 4.5),
                  ("Tick on subtle", "--color-success-fg", "--color-bg-subtle", 3)],
                 keys=[("<kbd>Tab</kbd>", "Moves into the group."), ("Arrow keys", "Change the choice.")],
                 focus="The browser's focus ring on the radio.", touch="The whole card is the target."),
    "content": ["Each choice says its consequence: “Check them in Events before families see them.”",
                "A point is a name and a line: “Every file is accepted” / “Any name or size, one file or many”."],
    "dos": [
        (adm(CHOICES), "Preselect drafts, the safe choice.",
         adm(CHOICES.replace(" checked", "")), "No default makes a risky choice as easy as the safe one."),
        (adm(CHOICES), "Say what each choice means for families.",
         adm(re.sub(r"<small>.*?</small>", "", CHOICES)), "“Go live straight away” with no warning."),
    ],
    "code": CHECKS_CODE,
    "classes": [(".imp fieldset label.imp-box", "A choice card."), (".imp-checks", "The checks list.")],
    "sources": [PAGE + "default", PAGE + "live", "dialogs/admin-import-format/default"],
}

COMPONENTS = [file_upload, import_progress, import_stats, import_table, import_checks]
