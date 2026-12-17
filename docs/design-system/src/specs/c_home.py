"""Components extracted from the Admin Home page mocks. Specimens are lifted from the built mocks."""
import re
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, DEF, FOCUS, HOVER, MUTED, MUTED_SURFACE, ON_SURFACE, RING, RING_PAGE, TEXT, a11y  # noqa: E402

PAGE = "pages/admin-home-page/"


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


# ----------------------------------------------------------- home preview ----
DESKTOP = part(PAGE + "default", "adm-preview")
PHONE = part(PAGE + "phone", "adm-preview")
TOGGLE = part(PAGE + "default", "adm-toggle")
PREVIEW_CODE = """<div class="adm-preview">            <!-- add .adm-preview--phone for the phone frame -->
  <div class="adm-preview__card">
    <div class="adm-pair"><span class="wordmark">…</span><span class="adm-find">Find events</span></div>
    <div class="adm-hero"><img src="…" alt="…"><span class="adm-flag adm-white">Today’s pick</span></div>
    <div class="adm-meta"><span class="adm-date">Sat<b>14</b></span><div><p>Title</p><div>…time, place, price…</div></div></div>
  </div>
</div>"""

home_preview = {
    "slug": "home-preview",
    "name": "Home preview",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The Welcome hero as every visitor will see it, at desktop or phone width.",
    "native": "<code>&lt;div&gt;</code> with a <code>radiogroup</code> size switch",
    "overview": "<p>Use on the Home page screen, above all to check the crop before an event goes live. Nothing inside it is interactive.</p>",
    "anatomy": {"figure": adm(DESKTOP), "parts": [("Frame", "A subtle surround."), ("Header", "Wordmark and Find events, as drawings."),
                                                  ("Photo", "21:9, or 4:3 on a phone, with “Today’s pick”."), ("Facts", "Date tile, title, time, place, price.")]},
    "variants": [
        {"html": adm(DESKTOP), "caption": "Desktop.", "code": PREVIEW_CODE},
        {"title": "Phone", "html": adm(PHONE), "caption": "A narrow card with a 4:3 photo."},
        {"title": "Size switch", "html": adm(TOGGLE), "caption": "Desktop or phone."},
    ],
    "sizes": {"na": "The frame follows its column; the phone card has a fixed maximum."},
    "states": {"na": "A picture of a page. The size switch is a radio group."},
    "responsive": ["One column below 992px.", "From 992px the preview stays in view beside the chooser."],
    "theming": "It follows the admin's theme, so both of the visitor's themes can be checked.",
    "themes": adm(PHONE),
    "a11y": a11y("A static preview. The switch is a radio group named “Preview size”.", "Each size button has a name and <code>aria-checked</code>.",
                 [TEXT, MUTED, ("Find events", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5)], keys=BUTTON_KEYS, focus=RING),
    "content": ["The flag over it says which this is: “Live now” or “Preview · not live yet”."],
    "dos": [
        (adm(DESKTOP), "Use the event's real photo.", adm(re.sub(r"<img [^>]*>", "", DESKTOP)), "Without it, a bad crop reaches the home page unseen."),
        (adm(PHONE), "Offer the phone crop.", adm(PHONE.replace("adm-preview--phone", "")), "Most visitors are on a phone."),
    ],
    "code": PREVIEW_CODE,
    "classes": [(".adm-preview", "The frame."), (".adm-preview--phone", "Phone width."), (".adm-hero", "Photo."), (".adm-meta", "Facts."),
                (".adm-date", "Date tile."), (".adm-toggle / .adm-mode", "Size switch.")],
    "sources": [PAGE + s for s in ("default", "phone", "dino", "printmaking")],
}

# ---------------------------------------------------------- event chooser ----
CHOICES = part(PAGE + "default", "adm-choices")
FIRST = re.search(r'<button type="button" class="adm-choice".*?</button>', CHOICES, re.S).group(0)


def radios(markup):
    return adm(f'<div role="radiogroup" aria-label="Home page event">{markup}</div>')


ROW = radios(FIRST.replace("<button ", "<button {s} ", 1))
CHOOSER_CODE = """<div role="radiogroup" aria-label="Home page event">
  <ul class="adm-choices"><li>
    <button type="button" class="adm-choice" role="radio" aria-checked="true">
      <span class="adm-thumb"><img src="…" alt=""></span>
      <span class="adm-summary"><b class="adm-crop">Title</b><small class="adm-crop">Sat 14 Jun · Venue</small></span>
      <span class="adm-flag adm-success">Live</span><span class="adm-radio">…</span>
    </button>
  </li></ul>
</div>"""

