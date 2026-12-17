"""Components extracted from the Admin event score mocks. Specimens are lifted from the built mocks."""
import re
import sys
from pathlib import Path

from mockparts import clean, part, raw

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, MUTED, MUTED_SURFACE, ON_SURFACE, RING, TEXT, a11y  # noqa: E402

PAGE = "pages/admin-event-score/"


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def element(source, cls, pattern):
    return clean(re.search(pattern, raw(source, cls), re.S).group(0))


# ------------------------------------------------------------ score panel ----
CARD = part(PAGE + "default", "adm-scorecard")
REVIEWED = part(PAGE + "overridden", "adm-scorecard")
SET = part("dialogs/admin-override-score/default", "adm-setscore")
LINK = part("pages/admin-events/default", "adm-scorelink")
CARD_CODE = """<section class="adm-scorecard" aria-labelledby="live-title">
  <p id="live-title" class="adm-scorecard__label">Live score</p>
  <p class="adm-scorecard__value">…mark…<span>91</span></p>
  <p class="adm-scorecard__verdict">Family favourite</p>
  <div class="adm-scorecard__source"><p>Engine score from 23 sources · Today, 04:10</p></div>
  <div class="adm-scorecard__actions"><button class="btn btn--primary">Override score</button><button class="btn">Re-score now</button></div>
</section>"""

score_panel = {
    "slug": "score-panel",
    "name": "Score panel",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The score families see right now, where it came from and how to change it.",
    "native": "<code>&lt;section&gt;</code>",
    "overview": '<p>Use at the head of an event\'s Score tab. Families see the <a href="oggio-score.html">Oggio score</a>; this panel adds '
                "who set it and the controls.</p>",
    "anatomy": {"figure": adm(CARD), "parts": [("Number", "Large, with the Oggio mark."), ("Verdict", "In words."),
                                              ("Source", "Engine or reviewer, and when."), ("Actions", "Override and Re-score.")]},
    "variants": [
        {"html": adm(CARD), "caption": "Engine score.", "code": CARD_CODE},
        {"title": "Reviewed", "html": adm(REVIEWED), "caption": "A person's score, with their reason quoted."},
        {"title": "In the override dialog", "html": adm(SET), "caption": "The new number beside the engine's."},
        {"title": "In the event list", "html": adm(LINK), "caption": "A link from the row to this tab."},
    ],
    "sizes": {"na": "Follows its column."},
    "states": {"na": "A container; its buttons have the Button states."},
    "responsive": ["Buttons stack below 576px, sit side by side above it and stack again in the narrow column from 992px."],
    "theming": "On <code>--color-bg-subtle</code> in both themes.",
    "themes": adm(CARD),
    "a11y": a11y("A region named “Live score”.", "The number is followed by its verdict in words.",
                 [("Text on panel", "--color-fg-default", "--color-bg-subtle", 4.5), ("Muted on panel", "--color-fg-muted", "--color-bg-subtle", 4.5), ON_SURFACE],
                 keys=BUTTON_KEYS, focus=RING),
    "content": ["“Engine score from 23 sources · Today, 04:10”.", "A reviewer's reason is shown to families, so write it for them."],
    "dos": [
        (adm(CARD), "Say the verdict with the number.", adm(CARD.replace("Family favourite", "")), "A bare 91 means nothing to a new admin."),
        (adm(CARD), "Say where the number came from.", adm(re.sub(r'<div class="adm-scorecard__source">.*?</div>', "", CARD, flags=re.S)),
         "Nobody can tell an engine score from a person's."),
    ],
    "code": CARD_CODE,
    "classes": [(".adm-scorecard", "The panel."), (".adm-scorecard__value / __verdict / __source / __actions", "Its parts."),
                (".adm-setscore", "The dialog's summary."), (".adm-scorelink", "The list's link.")],
    "tokens": ["--color-bg-subtle", "--font-size-4xl", "--font-family-brand"],
    "sources": [PAGE + "default", PAGE + "overridden", "dialogs/admin-override-score/default", "pages/admin-events/default"],
}

# ---------------------------------------------------------- score factors ----
FACTORS = element(PAGE + "default", "adm-factors", r"<ul.*</ul>")
TOTAL = part(PAGE + "default", "adm-total")
HISTORY = part(PAGE + "default", "adm-history")
ALL = FACTORS + TOTAL
FACTOR_CODE = """<ul class="adm-factors">
  <li><p><b>What families say</b> <span>× 35%</span></p>
    <p class="adm-rating"><b>94</b><span>+32.9</span></p>
    <p class="adm-why">212 reviews across Google and Mumsnet…</p></li>
</ul>
<p class="adm-total"><span>Engine score</span><b>91</b></p>"""

