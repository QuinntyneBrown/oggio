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


def changed(markup, old, new, count=1):
    """Change a specimen for a do/don't, and fail loudly if the mock no longer holds what is being changed."""
    if markup.count(old) < count:
        raise SystemExit(f"c_sources: {old!r} is not in the specimen {count} time(s)")
    return markup.replace(old, new)


# ------------------------------------------------------------ source list ----
ROWS = [bare(part(LIST + "default", "src-row", i)) for i in range(5)]
ATTENTION = bare(part(LIST + "default", "src-attention"))
HEADS = part(LIST + "default", "src-heads")
TABLE = f'<div class="src-table">{HEADS}{"".join(ROWS)}</div>'
ONE = lambda row: adm(f'<div class="src-table">{row}</div>')  # noqa: E731
ROW_CODE = """<div class="src-table">
  <article class="src-row src-row--reasoned">
    <label class="src-pick"><input type="checkbox" aria-label="Select Bay Library"></label>
    <div class="src-name"><span class="src-symbol">…</span><div><a href="/jobs/sources/bay">Bay Library</a><p>baylibrary.example</p></div></div>
    <span class="src-status src-status--bad">Failed</span>
    <div class="src-facts">… schedule, last run, live events, health and reason …</div>
    <button type="button" class="src-go">Retry<span class="sr-only"> Bay Library</span></button>
  </article>
</div>"""

source_list = {
    "slug": "source-list",
    "name": "Source list",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Every source Oggio reads, with its schedule, last run, status, live events and health.",
    "native": "<code>&lt;article&gt;</code> rows on a shared grid",
    "overview": "<p>Use for the list on Sources. The same markup is a table in a wide container and a card in a narrow one.</p>",
    "anatomy": {"figure": ONE(ROWS[3]), "parts": [("Checkbox", "Selects the source for the bar at the foot."), ("Name", "The kind as an icon, a link and the host."), ("Status", "A dot and a word, with the reason."),
                                                  ("Facts", "Schedule, last run, live events and health."), ("Action", "Run, Retry or Open.")]},
    "variants": [
        {"title": "List", "html": adm(TABLE), "caption": "Films first, then healthy, failed and waiting sources.", "code": ROW_CODE},
        {"title": "Selected", "html": ONE(bare(part(LIST + "selected", "src-row", 1))), "caption": "A 2px violet ring."},
    ],
    "sizes": {"na": "One size."},
    "states": {"na": "A row is static. Its checkbox, link and button have their own states."},
    "responsive": ["Columns from 888px of container: 24, the rest, 120, 120, 130, 100, 60 and 84px.", "Below that, a card with one wrapping line of facts and no sparkline.", "Below 480px the status moves under the name and the action to the first line."],
    "theming": "Surface with a hairline ring. The line is the brand violet, lighter in dark.",
    "themes": adm(TABLE),
    "a11y": a11y("Each row is an article with native controls.", "The checkbox and the action name their source. The sparkline is decoration: the count is beside it.", [TEXT, ON_SURFACE, MUTED_SURFACE],
                 keys=BUTTON_KEYS, focus=RING, touch="The checkbox’s label and the action are 44px tall."),
    "content": ["Status: Healthy, Failed, Degraded, Stale, Empty, Never run, Paused or Awaiting approval.", "A value never measured is a dash, not zero."],
    "dos": [
        (ONE(ROWS[3]), "Give a failure its reason.", ONE(ROWS[3].replace("Publisher unavailable", "")), "“Failed” alone leaves nothing to act on."),
        (ONE(ROWS[4]), "Show a dash for a value never measured.", ONE(changed(ROWS[4], "—", "0", 2)),
         "Zero live events reads as a source that ran and found nothing. This one has not run."),
    ],
    "code": ROW_CODE,
    "classes": [(".src-table", "The container that the rows measure."), (".src-row / --chosen / --reasoned", "A source, selected, or with a reason."), (".src-status--good / --bad / --quiet", "The tone of the status. Without one it is violet."), (".src-go", "The action.")],
    "sources": [LIST + s for s in ("default", "failed", "awaiting-approval", "selected")],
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
        (adm(CALM), "Say so when nothing needs attention.",
         adm(changed(CALM, "Nothing right now. Failed runs and new sources show up here.", "")),
         "A heading over nothing looks like a list that failed to load."),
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
        (adm(TREND), "Keep the table of every day’s numbers under the bars.", adm(re.sub(r"<details\b.*?</details>", "", TREND, flags=re.S)),
         "Bars alone give a screen reader one total and nobody an exact day."),
    ],
    "code": BARS_CODE,
    "classes": [(".src-trend", "The panel."), (".src-bar", "A day. Its child sets the height."), (".src-kind-0 to .src-kind-3", "Web page, iCal feed, open data and RSS feed."), (".src-numbers", "The table, which scrolls inside itself.")],
    "sources": [LIST + "default"],
    "drift": "none. The bars carry their heights and shares as inline styles, which are data.",
}

