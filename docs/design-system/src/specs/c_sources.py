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
ROWS = [bare(part(LIST + "default", "src-card", i)) for i in range(4)]
ATTENTION = bare(part(LIST + "default", "src-attention"))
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
    "lead": "One source Oggio reads: select it, see its health and live events, and run it.",
    "native": "<code>&lt;div&gt;</code> with a checkbox and a button",
    "overview": '<p>Use for each row on the Sources page, and as the plain box around the page\'s summaries. Health is a '
                '<a href="status-flag.html">status flag</a>.</p>',
    "anatomy": {"figure": adm(ROWS[0]), "parts": [("Name", "A checkbox to select for Run selected."), ("Health", "A flag."),
                                                  ("Live", "How many events it has live."), ("Run", "Disabled while running or awaiting approval.")]},
    "variants": [
        {"html": adm(LISTING), "caption": "Failed, awaiting approval, healthy and running.", "code": ROW_CODE},
    ],
    "sizes": {"na": "One size."},
    "states": {"na": "The card is static; its checkbox and button have their own states."},
    "responsive": ["The row wraps: name, flag, count and button move to new lines when narrow.", "Cards span the column at every width."],
    "theming": "Surface with a hairline border.",
    "themes": adm(ROWS[0]),
    "a11y": a11y("Ordinary content with native controls.", "The checkbox is named by the source's name. The Run button reads “Run”, "
                 "so it relies on the order of the row.", [ON_SURFACE, MUTED_SURFACE],
                 keys=BUTTON_KEYS, focus=RING, touch="Buttons are at least 44px tall."),
    "content": ["Health: Healthy, Running, Failed, Awaiting approval."],
    "dos": [
        (adm(ROWS[1]), "Disable Run until the source is approved.", adm(ROWS[1].replace(" disabled", "")),
         "Running an unapproved source would publish without permission."),
    ],
    "code": ROW_CODE,
    "classes": [(".src-card", "A bordered box."), (".src-line", "A wrapping row that spreads its items."), (".src-stack / .src-grid", "Column and 2:1 layouts.")],
    "sources": [LIST + s for s in ("default", "failed", "awaiting-approval", "running")],
}

# ------------------------------------------------------- source attention ----
ATTENTION_CODE = """<section class="src-attention" aria-labelledby="attention">
  <h2 id="attention">Needs attention</h2>
  <ul><li>
    <span class="src-failed"><svg class="icon icon--sm">…</svg></span>
    <div><a href="/jobs/sources/bay">Bay Library</a><p>Publisher unavailable</p><p class="src-count">3 runs in a row</p></div>
    <button type="button" class="src-action">Retry<span class="sr-only"> Bay Library</span></button>
  </li></ul>
</section>"""
CALM = bare(part(LIST + "healthy", "src-attention"))

source_attention = {
    "slug": "source-attention",
    "name": "Source attention",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The sources a person should look at, worst first, each with its one action.",
    "native": "<code>&lt;section&gt;</code> with a list",
    "overview": "<p>Use beside the activity chart on Sources. It lists up to five; a button opens the rest.</p>",
    "anatomy": {"figure": adm(ATTENTION), "parts": [("Icon", "Circle for a failure, triangle for a doubt, shield for an approval."), ("Name", "Opens the source."),
                                                    ("Reason", "What happened, in a few words."), ("Action", "Retry or Review.")]},
    "variants": [
        {"title": "With problems", "html": adm(ATTENTION), "code": ATTENTION_CODE},
        {"title": "Nothing to do", "html": adm(CALM), "caption": "Says what would show up here."},
    ],
    "sizes": {"na": "One size: 20px of padding, 24px from MD."},
    "states": {"na": "The panel is static; its links and buttons have their own states."},
    "responsive": ["Under the chart below LG and beside it from LG, four columns of twelve.", "When the panel is narrower than 14rem inside, the action moves under the words."],
    "theming": "The subtle tint, without a border.",
    "themes": adm(ATTENTION),
    "a11y": a11y("A named region with a list.", "Each action ends with the source’s name for screen readers, so ten Retry buttons differ.",
                 [TEXT, ON_SURFACE], keys=BUTTON_KEYS, focus=RING, touch="Actions are 44px tall."),
    "content": ["Give the reason: “Publisher unavailable”, not “Error”."],
    "dos": [
        (adm(ATTENTION), "Give each problem its reason.", adm(ATTENTION.replace("Publisher unavailable", "")), "A name with no reason cannot be judged."),
    ],
    "code": ATTENTION_CODE,
    "classes": [(".src-attention", "The panel."), (".src-action / .src-action--review", "The action of a row."), (".src-count", "Failures in a row.")],
    "sources": [LIST + s for s in ("default", "healthy", "failed")],
}