score_factors = {
    "slug": "score-factors",
    "name": "Score factors",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "How the engine reached its number: five weighted factors, their total and the history.",
    "native": "<code>&lt;ul&gt;</code> and <code>&lt;ol&gt;</code>",
    "overview": '<p>Use under “Engine breakdown”. Families see the shorter <a href="score-breakdown.html">score breakdown</a>.</p>',
    "anatomy": {"figure": adm(ALL), "parts": [("Factor", "Name and weight."), ("Rating", "Out of 100, with the points added."),
                                             ("Why", "The evidence."), ("Total", "Under a heavy rule.")]},
    "variants": [{"html": adm(ALL), "caption": "Points add up to the engine score.", "code": FACTOR_CODE},
                 {"title": "History", "html": adm(HISTORY), "caption": "Newest first; a person's entry has an accent dot."}],
    "sizes": {"na": "One size."},
    "states": {"na": "Static."},
    "responsive": ["The rating stays to the right at every width; the reason wraps under the name."],
    "theming": "Hairlines between factors and a heavy rule above the total.",
    "themes": adm(ALL),
    "a11y": a11y("Lists. Each factor reads name, weight, rating, points and reason.", "The total is labelled “Engine score”.",
                 [TEXT, MUTED, ("Weight text on page", "--color-fg-subtle", "--color-bg-canvas", 4.5)]),
    "content": ["Weights as “× 35%”, points as “+32.9”.", "A reason gives evidence: numbers, dates, quotes."],
    "dos": [
        (adm(ALL), "Give each factor its evidence.", adm(re.sub(r'<p class="adm-why">.*?</p>', "", ALL)), "A rating with no reason cannot be checked."),
        (adm(ALL), "Show the total the points add to.", adm(FACTORS), "The reader has to add them up."),
    ],
    "code": FACTOR_CODE,
    "classes": [(".adm-factors", "The list."), (".adm-rating", "Rating and points."), (".adm-why", "Evidence."), (".adm-total", "Sum."),
                (".adm-history / .adm-person", "History, and a person's entry.")],
    "sources": [PAGE + "default", PAGE + "seashore", PAGE + "overridden"],
}

# ------------------------------------------------------------ score swing ----
SWING = part(PAGE + "review", "adm-swing")
SWING_CODE = """<div class="adm-swing">
  <svg class="icon" aria-hidden="true">…</svg>
  <div><h2>…what moved…</h2>…</div>
  <div class="adm-swing__actions"><button class="btn">…</button><button class="btn">…</button></div>
</div>"""

score_swing = {
    "slug": "score-swing",
    "name": "Score swing notice",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The engine's number has moved far from a reviewer's, so someone should look again.",
    "native": "<code>&lt;div&gt;</code>",
    "overview": '<p>Appears above the <a href="score-panel.html">score panel</a> when the two numbers differ by 15 points or more. '
                "Nothing changes until the admin chooses.</p>",
    "anatomy": {"figure": adm(SWING), "parts": [("Icon", "From 992px."), ("Message", "What moved and why it matters."), ("Choices", "Set my own, or accept the engine's number.")]},
    "variants": [{"html": adm(SWING), "caption": "A change waits for a person.", "code": SWING_CODE}],
    "sizes": {"na": "Full width."},
    "states": {"na": "Static; its buttons have the Button states."},
    "responsive": ["Stacked below 992px; one row with an icon from 992px."],
    "theming": "The danger tint and its foreground in both themes.",
    "themes": adm(SWING),
    "a11y": a11y("A heading and two buttons.", "The message says both numbers in words.",
                 [("Text on danger tint", "--color-danger-fg", "--color-danger-bg", 4.5)], keys=BUTTON_KEYS, focus=RING),
    "content": ["Give both numbers.", "Never change the score on its own."],
    "dos": [
        (adm(SWING), "Offer both outcomes.", adm(re.sub(r"<button[^>]*>.*?</button>", "", SWING, count=1, flags=re.S)), "One button is not a choice."),
        (adm(SWING), "Say what moved.", adm(re.sub(r"<h2>.*?</h2>", "<h2>Score changed</h2>", SWING, flags=re.S)), "“Score changed” gives no numbers."),
    ],
    "code": SWING_CODE,
    "classes": [(".adm-swing", "The notice."), (".adm-swing__actions", "Its buttons.")],
    "sources": [PAGE + "review"],
}

COMPONENTS = [score_panel, score_factors, score_swing]