event_chooser = {
    "slug": "event-chooser",
    "name": "Event chooser",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Pick one event from a short list, seeing its photo, date and venue.",
    "native": "<code>radiogroup</code> of buttons",
    "overview": '<p>Use to choose the one event on the home page. To pick several, use the <a href="event-pick-list.html">event pick list</a>.</p>',
    "anatomy": {"figure": radios(CHOICES), "parts": [("Photo", "Thumbnail."), ("Title and line", "One line each."), ("Live", "Marks what visitors see now."),
                                                     ("Radio", "Filled on the chosen one.")]},
    "variants": [{"html": radios(CHOICES), "caption": "The live event is checked.", "code": CHOOSER_CODE}],
    "sizes": {"na": "One size."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS], "rows": [("Row", ROW)]},
    "responsive": ["Titles cut with an ellipsis; the full text is in <code>title</code>."],
    "theming": "The chosen row takes the surface and an accent ring.",
    "themes": radios(CHOICES),
    "a11y": a11y("Radios built from buttons with <code>aria-checked</code>.", "Each reads title, date, venue and Live.",
                 [TEXT, MUTED, ON_SURFACE, RING_PAGE], keys=BUTTON_KEYS, focus=RING, touch="The whole row is the target."),
    "content": ["The line is day, date and venue: “Sat 14 Jun · Hove Lagoon”."],
    "dos": [
        (radios(CHOICES), "Mark which event is live.", radios(CHOICES.replace('<span class="adm-flag adm-success">Live</span>', "")),
         "The admin cannot tell what they are replacing."),
        (radios(CHOICES), "Show the date and venue.", radios(re.sub(r"<small.*?</small>", "", CHOICES)), "Two events with similar names become one."),
    ],
    "code": CHOOSER_CODE,
    "classes": [(".adm-choices", "The list."), (".adm-choice", "A row."), (".adm-radio", "The mark."), (".adm-thumb", "Thumbnail.")],
    "sources": [PAGE + s for s in ("default", "results", "paged", "no-results")],
}

# ------------------------------------------------------------ publish bar ----
PENDING = part(PAGE + "printmaking", "adm-pending")
CONFIRM = part("dialogs/admin-set-home/default", "adm-confirm")
BAR = f'<div style="position: relative">{PENDING}</div>'
BAR_CODE = """<div class="adm-pending">
  <span>…what is about to change…</span>
  <div><button class="btn btn--ghost">Discard</button><button class="btn btn--primary">Put it live</button></div>
</div>"""

publish_bar = {
    "slug": "publish-bar",
    "name": "Publish bar",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Says that the previewed choice is not live yet, and offers to publish or discard it.",
    "native": "<code>&lt;div&gt;</code> stuck to the foot of the page",
    "overview": '<p>Appears once a different event is chosen. Publishing is confirmed in a <a href="dialog.html">dialog</a> that shows the '
                "photo and names both events.</p>",
    "anatomy": {"figure": adm(BAR), "parts": [("Message", "What has not happened yet."), ("Buttons", "Discard, then publish.")]},
    "variants": [{"html": adm(BAR), "caption": "A choice waits.", "code": BAR_CODE},
                 {"title": "Confirmation", "html": adm(CONFIRM), "caption": "The body of the dialog that follows."}],
    "sizes": {"na": "Full width of the page."},
    "states": {"na": "The bar is static; its buttons have the Button states."},
    "responsive": ["Stacked below 576px, one row above.", "Below 768px it sits above the bottom tabs."],
    "theming": "A surface with a hairline above.",
    "themes": adm(BAR),
    "a11y": a11y("Ordinary content after the choices, so it is next in tab order.", "The buttons are named by their words.",
                 [ON_SURFACE, MUTED_SURFACE], keys=BUTTON_KEYS, focus=RING),
    "content": ["Say what changes and what it replaces.", "The publish button says “Put it live”, not “Save”."],
    "dos": [
        (adm(BAR), "Keep a way to back out.", adm(re.sub(r'<button[^>]*btn--ghost.*?</button>', "", BAR, flags=re.S)), "Publish or nothing is no choice."),
        (adm(CONFIRM), "Name both events before publishing.", adm(re.sub(r" It replaces <b>.*?</b>\.", "", CONFIRM)),
         "The admin does not learn what disappears."),
    ],
    "code": BAR_CODE,
    "classes": [(".adm-pending", "The bar."), (".adm-confirm", "Photo and sentence inside the dialog.")],
    "sources": [PAGE + "printmaking", PAGE + "dino", "dialogs/admin-set-home/default"],
}

COMPONENTS = [home_preview, event_chooser, publish_bar]