# ---------------------------------------------------------- source wizard ----


def screen(state):
    return adm(bare(clean(raw(ADD + state, "src-wizard"))).replace('class="src-wizard"', 'class="src-wizard" style="min-height: 0"', 1))


def cut(state, tag):
    part = re.search(rf"<{tag}\b.*?</{tag}>", raw(ADD + state, "src-wizard"), re.S).group(0)
    return adm(f'<div class="src-wizard" style="min-height: 0">{bare(clean(part))}</div>')


STEPS = cut("preview", "header")
QUESTION = adm(f'<div class="src-wizard" style="min-height: 0; padding: var(--space-5)">{bare(clean(raw(ADD + "preview", "src-question")))}</div>')
assert "Do these look right?" in QUESTION, "c_sources: the preview step no longer asks its question"
WIZARD_CODE = """<div class="src-wizard">
  <header>
    <div class="src-top"><a class="src-close" href="/jobs" aria-label="Close">…</a><div><h1>Add a source</h1><p>…</p></div></div>
    <ol aria-label="Steps"><li><button type="button" aria-current="step"><span class="src-mark">1</span>Source address</button></li>…</ol>
  </header>
  <main id="main"><div class="src-question"><h2>Where are the events?</h2><p>…</p></div>… one step …</main>
  <footer><a class="btn btn--ghost" href="/jobs">Cancel</a><p></p><div class="src-next"><button class="btn btn--primary">Preview events</button></div></footer>
</div>"""

source_wizard = {
    "slug": "source-wizard",
    "name": "Source wizard",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Add a source in four steps: address, preview, settings, approval.",
    "native": "<code>&lt;ol&gt;</code> of <code>&lt;button&gt;</code>, <code>&lt;main&gt;</code>",
    "overview": "<p>Full screen, without the Admin navigation, because nothing is published until the owner approves. The header and the footer stay in view while a step scrolls.</p>",
    "anatomy": {"figure": STEPS,
                "parts": [("Close", "Back to Sources."), ("Title and promise", "“Add a source”, or the source’s name. The promise needs 576px."), ("Save draft", "Once there is an address."),
                          ("Steps", "Four. A finished one has a green check and leads back; a later one waits until it can be opened."), ("Footer", "Back or Cancel, what is still needed, and the next step.")]},
    "variants": [
        {"title": "Source address", "html": screen("default"), "code": WIZARD_CODE},
        {"title": "Preview events", "html": screen("preview"), "caption": "What the feed leaves out is flagged on the event."},
        {"title": "Review settings", "html": screen("mapping"), "caption": "A setting that is still needed has a violet edge."},
        {"title": "Approve", "html": screen("approve"), "caption": "Both buttons need the permission checkbox."},
        {"title": "Wrong address", "html": screen("error"), "caption": "The reason, and the feeds that the page links to."},
        {"title": "Editing", "html": screen("editing"), "caption": "Starts on the settings, with the history under them."},
    ],
    "sizes": {"na": "One size: the window, with content up to 80rem and the address up to 42rem."},
    "states": {"na": "Its own states are whole steps, shown under Variants. Buttons and fields have theirs."},
    "responsive": ["The steps scroll sideways when they don’t fit, and the current one stays in view.", "Events take one column, two from MD and three from XL.",
                   "A setting is a card, then a row of five columns from LG.", "A window under 32rem tall lets the header and footer scroll away."],
    "theming": "Header, footer and cards use the surface colour on the canvas. The current step is ink in light and cream in dark.",
    "themes": STEPS,
    "a11y": a11y("A list of buttons named “Steps”, then one step.", "The current step has <code>aria-current=\"step\"</code>. Its heading takes focus when the step changes. A finished step says “Done”.",
                 [TEXT, ON_SURFACE, ("Current step", "--color-fg-inverse", "--color-bg-inverse", 4.5)], keys=BUTTON_KEYS, focus=RING, touch="Steps and fields are 44px tall."),
    "content": ["Each step asks a question: “Do these look right?”", "The last button says what happens: “Approve and run now”."],
    "dos": [
        (cut("approve", "footer"), "Name the result on the button.", cut("approve", "footer").replace("Approve and run now", "OK"), "“OK” hides that events will be published."),
        (QUESTION, "Ask the question the step answers.", QUESTION.replace("Do these look right?", "Step 2 of 4"),
         "A step number says where the admin is, not what to decide. The list of steps already shows the place."),
    ],
    "code": WIZARD_CODE,
    "classes": [(".src-wizard", "The full-screen flow."), (".src-top", "Close, title and Save draft."), (".src-mark, .src-mark--done", "A step’s number or check."), (".src-question", "The step’s heading and intro."),
                (".src-events", "The event cards."), (".src-gap", "Something the feed leaves out."), (".src-settings, .src-needed", "The settings, and one still to fill."), (".src-permit", "The permission statement.")],
    "sources": [ADD + s for s in ("default", "preview", "mapping", "approve", "error", "empty", "duplicate", "editing")],
}

