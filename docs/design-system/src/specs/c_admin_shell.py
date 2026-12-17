"""The pieces on every Oggio Admin page: the logo, the account menu, status flags and the way back.

Every specimen is lifted from a built mock with mockparts.part().
"""
import re
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, DEF, FOCUS, HOVER, MUTED, ON_SURFACE, MUTED_SURFACE, RING, RING_PAGE, TEXT, a11y

LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def row(*items):
    return adm(f'<div class="cluster">{"".join(items)}</div>')


# ------------------------------------------------------------ admin logo ----
LOGO = part("pages/admin-events/default", "adm-logo")
LOGO_CODE = """<span class="adm-logo">
  <span class="wordmark" role="img" aria-label="Oggio">…</span>
  <span class="adm-flag adm-ink">Admin</span>
</span>"""

admin_logo = {
    "slug": "admin-logo",
    "name": "Admin logo",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The Oggio wordmark with an Admin flag, so nobody mistakes the tool for the family app.",
    "native": "<code>&lt;span&gt;</code>",
    "overview": '<p>Use at the top of every Admin page and on the sign-in page. It composes the <a href="brand-mark.html">brand mark</a> and a '
                '<a href="status-flag.html">flag</a>.</p>',
    "anatomy": {"figure": adm(LOGO), "parts": [("Wordmark", "Named “Oggio”."), ("Flag", "“Admin” on the inverse colour.")]},
    "variants": [{"html": adm(LOGO), "caption": "In the top bar and the side rail.", "code": LOGO_CODE}],
    "sizes": {"note": "The rail uses the large wordmark.",
              "html": row(LOGO, LOGO.replace('class="wordmark"', 'class="wordmark wordmark--lg"', 1))},
    "states": {"na": "Not interactive."},
    "responsive": ["In the side rail from 768px and in the top bar below it.", "It never wraps or shrinks its flag."],
    "theming": "The flag swaps to the inverse pair in either theme.",
    "themes": adm(LOGO),
    "a11y": a11y("Text and an image with a name.", "Read as “Oggio Admin”. The letters drawn beside the mark are hidden from screen readers.",
                 [("Admin flag", "--color-fg-inverse", "--color-bg-inverse", 4.5), TEXT]),
    "content": ["The flag says “Admin”, never “Back office” or “CMS”."],
    "dos": [
        (adm(LOGO), "Keep the flag with the wordmark.", adm(re.sub(r'<span class="adm-flag adm-ink">Admin</span>', "", LOGO)),
         "Without it the page looks like the family app."),
        (adm(LOGO), "Use the ink flag.", adm(LOGO.replace("adm-ink", "adm-danger")), "Red reads as a fault."),
    ],
    "code": LOGO_CODE,
    "classes": [(".adm-logo", "Lockup."), (".adm-flag.adm-ink", "The Admin flag.")],
    "sources": ["pages/admin-events/default", "pages/admin-sign-in/default", "pages/admin-import/default"],
}

# ----------------------------------------------------------- account menu ----
RAIL = part("pages/admin-events/account", "adm-account", 0)
PHONE = part("pages/admin-events/account", "adm-account", 1)


def closed(markup):
    return markup.replace('<details class="adm-account" open>', '<details class="adm-account">')


def room(markup):
    return adm(f'<div style="display: flex; flex-direction: column; justify-content: flex-end; min-height: 18rem; width: var(--layout-sidebar-width-xl); margin-inline: auto">{markup}</div>')


TRIGGER = closed(RAIL).replace("<summary ", "<summary {s} ", 1)
ACCOUNT_CODE = """<details class="adm-account">
  <summary aria-label="PS Priya Shah priya@oggio.ca, Account">
    <span aria-hidden="true" class="adm-avatar">PS</span> <span><b>Priya Shah</b> <small>priya@oggio.ca</small></span>
  </summary>
  <div class="adm-menu">
    <p>Signed in with Google<br><b>priya@oggio.ca</b></p>
    <button type="button" class="adm-option">Sign out</button>
  </div>
</details>"""

