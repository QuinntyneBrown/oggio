#!/usr/bin/env python3
"""Build the Oggio HTML mocks.

The mocks are static HTML and are reviewed as files; this script only keeps
the shared chrome (app shell, onboarding frame, mock bar) identical across
every file and writes manifest.json from the same registry. Edit content here,
run it, then run check_mocks.py --write to refresh the gallery and coverage.

    python3 docs/mocks/src/build.py
"""
from __future__ import annotations

import html
import json
from pathlib import Path

import score as S

ROOT = Path(__file__).resolve().parent.parent
FOLDER = {"page": "pages", "dialog": "dialogs", "notification": "notifications"}

# --------------------------------------------------------------------------
# Registry: every screen, its states and what cannot happen.
# --------------------------------------------------------------------------
SCREENS: dict[str, dict] = {}
RENDER: dict[tuple[str, str], tuple[str, str]] = {}


def screen(sid, kind, title, states, *, route=None, opens_from=None, na=None, reqs=""):
    SCREENS[sid] = {"id": sid, "kind": kind, "title": title, "states": states,
                    **({"route": route} if route else {}),
                    **({"opens_from": opens_from} if opens_from else {}),
                    "requirements": reqs.split(),
                    "not_applicable": na or {}}


def esc(text: str) -> str:
    return html.escape(text, quote=True)


def href(kind: str, sid: str, state: str = "default") -> str:
    return f"../../{FOLDER[kind]}/{sid}/{state}.html"


def P(sid, state="default"):
    return href("page", sid, state)


def D(sid, state="default"):
    return href("dialog", sid, state)


def N(sid, state):
    return href("notification", sid, state)


# --------------------------------------------------------------------------
# Icons (24-unit grid, 2px stroke, currentColor) and brand marks.
# --------------------------------------------------------------------------
ICONS = {
    "home": '<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V21h14V9.5"/><path d="M10 21v-6h4v6"/>',
    "calendar": '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18M7 14h4M13 18H7"/>',
    "repeat": '<path d="m17 2 4 4-4 4"/><path d="M3 11v-1a4 4 0 0 1 4-4h14"/><path d="m7 22-4-4 4-4"/><path d="M21 13v1a4 4 0 0 1-4 4H3"/>',
    "users": '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"/>',
    "arrow-left": '<path d="m12 19-7-7 7-7M19 12H5"/>',
    "arrow-up-right": '<path d="M7 7h10v10M7 17 17 7"/>',
    "check": '<path d="M20 6 9 17l-5-5"/>',
    "x": '<path d="M18 6 6 18M6 6l12 12"/>',
    "clock": '<circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/>',
    "car": '<path d="M19 17h2a1 1 0 0 0 1-1v-3a2 2 0 0 0-1.5-1.9L16 10l-2.2-2.3A2.5 2.5 0 0 0 12 7H5a1.5 1.5 0 0 0-1.4.9L2.2 10.8A3.7 3.7 0 0 0 2 12v4a1 1 0 0 0 1 1h2"/><circle cx="7" cy="17" r="2"/><path d="M9 17h6"/><circle cx="17" cy="17" r="2"/>',
    "walk": '<circle cx="13" cy="4" r="2"/><path d="m9 20 3-6 3 3v4M7 12l3-4 4 1 3 4M10 8l-1 5"/>',
    "ticket": '<path d="M2 9a3 3 0 0 1 0 6v2a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-2a3 3 0 0 1 0-6V7a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2Z"/><path d="M13 5v2M13 17v2M13 11v2"/>',
    "badge-check": '<path d="M3.85 8.62a4 4 0 0 1 4.78-4.77 4 4 0 0 1 6.74 0 4 4 0 0 1 4.78 4.78 4 4 0 0 1 0 6.74 4 4 0 0 1-4.77 4.78 4 4 0 0 1-6.75 0 4 4 0 0 1-4.78-4.77 4 4 0 0 1 0-6.76Z"/><path d="m9 12 2 2 4-4"/>',
    "chevron-right": '<path d="m9 18 6-6-6-6"/>',
    "chevron-left": '<path d="m15 18-6-6 6-6"/>',
    "chevron-down": '<path d="m6 9 6 6 6-6"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "pencil": '<path d="M17 3a2.85 2.83 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5Z"/><path d="m15 5 4 4"/>',
    "trash": '<path d="M3 6h18M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/>',
    "info": '<circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/>',
    "locate": '<path d="M2 12h3M19 12h3M12 2v3M12 19v3"/><circle cx="12" cy="12" r="7"/><circle cx="12" cy="12" r="3"/>',
    "map-pin": '<path d="M20 10c0 6-8 12-8 12s-8-6-8-12a8 8 0 0 1 16 0Z"/><circle cx="12" cy="10" r="3"/>',
    "check-circle": '<circle cx="12" cy="12" r="10"/><path d="m9 12 2 2 4-4"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    "shield": '<path d="M12 2 4 5v6c0 5 3.5 9.5 8 11 4.5-1.5 8-6 8-11V5Z"/><path d="m9 12 2 2 4-4"/>',
    "refresh": '<path d="M3 12a9 9 0 0 1 15-6.7L21 8"/><path d="M21 3v5h-5"/><path d="M21 12a9 9 0 0 1-15 6.7L3 16"/><path d="M8 16H3v5"/>',
    "wifi-off": '<path d="M12 20h.01M8.5 16.4a5 5 0 0 1 7 0M2 8.8a15 15 0 0 1 4.2-2.6M10.7 5c4-.4 8.1.9 11.3 3.8M16.9 11.3a10 10 0 0 1 2.2 1.7M5 13a10 10 0 0 1 5.2-2.8M2 2l20 20"/>',
    "alert-triangle": '<path d="m21.7 18-8-14a2 2 0 0 0-3.5 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.7-3"/><path d="M12 9v4M12 17h.01"/>',
    "alert-circle": '<circle cx="12" cy="12" r="10"/><path d="M12 8v4M12 16h.01"/>',
    "sparkles": '<path d="M9.9 15.5a2 2 0 0 0-1.4-1.4l-6.1-1.6a.5.5 0 0 1 0-1l6.1-1.6a2 2 0 0 0 1.4-1.4l1.6-6.1a.5.5 0 0 1 1 0l1.6 6.1a2 2 0 0 0 1.4 1.4l6.1 1.6a.5.5 0 0 1 0 1l-6.1 1.6a2 2 0 0 0-1.4 1.4l-1.6 6.1a.5.5 0 0 1-1 0Z"/>',
    "loader": '<path d="M21 12a9 9 0 1 1-6.2-8.6"/>',
    "external-link": '<path d="M15 3h6v6"/><path d="M10 14 21 3"/><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/>',
    "log-out": '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><path d="m16 17 5-5-5-5"/><path d="M21 12H9"/>',
    "download": '<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><path d="m7 10 5 5 5-5"/><path d="M12 15V3"/>',
    "smartphone": '<rect width="14" height="20" x="5" y="2" rx="2"/><path d="M12 18h.01"/>',
    "laptop": '<path d="M20 16V7a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v9m16 0H4m16 0 1.28 2.55a1 1 0 0 1-.9 1.45H3.62a1 1 0 0 1-.9-1.45L4 16"/>',
    "user-x": '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="m17 8 5 5M22 8l-5 5"/>',
    "sun": '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M6.3 17.7l-1.4 1.4M19.1 4.9l-1.4 1.4"/>',
    "moon": '<path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z"/>',
    "monitor": '<rect x="2" y="3" width="20" height="14" rx="2"/><path d="M8 21h8M12 17v4"/>',
    "bell": '<path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/>',
    "bell-off": '<path d="M8.7 3A6 6 0 0 1 18 8a21.3 21.3 0 0 0 .6 5"/><path d="M17 17H3s3-2 3-9a4.67 4.67 0 0 1 .3-1.7"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/><path d="m2 2 20 20"/>',
    "mail": '<rect width="20" height="16" x="2" y="4" rx="2"/><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"/>',
}


def icon(name: str, cls: str = "icon") -> str:
    return f'<svg class="{cls}" aria-hidden="true" viewBox="0 0 24 24">{ICONS[name]}</svg>'


MARK_SVG = '<svg class="mark{extra}" aria-hidden="true" viewBox="0 0 100 100"><circle class="mark__ring" cx="50" cy="50" r="41.5"/><circle class="mark__dot" cx="50" cy="50" r="15"/></svg>'


def mark(extra: str = "") -> str:
    return MARK_SVG.format(extra=f" {extra}" if extra else "")


def wordmark(size: str = "", link: str | None = None) -> str:
    cls = "wordmark" + (f" wordmark--{size}" if size else "")
    inner = ('<span aria-hidden="true">oggi</span><svg aria-hidden="true" viewBox="0 0 100 100">'
             '<circle class="mark__ring" cx="50" cy="50" r="41.5"/><circle class="mark__dot" cx="50" cy="50" r="15"/></svg>')
    if link:
        return f'<a class="{cls}" href="{link}" aria-label="Oggio, Today">{inner}</a>'
    return f'<span class="{cls}" role="img" aria-label="Oggio">{inner}</span>'


def landscape() -> str:
    """The Angular app's landscape illustration, recoloured through tokens."""
    rays = "".join(
        f'<path transform="rotate({a} 160 99)" d="M160 42v-{14 if i % 2 == 0 else 9}"/>'
        for i, a in enumerate(range(-94, 94, 17)))
    return f'''<svg aria-hidden="true" viewBox="0 0 320 178"><g stroke="var(--color-illo-orange)" stroke-width="5" stroke-linecap="round">{rays}</g><circle cx="160" cy="99" r="46" fill="var(--color-illo-sun)"/><g fill="var(--color-illo-bark)"><ellipse cx="143" cy="86" rx="3.5" ry="5"/><ellipse cx="177" cy="86" rx="3.5" ry="5"/></g><g fill="var(--color-illo-blush)"><ellipse cx="133" cy="97" rx="8" ry="4.5"/><ellipse cx="187" cy="97" rx="8" ry="4.5"/></g><path d="M151 94q9 14 18 0" fill="none" stroke="var(--color-illo-bark)" stroke-linecap="round" stroke-width="3.5"/><path fill="var(--color-illo-cloud)" d="M17 81q-5-14 12-13c0-23 32-27 37-4q19-4 21 17zm202-26q0-9 11-10 4-23 24-12 7 3 8 13 12-4 16 9z"/><g stroke="var(--color-illo-ink)" stroke-width="2.5" fill="none" stroke-linecap="round"><path d="M73 36q8 0 11 6 2-8 9-10M265 82q6 0 8 4 1-6 7-8M242 74q6-1 9 4 1-6 6-8"/></g><path fill="var(--color-illo-lime)" d="M24 133Q99 86 183 122L293 133q-114 59-269 0"/><path fill="var(--color-illo-meadow)" d="M89 152q100-70 209-25-37 35-209 25"/><path fill="var(--color-illo-pine)" d="M19 134q109-12 205 19-137 19-205-19"/><path fill="var(--color-illo-trail)" d="M143 125c61 0 76 5 42 12-39 8-29 11 2 20l-49 1c-36-20 52-21 51-27-2-4-32-5-46-6"/><path fill="var(--color-illo-pine)" d="M55 118c-30 0-5-61 5-40 8 14 16 40-5 40zM249 115c-33 0-3-69 7-43 8 18 16 43-7 43z"/><path d="M55 101v33m-6-26 6 7m195-17v36m0-20 6-8" stroke="var(--color-illo-bark)" stroke-width="3" stroke-linecap="round"/><g fill="var(--color-illo-trail)"><circle cx="90" cy="142" r="3"/><circle cx="100" cy="137" r="2"/><circle cx="75" cy="138" r="2"/><circle cx="218" cy="130" r="2"/></g><g fill="var(--color-illo-blush)"><circle cx="235" cy="137" r="3"/><circle cx="225" cy="143" r="2"/><circle cx="78" cy="119" r="3"/></g></svg>'''


def art(cls: str = "art--pick", tone: str = "") -> str:
    return f'<div class="art {cls}{" art--" + tone if tone else ""}" aria-hidden="true">{landscape()}</div>'


# --------------------------------------------------------------------------
# Document frame and mock bar.
# --------------------------------------------------------------------------
def document(sid: str, state: str, desc: str, body: str, notes: str = "") -> str:
    s = SCREENS[sid]
    kind = s["kind"]
    admin_css = ('<link rel="stylesheet" href="../../../design-system/assets/admin.css">\n'
                 if sid.startswith("admin-") else "")
    cur = ' aria-current="page"'
    states = "".join(
        f'<li><a href="{st}.html"{cur if st == state else ""}>{st}</a></li>'
        for st in s["states"])
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{esc(s["title"])} · {state} — Oggio mocks</title>
<meta name="mock:kind" content="{kind}">
<meta name="mock:screen" content="{sid}">
<meta name="mock:state" content="{state}">
<meta name="mock:requirements" content="{" ".join(s["requirements"])}">
<meta name="description" content="{esc(desc)}">
<link rel="stylesheet" href="../../../design-system/tokens/tokens.css">
<link rel="stylesheet" href="../../../design-system/assets/components.css">
{admin_css}<link rel="stylesheet" href="../../assets/mock.css">
</head>
<body>
<a class="skip-link" href="#main">Skip to content</a>
{body}
{notes}
<nav class="mock-bar" aria-label="Mock navigation">
  <a class="mock-bar__home" href="../../index.html" aria-label="All mocks">⌂</a>
  <span class="mock-bar__screen">{esc(s["title"])}</span>
  <ul class="mock-bar__states">{states}</ul>
  <button type="button" data-theme-toggle aria-pressed="false">☾ Dark</button>
  <button type="button" data-chrome-toggle aria-label="Hide mock chrome">×</button>
