"""Components extracted from "Your morning pick" and the messages it sends: the preference row, the emails and the push
notification preview (L2-182 to L2-196).

Every specimen is lifted from a built mock with mockparts.part(). The push preview is derived from Today's copy; the Magic Patterns
design does not draw it (see docs/mocks/README.md).
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Space</kbd>", "Toggles the switch."),
               ("<kbd>Arrow keys</kbd>, <kbd>Enter</kbd>", "Choose a time in the select.")]
NONE_KEYS: list = []


def block(markup):
    return f'<div class="ds-block ds-force">{markup}</div>'


def rows(markup):
    return f'<div class="ds-block ds-force"><ul class="settings__list" style="margin: 0">{markup}</ul></div>'


# -------------------------------------------------------------- pref row ----
P_TIME = part("pages/account/default", "setting-row--pref", 0)
P_PLAIN = part("pages/account/default", "setting-row--pref", 2)
P_OFF = part("pages/account/email-off", "setting-row--pref", 0)
P_ASK = part("pages/account/push-asking", "setting-row--pref", 1)
P_BLOCK = part("pages/account/push-blocked", "setting-row--pref", 1)
P_NONE = part("pages/account/push-unsupported", "setting-row--pref", 1)
P_SAVE = part("pages/account/saving", "setting-row--pref", 0)
PREF_CODE = """<li class="setting-row setting-row--pref setting-row--stack">
  <span class="setting-row__text">
    <span class="setting-row__label" id="e-l">Email me today’s pick</span>
    <span class="setting-row__hint" id="e-h">Every morning at 07:00, to maya.rossi@gmail.com</span>
  </span>
  <select class="select" aria-label="Email time">…</select>
  <label class="switch"><input type="checkbox" role="switch" aria-labelledby="e-l" aria-describedby="e-h" checked></label>
</li>