account_menu = {
    "slug": "account-menu",
    "name": "Account menu",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Who is signed in to Admin, and the way out. On phones it also holds the appearance switch.",
    "native": "<code>&lt;details&gt;</code> / <code>&lt;summary&gt;</code>",
    "overview": '<p>Use once per Admin page: at the foot of the side rail, or at the end of the top bar below 768px. Families use the '
                '<a href="account-avatar.html">account avatar</a> instead.</p>',
    "anatomy": {"figure": room(RAIL), "parts": [("Avatar", "Initials."), ("Name and email", "Rail only."),
                                                ("Menu", "The signed-in Google address."), ("Sign out", "Last, under a hairline.")]},
    "variants": [
        {"html": room(RAIL), "caption": "Rail: name and email beside the avatar.", "code": ACCOUNT_CODE},
        {"title": "Phone", "html": room(PHONE), "caption": "Avatar only; the menu gains the appearance switch."},
        {"title": "Closed", "html": adm(closed(RAIL))},
    ],
    "sizes": {"na": "One size; the trigger is at least 48px tall."},
    "states": {"note": "Forced with <code>data-state</code> on the summary.", "columns": [DEF, HOVER, FOCUS], "rows": [("Trigger", adm(TRIGGER))]},
    "responsive": ["Below 768px: top bar, avatar only, menu opens downwards.", "From 768px: side rail, menu opens upwards at the rail's width."],
    "theming": "The menu is a surface with <code>--shadow-3</code>; the avatar uses the accent tint.",
    "themes": room(RAIL),
    "a11y": a11y("A native disclosure, not an ARIA menu: its contents are reached with Tab.",
                 "The summary is named with the person's name, email and “Account”.",
                 [ON_SURFACE, MUTED_SURFACE, ("Avatar initials", "--color-fg-accent", "--color-accent-subtle", 4.5), RING_PAGE],
                 keys=BUTTON_KEYS, focus=RING, motion="The menu scales in over <code>--duration-base</code>; reduced motion removes it.",
                 touch="The trigger and Sign out are at least 48px tall."),
    "content": ["“Signed in with Google”, then the address.", "“Sign out”, never “Log out”."],
    "dos": [
        (room(RAIL), "Show which address is signed in.", room(re.sub(r"<p>Signed in.*?</p>", "", RAIL, flags=re.S)),
         "A person with two Google accounts cannot tell which this is."),
        (adm(closed(RAIL)), "Keep Sign out inside the menu.", adm('<button type="button" class="adm-option">Sign out</button>'),
         "A bare Sign out in the rail is pressed by mistake."),
    ],
    "code": ACCOUNT_CODE,
    "classes": [(".adm-account", "The disclosure."), (".adm-avatar", "Initials."), (".adm-menu", "The popover."), (".adm-option", "A full-width choice.")],
    "sources": ["pages/admin-events/account", "pages/admin-events/default", "pages/admin-import/default"],
}

# ------------------------------------------------------------ status flag ----


def flag(tone, text):
    return f'<span class="adm-flag {tone}">{text}</span>'


TONES = row(flag("", "With errors"), flag("adm-success", "Completed"), flag("adm-danger", "Failed"), flag("adm-muted", "Undone"),
            flag("adm-ink", "Hand-picked"), flag("adm-white", "Today’s pick"))
NOTICE = part("pages/admin-sign-in/denied", "adm-warning")
FLAG_CODE = """<span class="adm-flag">With errors</span>
<span class="adm-flag adm-success">Completed</span>
<span class="adm-flag adm-danger">Failed</span>
<span class="adm-flag adm-muted">Undone</span>"""

