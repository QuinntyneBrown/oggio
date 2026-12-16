"""Component extracted from "Signed in on": the device row (L2-197 to L2-209).

Every specimen is lifted from a built mock with mockparts.part(). The list is a settings section and the confirmation is the dialog;
only the row is new.
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
NONE_KEYS: list = []


def rows(markup):
    return f'<div class="ds-block ds-force"><ul class="settings__list" style="margin: 0">{markup}</ul></div>'


D_THIS = part("pages/account/default", "device-row", 0)
D_PHONE = part("pages/account/default", "device-row", 1)
D_LAPTOP = part("pages/account/devices-many", "device-row", 4)
D_LONG = D_PHONE.replace("Safari on iPhone", "Samsung Internet on Android, a very long browser and system name that keeps going")
D_SKEL = part("pages/account/devices-loading", "setting-row", 0)
DEVICE_CODE = """<li class="setting-row device-row" aria-label="Chrome on Mac, Ottawa, Active now, This device">
  <span class="setting-row__icon" aria-hidden="true"><svg class="icon" aria-hidden="true">…laptop…</svg></span>
  <span class="setting-row__text">
    <span class="setting-row__label">Chrome on Mac</span>
    <span class="setting-row__hint">Ottawa · <time datetime="2026-06-13T14:02:00Z">Active now</time></span>
  </span>
  <span class="setting-row__tag"><svg class="icon" aria-hidden="true">…check…</svg>This device</span>
</li>

<!-- another device: the same row without the tag; a phone shows the smartphone icon -->"""

device_row = {
    "slug": "device-row",
    "name": "Device row",
    "group": "Oggio",
    "lead": "One browser where the account is signed in: an icon, its name, where and when it was last used, and a tag on this one.",
    "native": "<code>&lt;li&gt;</code> in a <code>&lt;ul&gt;</code>",
    "overview": "<p>“Signed in on” is a <a href=\"settings-section.html\">settings section</a> of these rows, this device first and the others by last use. A row is information only: "
                "it has no button, because the one action, “Sign out of other devices”, belongs to the section heading and asks first in a <a href=\"dialog.html\">dialog</a>. "
                "The name is a browser and a system, the place a city; nothing that identifies a person is shown. The tag says “This device” in words, with a check, "
                "so it does not rely on colour.</p>",
    "anatomy": {
        "figure": rows(D_THIS),
        "callouts": [(5, 50), (30, 28), (30, 72), (92, 50)],
        "parts": [("Icon tile", "40px round tile with a laptop or a smartphone icon, decorative."), ("Name", "Browser and system, semibold, one line."),
                  ("Place and time", "“{city} · {when}”, muted. The time is a <code>&lt;time&gt;</code>."), ("Tag", "“This device” with a check, on the current row only.")],
    },
    "variants": [
        {"title": "This device", "html": rows(D_THIS), "caption": "The tag marks the browser the visitor is using; it always reads “Active now”.", "code": DEVICE_CODE},
        {"title": "Another device", "html": rows(D_PHONE + D_LAPTOP), "caption": "A phone or a laptop, with the city and how long ago. No tag, no button."},
        {"title": "Long name", "html": rows(D_LONG), "caption": "The name is cut with an ellipsis on one line, so the place and time stay visible."},
        {"title": "Loading", "html": rows(D_SKEL), "caption": "One skeleton row keeps the height of the list while it is read."},
    ],
    "sizes": {"na": "One size. A row is at least 44px tall with 12px of padding above and below (16px from MD). The icon tile is 40px."},
    "states": {"na": "A row has no state of its own: it is not interactive. Loading is shown above; a failed read replaces the list with an <a href=\"alert.html\">alert</a> and “Try again”."},
    "responsive": ["The tile, text and tag stay on one row at every width; the text takes the rest of the row and is cut with an ellipsis.",
                   "On XS the tag stays at the end of the row. The section heading wraps its action below the title when they do not fit."],
    "theming": "The tile uses <code>--color-bg-subtle</code> and <code>--color-fg-muted</code>; the tag uses the success tokens, so it reads in both themes.",
    "a11y": {
        "role": "A list item in a native list named by the section heading. Read as “{name}, {place}, {when}” and, for the current row, “This device”.",
        "keys": NONE_KEYS, "focus": "Not focusable. The action in the heading and the controls of the next section take focus.",
        "labelling": "Keep the full name in the row’s <code>aria-label</code> even when the visible text is cut short. Omit an unknown city and its comma. The icon is <code>aria-hidden</code>. The tag is text plus an icon, never colour alone. The time carries its ISO value in <code>datetime</code>.",
        "contrast": [("Name on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Place and time on page", "--color-fg-muted", "--color-bg-canvas", 4.5),
                     ("Tag text on its tint", "--color-success-fg", "--color-success-bg", 4.5), ("Icon on its tile", "--color-fg-muted", "--color-bg-subtle", 3)],
        "motion": "No motion. The loading skeleton does not shimmer under reduced motion.",
        "touch": "Not a target. The action that signs out the others is a 44px button in the heading.",
    },
    "content": ["The name is “{browser} on {system}”: “Chrome on Mac”, “Safari on iPhone”. Never a version, an address or a raw user-agent string.",
                "The line is the city and how long ago: “Ottawa · 2 hours ago”. When the city is unknown the line is only the time.",
                "Times read “Active now” (under 5 minutes), “{n} minutes ago”, “{n} hours ago”, “{n} days ago”."],
    "dos": [
        (rows(D_PHONE), "Show the city and the time so a family can tell two devices apart.", rows(D_PHONE.replace("Ottawa · ", "").replace("Ottawa, ", "")),
         "Two “Chrome on Android” rows with no place or time cannot be told apart."),
        (rows(D_THIS), "Mark this device with words and an icon.", rows(D_THIS.replace(", This device", "").replace('<span class="setting-row__tag">', '<span class="setting-row__tag" aria-hidden="true">')),
         "A tag a screen reader skips leaves the current device unmarked."),
    ],
    "code": DEVICE_CODE,
    "classes": [(".setting-row.device-row", "A device row; a settings row with an icon tile and a tag."), (".setting-row__tag", "The “This device” tag."),
                (".setting-row__icon", "The round icon tile.")],
    "sources": ["pages/account/default", "pages/account/devices-many", "pages/account/devices-loading"],
    "drift": "none. Built from the settings row; the device-row class is a name for the pattern and adds no rule.",
}

COMPONENTS = [device_row]