<!-- busy while saving or waiting for the browser; disabled when the browser cannot do it -->
<input type="checkbox" role="switch" aria-busy="true" disabled …>"""

pref_row = {
    "slug": "pref-row",
    "name": "Preference row",
    "group": "Oggio",
    "lead": "A setting row that ends in a switch, with an optional inline control, and says in its hint what is true now.",
    "native": "<code>&lt;li&gt;</code> with a native checkbox <code>role=\"switch\"</code>",
    "overview": "<p>“Your morning pick” is three of these in a <a href=\"settings-section.html\">settings section</a>. The row is a <code>.setting-row</code> with a "
                "<a href=\"switch.html\">switch</a> at its end and, for the email, a <a href=\"select.html\">select</a> for the time before it. A change saves at once, so the row "
                "has two states a plain switch does not: <b>busy</b> while it saves or waits for the browser, and <b>unavailable</b> when the browser blocks or cannot do the thing. "
                "The hint carries the reason in words and an icon.</p>",
    "anatomy": {
        "figure": rows(P_TIME),
        "callouts": [(5, 30), (5, 70), (70, 50), (92, 50)],
        "parts": [("Label", "What the switch controls, semibold."), ("Hint", "What is true now: the time and address, or what happens instead."),
                  ("Inline control", "Optional select; shown only while the switch is on."), ("Switch", "The 44px target; its position shows the state as well as its colour.")],
    },
    "variants": [
        {"title": "On, with a time", "html": rows(P_TIME), "caption": "The hint names the time and the address.", "code": PREF_CODE},
        {"title": "On, plain", "html": rows(P_PLAIN), "caption": "No inline control."},
        {"title": "Off", "html": rows(P_OFF), "caption": "The hint says what happens instead; the select goes away."},
        {"title": "Busy", "html": rows(P_SAVE + P_ASK), "caption": "Saving, and waiting for the browser’s permission prompt: the switch is disabled with <code>aria-busy</code> and a spinner leads the hint."},
        {"title": "Unavailable", "html": rows(P_BLOCK + P_NONE), "caption": "Blocked in this browser, and not supported: the switch is off and disabled, a bell-off icon and the words say why."},
    ],
    "sizes": {"na": "One size. Rows are at least 44px tall; the switch is the 44px target, not only its track."},
    "states": {"note": "The switch states are documented on the <a href=\"switch.html\">switch</a> page. The row adds:",
               "columns": [("Default", "")], "rows": [("Preference row", P_PLAIN)],
               "extra": "<ul><li><b>Busy</b>: <code>aria-busy=\"true\"</code> and <code>disabled</code>, spinner in the hint; the other rows stay usable.</li>"
                        "<li><b>Unavailable</b>: <code>disabled</code> with the reason as the hint.</li>"
                        "<li><b>Save failed</b>: the row returns to its previous value and a danger message appears (see the <a href=\"toast.html\">toast</a>).</li></ul>"},
    "responsive": ["Below SM a row with a select puts the select under the text, left-aligned, with the switch staying at the right of the first line.",
                   "From SM the select sits between the text and the switch on one line.", "Hints wrap over at most two lines."],
    "theming": "Text uses <code>--color-fg-default</code> and <code>--color-fg-muted</code>; the switch uses the accent and border tokens in both themes. No warning colour is used on the hint, so it reads on the canvas in both themes.",
    "a11y": {
        "role": "A native checkbox with <code>role=\"switch\"</code> in a list item.",
        "keys": BUTTON_KEYS, "focus": RING + " Order: the select (when shown), then the switch, then the next row. Focus stays on the control that changed.",
        "labelling": "The switch is named by the label (<code>aria-labelledby</code>) and described by the hint (<code>aria-describedby</code>). The select is named “Email time”.",
        "contrast": [("Label on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Hint on page", "--color-fg-muted", "--color-bg-canvas", 4.5)],
        "motion": "The thumb moves over <code>--duration-base</code>; reduced motion removes it and the spinner becomes a static “…”.",
        "touch": "The switch and select are at least 44px tall.",
    },
    "content": ["The label is what the switch does: “Email me today’s pick”. The hint is what is true now, never the label again.",
                "Say why a switch cannot be used and where to change it: “Blocked in this browser. Allow notifications for Oggio in your browser’s site settings.”",
                "Times in settings are 24-hour (“07:00”); the messages they send use 12-hour times."],
    "dos": [
        (rows(P_BLOCK), "Say why a switch is unavailable, in words.", rows(P_BLOCK.replace("Blocked in this browser. Allow notifications for Oggio in your browser’s site settings.", "")),
         "A disabled switch with no hint looks broken."),
        (rows(P_TIME), "Name the switch with its label and describe it with the hint.", rows(P_TIME.replace('aria-labelledby="acc-email-l" ', "")),
         "An unnamed switch is announced as just “switch”."),
    ],
    "code": PREF_CODE,
    "classes": [(".setting-row--pref", "A preference row."), (".setting-row--stack", "Lets the select wrap under the text on XS."),
                (".setting-row__hint .icon", "The spinner or bell-off icon that leads the hint.")],
    "sources": ["pages/account/default", "pages/account/email-off", "pages/account/push-asking", "pages/account/push-blocked", "pages/account/push-unsupported", "pages/account/saving"],
    "drift": "none. Built from the existing settings row and switch; only the hint icon and the XS grid are new.",
}

# --------------------------------------------------------------- email ----
def mail(markup, light=False):
    """An email on the colour of its own page."""
    theme = ' data-theme="light"' if light else ""
    return (f'<div class="ds-block"{theme} style="display: grid; justify-items: center; padding: var(--space-6) var(--space-3); '
            f'background: var(--color-bg-subtle); color: var(--color-fg-default)">{markup}</div>')


EM_MORNING = part("notifications/morning-email/one", "email")
EM_TWO = part("notifications/morning-email/likely", "email")
EM_SUNDAY = part("notifications/sunday-email/default", "email")
EM_DATA = part("notifications/export-email/default", "email")
EM_SHARE = part("notifications/share-email/default", "email")
EM_WEEK = f'<div class="email">{part("notifications/sunday-email/default", "email__week")}</div>'
EM_FOOT = f'<div class="email">{part("notifications/morning-email/default", "email__foot")}</div>'
EMAIL_CODE = """<article class="email" aria-label="Morning email">
  <div class="email__inbox"><p><strong>Oggio</strong> &lt;picks@oggio.ca&gt;</p><p>To maya.rossi@gmail.com</p>
    <p class="email__subject">Today: Animal tales storytime</p><p>11:00 AM – 11:45 AM · Rockcliffe Park branch</p></div>
  <div class="email__card">
    <a class="email__logo" href="https://oggio.ca" aria-label="Oggio">…wordmark…</a>
    <p class="email__lead">Saturday 13 June</p>
    <h2 class="email__title">One good thing today, Maya.</h2>
    <ul class="email__list"><li>
      <h3 class="email__event">Animal tales storytime <span class="email__label">Likely</span></h3>
      <p class="email__lead">11:00 AM – 11:45 AM · 6 min drive · Free<br>Rockcliffe Park branch</p>
      <p class="email__note">Ada loves animals, a 6-minute drive away.</p>
      <a class="btn btn--block" href="…">See the details</a></li></ul>
    <div class="email__close"><p class="email__lead">Plans can change. Open Oggio for the latest.</p>
      <a class="btn btn--accent btn--block" href="https://oggio.ca/today">Open Oggio</a></div>
  </div>
  <div class="email__foot"><p>You get this because you turned on Oggio’s morning email.</p>
    <p><a href="…">Unsubscribe</a> · <a href="https://oggio.ca/account">Change in My Account</a></p></div>
