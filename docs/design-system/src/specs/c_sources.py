"""Components extracted from the Sources and Add a source mocks. Specimens are lifted from the built mocks."""
import re
import sys
from pathlib import Path

from mockparts import clean, part, raw

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, MUTED_SURFACE, ON_SURFACE, RING, TEXT, a11y  # noqa: E402

LIST, ADD = "pages/admin-sources/", "pages/admin-add-source/"


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def bare(markup):
    """A mock's text input with no id or name keeps its aria-label; links to sibling states go nowhere here."""
    return re.sub(r'href="(?!https?:|#)[^"/]*\.html"', 'href="#"', markup)


# ------------------------------------------------------------ source card ----
CARDS = [bare(part(LIST + "default", "src-card", i)) for i in range(6)]
ATTENTION = CARDS[1]
ROWS = CARDS[2:6]
LISTING = f'<div class="src-stack">{"".join(ROWS)}</div>'
ROW_CODE = """<div class="src-line src-card">
  <label><input type="checkbox"> Bay Library</label>
  <span class="adm-flag">Failed</span>
  <span>0 live</span>
  <button type="button" class="btn">Run</button>
</div>"""

source_card = {
    "slug": "source-card",
    "name": "Source card",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One calendar Oggio reads: select it, see its health and live events, and run it.",
    "native": "<code>&lt;div&gt;</code> with a checkbox and a button",
    "overview": '<p>Use for each row on the Sources page, and as the plain box around the page\'s summaries. Health is a '
                '<a href="status-flag.html">status flag</a>.</p>',
    "anatomy": {"figure": adm(ROWS[0]), "parts": [("Name", "A checkbox to select for Run selected."), ("Health", "A flag."),
                                                  ("Live", "How many events it has live."), ("Run", "Disabled while running or awaiting approval.")]},
    "variants": [
        {"html": adm(LISTING), "caption": "Failed, awaiting approval, healthy and running.", "code": ROW_CODE},
        {"title": "Needs attention", "html": adm(ATTENTION), "caption": "On the accent tint: each problem with its one action."},
    ],
    "sizes": {"na": "One size."},
    "states": {"na": "The card is static; its checkbox and button have their own states."},
    "responsive": ["The row wraps: name, flag, count and button move to new lines when narrow.", "Cards span the column at every width."],
    "theming": "Surface with a hairline border; the attention box uses <code>--color-accent-subtle</code>.",
    "themes": adm(ROWS[0]),
    "a11y": a11y("Ordinary content with native controls.", "The checkbox is named by the source's name. The Run button reads “Run”, "
                 "so it relies on the order of the row.", [ON_SURFACE, MUTED_SURFACE, ("Text on accent tint", "--color-fg-default", "--color-accent-subtle", 4.5)],
                 keys=BUTTON_KEYS, focus=RING, touch="Buttons are at least 44px tall."),
    "content": ["Health: Healthy, Running, Failed, Awaiting approval.", "Say why something needs attention: “Bay Library · Timed out”."],
    "dos": [
        (adm(ROWS[1]), "Disable Run until the source is approved.", adm(ROWS[1].replace(" disabled", "")),
         "Running an unapproved source would publish without permission."),
        (adm(ATTENTION), "Give each problem its reason.", adm(ATTENTION.replace("Bay Library · Timed out", "Bay Library")),
         "A name with no reason cannot be judged."),
    ],
    "code": ROW_CODE,
    "classes": [(".src-card", "A bordered box."), (".src-line", "A wrapping row that spreads its items."), (".src-stack / .src-grid", "Column and 2:1 layouts.")],
    "sources": [LIST + s for s in ("default", "failed", "awaiting-approval", "running")],
}

# --------------------------------------------------------- activity chart ----
BARS = part(LIST + "default", "src-bars")
BARS_CODE = """<div class="src-bars" role="img" aria-label="Events read peaked on Thursday">
  <span style="height:62%"></span> … seven bars
</div>"""