# --------------------------------------------------------- activity chart ----
TREND = bare(part(LIST + "default", "src-trend"))
BARS = part(LIST + "default", "src-bars")
KEYS = part(LIST + "default", "src-legend")
BARS_CODE = """<section class="src-trend" aria-label="Reading over time">
  <header>… title, total, change and controls …</header>
  <div class="src-bars" role="img" aria-label="1,903 events read over the last 14 days">
    <span class="src-bar"><span style="height:58%"><i class="src-kind-0" style="flex-grow:51"></i> …</span><b class="src-tip">Jun 1: 115</b></span> …
  </div>
  <p class="src-ends"><span>Jun 1</span><span>Today</span></p>
  <ul class="src-legend"><li><i class="src-kind-0"></i>Web page</li> …</ul>
  <details><summary>Every day’s numbers</summary> … table … </details>
</section>"""

activity_chart = {
    "slug": "activity-chart",
    "name": "Activity chart",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One bar a day for what Oggio read, split by the kind of source.",
    "native": '<code>&lt;section&gt;</code> with a <code>role="img"</code> and a table',
    "overview": "<p>Use on Sources for the last 7 or 14 days. The total is in words above it, and a table under it holds every number.</p>",
    "anatomy": {"figure": adm(TREND), "parts": [("Total", "What the bars add up to, and the change."), ("Controls", "Measure, days and By type."), ("Bars", "One per day, height relative to the busiest. Today is paler, because it is not over."),
                                                ("Legend", "A colour for each kind, always in the same order."), ("Table", "The same numbers, behind a disclosure.")]},
    "variants": [{"html": adm(TREND), "caption": "Two weeks of reads, by kind.", "code": BARS_CODE}],
    "sizes": {"na": "The bars are 11rem tall, and up to 26rem beside a taller panel."},
    "states": {"na": "Hovering a bar shows its day and total. The controls have their own states."},
    "responsive": ["The bars share the width equally: 4px apart, 6px from SM.", "The controls wrap under the total when narrow."],
    "theming": "Ink, violet, light blue and pink in light. Ink becomes pale grey and violet becomes lighter in dark, so all four stay apart.",
    "themes": adm(TREND),
    "a11y": a11y("An image with a name, and a table.", "Light blue and pink are under 3:1 on white. The legend, the gaps between segments and the table carry what the colours cannot.",
                 [TEXT], keys=BUTTON_KEYS, focus=RING, touch="Controls are 44px tall."),
    "content": ["The name gives the total and the days, not “bar chart”."],
    "dos": [
        (adm(BARS + KEYS), "Name every colour in a legend.", adm(BARS), "Colours without names say nothing."),
    ],
    "code": BARS_CODE,
    "classes": [(".src-trend", "The panel."), (".src-bar", "A day. Its child sets the height."), (".src-kind-0 to .src-kind-3", "Web page, iCal feed, open data and RSS feed."), (".src-numbers", "The table, which scrolls inside itself.")],
    "sources": [LIST + "default"],
    "drift": "none. The bars carry their heights and shares as inline styles, which are data.",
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
    "lead": "Add a source in four steps: address, preview, mappings, approval.",
    "native": "<code>&lt;form&gt;</code>",
    "overview": "<p>Full screen, without the Admin navigation, because nothing is saved until the owner approves. Cancel is always in the footer.</p>",
    "anatomy": {"figure": adm(f'<div class="src-wizard" style="min-height: 0">{STEPS}</div>'),
                "parts": [("Title", "“Add a source”."), ("Promise", "Nothing is published until approval."), ("Steps", "Four; the current one is filled.")]},
    "variants": [
        {"title": "Source address", "html": screen("default"), "code": WIZARD_CODE},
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
    "content": ["Number the steps: “1 · Source address”.", "The last button says what happens: “Approve and run”."],
    "dos": [
        (screen("approve"), "Require the permission statement.", screen("approve").replace("<input required", "<input"),
         "Approval without consent publishes someone else's listings."),
        (screen("approve"), "Name the result on the button.", screen("approve").replace("Approve and run", "OK"), "“OK” hides that events will be published."),
    ],
    "code": WIZARD_CODE,
    "classes": [(".src-wizard", "The full-screen flow.")],
    "sources": [ADD + s for s in ("default", "preview", "mapping", "approve", "error")],
}

COMPONENTS = [source_card, source_attention, activity_chart, source_wizard]
