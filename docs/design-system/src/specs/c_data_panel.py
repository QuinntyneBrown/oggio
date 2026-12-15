"""Component extracted from "Your data": the data panel (L2-210 to L2-223).

Every specimen is lifted from a built mock with mockparts.part(). The panel is a settings section with a quiet action, a rule and a danger action.
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."


def panel(markup):
    return f'<div class="ds-block ds-force" style="max-width: 24rem">{markup}</div>'


P_DEFAULT = part("pages/account/default", "account__panel", 0)
P_REQUEST = part("pages/account/export-requesting", "account__panel", 0)
P_PENDING = part("pages/account/export-pending", "account__panel", 0)
P_FAILED = part("pages/account/export-failed", "account__panel", 0)
PANEL_CODE = """<section class="account__panel" aria-labelledby="acc-data">
  <h2 class="settings__title" id="acc-data">Your data</h2>
  <p class="settings__text">Everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.</p>
  <button class="btn btn--ghost" type="button"><svg class="icon" aria-hidden="true">…download…</svg>Download my data</button>
  <hr>
  <p>Closing your account deletes it all. Only want to start your household again? Do that from Household.</p>
  <button class="btn btn--danger-quiet" type="button"><svg class="icon" aria-hidden="true">…trash…</svg>Delete account</button>
</section>"""

data_panel = {
    "slug": "data-panel",
    "name": "Data panel",
    "group": "Oggio",
    "lead": "The two promises about a family’s data on My Account: take a copy, or close the account.",
    "native": "<code>&lt;section&gt;</code> with an <code>&lt;h2&gt;</code>",
    "overview": "<p>The panel holds one quiet action, “Download my data”, and, under a rule, one destructive action, “Delete account”. The rule and the words above the second action keep a visitor who only wants a copy away from the red button. "
                "The first action asks for a file that arrives by email; it does not download here. The second opens an alert <a href=\"dialog.html\">dialog</a> that asks first. "
                "From LG the panel sits on a raised, rounded surface in the side column; below that it is a plain section.</p>",
    "anatomy": {
        "figure": panel(P_DEFAULT),
        "callouts": [(5, 6), (22, 20), (42, 24), (60, 6), (84, 18)],
        "parts": [("Title", "“Your data”, a level-2 heading."), ("Explanation", "One sentence of what the file holds."), ("Quiet action", "A ghost button with a download icon."),
                  ("Rule", "A hairline between the two actions, decorative."), ("Danger action", "An outline button in the danger colour with a trash icon, after a sentence that says what it does and where the smaller step is.")],
    },
    "variants": [
        {"title": "Default", "html": panel(P_DEFAULT), "caption": "Both actions ready.", "code": PANEL_CODE},
        {"title": "Requesting", "html": panel(P_REQUEST), "caption": "The request is in flight: the button is busy and disabled by <code>aria-disabled</code> so it keeps focus."},
        {"title": "Pending", "html": panel(P_PENDING), "caption": "A file was asked for in the last hour: the button does nothing and a status line, read as its description, says where the file is going."},
        {"title": "Failed", "html": panel(P_FAILED), "caption": "The job could not send the file: an alert replaces the button and offers “Try again”."},
    ],
    "sizes": {"na": "One size. The ghost button is 44px tall and the danger button 48px, as designed. From LG the panel has 24px padding and a 24px radius, and 32px from XL."},
    "states": {"na": "The panel has no state of its own. Its buttons have the states of the <a href=\"button.html\">button</a>; requesting, pending and failed are shown above."},
    "responsive": ["Below MD the panel is a plain section in a single column and the ghost button’s text lines up with the heading.",
                   "From LG it is on a raised surface in the side column under “Sign out”. The danger button keeps its natural width at every size."],
    "theming": "The surface uses <code>--color-bg-subtle</code>; the danger action uses the danger tokens, so it reads in both themes.",
    "a11y": {
        "role": "A <code>section</code> named by its heading. The rule is decorative. In the pending state the button is <code>aria-disabled</code> and <code>aria-describedby</code> points at the status line.",
        "keys": [("Tab", "Moves to “Download my data”, then “Delete account”."), ("Enter, Space", "Activates the focused button.")],
        "focus": RING + " “Delete account” opens a dialog; when it closes without a change focus returns to the button.",
        "labelling": "Icons are <code>aria-hidden</code>. The danger action says “Delete account” in words, so it does not rely on colour. Status lines use <code>role=\"status\"</code>; the failed alert uses <code>role=\"alert\"</code>.",
        "contrast": [("Explanation on panel", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Danger text on panel", "--color-danger-fg", "--color-bg-subtle", 4.5),
                     ("Title on panel", "--color-fg-default", "--color-bg-subtle", 4.5)],
        "motion": "The busy spinner is static under reduced motion.",
        "touch": "Both buttons are at least 44px tall.",
    },
    "content": ["The explanation says what the file holds, not how it is sent: “Everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.”",
                "The sentence above the danger button names the consequence (“deletes it all”) and the gentler step (“Do that from Household”).",
                "A button names its action: “Download my data”, “Delete account”, never “OK” or “Continue”."],
    "dos": [
        (panel(P_DEFAULT), "Keep the destructive action apart from the copy, behind a rule and a sentence.",
         panel(P_DEFAULT.replace("<hr>", "")), "With no rule the two actions read as one group and the red button is easy to hit by mistake."),
        (panel(P_PENDING), "Say where the file is going and when, and make the line the button’s description.",
         panel(P_PENDING.replace('aria-describedby="acc-data-status"', "")), "A disabled-looking button with no explanation leaves a screen reader user guessing why."),
    ],
    "code": PANEL_CODE,
    "classes": [(".account__panel", "The section; a raised surface from LG."), (".settings__title", "The heading."), (".settings__text", "The explanation."),
                (".btn--ghost", "The quiet action."), (".btn--danger-quiet", "The outline danger action.")],
    "sources": ["pages/account/default", "pages/account/export-requesting", "pages/account/export-pending", "pages/account/export-failed"],
    "drift": "none. The panel is the account__panel section as drawn; the pending and failed variants are derived.",
}

COMPONENTS = [data_panel]