status_flag = {
    "slug": "status-flag",
    "name": "Status flag",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One or two words that say the state or kind of the thing beside it.",
    "native": "<code>&lt;span&gt;</code>",
    "overview": '<p>Use in rows, headings and tables. The word carries the meaning; the colour only supports it. For family screens use '
                '<a href="badge.html">Badge</a> or <a href="status-pill.html">Status pill</a>.</p>',
    "anatomy": {"figure": row(flag("adm-success", "Completed")), "parts": [("Text", "Overline type."), ("Tint", "A rounded fill.")]},
    "variants": [
        {"html": TONES, "caption": "Neutral, success, danger, muted, ink and white (for use on a photo).", "code": FLAG_CODE},
        {"title": "Notice", "html": adm(NOTICE), "caption": "<code>.adm-warning</code> is a large icon tile on the sign-in refusal, not a status."},
    ],
    "sizes": {"na": "One size."},
    "states": {"na": "Not interactive."},
    "responsive": ["A flag never wraps inside a table and never shrinks in a flex row."],
    "theming": "Each tone is a role pair, so both themes keep contrast.",
    "themes": TONES,
    "a11y": a11y("Plain text.", "The word is the label; a count or subject sits next to it.",
                 [("Neutral", "--color-fg-accent", "--color-accent-subtle", 4.5), ("Success", "--color-success-fg", "--color-success-bg", 4.5),
                  ("Danger", "--color-fg-on-danger", "--color-danger-solid", 4.5), ("Muted", "--color-fg-muted", "--color-bg-subtle", 4.5),
                  ("Ink", "--color-fg-inverse", "--color-bg-inverse", 4.5), ON_SURFACE]),
    "content": ["Live, Draft, Failed, Completed, Invited: a state, not a sentence.", "Sentence case."],
    "dos": [
        (row(flag("adm-danger", "Failed")), "Say the state in words.", row(flag("adm-danger", "●")), "Colour alone says nothing to many people."),
        (row(flag("adm-success", "Live")), "Keep it to one or two words.", row(flag("adm-success", "This event is now live for families")),
         "A sentence belongs in text."),
    ],
    "code": FLAG_CODE,
    "classes": [(".adm-flag", "Neutral."), (".adm-success / .adm-danger / .adm-muted", "Outcome tones."), (".adm-ink / .adm-white", "Kind, and on a photo."),
                (".adm-warning", "The large refusal tile.")],
    "sources": ["pages/admin-import/default", "pages/admin-admins/default", "pages/admin-sign-in/denied"],
}

# -------------------------------------------------------------- back link ----
BACK = part("pages/admin-import/default", "adm-back")
BACK_CODE = """<a class="adm-back" href="/sources"><svg class="icon" aria-hidden="true">…</svg>Sources</a>"""

back_link = {
    "slug": "back-link-admin",
    "name": "Admin back link",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "The way back to the list a page was opened from.",
    "native": "<code>&lt;a&gt;</code>",
    "overview": "<p>Use above the heading of a page reached from a list. It names the list, not “Back”.</p>",
    "anatomy": {"figure": adm(BACK), "parts": [("Arrow", "Decorative."), ("List name", "Where it goes.")]},
    "variants": [{"html": adm(BACK), "caption": "Muted until hovered.", "code": BACK_CODE}],
    "sizes": {"na": "One size, 48px tall."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS], "rows": [("Link", adm(BACK.replace("<a ", "<a {s} ", 1)))]},
    "responsive": ["The same at every width; it is only as wide as its text."],
    "theming": "Uses <code>--color-fg-muted</code> in both themes.",
    "themes": adm(BACK),
    "a11y": a11y("A link.", "Named by the list, for example “Sources”.", [MUTED, RING_PAGE], keys=LINK_KEYS, focus=RING,
                 touch="At least 48px tall."),
    "content": ["The destination's own name: “Events”, “Carousels”, “Sources”."],
    "dos": [
        (adm(BACK), "Name the destination.", adm(BACK.replace(">Sources</a>", ">Back</a>")), "“Back” does not say where."),
        (adm(BACK), "Put it above the heading.", adm("<h2>Import events</h2>" + BACK), "Below the heading it reads as part of the content."),
    ],
    "code": BACK_CODE,
    "classes": [(".adm-back", "The link.")],
    "sources": ["pages/admin-import/default", "pages/admin-carousel/default"],
}

COMPONENTS = [admin_logo, account_menu, status_flag, back_link]