</nav>
<script src="../../assets/mock.js"></script>
</body>
</html>
'''


def note(text: str, pos: str = "top: 5rem; right: 1rem;") -> str:
    return f'<p class="mock-note" style="{pos}">{text}</p>'


def add(sid: str, state: str, desc: str, body: str, notes: str = ""):
    RENDER[(sid, state)] = (desc, document(sid, state, desc, body, notes))


# --------------------------------------------------------------------------
# Cast and catalog (also written at the top of README.md).
# Today is Saturday 13 June 2026, about 8:40 in the morning, Ottawa time.
# Copy in quotes in docs/specs/L2.md is used verbatim.
# --------------------------------------------------------------------------
YOU = "Maya"
HOUSEHOLD_LINE = "Maya’s household&nbsp;· Ottawa"
INTERESTS = ["Animals", "Nature walks", "Painting", "Dancing", "Live music", "Swimming", "Dinosaurs", "Lego",
             "Football", "Cooking", "Cycling", "Theatre", "Science", "Books", "Markets"]
LUCA = ["Live music", "Cooking", "Cycling"]
LEO = ["Dinosaurs", "Lego", "Swimming"]
ADA = ["Animals", "Painting", "Dancing"]
LICENCE = ('<small class="attribution">Contains information licensed under the '
           '<a href="https://ottawa.ca/en/city-hall/open-transparent-and-accountable-government/open-data/open-data-licence-version-20" target="_blank" rel="noopener noreferrer">Open Government Licence – City of Ottawa</a>. '
           'Branch locations © <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap contributors</a>.</small>')
OPL = "https://booking.biblioottawalibrary.ca/en/rss-events"

PLANS = [
    {"title": "Swimming", "who": "Leo", "day": "Tue", "dayname": "Tuesday", "from": "16:00", "until": "17:00", "place": "Plant Recreation Centre"},
    {"title": "Ballet", "who": "Ada", "day": "Sat", "dayname": "Saturday", "from": "09:00", "until": "10:00", "place": "Studio Mouvement, New Edinburgh"},
    {"title": "Mass", "who": "Everyone", "day": "Sun", "dayname": "Sunday", "from": "10:00", "until": "11:15", "place": "St Brigid’s, Lowertown"},
]
MORE_PLANS = [
    ("Football practice", "Leo", "Mon", "18:00", "19:15", "Optimist Park"), ("Art club", "Ada", "Wed", "15:45", "16:45", "Rideau branch"),
    ("Choir rehearsal", "Luca", "Thu", "19:30", "21:00", "St Brigid’s, Lowertown"), ("Dinner at Nonna’s", "Everyone", "Fri", "17:30", "20:00", ""),
    ("Family swim", "Everyone", "Sat", "15:00", "16:00", "Plant Recreation Centre"), ("Gymnastics", "Ada", "Sun", "13:30", "14:30", "Ottawa Gymnastics Centre"),
    ("Cycling club", "Luca", "Sun", "07:00", "09:00", "Rideau Canal pathway"), ("Lego league", "Leo", "Wed", "18:00", "19:00", "Main branch"),
    ("Yoga", "Maya", "Mon", "06:30", "07:30", "Beechwood studio"), ("Piano lesson", "Leo", "Thu", "16:30", "17:00", "Ms Tremblay’s"),
    ("Book club", "Maya", "Tue", "19:30", "21:00", "Rockcliffe Park branch"), ("Market run", "Everyone", "Sat", "11:30", "12:30", "ByWard Market"),
    ("Speech therapy", "Ada", "Mon", "15:30", "16:15", "CHEO clinic"), ("Scouts", "Leo", "Fri", "18:30", "20:00", "St Brigid’s hall"),
    ("Cooking class", "Luca", "Wed", "19:00", "21:00", "Algonquin campus"), ("Grandparents’ call", "Everyone", "Sun", "17:00", "17:30", ""),
    ("Swim team", "Leo", "Sat", "07:00", "08:30", "Plant Recreation Centre"), ("Drama club", "Ada", "Thu", "15:45", "16:45", "School gym"),
    ("Running group", "Maya", "Sat", "06:30", "07:30", "Rockcliffe Park"), ("Tutoring", "Leo", "Mon", "16:30", "17:30", "Main branch"),
    ("Dance class", "Ada", "Wed", "17:00", "18:00", "Studio Mouvement"), ("Band practice", "Luca", "Fri", "20:00", "22:00", "Garage"),
    ("Pottery", "Maya", "Thu", "19:00", "21:00", "Ottawa School of Art"), ("Volunteer shift", "Maya", "Sun", "14:00", "16:00", "Food bank"),
    ("Chess club", "Leo", "Tue", "18:00", "19:00", "St-Laurent branch"), ("Playgroup", "Ada", "Fri", "09:30", "11:00", "Community centre"),
    ("Rowing", "Luca", "Tue", "06:00", "07:30", "Rideau Canoe Club"),
]
DAY_ORDER = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
DAY_NAME = dict(zip(DAY_ORDER, ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]))


def more_plans(n):
    return [{"title": t, "who": w, "day": d, "dayname": DAY_NAME[d], "from": a, "until": b, "place": pl} for t, w, d, a, b, pl in MORE_PLANS[:n]]


PICK_STORY = {"title": "Animal tales storytime", "when": "11:00 AM – 11:45 AM", "where": "Rockcliffe Park branch, Ottawa Public Library",
              "travel": "6 min drive", "price": "Free", "why": "Ada loves animals, a 6-minute drive away. It starts after Ada's Ballet.",
              "check": "Verified today"}
PICK_DINO = {"title": "Dinosaur dig and Lego build", "when": "2:00 PM – 3:30 PM", "where": "Main branch, Ottawa Public Library",
             "travel": "14 min drive", "price": "Free", "why": "Leo loves dinosaurs, a 14-minute drive away.", "check": "Verified today"}
TOMORROW = {"title": "Sunday songs and stories", "why": "Luca loves live music, a 9-minute drive away. It starts after Mass."}
DATE_XS = "Saturday 13 June"

WEEK = [
    ("Today", "Sat 13", "Animal tales storytime, Rockcliffe Park branch", "verified", "After Ballet"),
    ("Tomorrow", "Sun 14", "Sunday songs and stories, Vanier branch", "likely", "After Mass"),
    ("Monday", "Mon 15", None, None, None),
    ("Tuesday", "Tue 16", "Lego builders, St-Laurent branch", "likely", "After Swimming"),
    ("Wednesday", "Wed 17", "Pyjama storytime, Rockcliffe Park branch", "likely", None),
    ("Thursday", "Thu 18", None, None, None),
    ("Friday", "Fri 19", "Family movie night, Main branch", "early", None),
]
CONF_LABEL = {"verified": "Verified", "likely": "Likely", "early": "Early look"}


def confidence(level: str) -> str:
    return (f'<span class="confidence confidence--{level}"><span class="confidence__bars" aria-hidden="true">'
            f'<i></i><i></i><i></i></span>{CONF_LABEL[level]}</span>')


APPEARANCE = [("light", "Light", "sun"), ("dark", "Dark", "moon"), ("system", "Auto", "monitor")]


def appearance(compact: bool = False) -> str:
    """The Appearance switch (L2-109). Icon-only when compact; mock.js drives the theme from it."""
    name = "appearance-rail" if compact else "appearance-page"
    options = []
    for value, label, ic in APPEARANCE:
        checked = " checked" if value == "system" else ""
        aria = f' aria-label="{label}"' if compact else ""
        tip = f' title="{"Match this device" if value == "system" else label}"' if compact else ""
        text = "" if compact else f"<span>{label}</span>"
        options.append(f'<label class="appearance__option"{tip}><input type="radio" name="{name}" value="{value}"{checked}{aria}>{icon(ic)}{text}</label>')
    cls = "appearance appearance--compact" if compact else "appearance"
    return f'<div class="{cls}" role="radiogroup" aria-label="Appearance">{"".join(options)}</div>'


# Requirement IDs shared by every screen of a kind (docs/specs/L2.md).
R_SETUP = "L2-006 L2-008 L2-009 L2-010 L2-078 L2-082 L2-083 L2-084 L2-085 L2-087 L2-088 L2-089 L2-109"
R_APP = "L2-075 L2-076 L2-078 L2-079 L2-080 L2-082 L2-083 L2-085 L2-086 L2-089 L2-109 L2-173 L2-174"
R_DIALOG = "L2-081 L2-087 L2-088 L2-089"
R_MSG = "L2-081 L2-088"

# --------------------------------------------------------------------------
# App shell: sidebar from MD, bottom tabs below (L2-075, L2-082, L2-083).
# --------------------------------------------------------------------------
NAV = [("today", "Today", "home"), ("ahead", "Ahead", "calendar"), ("plans", "Plans", "repeat"), ("household", "Household", "users")]


# The signed-in family (Google's name, email and photo) for the avatar entry (L2-173, L2-181).
ACCOUNT = {"name": "Maya Rossi", "email": "maya.rossi@gmail.com", "initial": "M", "since": "June 2"}
PHOTO = ("data:image/svg+xml;utf8,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 72 72'%3E%3Crect width='72' height='72' fill='%23c9d8e6'/%3E"
         "%3Ccircle cx='36' cy='28' r='13' fill='%23f1c9a5'/%3E%3Cpath d='M12 72c2-16 12-24 24-24s22 8 24 24z' fill='%23365a7a'/%3E%3Cpath d='M22 26c0-10 7-16 15-16s13 6 13 14c-4-4-10-6-16-6s-9 3-12 8z' fill='%234a3328'/%3E%3C/svg%3E")


def account_avatar(size: str = "", photo: bool = False, skeleton: bool = False) -> str:
    """The round avatar: Google's photo, or the first letter of the name (L2-181). Decorative: the name is beside it."""
    cls = "account-avatar" + (f" account-avatar--{size}" if size else "") + (" account-avatar--skeleton skeleton" if skeleton else "")
    if skeleton:
        return f'<span class="{cls}" aria-hidden="true"></span>'
    dims = {"": 34, "rail": 36, "profile": 72}[size]
    img = f'<img src="{PHOTO}" alt="" width="{dims}" height="{dims}" referrerpolicy="no-referrer" decoding="async">' if photo else ""
    return f'<span class="{cls}" aria-hidden="true">{ACCOUNT["initial"]}{img}</span>'


def account_link(active: str, photo: bool = False) -> str:
    """Phone top bar: the avatar as a link named My account."""
    cur = ' aria-current="page"' if active == "account" else ""
    return f'<a class="account-link" href="{P("account")}" aria-label="My account"{cur}>{account_avatar(photo=photo)}</a>'


def account_entry(active: str, household: str, photo: bool = False) -> str:
    """Sidebar foot: avatar, name and household line as one link."""
    cur = ' aria-current="page"' if active == "account" else ""
    return (f'<a class="account-entry" href="{P("account")}"{cur}><span class="visually-hidden">My account: </span>{account_avatar("rail", photo)}'
            f'<span class="account-entry__text"><span class="account-entry__name">{ACCOUNT["name"]}</span>'
            f'<span class="account-entry__line">{household}</span></span></a>')


def app(active: str, main: str, *, top_right: str = "", household: str = HOUSEHOLD_LINE, signed_in: bool = False, photo: bool = False) -> str:
    """The app shell. A household with no account sees no avatar (L2-174); a signed-in family sees the account entry (L2-173)."""
    signed_in = signed_in or active == "account"
    links = []
    for sid, label, ic in NAV:
        cur = ' aria-current="page"' if sid == active else ""
        links.append(f'<a href="{P(sid)}"{cur}>{icon(ic)}{label}</a>')
    side = "\n      ".join(links)
    bottom = "".join(f"<li>{a}</li>" for a in links)
    foot = (f"{appearance(compact=True)}\n      {account_entry(active, household, photo)}" if signed_in
            else f"<p>{household}</p>\n      {appearance(compact=True)}")
    top_end = f'<span class="app__top-end">{top_right}{account_link(active, photo)}</span>' if signed_in else top_right
    return f'''<div class="app">
  <aside class="app__side">
    <div class="app__brand">{wordmark("lg", P("today"))}</div>
    <nav class="side-nav" aria-label="Primary">
      {side}
    </nav>
    <div class="app__household">
      {foot}
    </div>
  </aside>
  <div class="app__body">
    <header class="app__top">{wordmark(link=P("today"))}{top_end}</header>
    <main id="main" class="app__main">
{main}
    </main>
  </div>
  <nav class="bottom-nav" aria-label="Primary"><ul>{bottom}</ul></nav>
</div>'''


def inert(page_html: str) -> str:
    return f'<!-- The page underneath stays visible for context but is inert while the overlay is open. -->\n<div inert aria-hidden="true">\n{page_html}\n</div>'


def toast_region(*toasts: str, alert: bool = False) -> str:
    role = 'role="alert" aria-live="assertive"' if alert else 'role="status" aria-live="polite"'
    return f'<div class="toast-region" {role}>{"".join(toasts)}</div>'


def toast(tone: str, text: str, action: str = "", action_href: str = "", ic: str | None = None) -> str:
    ic = ic or {"success": "check-circle", "info": "info", "warning": "alert-triangle", "danger": "alert-circle"}[tone]
    go = f' data-mock-href="{action_href}"' if action_href else ""
    act = f'<button class="toast__action" type="button"{go}>{action}</button>' if action else ""
    return (f'<div class="toast toast--{tone}">{icon(ic)}<div class="toast__body"><p class="toast__text">{text}</p></div>{act}'
            f'<button class="close" type="button" aria-label="Dismiss">{icon("x", "icon icon--sm")}</button></div>')


def page_error(title: str, text: str, actions: str) -> str:
    return f'''<div class="page-error" role="alert">
        <span class="page-error__icon">{icon("alert-circle", "icon icon--lg")}</span>
        <h2 class="page-error__title">{title}</h2>
        <p>{text}</p>
        <div class="cluster">{actions}</div>
      </div>'''


def status(text: str) -> str:
    return f'<p class="hint" role="status" style="margin-top: var(--space-4);">{icon("loader", "icon spin")}{text}</p>'


# --------------------------------------------------------------------------
# Onboarding: one question per screen (L2-005), progress and Back (L2-009).
# --------------------------------------------------------------------------
SECTIONS = ["About you", "Your partner", "Children", "Faith", "Where you live", "Getting about", "Weekly plans"]
PATH = ["name", "home", "partner-name", "partner-age", "partner-interests", "child1-name", "child1-age", "child1-interests",
        "child1-more", "child2-name", "child2-age", "child2-interests", "child2-more", "faith", "location", "cars", "travel", "commitments"]


def percent(key: str) -> int:
    i = PATH.index(key)
    return max(6, round((i + 1) / (len(PATH) + 1) * 100))


def section(key: str) -> int:
    if key in ("name", "home"):
        return 0
    if key.startswith("partner"):
        return 1
    if key.startswith("child"):
        return 2
    return {"faith": 3, "location": 4, "cars": 5, "travel": 5, "commitments": 6}[key]


def onboard(key: str, back: str, title: str, lead: str, body: str, *, primary: str = "Continue", disabled: bool = False,
            next_href: str = "", secondary: str = "", top: str = "", busy: bool = False) -> str:
    step = section(key)
    items = []
    for i, name in enumerate(SECTIONS):
        if i < step:
            items.append(f'<li data-done><span class="onboard__num">{icon("check")}</span>{name}<span class="visually-hidden"> (done)</span></li>')
        elif i == step:
            items.append(f'<li aria-current="step"><span class="onboard__num">{i + 1}</span>{name}</li>')
        else:
            items.append(f'<li><span class="onboard__num">{i + 1}</span>{name}</li>')
    go = f' data-mock-href="{next_href}"' if next_href and not busy and not disabled else ""
    state = ' aria-busy="true" disabled' if busy else (" disabled" if disabled else "")
    pct = percent(key)
    return f'''<div class="onboard">
  <aside class="onboard__aside" aria-label="Setup steps">
    {wordmark("xl")}
    <div class="onboard__appearance">{appearance(compact=True)}</div>
    <p class="onboard__aside-title">Setting up your household</p>
    <ol class="onboard__steps">{"".join(items)}</ol>
    <p class="onboard__note">Your answers save as you go. Close the tab and you’ll come back to this question.</p>
  </aside>
  <div class="onboard__col">
    <header class="onboard__top">
      <div class="onboard__brand">{wordmark()}</div>
      <a class="onboard__back" href="{back}" aria-label="Back to the previous question">{icon("arrow-left")}<span class="onboard__back-label" aria-hidden="true">Back</span></a>
      <div class="onboard__progress" role="progressbar" aria-label="Setup progress" aria-valuenow="{pct}" aria-valuemin="0" aria-valuemax="100" style="--value: {pct}%"><span></span></div>
      <span class="onboard__balance" aria-hidden="true"></span>
      <span class="onboard__count">{step + 1} of {len(SECTIONS)}</span>
    </header>
    <main id="main" class="onboard__content">
      {top}
      <h1 class="question" tabindex="-1">{title}</h1>
      <p class="lead question-lead">{lead}</p>
      <form id="step" class="question-body" novalidate>
{body}
      </form>
    </main>
    <footer class="onboard__footer">
      <div class="onboard__bar">
        <button class="btn btn--primary btn--lg" type="submit" form="step"{go}{state}>{primary}</button>
        {secondary}
        <p class="hint">{icon("lock")}Private to your family. No sign-in.</p>
      </div>
    </footer>
  </div>