# -------------------------------------------------------------- film feed ----
FEED = "pages/admin-film-feed/"


def feed(state, cls="feed-layout"):
    return adm(bare(clean(raw(FEED + state, cls))))


FEED_CODE = """<div class="feed-layout">
  <div class="feed-settings">
    <section><h2>Connection</h2>…</section>
    <section><h2>What to bring in</h2>
      <div class="feed-toggle"><div><p id="feeding">Bring in new films</p><p class="feed-hint">…</p></div><label class="switch">…</label></div>
      <fieldset class="feed-rating"><legend>Highest certificate</legend><div><label><input type="radio" name="ceiling">G</label>…</div></fieldset>
    </section>
    <section><fieldset class="feed-days"><legend><h2>Which days it’s a pick</h2></legend><label><input type="radio" name="window"><span>Release day only<small>…</small></span></label>…</fieldset></section>
  </div>
  <aside class="feed-films" aria-labelledby="coming"><div><h2 id="coming">Next 30 days</h2><p class="feed-hint">3 of 3 films</p></div><ul>…</ul></aside>
</div>"""

film_feed = {
    "slug": "film-feed",
    "name": "Film feed",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Connect TMDB, choose which films become picks, and see them before saving.",
    "native": "<code>&lt;section&gt;</code>, <code>&lt;fieldset&gt;</code> and <code>&lt;aside&gt;</code>",
    "overview": "<p>Settings on the left, what they would give families on the right. Nothing changes for families until Save changes.</p>",
    "anatomy": {"figure": feed("default"),
                "parts": [("Connection", "The end of the token, and a failure with how long the films stay."), ("What to bring in", "A switch that pauses the feed, and the highest certificate."), ("Days", "Three choices, each with its effect."),
                          ("Where to watch", "The link to a showtime search."), ("Next 30 days", "The films under the chosen certificate, with their count.")]},
    "variants": [
        {"title": "Connected", "html": feed("default"), "code": FEED_CODE},
        {"title": "Not connected", "html": feed("no-key"), "caption": "The settings wait for a token."},
        {"title": "Last refresh failed", "html": feed("failed"), "caption": "The reason to act, and how long there is."},
        {"title": "Paused", "html": feed("paused")},
    ],
    "sizes": {"na": "One size: seven columns of settings beside five of films."},
    "states": {"na": "Buttons, switches and radios have their own states. Editors get them disabled."},
    "responsive": ["One column, with the films after the settings.", "Two columns from LG, and the films stay in view while the settings scroll."],
    "theming": "Sections stand on the canvas with hairlines between them. The chosen days and certificate use the surface colour.",
    "themes": feed("default"),
    "a11y": a11y("Sections with headings, and native radios and switches.", "Each switch is named by its line and described by its hint. The count is a live region.", [TEXT, ON_SURFACE], keys=BUTTON_KEYS, focus=RING,
                 touch="Switches, certificates and days are at least 44px tall."),
    "content": ["Say what a choice does: “It can crowd out local events.”", "Say “theatres”, not “cinemas”, to Canadian staff."],
    "dos": [
        (feed("default", "feed-films"), "Show the films a choice would give.", feed("empty", "feed-films"), "An empty list without a reason or a way on."),
        (feed("default", "feed-days"), "Say what a choice does.",
         changed(feed("default", "feed-days"), "Good for quiet weeks. It can crowd out local events.", "Three weeks."),
         "The label repeated tells staff nothing about what families will see."),
    ],
    "code": FEED_CODE,
    "classes": [(".feed-layout", "The two columns."), (".feed-settings", "The sections."), (".feed-toggle", "A line, its hint and its switch."), (".feed-rating", "Certificates on one track."), (".feed-days", "Choices as cards."), (".feed-films", "The preview.")],
    "sources": [FEED + s for s in ("default", "no-key", "failed", "paused", "empty")],
}