</article>"""

email_preview = {
    "slug": "email-preview",
    "name": "Email preview",
    "group": "Oggio",
    "lead": "The frame of every email Oggio sends: the logo at the top of a card, on a quiet page, with the small print under it.",
    "native": "<code>&lt;article&gt;</code>; the real email has the same parts in tables",
    "overview": "<p>Use for the morning email, the Sunday look-ahead, the email with a family’s data and the one that shares an event. Each has one thing to do, "
                "in a violet button as wide as the card. It is a spec for the real emails, not product UI inside the app: those write every value here into the "
                "element that needs it, because mail apps leave out style sheets (L2-189 criterion 10). "
                "Drawn in the design as <a href=\"https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=ebvLFxcit3ok1ptDJFBUE8\">Account Emails</a> and the "
                "<a href=\"https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=aLxacxMiNWacpHB4g6S2wW\">Share Email</a>. "
                "The <a href=\"collection-email.html\">collection email</a> adds pictures to the same frame.</p>",
    "anatomy": {
        "figure": mail(EM_MORNING),
        "callouts": [(4, 8), (4, 25), (4, 52), (4, 82), (4, 95)],
        "parts": [("Inbox lines", "From, To, the subject and the line beside it. They name no one in the family."),
                  ("Logo and title", "The wordmark opens Oggio. The title says what the email is, in the brand’s typeface."),
                  ("Body", "Picks, the week or an event’s facts. A reason or a note sits on the page’s palest colour."),
                  ("Main button", "One per email: violet, 52px tall and as wide as the card."),
                  ("Small print", "Under the card: why it came and how to stop it.")],
    },
    "variants": [
        {"title": "Morning email", "html": mail(EM_TWO), "caption": "One or two picks, each with its reason and a quiet button. A pick below Verified has a label.", "code": EMAIL_CODE},
        {"title": "Sunday look-ahead", "html": mail(EM_SUNDAY), "caption": "Ahead’s seven days in a table, with the top pick of each or “A day at home”. No reasons, no names."},
        {"title": "Your data", "html": mail(EM_DATA), "caption": "A link to the file and its rules. There is nothing to unsubscribe from."},
        {"title": "Share an event", "html": mail(EM_SHARE, light=True), "caption": "The sender’s note, the event’s picture and facts. It stays light for someone who may never have seen Oggio."},
    ],
    "sizes": {"na": "One column, at most 600px wide; the width of the mail app below that."},
    "states": {"na": "A message has no interactive states of its own; its buttons are the standard <a href=\"button.html\">button</a>."},
    "responsive": ["One column at every width. The card keeps 24px at its sides, and 40px from SM (576px).", "The title is 26px, and 30px from SM.",
                   "The day column of the week stays 104px wide; a label that doesn’t fit beside the place goes under it."],
    "theming": "The account’s emails follow the device, with the app’s light and dark colours and a logo for each. Gmail shows them light. The share email stays light.",
    "a11y": {
        "role": "An <code>&lt;article&gt;</code> with a heading; the real email has a plain-text twin, and its layout tables have <code>role=\"presentation\"</code>. The week and the facts are real tables with row headers.",
        "keys": NONE_KEYS, "focus": "Links and buttons use the mail app’s focus ring; targets are at least 44px tall.",
        "labelling": "The wordmark is a picture with <code>alt=\"Oggio\"</code>. How sure Oggio is is a word, never bars. There is no tracking pixel.",
        "contrast": [("Text on the card", "--color-fg-default", "--color-bg-surface", 4.5), ("Facts on the card", "--color-fg-muted", "--color-bg-surface", 4.5),
                     ("Reason on its note", "--color-fg-default", "--color-bg-canvas", 4.5), ("Label", "--color-fg-muted", "--color-bg-subtle", 4.5),
                     ("Small print on the page", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Main button", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5)],
        "motion": "None.", "touch": "Buttons are 48 and 52px tall.",
    },
    "content": ["The subject is the lead pick’s title only; no child’s name and no reason.", "The small print says why the family gets the email and how to stop it.",
                "No email is sent on a day with no pick; there is no “nothing today” email."],
    "dos": [
        (block(EM_WEEK), "Show Ahead’s days as Ahead does, including “A day at home”.", block(EM_WEEK.replace("A day at home", "")), "A blank day looks like a bug."),
        (mail(EM_FOOT), "End with the reason and a way to stop.", mail(EM_FOOT.replace('<a href="#">Unsubscribe</a> · ', "")), "Every email must offer a way to stop."),
    ],
    "code": EMAIL_CODE,
    "classes": [(".email / __inbox / __subject", "The email, and the lines a mail app shows above it."), (".email__card / __logo / __title / __lead", "Card, wordmark, heading, muted line."),
                (".email__list / __event / __label / __note", "Picks: title, how sure, reason."), (".email__week / __place / __home", "The week."),
                (".email__photo / __facts / __address / __about", "A shared event."), (".email__close / __rules / __foot", "The last line and button, rules under a line, small print.")],
    "sources": ["notifications/morning-email/default", "notifications/morning-email/one", "notifications/morning-email/likely", "notifications/sunday-email/default",
                "notifications/export-email/default", "notifications/share-email/default"],
}

# ----------------------------------------------------------------- push ----
PN = part("notifications/push-notification/default", "push-notification")
PN2 = part("notifications/push-notification/changed", "push-notification")
PUSH_CODE = """<div class="push-notification" role="group" aria-label="Notification">
  <svg class="app-icon" aria-hidden="true" viewBox="0 0 100 100">…app icon…</svg>
  <span class="push-notification__text">
    <span class="push-notification__source"><span>Oggio</span><span>7:02 AM</span></span>
    <span class="push-notification__title">Today’s pick is ready</span>
    <span class="push-notification__body">Animal tales storytime · 11:00 AM</span>
  </span>