</div>'''


def chip_input(name: str, label: str, checked: bool = False, kind: str = "radio", extra: str = "", disabled: bool = False) -> str:
    return (f'<label class="chip{extra}"><input type="{kind}" name="{name}" value="{esc(label)}"'
            f'{" checked" if checked else ""}{" disabled" if disabled else ""}>'
            f'{icon("check", "icon chip__check")}{label}</label>')


def toggle_chip(label: str, pressed: bool, disabled: bool = False) -> str:
    return (f'<button class="chip" type="button" aria-pressed="{"true" if pressed else "false"}"{" disabled" if disabled else ""}>'
            f'{icon("check", "icon chip__check")}{label}</button>')


def interests_body(person: str, picked: list[str], *, show_all=False, disabled=False, error="") -> str:
    shown = INTERESTS if show_all else INTERESTS[:9]
    shown = shown + [i for i in picked if i not in shown]
    chips = "".join(toggle_chip(i, i in picked, disabled) for i in shown)
    more = "" if show_all else '<button class="chip chip--more" type="button" aria-expanded="false">More…</button>'
    err = f'<p class="field__error" id="interests-error" style="margin-top: var(--space-3);">{icon("alert-circle")}{error}</p>' if error else ""
    desc = ' aria-describedby="interests-error"' if error else ""
    return f'''        <div role="group" aria-labelledby="interests-label"{desc}>
          <div class="label-row"><span class="field__label" id="interests-label">What {person} enjoys</span><span class="text-caption">Pick any</span></div>
          <div class="chip-group" style="margin-top: var(--space-3);">{chips}{more}</div>
        </div>
        {err}'''


def field(fid: str, label: str, value: str = "", *, typ: str = "text", help_text: str = "", error: str = "",
          placeholder: str = "", extra: str = "", attrs: str = "", readonly: bool = False) -> str:
    described = [x for x, on in ((f"{fid}-error", error), (f"{fid}-help", help_text)) if on]
    db = f' aria-describedby="{" ".join(described)}"' if described else ""
    inv = ' aria-invalid="true"' if error else ""
    ph = f' placeholder="{esc(placeholder)}"' if placeholder else ""
    val = f' value="{esc(value)}"' if value else ""
    help_html = f'<span class="field__help" id="{fid}-help">{help_text}</span>' if help_text else ""
    err_html = f'<span class="field__error" id="{fid}-error" role="alert">{icon("alert-circle")}{error}</span>' if error else ""
    return (f'<div class="field{extra}"><label class="field__label" for="{fid}">{label}</label>'
            f'<input class="input" id="{fid}" name="{fid}" type="{typ}"{val}{ph}{db}{inv}{" readonly" if readonly else ""}{attrs}>{err_html}{help_html}</div>')


def options(name: str, labels: list[str], picked: str | None, *, disabled=False, cols2=False, cols3=False) -> str:
    cards = "".join(
        f'<label class="option-card"><input type="radio" name="{name}" value="{esc(l)}"{" checked" if l == picked else ""}{" disabled" if disabled else ""}>{l}'
        f'<span class="option-card__tick">{icon("check")}</span></label>' for l in labels)
    return f'<div class="option-grid{" option-grid--2" if cols2 else ""}{" option-grid--3" if cols3 else ""}" role="radiogroup" aria-labelledby="q">{cards}</div>'


def save_failed(msg: str = "Couldn’t save. Please try again.") -> str:
    return (f'<div class="alert alert--danger form-summary" role="alert">{icon("alert-circle")}<div class="alert__body">'
            f'<p class="alert__title">{msg}</p><p>Your answer is still here.</p></div></div>')


def server_error(msg: str) -> str:
    return (f'<div class="alert alert--danger form-summary" role="alert" tabindex="-1" autofocus>{icon("alert-circle")}<div class="alert__body">'
            f'<p class="alert__title">{msg}</p></div></div>')


def loading_body(rows=2):
    sk = "\n".join('<span class="skeleton skeleton--row"></span>' for _ in range(rows))
    return f'<div class="stack" aria-hidden="true">{sk}</div>\n{status("Opening your household…")}'


def setup_states(sid, key, back, title, lead, render, *, next_href, extra=None, invalid=None, primary="Continue",
                 secondary=None, empty=None):
    """The common states for one question. `render(disabled)` returns the form body."""
    sec = secondary or (lambda disabled=False: "")
    add(sid, "default", f"{title} — answered and ready to continue.",
        onboard(key, back, title, lead, render(), next_href=next_href, primary=primary, secondary=sec()))
    add(sid, "loading", "The question frame while the household loads.",
        onboard(key, back, f'<span class="skeleton skeleton--title" aria-hidden="true"></span><span class="visually-hidden">Loading the question</span>',
                '<span class="skeleton skeleton--text" aria-hidden="true"></span>', loading_body(), disabled=True, primary=primary))
    add(sid, "error", "The network failed while saving: the message is announced and the answer is kept (L2-010).",
        onboard(key, back, title, lead, render(), next_href=next_href, top=save_failed(), primary=primary, secondary=sec()))
    add(sid, "submitting", "Saving: Continue is busy, the answer is read-only and a second press sends nothing (L2-010).",
        onboard(key, back, title, lead, render(True), busy=True, primary="Saving…", secondary=sec(True)))
    if invalid:
        desc, body, top = invalid
        add(sid, "invalid", desc, onboard(key, back, title, lead, body, top=top, primary=primary, secondary=sec()),
            note("Focus moves to the message; the answer stays as typed.", "top: 7rem; right: 1rem;"))
    if empty:
        desc, body = empty
        add(sid, "empty", desc, onboard(key, back, title, lead, body, disabled=True, primary=primary, secondary=sec()))
    for state, (desc, html, notes) in (extra or {}).items():
        add(sid, state, desc, html, notes)


NO_COLLECTION = "A single question; there is no collection to be empty."

# ==========================================================================
# PAGES
# ==========================================================================

# ---- Welcome (L2-001 – L2-004) -------------------------------------------
screen("welcome", "page", "Welcome", ["default", "resume", "deleted", "signed-out", "loading", "error"], route="/",
       reqs="L2-001 L2-002 L2-003 L2-004 L2-159 L2-071 L2-217 L2-078 L2-079 L2-083 L2-084",
       na={"empty": "The welcome page has no collection."})

FEATURED = {
    "dow": "SAT",
    "day": "19",
    "title": "Charlie Brown Christmas",
    "when": "2:00 PM – 3:30 PM",
    "where": "Hugh’s Room Live, Toronto",
    "price": "From $16.37",
    "image": "../../assets/charlie-brown-christmas.jpg",
    "alt": "A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live",
}


def welcome(copy: str, actions: str, top: str = "", sample: bool = True) -> str:
    """Centred shell retained for Unavailable (L2-077)."""
    card = f'''
    <div class="sample-card">
      <span class="verified">{icon("badge-check")}Verified today</span>
      <span class="sample-card__title">{PICK_STORY["title"]}</span>
      <span class="pick-mini__meta">11:00 AM · 6 min drive · Free</span>
      <span class="why">{mark()}<span>Ada loves animals, a 6-minute drive away.</span></span>
    </div>''' if sample else ""
    return f'''<div class="welcome-layout">
<main id="main" class="welcome">
  {wordmark("xl")}
  <div class="welcome__art">{art("art--pick")}</div>
  <div class="welcome__copy">{top}{copy}</div>
  <div class="welcome__actions">{actions}</div>
</main>
<div class="welcome-side" aria-hidden="true">
  <div class="welcome-side__inner">
    {art("art--pick")}{card}
  </div>
</div>
</div>'''


def landing(*, resuming: bool = False, deleted: bool = False, loading: bool = False, top: str = "", signed_out: bool = False) -> str:
    """Landing / Welcome screen per Magic Patterns (Landing design, Welcome screen)."""
    if loading:
        head_actions = '<span class="skeleton" aria-hidden="true" style="width: 7.5rem; height: var(--control-height-md); border-radius: var(--radius-full);"></span>'
        copy = '<h1 class="visually-hidden">Opening Oggio</h1>'
        event_html = f'''    <article class="landing__event" aria-label="Loading today’s pick">
      <div class="landing__media"><span class="skeleton" aria-hidden="true"></span></div>
      <div class="landing__details">
        <div class="landing__info">
          <div class="landing__date" aria-hidden="true"><span class="skeleton" style="width: 2rem; height: 2.25rem;"></span></div>
          <div class="landing__meta-col">
            <span class="skeleton skeleton--title" aria-hidden="true"></span>
            <span class="skeleton skeleton--text" aria-hidden="true" style="margin-top: var(--space-3);"></span>
            {status("Opening your household…")}
          </div>
        </div>
      </div>
    </article>'''
        foot = '<button class="btn btn--accent btn--lg btn--block" type="button" disabled>Find events</button>'
        toast_html = ""
    else:
        if resuming:
            head_actions = (f'<button class="btn btn--ghost btn--sm" type="button" data-mock-href="{P("setup-name", "empty")}">Start over</button>'
                            f'<button class="btn btn--accent btn--sm" type="button" data-mock-href="{P("setup-faith")}">Carry on</button>')
            copy = (f'    <h1 class="landing__title">Welcome back, {YOU}.</h1>\n'
                    '    <p class="landing__lead">You stopped at “Does your family follow a faith?”</p>')
            primary_md = f'<button class="btn btn--primary btn--lg" type="button" data-mock-href="{P("setup-faith")}">Carry on</button>'
            foot = (f'<button class="btn btn--primary btn--lg btn--block" type="button" data-mock-href="{P("setup-faith")}">Carry on</button>'
                    f'<button class="btn btn--ghost btn--block" type="button" data-mock-href="{P("setup-name", "empty")}">Start over</button>')
        else:
            head_actions = (f'<button class="btn btn--ghost btn--sm" type="button" data-mock-href="{P("sign-in")}">Sign in</button>'
                            f'<button class="btn btn--accent btn--sm" type="button" data-mock-href="{P("setup-name")}">Find events</button>')
            copy = '    <h1 class="visually-hidden">Oggio — today’s pick</h1>'
            primary_md = f'<button class="btn btn--accent btn--lg" type="button" data-mock-href="{P("setup-name")}">Find events</button>'
            foot = (f'<button class="btn btn--accent btn--lg btn--block" type="button" data-mock-href="{P("setup-name")}">Find events</button>'
                    f'<button class="btn btn--ghost btn--block" type="button" data-mock-href="{P("sign-in")}">I have an account · Sign in</button>')

        ev_cls = "landing__event landing__event--after-copy" if (resuming or top) else "landing__event"
        event_html = f'''    <article class="{ev_cls}">
      <div class="landing__media">
        <img src="{FEATURED["image"]}" alt="{esc(FEATURED["alt"])}">
        <span class="landing__badge">Today’s pick</span>
      </div>
      <div class="landing__details">
        <div class="landing__info">
          <div class="landing__date" aria-hidden="true">
            <span class="landing__dow">{FEATURED["dow"]}</span>
            <span class="landing__day">{FEATURED["day"]}</span>
          </div>
          <div class="landing__meta-col">
            <h2 class="landing__event-title">{esc(FEATURED["title"])}</h2>
            <ul class="landing__meta">
              <li>{icon("clock")}{esc(FEATURED["when"])}</li>
              <li>{icon("map-pin")}{esc(FEATURED["where"])}</li>
              <li>{icon("ticket")}{esc(FEATURED["price"])}</li>
            </ul>
          </div>
        </div>
        <div class="landing__action-md">{primary_md}</div>
      </div>
    </article>'''
        toast_html = ("\n" + toast_region(toast("info", "Everything’s deleted. Your household is gone from Oggio."))) if deleted else ""
        if signed_out:
            toast_html = "\n" + toast_region(toast("info", "You’re signed out. Your household is saved for next time."))

    top_html = f"\n    {top}" if top else ""
    return f'''<main id="main" class="landing">
  <header class="landing__header">
    {wordmark("lg")}
    <div class="landing__head-actions">{head_actions}</div>
  </header>
  <div class="landing__scroll">
    <div class="landing__inner">
{copy}{top_html}
{event_html}
    </div>
  </div>
  <div class="landing__foot">{foot}</div>