# ------------------------------------------------------------- run report ----
RUN = "pages/admin-run/"


def report(state, cls="run-parts"):
    return adm(bare(clean(raw(RUN + state, cls))))


RUN_CODE = """<section class="run-outcome" aria-label="How it went">
  <p class="src-headline" role="status"><span class="src-dot src-dot--bad"></span>2 of 6 sources failed</p>
  <p class="run-about">2 read · 1 partly read · 1 skipped · It took 3 min 27 s</p>
  <dl class="run-figures"><div><dt>New events</dt><dd>6</dd></div>…</dl>
</section>
<section class="run-list" aria-labelledby="results">
  <h2 id="results">Sources in this run</h2>
  <div class="src-tabs" role="group" aria-label="Result"><button type="button" aria-pressed="true">All <span>6</span></button>…</div>
  <div class="run-heads" aria-hidden="true"><span>Source</span>…</div>
  <ul><li><span class="run-mark" data-result="bad">…</span><div class="run-name"><a href="/jobs/sources/…">Bay Library</a><p>baylibrary.example</p></div>
    <p class="run-result"><b data-result="bad">Failed</b> <span>Publisher unavailable</span></p><div class="run-counts">…</div></li></ul>
</section>"""

run_report = {
    "slug": "run-report",
    "name": "Run report",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One run of the sources in full: whether it worked, what it changed and how each source did.",
    "native": "<code>&lt;section&gt;</code>, <code>&lt;dl&gt;</code>, <code>&lt;ul&gt;</code> and <code>&lt;details&gt;</code>",
    "overview": "<p>The first card answers “did it work?”. The sources follow, those that need a person first. Times, IDs and the numbers few need are last.</p>",
    "anatomy": {"figure": report("default"),
                "parts": [("Outcome", "A dot, the answer in a few words, then the results and how long the run took."), ("Figures", "What changed for families. A dash is a value never measured."),
                          ("Progress", "A bar while the run is under way."), ("Sources", "Filters with counts, then each source with its result, reason, counts and length."),
                          ("Times and details", "When it ran and what ran it, with every other number in a table.")]},
    "variants": [
        {"title": "Some sources failed", "html": report("default"), "code": RUN_CODE},
        {"title": "Under way", "html": report("running", "run-outcome"), "caption": "The page follows the run until it ends."},
        {"title": "Everything read", "html": report("completed", "run-outcome")},
        {"title": "Stopped early", "html": report("stopped", "run-outcome"), "caption": "The reason, and what is kept."},
        {"title": "Never started", "html": report("not-started", "run-outcome")},
        {"title": "A run of the score", "html": report("scoring", "run-outcome"), "caption": "Its scores in place of events, and no sources."},
    ],
    "sizes": {"na": "One size. The list chooses cards or columns by its own width."},
    "states": {"na": "Filters, buttons and links have their own states."},
    "responsive": ["Figures in two columns, three from SM and five from LG.", "Sources are cards, and columns once the list is 832px wide.", "The table of numbers scrolls inside its box."],
    "theming": "The outcome and each source stand on the surface colour with a hairline. The details are on the subtle one.",
    "themes": report("default", "run-outcome"),
    "a11y": a11y("Sections with headings, a description list for the figures and a list for the sources.", "The headline is a live region and the bar has its values. An icon, a word and a colour give each result.", [TEXT, ON_SURFACE],
                 keys=BUTTON_KEYS, focus=RING, touch="Filters and buttons are at least 44px tall."),
    "content": ["Lead with what failed: “2 of 6 sources failed”.", "Say who asked as “you” or “an owner”."],
    "dos": [
        (report("stopped", "run-outcome"), "Say why, and what was kept.", report("loading", "adm-placeholder"), "Blank rows after the run has ended."),
        (report("default", "run-outcome"), "Lead with what failed.", changed(report("default", "run-outcome"), "2 of 6 sources failed", "Run finished"),
         "“Run finished” hides two failures behind a list the admin has to read."),
    ],
    "code": RUN_CODE,
    "classes": [(".run-outcome, .run-about", "The card and its second line."), (".run-bar", "Progress."), (".run-figures", "What changed."), (".run-list, .run-heads", "The sources and their column names."),
                (".run-mark, .run-result", "A result’s icon and words."), (".run-details, .run-numbers", "The details and the table.")],
    "sources": [RUN + s for s in ("default", "running", "completed", "stopped", "not-started", "scoring")],
}

COMPONENTS = [source_list, source_attention, activity_chart, source_wizard, film_feed, run_report]