</div>"""

push_notification = {
    "slug": "push-notification",
    "name": "Push notification preview",
    "group": "Oggio",
    "lead": "What a device shows when today’s pick is ready or changes. Derived, not in Magic Patterns.",
    "native": "<code>&lt;div role=\"group\"&gt;</code>",
    "overview": "<p>The operating system draws the real notification; this specimen is the content Oggio sends into it: the app icon, “Oggio”, a title and one line with the pick’s name and start. "
                "It holds no name of a person, no reason and no address, because the push service sees it. A changed pick replaces the first notification (the same tag).</p>",
    "anatomy": {
        "figure": block(PN),
        "callouts": [(10, 50), (30, 20), (30, 80)],
        "parts": [("Icon", "The app icon: the mark on violet, the same in both themes."), ("Source and time", "“Oggio” and the time it arrived."), ("Title and body", "What happened, then the pick’s title and start.")],
    },
    "variants": [
        {"title": "Ready", "html": block(PN), "caption": "Sent the first time that day there is a verified pick.", "code": PUSH_CODE},
        {"title": "Changed", "html": block(PN2), "caption": "Sent at most once more if the lead pick changes."},
    ],
    "sizes": {"na": "The system sets the size; the specimen is at most 24rem wide."},
    "states": {"na": "The operating system owns tapping and dismissing. Tapping opens or focuses Today."},
    "responsive": ["The system adapts it to the device; the text wraps over two lines at most."],
    "theming": "The specimen uses the raised surface; the system applies its own theme to the real notification. The app icon does not change.",
    "a11y": {
        "role": "The operating system’s notification; the specimen is a named group.",
        "keys": NONE_KEYS, "focus": "Handled by the system.",
        "labelling": "Title first, then body; the icon is decorative.",
        "contrast": [("Title on the card", "--color-fg-default", "--color-bg-surface-raised", 4.5), ("Body on the card", "--color-fg-muted", "--color-bg-surface-raised", 4.5)],
        "motion": "None.", "touch": "The whole notification is the target.",
    },
    "content": ["Title: “Today’s pick is ready” or “Today’s pick changed”.", "Body: “{pick title} · {start}” with a 12-hour start.",
                "Never a name of a person, an email, a reason or an address."],
    "dos": [
        (block(PN), "Keep the payload to a title, the pick and its start.", block(PN.replace("Animal tales storytime · 11:00 AM", "Ada loves animals, a 6-minute drive away.")),
         "A reason names a child to the push service."),
        (block(PN2), "Let a changed pick replace the first notification.", block(PN2 + PN), "Two stacked notifications show a stale pick."),
    ],
    "code": PUSH_CODE,
    "classes": [(".push-notification / __icon / __text", "Card, mark tile and text column."), (".push-notification__source / __title / __body", "The three lines.")],
    "sources": ["notifications/push-notification/default", "notifications/push-notification/changed"],
    "drift": "none. Derived from Today copy; not in the Magic Patterns design.",
}

COMPONENTS = [pref_row, email_preview, push_notification]