</main>{toast_html}'''


add("welcome", "default", "First visit: featured local pick directly under the top bar with a Find events button.", landing())
add("welcome", "resume", "Setup unfinished: Welcome back heading and stopped-at question above the featured pick, with Carry on and Start over.",
    landing(resuming=True),
    note("Start over deletes the unfinished household, clears drafts, creates a new one and opens an empty name question (L2-003).", "bottom: 6rem; right: 1rem;"))
add("welcome", "deleted", "Straight after Delete everything or Delete account: confirmation toast over the first-visit landing screen; gone on reload. The design uses this one state for both.",
    landing(deleted=True))
add("welcome", "signed-out", "Straight after signing out: the first-visit landing screen with a confirmation toast; gone on reload.",
    landing(signed_out=True),
    note("Sign out itself is in the account menu, specified with My Account. A signed-out browser keeps its household cookie (L2-160).", "top: 5rem; right: 1rem;"))
add("welcome", "loading", "Opening the household from the cookie before deciding where to go.",
    landing(loading=True),
    note("Only after 300 ms. A finished household goes straight to Today (L2-002).", "bottom: 6rem; right: 1rem;"))
add("welcome", "error", "Start over failed: the visitor stays on Welcome with the saved answers.",
    landing(resuming=True, top=(f'<div class="alert alert--danger landing__alert" role="alert">{icon("alert-circle")}'
                                '<div class="alert__body"><p class="alert__title">Couldn’t delete. Please try again.</p></div></div>')))

# ---- name (L2-012) -----------------------------------------------------------
screen("setup-name", "page", "Setup · First name", ["default", "empty", "loading", "error", "invalid", "submitting"],
       route="/setup/name", reqs="L2-005 L2-012 " + R_SETUP)
NAME_T, NAME_L = "First, who’s this for?", "We’ll use your name and who’s at home to shape every pick."


def name_body(value=YOU, error="", disabled=False):
    return "        " + field("first-name", "Your first name", value, placeholder="e.g. Maya", error=error, extra=" field--narrow",
                                attrs=' autocomplete="given-name"', readonly=disabled)


setup_states("setup-name", "name", P("welcome"), NAME_T, NAME_L, lambda d=False: name_body(disabled=d), next_href=P("setup-home"),
             invalid=("Continue with a blank name: no request is sent and the message is announced.",
                      name_body("", "Add your first name so we know what to call you."), ""))
add("setup-name", "empty", "After Start over: the empty name question. Continue checks the field in the browser.",
    onboard("name", P("welcome"), NAME_T, NAME_L, name_body(""), next_href=P("setup-name", "invalid")))

# ---- home (L2-013) -----------------------------------------------------------
screen("setup-home", "page", "Setup · Who’s at home", ["default", "loading", "error", "invalid", "submitting"],
       route="/setup/home", reqs="L2-005 L2-007 L2-013 " + R_SETUP, na={"empty": NO_COLLECTION})
HOME = ["Just me", "Me and a partner", "Me and my kids", "Me, a partner and kids"]
HOME_T, HOME_L = "Who’s at home?", "We’ll only ask about the people who live with you."
setup_states("setup-home", "home", P("setup-name"), f'<span id="q">{HOME_T}</span>', HOME_L,
             lambda d=False: "        " + options("home", HOME, HOME[3], disabled=d), next_href=P("setup-partner-name"),
             invalid=("Nothing chosen: the API answers “Choose an option.”", "        " + options("home", HOME, None), server_error("Choose an option.")))

# ---- partner (L2-012, L2-014, L2-015) ------------------------------------------
screen("setup-partner-name", "page", "Setup · Partner’s name", ["default", "empty", "loading", "error", "invalid", "submitting"],
       route="/setup/partner-name", reqs="L2-005 L2-012 " + R_SETUP)
PN_T, PN_L = "What’s your partner’s first name?", "Picks should be fun for both of you, not just the kids."


def pname_body(value="Luca", error="", disabled=False, fid="partner-name", ph="e.g. Luca"):
    return "        " + field(fid, "First name", value, placeholder=ph, error=error, extra=" field--narrow", attrs=' autocomplete="off"', readonly=disabled)


setup_states("setup-partner-name", "partner-name", P("setup-home"), PN_T, PN_L, lambda d=False: pname_body(disabled=d),
             next_href=P("setup-partner-age"),
             invalid=("“Luca Bianchi” is refused: just a first name.", pname_body("Luca Bianchi", "Enter just a first name."), ""),
             empty=("Blank: Continue is disabled until a name is typed.", pname_body("")))

screen("setup-partner-age", "page", "Setup · Partner’s age", ["default", "loading", "error", "invalid", "submitting"],
       route="/setup/partner-age", reqs="L2-005 L2-014 " + R_SETUP, na={"empty": NO_COLLECTION})


def age_body(fid, value, help_text, error="", disabled=False):
    return "        " + field(fid, "Age in years", value, typ="text", help_text="" if error else help_text, error=error, extra=" field--narrow field--age",
                                attrs=' inputmode="numeric" autocomplete="off"', readonly=disabled)


setup_states("setup-partner-age", "partner-age", P("setup-partner-name"), "How old is Luca?", "So picks suit the grown-ups too.",
             lambda d=False: age_body("partner-age", "38", "18 to 120", disabled=d), next_href=P("setup-partner-interests"),
             invalid=("17 is refused with the API’s message.", age_body("partner-age", "17", "18 to 120", "Enter an age from 18 to 120."), ""))

screen("setup-partner-interests", "page", "Setup · Partner’s interests", ["default", "more", "loading", "error", "invalid", "submitting"],
       route="/setup/partner-interests", reqs="L2-005 L2-015 " + R_SETUP, na={"empty": "The catalog always has 15 interests; “none chosen” is the invalid state."})
setup_states("setup-partner-interests", "partner-interests", P("setup-partner-age"), "What does Luca love?", "Interests make picks good. Pick any that fit.",
             lambda d=False: interests_body("Luca", LUCA, disabled=d), next_href=P("setup-child-name"),
             invalid=("No chip pressed: the API answers “Choose an option.”", interests_body("Luca", [], error="Choose an option."), ""),
             extra={"more": ("“More…” pressed: all 15 interests show.",
                             onboard("partner-interests", P("setup-partner-age"), "What does Luca love?", "Interests make picks good. Pick any that fit.",
                                     interests_body("Luca", LUCA, show_all=True), next_href=P("setup-child-name")),
                             note("Cooking and Cycling were chosen earlier, so they show before “More…” too (L2-015.2).", "top: 7rem; right: 1rem;"))})

# ---- children (L2-016) ----------------------------------------------------------
screen("setup-child-name", "page", "Setup · Child’s name", ["default", "next", "household", "empty", "loading", "error", "invalid", "submitting"],
       route="/setup/child1-name", reqs="L2-005 L2-012 L2-016 " + R_SETUP)
CN_L = "We’ll use it in reasons, like “Leo loves dinosaurs”."
setup_states("setup-child-name", "child1-name", P("setup-partner-interests"), "What’s your child’s first name?", CN_L,
             lambda d=False: pname_body("Leo", disabled=d, fid="child1-name", ph="e.g. Leo"), next_href=P("setup-child-age"),
             invalid=("“1234” is refused: just a first name.", pname_body("1234", "Enter just a first name.", fid="child1-name", ph="e.g. Leo"), ""),
             empty=("Blank: Continue is disabled until a name is typed.", pname_body("", fid="child1-name", ph="e.g. Leo")),
             extra={"next": ("The second child: the question says “your next child’s”.",
                             onboard("child2-name", P("setup-child-more"), "What’s your next child’s first name?", CN_L,
                                     pname_body("Ada", fid="child2-name", ph="e.g. Ada"), next_href=P("setup-child-age")), "")})


def household_edit(title: str, body: str, rows: list[tuple[str, str, str]]) -> str:
    """An answer opened from Household: the app shell stays, Household is selected, and
    the related answers sit beside the question from LG and under it below (#22, L2-065)."""
    items = "".join(
        f'<li><a class="row-link" href="{P(target)}"><span class="row-link__text"><span class="row-link__label">{label}</span>'
        f'<span class="row-link__value">{value}</span></span>{icon("chevron-right")}</a></li>'
        for label, value, target in rows)
    return app("household", f'''      <div class="onboard onboard--embedded">
        <div class="onboard__col">
          <nav class="onboard__top" aria-label="Edit">
            <a class="onboard__back" href="{P("household")}" aria-label="Back">{icon("arrow-left")}<span class="onboard__back-label" aria-hidden="true">Back</span></a>
            <span class="onboard__section" aria-current="page">Children</span>
          </nav>
          <div class="onboard__panes">
            <div class="onboard__content">
              <h1 class="question" tabindex="-1">{title}</h1>
              <form id="step" class="question-body" novalidate>
{body}
              </form>
            </div>
            <nav class="related" aria-labelledby="other-answers">
              <h2 id="other-answers">Other answers</h2>
              <ul class="rows">{items}</ul>
              <p class="hint">{icon("info")}Changes apply from tomorrow’s picks.</p>
            </nav>
          </div>
          <footer class="onboard__footer">
            <div class="onboard__bar">
              <button class="btn btn--primary btn--lg" type="submit" form="step" data-mock-href="{P("household")}">Continue</button>
            </div>
          </footer>
        </div>
      </div>''')


add("setup-child-name", "household", "Edit Leo’s name alongside the children’s other answers and shortcuts to the rest of the household.",
    household_edit("What’s your child’s first name?", pname_body("Leo", fid="child1-name", ph="e.g. Leo"), [
        ("How old is Leo?", "8", "setup-child-age"), ("What does Leo love?", ", ".join(LEO), "setup-child-interests"),
        ("Add another child after Leo?", "Yes", "setup-child-more"), ("Child 2’s first name", "Ada", "setup-child-name"),
        ("How old is Ada?", "5", "setup-child-age"), ("What does Ada love?", ", ".join(ADA), "setup-child-interests"),
        ("Add another child after Ada?", "No", "setup-child-more"), ("Who’s at home?", "Me, a partner and kids", "setup-home"),
        ("You", YOU, "setup-name"), ("Partner", "Luca", "setup-partner-name"), ("Faith", "Catholic", "setup-faith"),
        ("Where you live", "Ottawa", "setup-location"), ("Cars", "One", "setup-cars"), ("Travel limit", "25 min", "setup-travel")]),
    note("Continue saves and returns to Household (L2-065). On phones the footer sits above the bottom tabs.", "top: 5rem; right: 1rem;"))

screen("setup-child-age", "page", "Setup · Child’s age", ["default", "loading", "error", "invalid", "submitting"],
       route="/setup/child1-age", reqs="L2-005 L2-014 L2-016 " + R_SETUP, na={"empty": NO_COLLECTION})
setup_states("setup-child-age", "child1-age", P("setup-child-name"), "How old is Leo?", "Ages keep picks safe and suitable.",
             lambda d=False: age_body("child1-age", "8", "0 to 17", disabled=d), next_href=P("setup-child-interests"),
             invalid=("18 is refused with the API’s message.", age_body("child1-age", "18", "0 to 17", "Enter an age from 0 to 17."), ""))

screen("setup-child-interests", "page", "Setup · Child’s interests", ["default", "loading", "error", "invalid", "submitting"],
       route="/setup/child1-interests", reqs="L2-005 L2-015 L2-016 " + R_SETUP, na={"empty": "The catalog always has 15 interests; “none chosen” is the invalid state."})
setup_states("setup-child-interests", "child1-interests", P("setup-child-age"), "What does Leo love?", "Interests make picks good. Pick any that fit.",
             lambda d=False: interests_body("Leo", LEO, disabled=d), next_href=P("setup-child-more"),
             invalid=("No chip pressed: the API answers “Choose an option.”", interests_body("Leo", [], error="Choose an option."), ""))

screen("setup-child-more", "page", "Setup · Another child", ["default", "limit", "loading", "error", "submitting"],
       route="/setup/child1-more", reqs="L2-005 L2-007 L2-016 " + R_SETUP,
       na={"empty": NO_COLLECTION, "invalid": "Yes or No is always selected; at the limit only No is offered."})
setup_states("setup-child-more", "child1-more", P("setup-child-interests"), '<span id="q">Add another child?</span>', "You can add up to 10.",
             lambda d=False: "        " + options("more", ["Yes", "No"], "Yes", disabled=d, cols2=True), next_href=P("setup-child-name", "next"),
             extra={"limit": ("Ten children: only “No” is offered, and why.",
                              onboard("child2-more", P("setup-child-interests"), '<span id="q">Add another child?</span>', "You’ve added 10 children, the most Oggio can plan for.",
                                      "        " + options("more", ["No"], "No", cols2=True), next_href=P("setup-faith")), "")})

# ---- faith (L2-017, L2-018) ---------------------------------------------------------
screen("setup-faith", "page", "Setup · Faith", ["default", "empty", "loading", "error", "submitting"], route="/setup/faith",
       reqs="L2-005 L2-017 L2-018 " + R_SETUP, na={"invalid": "Choices are fixed and the question is optional; Skip is always offered."})
FAITHS = ["Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith"]
FAITH_T = "Does your family follow a faith?"
FAITH_L = "It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional."


def faith_body(picked="Catholic", disabled=False):
    chips = "".join(chip_input("faith", f, f == picked, disabled=disabled) for f in FAITHS)
    return f'''        <fieldset role="radiogroup"><legend class="visually-hidden">Faith</legend><div class="chip-group">{chips}</div></fieldset>
        <p class="hint" style="margin-top: var(--space-6);">{icon("shield")}We never share this, and you can change or remove it any time from Household.</p>'''


def skip(disabled=False):
    return (f'<button class="btn btn--ghost btn--lg" type="button"{" disabled" if disabled else ""}'
            f'{"" if disabled else " data-mock-href=" + chr(34) + P("setup-location") + chr(34)}>Skip this question</button>')


setup_states("setup-faith", "faith", P("setup-child-more"), FAITH_T, FAITH_L, lambda d=False: faith_body(disabled=d),
             next_href=P("setup-location"), secondary=skip,
             empty=("Nothing chosen: Continue is disabled and Skip moves on. Pressing the chosen chip again clears it.", faith_body(None)))

# ---- location (L2-019 – L2-021) -------------------------------------------------------
screen("setup-location", "page", "Setup · Where you live",
       ["default", "empty", "loading", "error", "invalid", "submitting", "locating", "located", "denied", "unsupported", "saved"],
       route="/setup/location", reqs="L2-005 L2-019 L2-020 L2-021 " + R_SETUP)
LOC_T, LOC_L = "Where do you live?", "We only need a rough area to find what’s near. A city or the start of your postal code is plenty."


def loc_body(value="Ottawa", *, error="", geo="idle", disabled=False, placeholder="e.g. Ottawa or K1M"):
    f = field("place", "City or postal code", value, error=error, placeholder=placeholder, attrs=' autocomplete="postal-code"',
              readonly=disabled or geo == "locating")
    if geo == "located":
        g = f'<p class="status-pill" role="status">{icon("check-circle")}Found you near Ottawa</p>'
    elif geo == "locating":
        g = f'<button class="btn btn--tile" type="button" disabled>{icon("loader", "icon spin")}Finding you…</button>'
    elif geo == "unsupported":
        g = f'<p class="hint">{icon("map-pin")}Enter a city or postal code instead.</p>'
    else:
        go = "" if disabled else f' data-mock-href="{P("setup-location", "locating")}"'
        g = f'<button class="btn btn--tile" type="button"{" disabled" if disabled else ""}{go}>{icon("locate")}Use my location</button>'
    denied = (f'<p class="hint" role="alert" style="margin-top: var(--space-3);">{icon("map-pin")}Your browser didn’t share a location. Type your city above instead — it works just as well.</p>'
              if geo == "denied" else "")
    if geo == "unsupported":
        return f'''        {f}
        <div class="or">or</div>
        {g}'''
    return f'''        <div class="place-pick">
          {f}
          <div class="or or--split">or</div>
          {g}
        </div>
        {denied}'''


setup_states("setup-location", "location", P("setup-faith"), LOC_T, LOC_L, lambda d=False: loc_body(disabled=d), next_href=P("setup-cars"),
             invalid=("“Springfield” isn’t a supported place: the API’s message under the field.",
                      loc_body("Springfield", error="Try a supported city, postal code or device location."), ""),
             empty=("Field empty: Continue is disabled.", loc_body("")),
             extra={
                 "locating": ("Waiting for the browser: the button spins and Continue waits.",
                              onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="locating"), disabled=True),
                              note("Gives up after 10 s. A reply that arrives after leaving the question is ignored (L2-007).", "bottom: 8rem; right: 1rem;")),
                 "located": ("Device location rounded to 2 decimals and matched to the nearest catalog place.",
                             onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="located"), next_href=P("setup-cars")), ""),
                 "denied": ("Permission refused or no reply in 10 s: typing still works.",
                            onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="denied"), disabled=True), ""),
                 "unsupported": ("No geolocation in this browser: the button gives way to a hint.",
                                 onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="unsupported"), disabled=True), ""),
                 "saved": ("Revisited after setup: the typed place was discarded, so the field says “Saved location”.",
                           onboard("location", P("household"), LOC_T, LOC_L, loc_body("", placeholder="Saved location"), next_href=P("household")),
                           note("Continue keeps the saved point and returns to Household (L2-065).", "bottom: 8rem; right: 1rem;")),
             })

# ---- cars (L2-022) ---------------------------------------------------------------------------
screen("setup-cars", "page", "Setup · Cars", ["default", "loading", "error", "submitting"], route="/setup/cars",
       reqs="L2-005 L2-022 " + R_SETUP, na={"empty": NO_COLLECTION, "invalid": "One choice is always selected."})
CARS = ["None", "One", "Two or more"]


def cars_body(picked="One", disabled=False):
    # Three cards across the pane from SM, full-width rows on phones (#37).
    return "        " + options("cars", CARS, picked, disabled=disabled, cols3=True)


setup_states("setup-cars", "cars", P("setup-location"), "How do you get about?",
             "So we never pick something you can’t reach, or that has you driving all afternoon.",
             lambda d=False: cars_body(disabled=d), next_href=P("setup-travel"))

# ---- travel (L2-023, L2-024) -----------------------------------------------------------------
screen("setup-travel", "page", "Setup · How far", ["default", "walk", "loading", "error", "submitting"], route="/setup/travel",
       reqs="L2-005 L2-023 L2-024 " + R_SETUP,
       na={"empty": NO_COLLECTION, "invalid": "The slider only offers 5–60 in steps of 5, so the browser cannot send an invalid value."})
TRAVEL_L = "We’ll never pick anything further than this."
# From LG the slider spans the pane, so 20, 30, 40 and 50 minutes are labelled between the ends.
TICKS = "".join(f'<span class="range-field__tick" style="--at: {(t - 5) / 55:.4f}">{t} min</span>' for t in (20, 30, 40, 50))


def travel_body(minutes=25, walk=False, disabled=False):
    label = "Furthest you’ll travel" if walk else "Furthest you’ll drive"
    km = round(((minutes - 4) / 60 * 35) / 1.25)
    helper = (f"We’ll stick to places you can walk to within {minutes} minutes." if walk else
              f"About {km} km each way. We also leave time to get back for your regular plans.")
    return f'''        <div class="range-field">
          <div class="range-field__head"><label class="field__label" for="travel">{label}</label><output class="range-field__value" for="travel" aria-hidden="true">{minutes} min</output></div>
          <input class="range" id="travel" name="travel" type="range" min="5" max="60" step="5" value="{minutes}" aria-valuetext="{minutes} minutes" aria-describedby="travel-help"{" disabled" if disabled else ""}>
          <div class="range-field__ends" aria-hidden="true"><span>Round the corner</span>{TICKS}<span>An hour</span></div>
        </div>
        <p class="well" id="travel-help" style="margin-top: var(--space-6);">{helper}</p>'''


setup_states("setup-travel", "travel", P("setup-cars"), "How far would you go?", TRAVEL_L,
             lambda d=False: travel_body(disabled=d), next_href=P("setup-plans"),
             extra={"walk": ("No car: the label and helper talk about walking.",
                             onboard("travel", P("setup-cars"), "How far would you go?", TRAVEL_L, travel_body(20, walk=True), next_href=P("setup-plans")),
                             note("Arrow keys move 5 minutes and announce the new value (L2-023.5).", "bottom: 8rem; right: 1rem;"))})

# ---- commitments during setup (L2-030) -------------------------------------------------------
screen("setup-plans", "page", "Setup · Weekly plans", ["default", "empty", "loading", "error", "submitting"], route="/setup/commitments",
       reqs="L2-005 L2-025 L2-028 L2-030 " + R_SETUP,
       na={"invalid": "Each plan is checked in its own sheet (dialogs/plan-editor/invalid); Finish has nothing to check."})


def plan_row(p: dict, edit_href: str = "", disabled=False) -> str:
    go = f' data-mock-href="{edit_href}"' if edit_href and not disabled else ""
    place = f'<span>{icon("map-pin")}{p["place"]}</span>' if p["place"] else ""
    return f'''<li class="plan-row">
          <span class="plan-row__when" aria-hidden="true"><span class="plan-row__day">{p["day"]}</span><span class="plan-row__time">{p["from"]}</span></span>
          <div class="plan-row__body">
            <p class="plan-row__title truncate">{p["title"]}</p>
            <p class="plan-row__meta"><span>{p["who"]}</span><span>{icon("clock")}<span class="visually-hidden">{p["dayname"]}, </span>{p["from"]} – {p["until"]}</span>{place}</p>
          </div>
          <button class="btn btn--ghost btn--icon" type="button" aria-label="Change {esc(p["title"])}"{go}{" disabled" if disabled else ""}>{icon("pencil")}</button>
        </li>'''


def sorted_plans(plans):
    return sorted(plans, key=lambda p: (DAY_ORDER.index(p["day"]), p["from"]))


def plans_list(plans, disabled=False, style=""):
    return f'<ul class="rows"{style}>{"".join(plan_row(p, D("plan-editor", "edit"), disabled) for p in sorted_plans(plans))}</ul>'


SP_T, SP_L = "Anything you do every week?", "Lessons, clubs, church. We’ll plan around them, with time to get there and back."


def sp_body(plans, disabled=False):
    lst = plans_list(plans, disabled, ' style="margin-top: 0;"') if plans else ""
    go = "" if disabled else f' data-mock-href="{D("plan-editor")}"'
    return f'''        {lst}
        <button class="btn btn--tile" type="button" style="margin-top: var(--space-4);"{" disabled" if disabled else ""}{go}>{icon("plus")}Add a plan</button>'''


setup_states("setup-plans", "commitments", P("setup-travel"), SP_T, SP_L, lambda d=False: sp_body(PLANS, d), primary="Finish",
             next_href=N("today-toast", "success"),
             empty=None)
add("setup-plans", "empty", "No plans: the main button says so and finishes setup.",
    onboard("commitments", P("setup-travel"), SP_T, SP_L, sp_body([]), primary="No regular plans — finish", next_href=N("today-toast", "success")))
# The common error copy for plans comes from the plans client.
RENDER[("setup-plans", "error")] = (RENDER[("setup-plans", "error")][0], RENDER[("setup-plans", "error")][1].replace(
    "Couldn’t save. Please try again.", "Couldn’t update your plans. Please try again.").replace("Your answer is still here.", "Plans already added are saved."))
RENDER[("setup-plans", "submitting")] = (RENDER[("setup-plans", "submitting")][0], RENDER[("setup-plans", "submitting")][1].replace(">Saving…<", ">Finishing…<"))

# ---- Today (L2-032 – L2-039, L2-048, L2-052, L2-061, L2-062, L2-073, L2-074) ----------------------
screen("today", "page", "Today", ["default", "one", "picks-only", "carousels-loading", "carousels-error", "empty", "loading", "error",
                                  "sample", "rephrasing", "rephrased", "edge"],
       route="/today", reqs="L2-011 L2-032 L2-033 L2-034 L2-035 L2-036 L2-037 L2-039 L2-048 L2-052 L2-061 L2-062 L2-073 L2-074 L2-084 "
                            "L2-125 L2-135 L2-136 L2-137 L2-139 " + R_APP)


def meta(p):
    return (f'<p class="meta"><span>{icon("clock")}<span class="visually-hidden">When: </span>{p["when"]}</span>'
            f'<span>{icon("car")}<span class="visually-hidden">Travel: </span>{p["travel"]}</span>'
            f'<span>{icon("ticket")}<span class="visually-hidden">Price: </span>{p["price"]}</span></p>')


def why(text, extra=""):
    return f'<p class="why">{mark()}<span><span class="visually-hidden">Why it fits: </span>{text}{extra}</span></p>'


def rephrase_btn(state="idle"):
    if state == "busy":
        return f'<button class="btn btn--ghost btn--sm" type="button" aria-busy="true" disabled>{icon("sparkles")}Rephrase on this device</button>'
    return f'<button class="btn btn--ghost btn--sm" type="button" data-mock-href="{P("today", "rephrasing")}">{icon("sparkles")}Rephrase on this device</button>'


def listing(title, primary=True):
    cls = "btn btn--primary btn--lg" if primary else "btn btn--sm"
    return (f'<a class="{cls}" href="{OPL}" target="_blank" rel="noopener noreferrer">See the listing{icon("arrow-up-right")}'
            f'<span class="visually-hidden"> for {title} (opens in a new tab)</span></a>')


def lead_pick(p, *, rephrase="idle", why_text=None, why_extra="", sample=False):
    check = (f'<p class="verified verified--sample">{icon("info")}Sample only</p>' if sample else
             f'<p class="verified">{icon("badge-check")}{p["check"]}</p>')
    link = '<p class="text-caption">Samples have no listing page.</p>' if sample else listing(p["title"])
    return f'''<article class="pick" aria-labelledby="pick-1">
        {art()}
        {meta(p)}
        <h2 class="pick__title" id="pick-1">{p["title"]}</h2>
        <p class="pick__where">{p["where"]}</p>
        {why(why_text or p["why"], why_extra)}
        {check}
        {link}
        {"" if rephrase == "hidden" else "<div>" + rephrase_btn(rephrase) + "</div>"}
        {"" if sample else LICENCE}
      </article>'''


def second_pick(p):
    return f'''<section aria-labelledby="also">
        <h2 class="section-label" id="also">Also good today</h2>
        <article class="pick-mini" aria-labelledby="pick-2">
          <div class="pick-mini__head">
            {art("art--thumb", "leaf")}
            <div>
              <h3 class="pick-mini__title" id="pick-2">{p["title"]}</h3>
              <p class="pick-mini__meta">{p["when"]} · {p["travel"]} · {p["price"]}</p>
              <p class="pick-mini__meta">{p["where"]}</p>
            </div>
          </div>
          {why(p["why"])}
          <div class="cluster cluster--between">
            <p class="verified">{icon("badge-check")}{p["check"]}</p>
            {listing(p["title"], False)}
          </div>
          {LICENCE}
        </article>
      </section>'''


def coming_up():
    days = [("Sun 14", "Sunday songs and stories", "likely"), ("Mon 15", None, None),
            ("Tue 16", "Lego builders", "likely"), ("Wed 17", "Pyjama storytime", "likely")]
    rows = "".join(
        f'<li><span class="coming-up__date">{d}</span><span class="coming-up__pick{"" if t else " coming-up__pick--none"}">{t or "A day at home"}</span>'
        f'{confidence(c) if c else ""}</li>' for d, t, c in days)
    return f'''<section class="coming-up" aria-labelledby="coming-up">
        <h2 class="section-label" id="coming-up">Coming up</h2>
        <ul class="coming-up__list">{rows}</ul>
        <a class="coming-up__more" href="{P("ahead")}">Whole week →</a>
      </section>'''


# ---- Carousels: "Everything else on today" (L2-135 – L2-139) ---------------------------------
# One pool of events that pass today's checks for Maya's household, so every count on the page is real.
# id: (title, venue, start, minutes by car, price, photo, Oggio score or None for "New")
POOL = {
    "picnic": ("Storytelling picnic", "Rideau Hall grounds", "12:00 PM", 4, "Free", "outdoors", 92),
    "icecream": ("Ice cream social", "Beechwood Village", "3:00 PM", 5, "Free", "food", 75),
    "bake": ("Cookie decorating", "Beechwood Village", "12:30 PM", 5, "$6", "food", 74),
    "drum": ("Drum circle in the park", "Strathcona Park", "5:00 PM", 6, "Free", "music", 72),
    "movie": ("Family matinee", "ByTowne Cinema", "2:15 PM", 6, "$9", "music", 78),
    "kite": ("Kite making and flying", "Major’s Hill Park", "1:00 PM", 7, "Free", "outdoors", 87),
    "swim3": ("Learn-to-swim taster", "Champagne Bath", "12:15 PM", 7, "$8", "swim", 81),
    "hockey": ("Ball hockey drop-in", "Sandy Hill Arena", "4:00 PM", 7, "Free", "hockey", 73),
    "birdhouse": ("Paint a birdhouse", "Ottawa School of Art", "2:30 PM", 8, "$12", "crafts", None),
    "concert": ("Family jazz hour", "National Arts Centre", "4:00 PM", 8, "$15", "music", 89),
    "puppet": ("Puppet show: The Three Bears", "Ottawa Little Theatre", "3:00 PM", 8, "$12", "music", 83),
    "faith3": ("Children’s liturgy workshop", "St Joseph’s Parish", "3:00 PM", 8, "Free", "faith", None),
    "swim1": ("Family swim", "Plant Recreation Centre", "1:00 PM", 9, "$6", "swim", 88),
    "choir": ("Children’s choir open rehearsal", "Dominion-Chalmers", "1:00 PM", 9, "Free", "music", 80),
    "faith1": ("Family rosary and picnic", "Notre-Dame Cathedral Basilica", "12:15 PM", 9, "Free", "faith", 78),
    "cook": ("Kids in the kitchen: pizza", "C’est Bon Cooking", "4:30 PM", 9, "$20", "food", 86),
    "chalk": ("Sidewalk chalk festival", "ByWard Market", "12:00 PM", 9, "Free", "crafts", 79),
    "gym": ("Open gym for kids", "Jack Purcell Community Centre", "3:00 PM", 10, "Free", "basketball", 74),
    "busk": ("Buskers on Sparks Street", "Sparks Street", "12:00 PM", 10, "Free", "music", 76),
    "dance": ("Dance party for under-10s", "Ottawa Dance Directive", "11:30 AM", 10, "$8", "toddler", 80),
    "market": ("Farmers’ market kids’ table", "Lansdowne Park", "12:30 PM", 11, "Free", "food", 86),
    "faith2": ("Parish summer fair", "St Patrick’s Basilica", "1:00 PM", 11, "Free", "faith", 85),
    "skate": ("Roller skate afternoon", "Lansdowne skating court", "2:00 PM", 11, "$5", "hockey", 70),
    "dinos": ("Dinosaur gallery tour", "Canadian Museum of Nature", "1:30 PM", 12, "$17", "museum", 93),
    "lego": ("Lego free build", "Sunnyside branch, Ottawa Public Library", "3:30 PM", 12, "Free", "crafts", 82),
    "aviation": ("Paper plane challenge", "Canada Aviation and Space Museum", "1:00 PM", 12, "$10", "museum", 88),
    "swim2": ("Splash pad opening day", "Brewer Park", "11:30 AM", 13, "Free", "swim", 84),
    "clay": ("Clay animals workshop", "Gladstone Clayworks", "2:00 PM", 13, "$14", "crafts", 84),
    "bike": ("Canal-side family bike ride", "Dow’s Lake Pavilion", "2:00 PM", 14, "Free", "outdoors", 79),
    "boat": ("Pedal boats on the canal", "Dow’s Lake Pavilion", "3:00 PM", 14, "$18", "outdoors", 81),
    "farm": ("Meet the lambs", "Canada Agriculture and Food Museum", "12:00 PM", 15, "$13", "outdoors", 91),
    "garden": ("Seed planting for kids", "Central Experimental Farm", "1:30 PM", 15, "Free", "outdoors", 85),
    "hoops": ("Junior hoops clinic", "Carleton University Ravens’ Nest", "12:30 PM", 15, "Check price", "basketball", None),
    "swim5": ("Junior lifeguard try-it", "Dovercourt Recreation Centre", "4:00 PM", 16, "$10", "swim", None),
    "turtle": ("Turtle talk at the pond", "Fletcher Wildlife Garden", "3:00 PM", 16, "Free", "outdoors", None),
    "science": ("Planetarium pop-up", "Canada Science and Technology Museum", "2:00 PM", 17, "$12", "museum", 90),
    "swim4": ("Wave pool family hour", "Splash Wave Pool", "3:30 PM", 19, "$7", "swim", 77),
    "birds": ("Bird walk for beginners", "Mud Lake", "10:45 AM", 21, "Free", "outdoors", 83),
}
CAROUSEL_SHOWN, CAROUSEL_MIN = 10, 3


def _clock(key):
    hour, rest = POOL[key][2].split(":")
    return (int(hour) % 12 + (12 if rest.endswith("PM") else 0)) * 60 + int(rest[:2])


def _by(order, keys):
    return sorted(keys, key=order)


AFTERNOON = _by(_clock, [k for k in POOL if 12 * 60 <= _clock(k) < 17 * 60])
# slug: (title, note, wide, events in the carousel's order). The kind never reaches the family site (L2-140).
CAROUSELS = {
    "this-afternoon": ("This afternoon", "Starts between noon and 5", True, AFTERNOON),
    "leo-swimming": ("Because Leo loves swimming", "", False, ["swim2", "swim3", "swim1", "swim4", "swim5"]),
    "together": ("For Leo and Ada together", "Things Leo (8) and Ada (5) can both do", False,
                 ["picnic", "farm", "kite", "dance", "lego", "aviation", "clay", "chalk", "movie", "icecream", "market", "garden",
                  "puppet", "bake", "science", "swim1", "swim2", "boat", "cook", "skate", "dinos", "bike"]),
    "ada-animals": ("Because Ada loves animals", "", False, ["farm", "birds", "turtle", "clay"]),
    "free": ("Free today", "", False, _by(lambda k: POOL[k][3], [k for k in POOL if POOL[k][4] == "Free"])),
    "sunshine": ("Out in the sunshine", "", False, ["bike", "boat", "garden", "kite", "birds", "picnic"]),
    "faith": ("Because you’re Catholic", "", False, ["faith2", "faith1", "faith3"]),
    "new": ("New on Oggio", "Added in the last 24 hours", False, ["birdhouse", "turtle", "swim5", "hoops", "faith3", "bake", "skate"]),
    "luca-music": ("Because Luca loves live music", "", False, ["concert", "busk", "choir", "drum"]),
    "close": ("Close to home", "15 minutes or less", False, _by(lambda k: POOL[k][3], [k for k in POOL if POOL[k][3] <= 15])),
    "favourites": ("Family favourites", "Oggio score of 85 or more", False,
                   _by(lambda k: -POOL[k][6], [k for k in POOL if (POOL[k][6] or 0) >= 85])),
}
SEE_ALL = {slug: "default" if slug == "this-afternoon" else slug for slug, c in CAROUSELS.items() if len(c[3]) > CAROUSEL_SHOWN}


def event_card(key):
    title, venue, start, minutes, price, photo, value = POOL[key]
    free = price == "Free"
    tier = S.tier_of(value or 0, S.MIN_SOURCES if value else 0)
    line = f"{start} · {minutes} min" + ("" if free else f" · {price}")
    heard = "Oggio score: New" if value is None else f"Oggio score {value}, {S.TIERS[tier][0]}"
    name = esc(f"{title}, {start}, {minutes}-minute drive, {price}, {venue}, {heard} (opens in a new tab)")
    return (f'<a class="event-card" href="{OPL}" target="_blank" rel="noopener noreferrer" aria-label="{name}">'
            f'<span class="event-card__art"><img src="../../assets/carousels/{photo}.jpg" alt="" loading="lazy">'
            + ('<span class="event-card__free">Free</span>' if free else "")
            + f'<span class="event-card__score">{S.badge(value, tier, small=True)}</span></span>'
            f'<span class="event-card__meta">{line}</span>'
            f'<span class="event-card__title">{title}</span><span class="event-card__where">{venue}</span></a>')


def carousel(slug, *, preview=False):
    title, sub, wide, keys = CAROUSELS[slug]
    count = len(keys)
    more = count > CAROUSEL_SHOWN
    link = "#" if preview else P("today-carousel", SEE_ALL.get(slug, "default"))
    every = (f'<a class="carousel__all" href="{link}">All {count}<span class="visually-hidden"> in {title}</span>{icon("chevron-right")}</a>'
             if more else "")
    cards = "".join(f"<li>{event_card(k)}</li>" for k in keys[:CAROUSEL_SHOWN])
    if more:
        cards += (f'<li class="carousel__more"><a href="{link}"><span class="carousel__more-icon">{icon("chevron-right")}</span>'
                  f'<span>See all {count}<span class="visually-hidden"> in {title}</span></span></a></li>')
    return f'''<section class="carousel{" carousel--wide" if wide else ""}" aria-labelledby="c-{slug}">
          <div class="carousel__head">
            <div><h3 class="carousel__title" id="c-{slug}">{title}</h3>{f'<p class="carousel__note">{sub}</p>' if sub else ""}</div>
            <div class="carousel__tools">{every}<span class="carousel__nav">
              <button class="carousel__btn" type="button" data-carousel-scroll="back" aria-label="Scroll {title} back" disabled>{icon("chevron-left")}</button>
              <button class="carousel__btn" type="button" data-carousel-scroll="forward" aria-label="Scroll {title} forward">{icon("chevron-right")}</button>
            </span></div>
          </div>
          <ul class="carousel__track">{cards}</ul>
        </section>'''


def carousel_skeleton(wide=False, n=6):
    cards = ('<li><span class="skeleton skeleton--card"></span><span class="skeleton skeleton--text" style="width: 60%;"></span>'
             '<span class="skeleton skeleton--text"></span></li>') * n
    return (f'<div class="carousel{" carousel--wide" if wide else ""}"><span class="skeleton skeleton--title"></span>'
            f'<ul class="carousel__track">{cards}</ul></div>')


BROWSE_T = '<h2 class="browse__title" id="browse-title">Everything else on today</h2>'


def browse(state="default"):
    if state == "loading":
        return f'''<section class="browse" aria-labelledby="browse-title">
        {BROWSE_T}
        <div aria-label="Finding more for today" aria-busy="true" role="group">
          <div class="browse__rows" aria-hidden="true">{carousel_skeleton(True, 4)}{carousel_skeleton()}{carousel_skeleton()}</div>
          {status("Finding more for today…")}
        </div>
      </section>'''
    if state == "error":
        return f'''<section class="browse" aria-labelledby="browse-title">
        {BROWSE_T}
        <div class="empty empty--compact" role="alert">
          <span class="empty__icon">{icon("wifi-off")}</span>
          <p class="empty__title">We couldn’t load the rest of today.</p>
          <p class="text-muted">Your picks above are fine.</p>
          <button class="btn" type="button" data-mock-href="{P("today", "carousels-loading")}">{icon("refresh")}Try again</button>
        </div>
      </section>'''
    rows = "\n        ".join(carousel(slug) for slug in CAROUSELS)
    return f'''<section class="browse" aria-labelledby="browse-title">
        {BROWSE_T}
        <p class="browse__sub">{len(POOL)} more events within a 25-minute drive</p>
        <div class="browse__rows">
        {rows}
        </div>
        <p class="browse__end"><span>That’s today.</span><a href="{P("ahead")}">See the week ahead</a></p>
        {LICENCE}
      </section>'''


def today_page(title, inner, more=""):
    return app("today", f'''      <div class="page page--wide">
        <p class="kicker only-md">{DATE_XS}</p>
        {title}
        {inner}
        {more}
      </div>''', top_right=f'<span class="app__date">{DATE_XS}</span>')


TWO_T = f'<h1 class="page-title">Two good things today, {YOU}.</h1>'
ONE_T = f'<h1 class="page-title">One good thing today, {YOU}.</h1>'


def today_two(carousels="default", **kw):
    return today_page(TWO_T, f'''<div class="today-grid">
      {lead_pick(PICK_STORY, **kw)}
      <div class="side-col">{second_pick(PICK_DINO)}{coming_up()}</div>
      </div>''', browse(carousels) if carousels else "")


def today_one(p, carousels="", **kw):
    return today_page(ONE_T, f'<div class="today-grid">{lead_pick(p, **kw)}<div class="side-col">{coming_up()}</div></div>',
                      browse(carousels) if carousels else "")


TODAY_DEFAULT = today_two()
add("today", "default", "Two verified picks, Coming up beside them from MD, then “Everything else on today”: eleven carousels of events that passed the same checks.",
    TODAY_DEFAULT,
    note("Carousels come in the order the Oggio team set in Admin. Hand-picked, automatic and personal ones look the same here (L2-140). "
         "Cards open the original listing. From MD the round buttons scroll a carousel.", "top: 5rem; right: 1rem;"))
add("today", "one", "One pick passed today’s checks; the carousels follow it.", today_one(PICK_STORY, "default"))
add("today", "picks-only", "No carousel has three events that qualify: the picks stand alone and the section is absent.", today_two(""))
add("today", "carousels-loading", "The picks are in and usable while the carousels are still on their way.", today_two("loading"),
    note("The carousels are requested after the picks and never hold them up (L2-139, L2-151).", "top: 5rem; right: 1rem;"))
add("today", "carousels-error", "The carousels failed to load: the picks stay, and Try again retries only the carousels.", today_two("error"))
add("today", "empty", "Nothing qualifies: the real number checked, an honest quiet day and tomorrow’s pick.", today_page(
    "", f'''<div class="today-grid">
      <section class="quiet-day" style="margin-top: var(--space-10);">
        {mark("mark--muted")}
        <h1 class="page-title">Nothing worth going out for today.</h1>
        <p>We checked 14 listings within a 25-minute drive. None suited Leo and Ada around Ada’s Ballet. A slow day at home is a fine plan, {YOU}.</p>
        <a class="next-card" href="{P("ahead")}">
          {art("art--thumb art--sm", "leaf")}
          <span class="next-card__text"><span class="next-card__kicker">Tomorrow looks good</span><span class="next-card__title">{TOMORROW["title"]}</span><span class="next-card__why">{TOMORROW["why"]}</span></span>
          {icon("chevron-right")}
        </a>
      </section>
      <div class="side-col">{coming_up()}</div>
      </div>'''))
add("today", "loading", "Placeholder blocks shaped like the picks while today is checked.", today_page(
    '<h1 class="visually-hidden">Today</h1>',
    f'''<section aria-label="Finding today's picks" aria-busy="true">
      <div class="today-grid" aria-hidden="true">
        <div class="stack"><span class="skeleton skeleton--title" style="width: 80%;"></span><span class="skeleton skeleton--art"></span><span class="skeleton skeleton--text" style="width: 50%;"></span><span class="skeleton skeleton--title" style="width: 70%;"></span><span class="skeleton skeleton--text"></span></div>
        <div class="stack only-md"><span class="skeleton skeleton--text" style="width: 40%;"></span><span class="skeleton skeleton--row"></span><span class="skeleton skeleton--text"></span></div>
      </div>
      {status("Checking this morning's listings…")}
      </section>'''))
add("today", "error", "The request failed: the message and Try again, which retries without a reload.", today_page(
    '<h1 class="page-title">Today</h1>',
    page_error("We couldn’t check today’s plans.", "Your household is safe. Usually this is a connection blip.",
               f'<button class="btn btn--primary" type="button" data-mock-href="{P("today", "loading")}">{icon("refresh")}Try again</button>'
               f'<a class="btn" href="{P("ahead")}">See the week ahead</a>')))
SAMPLE = {"title": "Family splash", "when": "10:00 AM – 11:00 AM", "where": "Community pool", "travel": "4 min drive", "price": "Free",
          "why": "Leo loves swimming, a 4-minute drive away.", "check": ""}
add("today", "sample", "Development only: a sample pick labelled “Sample only”, with no listing page.",
    today_page(ONE_T, f'<div class="today-grid">{lead_pick(SAMPLE, sample=True)}</div>'),
    note("Only with Samples=true in Development, for Toronto. Never served elsewhere (L2-052).", "top: 5rem; right: 1rem;"))
add("today", "rephrasing", "Rephrasing on the device: the button is busy; the original reason stays until a reply passes the checks.",
    today_two(rephrase="busy"),
    note("Shown only when the on-device model reports “available”. No reply in 6 s keeps the original and announces “Local wording is unavailable.”", "top: 5rem; right: 1rem;"))
add("today", "rephrased", "The reason reworded on the device, marked as such.", today_two(
    why_text="Ada gets an animal storytime right after her Ballet, a 6-minute drive away.",
    why_extra='<span class="why__note">Reworded on this device</span>'))
EDGE = {"title": "Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team",
        "when": "10:30 AM · end unlisted", "where": "St-Laurent branch, Ottawa Public Library — Community Room B, lower level",
        "travel": "24 min drive", "price": "Check price", "why": "A 24-minute drive that fits your schedule.", "check": "Verified today"}
add("today", "edge", "A long title and venue, an unlisted end time, an unknown price and a reason with no interest match.",
    today_one(EDGE), note("An unlisted end blocks the rest of the day for planning (L2-062).", "top: 5rem; right: 1rem;"))

# ---- See all of a carousel (L2-138) -------------------------------------------------------------
screen("today-carousel", "page", "Today · See all", [*SEE_ALL.values(), "loading", "empty", "error"],
       route="/today/carousels/:slug", opens_from="today", reqs="L2-011 L2-061 L2-125 L2-137 L2-138 L2-140 " + R_APP)
BACK_TODAY = f'<a class="back-link" href="{P("today")}">{icon("arrow-left")}Today</a>'


def see_all(slug, inner=None, count=True):
    title, sub, _, keys = CAROUSELS[slug]
    grid = inner or f'<ul class="event-grid">{"".join(f"<li>{event_card(k)}</li>" for k in keys)}</ul>\n        {LICENCE}'
    return app("today", f'''      <div class="page page--wide">
        {BACK_TODAY}
        <h1 class="page-title">{title}</h1>
        <p class="page-sub">{sub + " · " if sub and count else ""}{f"{len(keys)} events today" if count else sub}</p>
        {grid}
      </div>''', top_right=f'<span class="app__date">{DATE_XS}</span>')


for _slug, _state in SEE_ALL.items():
    add("today-carousel", _state, f"Every event in “{CAROUSELS[_slug][0]}” that passes today’s checks, in the carousel’s order.", see_all(_slug))
add("today-carousel", "loading", "Placeholder cards in the same grid while the events load.", see_all(
    "this-afternoon", f'''<section aria-label="Finding events" aria-busy="true">
          <ul class="event-grid" aria-hidden="true">{('<li><span class="skeleton skeleton--card"></span><span class="skeleton skeleton--text" style="width: 60%;"></span><span class="skeleton skeleton--text"></span></li>') * 10}</ul>
          {status("Finding events…")}
        </section>''', count=False))
add("today-carousel", "empty", "The carousel was paused or ran out of events since Today was opened: an honest dead end with a way back.", app(
    "today", f'''      <div class="page page--wide">
        {BACK_TODAY}
        <div class="empty">
          {mark("mark--muted")}
          <h1 class="empty__title">Nothing left here today.</h1>
          <p class="text-muted">These events have finished or are no longer on. Today has the rest.</p>
          <a class="btn btn--primary" href="{P("today")}">Back to Today</a>
        </div>
      </div>''', top_right=f'<span class="app__date">{DATE_XS}</span>'))
add("today-carousel", "error", "The request failed: the message and Try again, which retries without a reload.", see_all(
    "this-afternoon", page_error("We couldn’t load these events.", "Usually this is a connection blip.",
                                 f'<button class="btn btn--primary" type="button" data-mock-href="{P("today-carousel", "loading")}">{icon("refresh")}Try again</button>'
                                 f'<a class="btn" href="{P("today")}">Back to Today</a>'), count=False))

# ---- Ahead (L2-041 – L2-043, L2-050, L2-053) -------------------------------------------------
screen("ahead", "page", "Ahead", ["default", "month", "outings", "outings-scrolled", "loading", "error", "empty"], route="/ahead",
       reqs="L2-011 L2-040 L2-041 L2-042 L2-043 L2-050 L2-053 L2-110 L2-111 L2-112 " + R_APP)


def range_bar(current: str) -> str:
    def tab(label, state, key):
        cur = ' aria-current="page"' if key == current else ""
        return f'<a class="seg__item" href="{P("ahead", state)}"{cur}>{label}</a>'
    return f'''<div class="range-bar">
        <nav class="seg" aria-label="Range">{tab("Next 7 days", "default", "week")}{tab("Next 30 days", "month", "month")}</nav>
        <button class="btn btn--ghost btn--sm" type="button" data-mock-href="{D("how-sure")}">{icon("info")}How sure?</button>
      </div>'''


EXPLAIN = [("verified", "The organiser’s listing was checked again today and it fits everyone’s plans."),
           ("likely", "Listed recently and a good fit, but not yet checked again for that day."),
           ("early", "An early look from listings further out. Expect it to change.")]


def sure_side() -> str:
    """The confidence key beside the week from XL (L2-043); the How sure? dialog covers smaller screens."""
    levels = "".join(f"<div><dt>{confidence(c)}</dt><dd>{t}</dd></div>" for c, t in EXPLAIN)
    return f'''<aside class="sure" aria-labelledby="sure-title">
          <h2 class="sure__title" id="sure-title">How sure are we?</h2>
          <p class="sure__lead">Picks firm up as the day gets closer. Today’s are always checked that morning.</p>
          <dl class="sure__levels">{levels}</dl>
        </aside>'''


def ahead(inner, current="week", legend=True):
    if current == "month":
        return app("ahead", f'''      <div class="page">
        <h1 class="page-title">Coming up</h1>
        {range_bar(current)}
        {inner}
      </div>''')
    body = f'''<div class="page-grid">
        <div class="page-grid__main">{inner}</div>
        {sure_side()}
      </div>''' if legend else inner
    return app("ahead", f'''      <div class="page page--wide">
        <h1 class="page-title">Coming up</h1>
        {range_bar(current)}
        {body}
      </div>''')


def week_list():
    items = []
    for name, date, pick, conf, after in WEEK:
        p = f'<span class="day__pick">{pick}</span>' if pick else '<span class="day__pick day__pick--none">A day at home</span><span class="day__note">Nothing fits yet</span>'
        tags = (confidence(conf) if conf else "") + (f'<span class="tag">{icon("repeat")}{after}</span>' if after else "")
        cls = "day" if pick else "day day--none"
        items.append(f'''<li class="{cls}"><div class="day__row"><span><span class="day__name">{name}</span><span class="day__date">{date}</span></span>
          <span>{p}{f'<span class="day__tags">{tags}</span>' if tags else ""}</span></div></li>''')
    return f'<ol class="days">{"".join(items)}</ol>'


AHEAD_DEFAULT = ahead(week_list())
add("ahead", "default", "The next seven days: a pick or “A day at home”, how sure we are, and the plan it follows.", AHEAD_DEFAULT)


def month_view():
    levels = []
    for i in range(30):
        if i == 0:
            c = "verified"
        elif i < 4:
            c = None if i == 2 else "likely"
        elif i < 7:
            c = "likely" if i == 4 else ("early" if i == 6 else None)
        else:
            c = None if i % 3 == 0 else "early"
        levels.append(c)
    cells = ['<span class="cal__dow" aria-hidden="true">' + d + "</span>" for d in "MTWTFSS"]
    cells += ['<span aria-hidden="true"></span>'] * 5
    selected = 6
    names = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"]
    for i, c in enumerate(levels):
        day = 13 + i
        month, n = ("June", day) if day <= 30 else ("July", day - 30)
        label = f'{names[i % 7]} {n} {month}: {CONF_LABEL[c] if c else "No picks"}'
        dot = f'<span class="cal__dot cal__dot--{c}" aria-hidden="true"></span>' if c else '<span class="cal__dot" aria-hidden="true"></span>'
        cells.append(f'<button class="cal__day" type="button" aria-pressed="{"true" if i == selected else "false"}" aria-label="{label}">{n}{dot}</button>')
    return f'''<p class="month-intro">An early look. Most of these will change as organisers publish and confirm.</p>
        <div class="month-layout">
          <div>
            <div class="cal" role="group" aria-label="13 June to 12 July">{"".join(cells)}</div>
            <div class="legend"><span><span class="cal__dot cal__dot--verified" aria-hidden="true"></span>Verified</span><span><span class="cal__dot cal__dot--likely" aria-hidden="true"></span>Likely</span><span><span class="cal__dot cal__dot--early" aria-hidden="true"></span>Early look</span></div>
          </div>
          <section class="day-panel" aria-live="polite" aria-labelledby="day-panel-date">
            <h2 class="day-panel__date" id="day-panel-date">Friday 19 June</h2>
            <p class="day-panel__pick">Family movie night, Main branch</p>
            {confidence("early")}
          </section>
        </div>
        <p class="mock-note" style="position: static; margin-top: var(--space-6); max-width: none;">A day with no pick shows “Nothing yet — we’ll keep looking.” in the panel.</p>'''


add("ahead", "month", "Thirty days on a Monday-first grid with a dot per day, a key, and details for the chosen day.", ahead(month_view(), "month"))
OUTINGS = [
    ("Sat, Jun 13", "Free", "Family splash", "10:00 am – 11:00 am", "Plant Recreation Centre · 4 min drive", "All ages"),
    ("Sat, Jun 13", "$12", "Dinosaur dig workshop", "1:30 pm – 3:00 pm", "Canadian Museum of Nature · 14 min drive", "Ages 6–10"),
    ("Sat, Jun 13", "Check price", "Saturday drop-in: build, paint and tell stories", "10:30 am · end unlisted", "St-Laurent branch, Ottawa Public Library · 24 min drive", "Ages 4–12"),
    ("Sun, Jun 14", "Free", "Animal tales storytime", "11:00 am – 11:45 am", "Rideau branch · 6 min drive", "Ages 3–6"),
    ("Sun, Jun 14", "Free", "Leisure skate", "1:00 pm – 2:30 pm", "Minto Skating Centre · 12 min drive", "All ages"),
    ("Sun, Jun 14", "$8", "Junior painting studio", "2:00 pm – 3:30 pm", "Arts Court · 9 min drive", "Ages 5–9"),
    ("Mon, Jun 15", "Free", "Lego club", "4:00 pm – 5:00 pm", "Main branch · 8 min drive", "Ages 6–12"),
    ("Mon, Jun 15", "Free", "Walking/running track", "6:30 pm – 7:30 pm", "Jim Durrell Complex · 17 min drive", "Ages 13+"),
    ("Tue, Jun 16", "$5", "Family dance party", "6:00 pm – 7:00 pm", "Routhier Community Centre · 7 min drive", "All ages"),
]


def outing_card(o, n, total):
    day, price, title, when, where, ages = o
    free = ' class="event__free"' if price == "Free" else ""
    return f'''<li aria-posinset="{n}" aria-setsize="{total}"><article class="event" aria-label="{title}">
            <p class="event__when"><time>{day}</time><span{free}>{price}</span></p>
            <h3 class="event__title">{title}</h3>
            <p class="meta"><span>{icon("clock")}{when}</span></p>
            <p class="meta"><span>{icon("map-pin")}{where}</span></p>
            <p class="text-caption">{ages}</p>
            <div class="event__foot"><p class="verified">{icon("badge-check")}Verified today</p>{listing(title, primary=False)}</div>
            {LICENCE}
          </article></li>'''


def outings_view(first: int, above: int, below: int) -> str:
    """Find outings with 196 matches: only rows near the screen hold cards (L2-112)."""
    total = 196
    cards = "".join(outing_card(OUTINGS[i % len(OUTINGS)], first + i, total) for i in range(9 if first == 1 else 6))
    top = (f'<li class="outings__reserved" aria-hidden="true" style="height: {above}px;">Rows 1–{(first - 1) // 3} reserved · not in the page</li>' if above else "")
    bottom = f'<li class="outings__reserved" aria-hidden="true" style="height: {below}px;">Rows {(first + (8 if first == 1 else 5)) // 3 + 1}–66 reserved · not in the page</li>'
    return f'''<h2 style="margin-top: var(--space-8); font: var(--text-h2);">Find outings</h2>
        <p class="text-caption">Fits your plans and a 25 min drive. Check the listing for tickets and age limits.</p>
        <search class="panel panel--sm" aria-label="Find outings" style="margin-top: var(--space-4);">
          <div class="field"><label class="field__label" for="q">Search outings</label>
            <input class="input" id="q" type="search" placeholder="Activity, venue or day" autocomplete="off"></div>
          <p class="text-caption" style="margin-top: var(--space-2);">Search stays on this device. Try “tomorrow after 3 pm”.</p>
        </search>
        <p style="margin-top: var(--space-5);"><strong>196 outings</strong></p>
        <ol class="outings" aria-label="Outing results">{top}{cards}{bottom}</ol>'''


add("ahead", "outings", "Find outings: every match in one virtually scrolled list. No Show more button; rows below the screen are reserved space.",
    ahead(outings_view(1, 0, 2400), legend=False),
    note("Virtual scroll (L2-112): cards render for the rows on screen plus one screen above and below. The dashed blocks are reserved height, shown only in the mock; in the product they are empty padding. Each item announces “n of 196”.", "top: 5rem; right: 1rem;"))
add("ahead", "outings-scrolled", "Find outings scrolled to the middle: rows above and below are reserved, the scrollbar still covers all 196 matches.",
    ahead(outings_view(97, 1800, 1400), legend=False),
    note("Scrolled to item 97 of 196. A focused card stays in the page even when scrolled away, so keyboard focus is never lost. Tab past the last rendered card scrolls the next one in.", "top: 5rem; right: 1rem;"))
add("ahead", "loading", "Placeholder rows shaped like the week list.", ahead(
    '<ol class="days" aria-hidden="true">' + "".join(
        '<li style="padding: var(--space-4) 0;"><span class="skeleton skeleton--text" style="width: 30%;"></span><span class="skeleton skeleton--text" style="width: 75%;"></span></li>' for _ in range(5))
    + "</ol>" + status("Checking the forecast…"), legend=False))
add("ahead", "error", "The forecast failed: the switch stays; retry or go back to Today.", ahead(
    page_error("We couldn’t load the forecast.", "Today’s picks still work. Try again in a moment.",
               f'<button class="btn btn--primary" type="button" data-mock-href="{P("ahead", "loading")}">{icon("refresh")}Try again</button>'
               f'<a class="btn" href="{P("today")}">Back to Today</a>'), legend=False))
add("ahead", "empty", "No day has a pick yet: seven “A day at home” rows would hide why, so say it once.", ahead(
    f'''<div class="empty-card" style="margin-top: var(--space-8);">
        <h2 class="empty-card__title">Nothing fits yet</h2>
        <p>We only read approved public calendars, and none list anything that suits your family in the next 7 days. We check again every morning.</p>
        <a class="btn" href="{P("household")}">Review your household</a>
      </div>'''))

# ---- Plans (L2-027 – L2-031) -------------------------------------------------------------------
screen("plans", "page", "Plans", ["default", "loading", "empty", "error", "limit"], route="/plans",
       reqs="L2-025 L2-026 L2-027 L2-028 L2-029 L2-031 " + R_APP)


def plans_page(inner, *, add_disabled=False, sub_extra=""):
    btn = (f'<button class="btn btn--primary" type="button" disabled aria-describedby="limit">{icon("plus")}Add</button>' if add_disabled else
           f'<button class="btn btn--primary" type="button" data-mock-href="{D("plan-editor")}">{icon("plus")}Add<span class="visually-hidden"> a weekly plan</span></button>')
    return app("plans", f'''      <div class="page page--plans">
        <div class="page-head">
          <div>
            <h1 class="page-title">Every week</h1>
            <p class="page-sub">Picks always leave room for these.</p>
          </div>
          {btn}
        </div>
        {sub_extra}
        {inner}
      </div>''')


PLANS_DEFAULT = plans_page(plans_list(PLANS))
add("plans", "default", "Three weekly plans, Monday to Sunday, each with a Change button.", PLANS_DEFAULT)
add("plans", "loading", "Placeholder rows while plans load.", plans_page(
    '<ul class="rows" aria-hidden="true">' + "".join(
        '<li class="plan-row"><span class="skeleton skeleton--row" style="width: 3.5rem;"></span><span style="flex: 1;"><span class="skeleton skeleton--text" style="width: 40%;"></span><span class="skeleton skeleton--text" style="width: 70%;"></span></span></li>' for _ in range(3))
    + "</ul>" + status("Loading your plans…")))
add("plans", "empty", "No plans yet: what they’re for and one way to add the first.", plans_page(
    f'''<div class="empty-card" style="margin-top: var(--space-10);">
        <h2 class="empty-card__title">No regular plans</h2>
        <p>Add lessons, clubs or services and we’ll pick around them, travel included.</p>
        <button class="btn" type="button" data-mock-href="{D("plan-editor")}">{icon("plus")}Add a plan</button>
      </div>'''))
add("plans", "error", "Loading failed: saved plans still shape picks; retry.", plans_page(
    page_error("Couldn’t update your plans. Please try again.", "Your saved plans are safe and picks still work around them.",
               f'<button class="btn btn--primary" type="button" data-mock-href="{P("plans", "loading")}">{icon("refresh")}Try again</button>')))
add("plans", "limit", "Thirty plans: Add is disabled and says why.", plans_page(
    plans_list(PLANS + more_plans(27)), add_disabled=True,
    sub_extra=f'<p class="hint" id="limit" style="margin-top: var(--space-4);">{icon("info")}You can keep up to 30 weekly plans.</p>'))

# ---- Household (L2-064 – L2-066) ---------------------------------------------------------------
screen("household", "page", "Household", ["default", "loading", "error", "edge"], route="/household",
       reqs="L2-018 L2-064 L2-065 L2-066 L2-072 L2-219 " + R_APP,
       na={"empty": "A finished household always has at least you; before that the setup gate applies (L2-011)."})


def household_page(rows, household=HOUSEHOLD_LINE):
    items = "".join(
        f'<li><a class="row-link" href="{P(target, "household" if target == "setup-child-name" else "default")}"><span class="row-link__text"><span class="row-link__label">{label}</span>'
        f'<span class="row-link__value truncate">{value}</span></span>{icon("chevron-right")}</a></li>'
        for label, value, target in rows)
    return app("household", f'''      <div class="page page--wide">
        <h1 class="page-title">Your household</h1>
        <p class="page-sub">Change an answer and tomorrow's picks follow.</p>
        <div class="answers-layout">
          <ul class="rows" aria-label="Your answers">{items}</ul>
          <div class="answers-side">
            <section class="appearance-section" aria-labelledby="appearance">
              <h2 id="appearance">Appearance</h2>
              <p>Auto follows this device’s setting.</p>
              {appearance()}
            </section>
            <section class="data-section" aria-labelledby="data">
              <h2 id="data">Your data</h2>
              <p>There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.</p>
              <button class="btn btn--danger-quiet" type="button" data-mock-href="{D("delete-household")}">{icon("trash")}Delete everything</button>
            </section>
          </div>
        </div>
      </div>''', household=household)


HH_ROWS = [("You", YOU, "setup-name"), ("Partner", "Luca, 38 · Live music, Cooking, Cycling", "setup-partner-name"),
           ("Children", "Leo, 8 · Ada, 5", "setup-child-name"), ("Faith", "Catholic", "setup-faith"),
           ("Where you live", "Ottawa", "setup-location"), ("Getting about", "One car · up to 25 min", "setup-cars")]
HH_DEFAULT = household_page(HH_ROWS)
add("household", "default", "Each answer opens its question. From LG, Appearance and Your data sit beside the answers.", HH_DEFAULT,
    note("After an edit, Continue returns here with the new value (L2-065). Where you live opens the “Saved location” state.", "top: 5rem; right: 1rem;"))
add("household", "loading", "Placeholder rows while answers load.", app("household", '''      <div class="page">
        <h1 class="page-title">Your household</h1>
        <p class="page-sub">Change an answer and tomorrow's picks follow.</p>
        <ul class="rows" aria-hidden="true">''' + "".join(
    '<li style="padding: var(--space-4) 0;"><span class="skeleton skeleton--text" style="width: 25%;"></span><span class="skeleton skeleton--text" style="width: 60%;"></span></li>' for _ in range(6))
    + "</ul>" + status("Loading your answers…") + "</div>"))
add("household", "error", "Answers failed to load; deleting still works.", app("household", f'''      <div class="page">
        <h1 class="page-title">Your household</h1>
        {page_error("Couldn’t load your answers.", "Nothing has changed. Try again, or delete everything if that’s what you came to do.",
                    f'<button class="btn btn--primary" type="button" data-mock-href="{P("household", "loading")}">{icon("refresh")}Try again</button>'
                    f'<button class="btn btn--danger-quiet" type="button" data-mock-href="{D("delete-household")}">{icon("trash")}Delete everything</button>')}
      </div>'''))
add("household", "edge", "One person on foot, faith skipped, a very long name: optional rows disappear.", household_page(
    [("You", "Anastasia-Marguerite", "setup-name"), ("Faith", "Not shared", "setup-faith"),
     ("Where you live", "Toronto", "setup-location"), ("Getting about", "No car · up to 20 min", "setup-cars")],
    household="Anastasia-Marguerite’s household&nbsp;· Toronto"))

# ---- Unavailable (L2-077) ----------------------------------------------------------------------
screen("unavailable", "page", "Unavailable", ["default"], route="/unavailable", reqs="L2-076 L2-077 L2-078 L2-085",
       na={"loading": "Static page shown after opening the household failed; nothing loads.",
           "empty": "No collection.", "error": "This page is the error state for opening the app."})
add("unavailable", "default", "Opening the household failed: the welcome layout, centred like Welcome, with the message and Try again as the main button (#45).", welcome(
    '<h1 class="welcome__title">We couldn’t load your family’s plans.</h1><p class="welcome__lead">Check your connection and try again.</p>',
    f'<a class="btn btn--primary btn--lg btn--block" href="{P("welcome", "loading")}">{icon("refresh")}Try again</a>',
    sample=False))

# ==========================================================================
# DIALOGS
# ==========================================================================


def dialog(title: str, body: str, footer: str, *, under: str, close_href: str, desc: str = "", sm: bool = False,
           alert: bool = False, top: str = "", stack: bool = False, busy: bool = False) -> str:
    role = "alertdialog" if alert else "dialog"
    d = ' aria-describedby="dlg-desc"' if desc else ""
    desc_html = f'<p class="dialog__desc" id="dlg-desc">{desc}</p>' if desc else ""
    esc_attr = "" if busy else f' data-dismiss-on-escape data-dismiss-href="{close_href}"'
    close = (f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close" disabled>{icon("x")}</button>' if busy else
             f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close" data-mock-href="{close_href}">{icon("x")}</button>')
    return f'''{inert(under)}
