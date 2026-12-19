"""The query suggestion of Ask on Admin Events (L2-405): plain words in, a checked query out, to copy or use.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, DEF, FOCUS, HOVER, MUTED_SURFACE, ON_SURFACE, RING, a11y  # noqa: E402

PAGE = "pages/admin-events/"


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


PANEL = part(PAGE + "ask-suggested", "pick-ask-panel")
COPIED = part(PAGE + "ask-copied", "pick-ask-panel")
NOTHING = part(PAGE + "ask-nothing", "pick-ask-panel")
EMPTY = part(PAGE + "ask", "pick-ask-panel")
FROM_QUERY = part(PAGE + "ask-from-query", "pick-ask-panel")
CARD = part(PAGE + "ask-suggested", "pick-suggestion")
COPY_BUTTON = part(PAGE + "ask-suggested", "btn--secondary")
CODE = """<section class="pick-group pick-ask-panel" aria-labelledby="ask-title">
  <h2 class="pick-name" id="ask-title"><svg …/>Ask in plain words</h2>
  <label class="pick-ask"><span class="sr-only">What are you looking for?</span><textarea class="pick-query" rows="2"></textarea></label>
  <div class="pick-ask-go"><button class="btn btn--primary">Write query</button><p class="pick-small">…</p></div>
  <div class="pick-suggestion">
    <p class="pick-name">Suggested query</p>
    <code class="pick-code">date >= "2026-06-14" AND date <= "2026-06-14" AND city IN ("Toronto", "Mississauga")</code>
    <p class="pick-small">Tomorrow is Sunday 14 June. GTA: 2 cities with events.</p>
    <div class="pick-suggestion__actions">
      <button class="btn btn--secondary btn--sm"><svg …/>Copy<span class="sr-only"> query</span></button>
      <button class="btn btn--primary btn--sm"><svg …/>Use query</button>
    </div>
    <p class="pick-small pick-done" role="status">Query copied.</p>
  </div>
</section>"""

query_suggestion = {
    "slug": "query-suggestion",
    "name": "Query suggestion",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Turns plain words into a checked query that can be copied or used at once.",
    "native": "<code>&lt;section&gt;</code> with a <code>&lt;textarea&gt;</code>, <code>&lt;code&gt;</code> and two buttons",
    "overview": "<p>Use under Ask on Admin Events. The query is written in the browser from the words, today’s date and the cities "
                "the events are in, and the validator accepts it before it is shown. Nothing runs until the editor presses "
                "Use query.</p>",
    "anatomy": {"figure": adm(PANEL), "parts": [("Heading", "Ask in plain words."), ("Words", "A text area with no visible label beyond the heading."),
                                                ("Write query", "Writes and checks the query."), ("Suggestion", "The query in code type, then what it was read as."),
                                                ("Copy and Use query", "Copy puts the exact text on the clipboard; Use query runs it."),
                                                ("Status", "Announces “Query copied.”")]},
    "variants": [{"title": "Waiting for words", "html": adm(EMPTY), "caption": "Write query is the only action."},
                 {"title": "Suggested", "html": adm(PANEL), "caption": "A checked query to copy or use.", "code": CODE},
                 {"title": "Copied", "html": adm(COPIED), "caption": "The tick and the status say it worked."},
                 {"title": "Nothing to suggest", "html": adm(NOTHING), "caption": "No query, and how to ask again."},
                 {"title": "Starting from your query", "html": adm(FROM_QUERY),
                  "caption": "A query already in Query is where Ask starts. The words add to it, and Start fresh sets it aside (issue 787)."}],
    "sizes": {"na": "One size; the query wraps."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS], "rows": [("Copy", adm(COPY_BUTTON.replace("<button ", "<button {s} ", 1)))]},
    "responsive": ["The query wraps anywhere, so a long city list never scrolls sideways.", "Below 576px the hint under Write query drops to its own line."],
    "theming": "The suggestion sits on the subtle background inside the surface panel, in both themes.",
    "themes": adm(PANEL),
    "a11y": a11y("A section named by its heading; the status paragraph is a live region.",
                 "Copy reads “Copy query”. Use query and Write query are named by their words.",
                 [ON_SURFACE, MUTED_SURFACE], keys=BUTTON_KEYS, focus=RING),
    "content": ["Say what the words were read as: “Tomorrow is Sunday 14 June. GTA: 2 cities with events.”",
                "Name words that were not used: “Not used: pottery.”",
                "When nothing can be written: “Couldn’t write a query from those words. Try a day, a place, a price or an activity.”"],
    "dos": [
        (adm(CARD), "Show the exact query that Copy and Use query take.", adm(CARD.replace("pick-code", "pick-small")),
         "Prose hides the fields and values the editor must check."),
        (adm(COPIED), "Confirm the copy in words.", adm(COPIED.replace("Query copied.", "")), "A silent copy leaves the editor unsure."),
    ],
    "code": CODE,
    "classes": [(".pick-ask-panel", "The panel."), (".pick-ask-go", "Write query and its hint."), (".pick-suggestion", "The suggested query."),
                (".pick-code", "The query in code type."), (".pick-suggestion__actions", "Copy and Use query."), (".pick-done", "The copy status.")],
    "sources": [PAGE + s for s in ("ask", "ask-suggested", "ask-copied", "ask-nothing")],
}

COMPONENTS = [query_suggestion]