activity_chart = {
    "slug": "activity-chart",
    "name": "Activity chart",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Seven bars: the events read on each of the last seven days.",
    "native": '<code>&lt;div role="img"&gt;</code>',
    "overview": "<p>A small shape of the week, beside the total in words. It is not for reading values: there is no axis.</p>",
    "anatomy": {"figure": adm(BARS), "parts": [("Bars", "One per day, height relative to the busiest."), ("Bands", "Three decorative colour bands.")]},
    "variants": [{"html": adm(BARS), "caption": "A week of reads.", "code": BARS_CODE}],
    "sizes": {"na": "10rem tall, as wide as its card."},
    "states": {"na": "Not interactive."},
    "responsive": ["The bars share the width equally at every size."],
    "theming": "The bands are border, sun and accent tokens.",
    "themes": adm(BARS),
    "a11y": a11y("One image.", "Its name states the finding, “Events read peaked on Thursday”. The total is in the heading above.",
                 [("Accent band on surface", "--color-accent", "--color-bg-surface", 3), TEXT]),
    "content": ["The name says what the shape shows, not “bar chart”."],
    "dos": [
        (adm(BARS), "State the finding in the name.", adm(BARS.replace("Events read peaked on Thursday", "Chart")), "“Chart” tells a screen reader user nothing."),
        (adm("<h3>1,903 events read</h3>" + BARS), "Keep the total in text.", adm(BARS), "Bars alone give no number at all."),
    ],
    "code": BARS_CODE,
    "classes": [(".src-bars", "The chart. Each child span sets its height.")],
    "sources": [LIST + "default"],
    "drift": "none. The bars carry their heights as inline styles, which are data.",
}

# ---------------------------------------------------------- source wizard ----


def wizard(state, tag):
    return bare(clean(re.search(rf"<{tag}\b.*?</{tag}>", raw(ADD + state, "src-wizard"), re.S).group(0)))


def screen(state):
    inner = re.search(r'<main[^>]*class="[^"]*src-wizard[^"]*"[^>]*>(.*)</main>', raw(ADD + state, "src-wizard"), re.S)
    body = inner.group(1) if inner else raw(ADD + state, "src-wizard")
    return adm(f'<div class="src-wizard" style="min-height: 0">{bare(clean(body))}</div>')


STEPS = wizard("default", "header")
WIZARD_CODE = """<main class="src-wizard">
  <header class="src-card"><h1>Add a source</h1>… the four steps …</header>
  <form>
    <section>… one step …</section>
    <footer class="src-line src-card"><a href="/sources">Cancel</a><button class="btn btn--primary">Preview events</button></footer>
  </form>
</main>"""

source_wizard = {
    "slug": "source-wizard",
    "name": "Source wizard",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Add a calendar in four steps: address, preview, mappings, approval.",
    "native": "<code>&lt;form&gt;</code>",
    "overview": "<p>Full screen, without the Admin navigation, because nothing is saved until the owner approves. Cancel is always in the footer.</p>",
    "anatomy": {"figure": adm(f'<div class="src-wizard" style="min-height: 0">{STEPS}</div>'),
                "parts": [("Title", "“Add a source”."), ("Promise", "Nothing is published until approval."), ("Steps", "Four; the current one is filled.")]},
    "variants": [
        {"title": "Calendar address", "html": screen("default"), "code": WIZARD_CODE},
        {"title": "Review mappings", "html": screen("mapping")},
        {"title": "Approve", "html": screen("approve"), "caption": "Approval needs the permission checkbox."},
    ],
    "sizes": {"na": "One size: a 46rem column."},
    "states": {"na": "Fields and buttons have their own states."},
    "responsive": ["One column at every width; the steps and rows wrap.", "The footer stays after the step's content."],
    "theming": "Header and footer are cards; the step sits on the page.",
    "themes": adm(f'<div class="src-wizard" style="min-height: 0">{STEPS}</div>'),
    "a11y": a11y("A form with one step at a time.", "Fields have labels or <code>aria-label</code>. The current step is shown only by its fill, "
                 "so it needs <code>aria-current=\"step\"</code> when built.", [TEXT, ON_SURFACE, ("Current step", "--color-fg-on-accent", "--color-accent", 4.5)],
                 keys=BUTTON_KEYS, focus=RING),
    "content": ["Number the steps: “1 · Calendar address”.", "The last button says what happens: “Approve and run”."],
    "dos": [
        (screen("approve"), "Require the permission statement.", screen("approve").replace("<input required", "<input"),
         "Approval without consent publishes someone else's listings."),
        (screen("approve"), "Name the result on the button.", screen("approve").replace("Approve and run", "OK"), "“OK” hides that events will be published."),
    ],
    "code": WIZARD_CODE,
    "classes": [(".src-wizard", "The full-screen flow.")],
    "sources": [ADD + s for s in ("default", "preview", "mapping", "approve", "error")],
}

COMPONENTS = [source_card, activity_chart, source_wizard]