<div class="backdrop"></div>
<div class="dialog" role="{role}" aria-modal="true" aria-labelledby="dlg-title"{d}{esc_attr}>
  <div class="dialog__panel{" dialog__panel--sm" if sm else ""}">
    <div class="dialog__header">
      <h2 class="dialog__title" id="dlg-title">{title}</h2>
      {close}
    </div>
    <div class="dialog__body">{top}{desc_html}{body}</div>
    <div class="dialog__footer{" dialog__footer--stack" if stack else ""}">{footer}</div>
  </div>
</div>'''


def failed(msg: str, extra: str) -> str:
    return (f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}<div class="alert__body">'
            f'<p class="alert__title">{msg}</p><p>{extra}</p></div></div>')


# ---- Plan editor (L2-025, L2-028, L2-029) ----------------------------------------------------
screen("plan-editor", "dialog", "Add or change a plan", ["default", "edit", "busy", "invalid", "failed"], opens_from="plans",
       reqs="L2-025 L2-026 L2-028 L2-029 L2-049 " + R_DIALOG)
PEOPLE = ["Maya", "Luca", "Leo", "Ada", "Everyone"]
DAYS_SHORT = [("Mo", "Monday"), ("Tu", "Tuesday"), ("We", "Wednesday"), ("Th", "Thursday"), ("Fr", "Friday"), ("Sa", "Saturday"), ("Su", "Sunday")]


def plan_form(title="", who="Maya", day="Saturday", start="10:00", end="11:00", place="", *, disabled=False, autofocus=False, invalid=False):
    who_chips = "".join(chip_input("who", p, p == who, disabled=disabled) for p in PEOPLE)
    day_chips = "".join(
        f'<label class="chip"><input type="radio" name="day" value="{full}" aria-label="{full}"{" checked" if full == day else ""}{" disabled" if disabled else ""}>{short}</label>'
        for short, full in DAYS_SHORT)
    af = " autofocus" if autofocus else ""
    inv = ' aria-invalid="true" aria-describedby="plan-error"' if invalid else ""
    return f'''<form id="plan" class="stack stack--lg" novalidate>
      {field("plan-title", "What is it?", title, placeholder="Swimming lesson, church, soccer…", attrs=' autocomplete="off" maxlength="60"' + af, readonly=disabled)}
      <fieldset role="radiogroup"><legend>Who goes</legend><div class="chip-group">{who_chips}</div></fieldset>
      <fieldset role="radiogroup"><legend>Every</legend><div class="weekday-grid">{day_chips}</div></fieldset>
      <div class="time-grid">{field("plan-start", "From", start, typ="time", readonly=disabled, attrs=inv)}{field("plan-end", "Until", end, typ="time", readonly=disabled, attrs=inv)}</div>
      {field("plan-place", 'Where <span class="optional">(optional)</span>', place, placeholder="So we can allow for travel", attrs=' maxlength="80"', readonly=disabled)}
    </form>'''


CLOSE_PLANS = P("plans")
add("plan-editor", "default", "Add a weekly plan: a bottom sheet on phones; What is focused; Add plan waits for it.", dialog(
    "Add a regular plan", plan_form(autofocus=True),
    '<button class="btn btn--primary btn--lg" type="submit" form="plan" disabled>Add plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True),
    note("Defaults: Who goes = Maya (the first name), Every = Sa, 10:00–11:00 (L2-025.1). Add plan enables once What has text.", "top: 4.5rem; right: 1rem;"))
add("plan-editor", "edit", "Change Swimming: filled in, Save changes, and Remove this plan.", dialog(
    "Change plan", plan_form("Swimming", "Leo", "Tuesday", "16:00", "17:00", "Plant Recreation Centre"),
    f'<button class="btn btn--primary btn--lg" type="submit" form="plan" data-mock-href="{N("plan-toast", "info")}">Save changes</button>'
    f'<button class="btn btn--ghost btn--lg" type="button" style="color: var(--color-danger-fg);" data-mock-href="{D("remove-plan")}">{icon("trash")}Remove this plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True),
    note("During setup, Remove this plan removes it straight away, without the confirm (L2-028.4).", "top: 4.5rem; right: 1rem;"))
add("plan-editor", "busy", "Adding: one request only; the form is read-only.", dialog(
    "Add a regular plan", plan_form("Ballet", "Ada", "Saturday", "09:00", "10:00", "Studio Mouvement, New Edinburgh", disabled=True),
    '<button class="btn btn--primary btn--lg" type="submit" form="plan" aria-busy="true" disabled>Adding plan…</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True, busy=True))
add("plan-editor", "invalid", "Until is before From: the API’s message at the top, the times marked, nothing lost.", dialog(
    "Add a regular plan", plan_form("Ballet", "Ada", "Saturday", "10:00", "09:00", invalid=True),
    f'<button class="btn btn--primary btn--lg" type="submit" form="plan" data-mock-href="{N("plan-toast", "success")}">Add plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True,
    top=(f'<div class="alert alert--danger" role="alert" id="plan-error" tabindex="-1" autofocus>{icon("alert-circle")}<div class="alert__body">'
         '<p class="alert__title">Enter an activity, weekday and an end time after the start.</p></div></div>')))
add("plan-editor", "failed", "The save didn’t reach the server: the message at the top and every field kept.", dialog(
    "Add a regular plan", plan_form("Ballet", "Ada", "Saturday", "09:00", "10:00", "Studio Mouvement, New Edinburgh"),
    '<button class="btn btn--primary btn--lg" type="submit" form="plan">Add plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True,
    top=failed("Couldn’t update your plans. Please try again.", "Your plan is still here.")))

# ---- Remove plan (L2-028) ------------------------------------------------------------------------
screen("remove-plan", "dialog", "Remove plan", ["default", "busy", "failed"], opens_from="plans",
       reqs="L2-028 " + R_DIALOG, na={"invalid": "A confirmation with no inputs."})
RM_DESC = "Leo’s Tue 16:00 slot will be free for picks again."
add("remove-plan", "default", "Confirm removing Swimming; Keep it is focused.", dialog(
    "Remove Swimming?", "",
    f'<button class="btn" type="button" autofocus data-mock-href="{CLOSE_PLANS}">Keep it</button>'
    f'<button class="btn btn--danger" type="button" data-mock-href="{N("plan-toast", "with-action")}">Remove plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, desc=RM_DESC, sm=True, alert=True))
add("remove-plan", "busy", "Removing: both buttons disabled; Escape waits.", dialog(
    "Remove Swimming?", "",
    '<button class="btn" type="button" disabled>Keep it</button><button class="btn btn--danger" type="button" aria-busy="true" disabled>Remove plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, desc=RM_DESC, sm=True, alert=True, busy=True))
add("remove-plan", "failed", "Removing failed: Swimming is still saved.", dialog(
    "Remove Swimming?", "",
    f'<button class="btn" type="button" data-mock-href="{CLOSE_PLANS}">Keep it</button><button class="btn btn--danger" type="button" autofocus>Remove plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, desc=RM_DESC, sm=True, alert=True,
    top=failed("Couldn’t update your plans. Please try again.", "Swimming is still saved.")))

# ---- Delete household (L2-070, L2-071) -------------------------------------------------------------
screen("delete-household", "dialog", "Delete household", ["default", "busy", "failed"], opens_from="household",
       reqs="L2-070 L2-071 L2-219 " + R_DIALOG, na={"invalid": "A confirmation with no inputs; the red, named button is the friction."})
DEL_DESC = ("This erases Maya, Luca, Leo and Ada, your weekly plans, your location and every pick we’ve made. "
            "You can’t undo it — you’d start again from the first question.")
CLOSE_HH = P("household")
add("delete-household", "default", "Confirm deleting everything; Cancel is focused, the red button names the action.", dialog(
    "Delete your household?", "",
    f'<button class="btn" type="button" autofocus data-mock-href="{CLOSE_HH}">Cancel</button>'
    f'<button class="btn btn--danger" type="button" data-mock-href="{D("delete-household", "busy")}">Delete everything</button>',
    under=HH_DEFAULT, close_href=CLOSE_HH, desc=DEL_DESC, sm=True, alert=True))
add("delete-household", "busy", "Deleting…: both buttons disabled; Escape and outside clicks do nothing.", dialog(
    "Delete your household?", "",
    f'<button class="btn" type="button" disabled>Cancel</button><button class="btn btn--danger" type="button" disabled data-mock-href="{P("welcome", "deleted")}">Deleting…</button>',
    under=HH_DEFAULT, close_href=CLOSE_HH, desc=DEL_DESC, sm=True, alert=True, busy=True),
    note("On success the cookie and drafts are cleared and Welcome shows the deleted state (pages/welcome/deleted).", "top: 4.5rem; right: 1rem;"))
add("delete-household", "failed", "Deleting failed: the household remains; try again.", dialog(
    "Delete your household?", "",
    f'<button class="btn" type="button" data-mock-href="{CLOSE_HH}">Cancel</button><button class="btn btn--danger" type="button" autofocus>Delete everything</button>',
    under=HH_DEFAULT, close_href=CLOSE_HH, desc=DEL_DESC, sm=True, alert=True,
    top=failed("Couldn’t delete. Please try again.", "Nothing was erased.")))

# ---- How sure (L2-043) ---------------------------------------------------------------------------
screen("how-sure", "dialog", "How sure are we?", ["default"], opens_from="ahead", reqs="L2-043 " + R_DIALOG,
       na={"busy": "Read-only explainer; it performs no action.", "invalid": "No inputs."})
add("how-sure", "default", "What Verified, Likely and Early look mean: slides up on phones, centred from MD.", dialog(
    "How sure are we?",
    '<ul class="explain">' + "".join(f"<li>{confidence(c)}<span>{t}</span></li>" for c, t in EXPLAIN) + "</ul>",
    f'<button class="btn btn--primary btn--lg" type="button" autofocus data-mock-href="{P("ahead")}">Got it</button>',
    under=AHEAD_DEFAULT, close_href=P("ahead"), desc="Picks firm up as the day gets closer. Today’s are always checked that morning.", stack=True))

# ==========================================================================
# NOTIFICATIONS
# ==========================================================================
screen("today-toast", "notification", "Today message", ["success", "info", "warning"], opens_from="today",
       reqs="L2-029 L2-030 L2-038 L2-074 " + R_MSG,
       na={"danger": "Today’s failures are shown in the page with Try again (pages/today/error), never as a passing message."})
add("today-toast", "success", "Setup just finished: the welcome message with OK; it doesn’t come back on reload.",
    TODAY_DEFAULT + toast_region(toast("success", f"You're all set, {YOU}. Here's today.", "OK", P("today"))),
    note("Sits 96 px above the bottom on phones; 32 px and at most 448 px wide from MD.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "info", "A plan changed since Today was last shown.",
    TODAY_DEFAULT + toast_region(toast("info", "Picks updated around your plans.", "See week", P("ahead"), "repeat")),
    note("Closes after 4.5 s without interaction; announced politely.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "warning", "On-device rephrasing gave up: the standard wording stays.",
    TODAY_DEFAULT + toast_region(toast("warning", "Local wording is unavailable.")),
    note("Shown when the device model is missing, slow (6 s) or its reply fails the checks (L2-074).", "bottom: 10rem; right: 1rem;"))

screen("plan-toast", "notification", "Plan message", ["success", "info", "with-action", "stacked"], opens_from="plans",
       reqs="L2-028 L2-029 " + R_MSG,
       na={"warning": "No plan outcome is partial: a plan is saved or it isn’t.",
           "danger": "Plan failures stay inside the sheet or confirm so nothing typed is lost (dialogs/plan-editor/failed, dialogs/remove-plan/failed)."})
WITH_BALLET = plans_page(plans_list(PLANS))
add("plan-toast", "success", "Plan added, with See week.",
    WITH_BALLET + toast_region(toast("success", "Plan added. Picks now work around Ballet.", "See week", P("ahead"))),
    note("Closes after 4.5 s without interaction; announced politely (L2-029.3).", "bottom: 10rem; right: 1rem;"))
add("plan-toast", "info", "Plan changed, with See week.",
    PLANS_DEFAULT + toast_region(toast("info", "Plan changed. Picks now work around Swimming.", "See week", P("ahead"), "repeat")))
WITHOUT_SWIM = plans_page(plans_list([PLANS[1], PLANS[2]]))
add("plan-toast", "with-action", "Swimming removed, with Undo for 4.5 s.",
    WITHOUT_SWIM + toast_region(toast("success", "Swimming removed. Picks can use that time again.", "Undo", P("plans"), "trash")),
    note("Undo recreates the plan with the same fields (L2-028.3).", "bottom: 10rem; right: 1rem;"))
add("plan-toast", "stacked", "Two quick changes: newest at the bottom; each closes on its own.",
    plans_page(plans_list([PLANS[1], PLANS[2], dict(PLANS[0], title="Swim team", day="Sat", dayname="Saturday", **{"from": "07:00", "until": "08:30"})])) + toast_region(
        toast("success", "Swimming removed. Picks can use that time again.", "Undo", P("plans"), "trash"),
        toast("success", "Plan added. Picks now work around Swim team.", "See week", P("ahead"))))


# ==========================================================================
# Write
# ==========================================================================
def main() -> None:
    import re
    import admin
    admin.register(screen, add, ICONS, icon, wordmark, appearance, dialog, toast_region, toast)
    import score
    score.register(screen, add, icon, wordmark)
    import auth
    auth.register(screen, add, icon, wordmark, P, FEATURED, esc, note)
    import account
    account.register(globals())
    for sub in FOLDER.values():
        folder = ROOT / sub
        if folder.exists():
            for f in folder.rglob("*.html"):
                f.unlink()
            for d in sorted(folder.glob("*"), reverse=True):
                if d.is_dir() and not any(d.iterdir()):
                    d.rmdir()
    missing = [f"{sid}/{st}" for sid, s in SCREENS.items() for st in s["states"] if (sid, st) not in RENDER]
    extra = [f"{k[0]}/{k[1]}" for k in RENDER if k[1] not in SCREENS[k[0]]["states"]]
    if missing or extra:
        raise SystemExit(f"missing renders: {missing}; unregistered renders: {extra}")
    for sid, s in SCREENS.items():
        for st in s["states"]:
            out = ROOT / FOLDER[s["kind"]] / sid / f"{st}.html"
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_text(RENDER[(sid, st)][1], encoding="utf-8")
    broken = []
    for f in ROOT.glob("*/*/*.html"):
        for target in re.findall(r'data-(?:mock|dismiss)-href="([^"]+)"', f.read_text(encoding="utf-8")):
            if not (f.parent / target).resolve().exists():
                broken.append(f"{f.relative_to(ROOT)} -> {target}")
    if broken:
        raise SystemExit("broken mock links:\n" + "\n".join(broken))
    manifest = {
        "project": "Oggio",
        "required_states": {"page": ["default", "loading", "empty", "error"],
                            "dialog": ["default", "busy", "invalid"],
                            "notification": ["info", "success", "warning", "danger"]},
        "screens": list(SCREENS.values()),
    }
    (ROOT / "manifest.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"{len(SCREENS)} screens, {len(RENDER)} files")


if __name__ == "__main__":
    main()
