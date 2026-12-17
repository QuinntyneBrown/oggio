"""Components of the inline plan editor (L2-025, L2-232 to L2-235).

Every specimen is lifted from a built mock with mockparts.part(). Source: the Magic Patterns design "Landing", screens Plans and
Regular Plans, and the shared PlanEditor (PlanFields, PlanRow, PlanEditor). The design edits a plan inline only in setup from XL.
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."


def box(markup, width="38rem"):
    return f'<div class="ds-block ds-force" style="max-width: {width}">{markup}</div>'


FIELDS = part("pages/setup-plans/adding", "plan-fields", 0)
PANE_ADD = part("pages/setup-plans/adding", "plan-pane", 0)
PANE_EDIT = part("pages/setup-plans/editing", "plan-pane", 0)
PANE_INVALID = part("pages/setup-plans/invalid", "plan-pane", 0)
PANE_BUSY = part("pages/setup-plans/saving", "plan-pane", 0)
SELECTED = part("pages/setup-plans/editing", "plan-row", 0)
GLANCE = part("pages/plans/default", "week-glance", 0)

# ------------------------------------------------------------------ plan fields ----
plan_fields = {
    "slug": "plan-fields", "name": "Plan fields", "group": "Oggio",
    "lead": "The six answers that describe one weekly plan, in one order wherever a plan is added or changed.",
    "native": "A text input, a radio group of chips, a text input, a <code>&lt;select&gt;</code> and two <code>&lt;input type=\"time\"&gt;</code>",
    "overview": "<p>Activity, Who goes, Where, then Every, From and Until on one row. The same fields sit in the plan sheet and in the <a href=\"plan-pane.html\">plan pane</a>, so a draft carries from one to the other. "
                "Every is a select of full day names; the times are native time inputs. Until must be after From.</p>",
    "anatomy": {"figure": box(FIELDS, "26rem"), "callouts": [(4, 6), (4, 28), (4, 58), (4, 86)],
                "parts": [("Activity", "Required, up to 60 characters."), ("Who goes", "A chip for each first name, then Everyone."), ("Where", "Optional, so we can allow for travel."), ("Every, From, Until", "One row of three controls.")]},
    "variants": [{"title": "Blank", "html": box(FIELDS, "26rem"), "caption": "Defaults: the first name, Saturday, 10:00 to 11:00.",
                  "code": '<div class="plan-fields">\n  <div class="field">…Activity…</div>\n  <fieldset role="radiogroup"><legend>Who goes</legend><div class="chip-group">…</div></fieldset>\n  <div class="field">…Where…</div>\n  <div class="plan-fields__when">…Every, From, Until…</div>\n</div>'}],
    "sizes": {"na": "Every control is at least 48px high."},
    "states": {"na": "Each control follows the <a href=\"text-field.html\">input</a>, <a href=\"select.html\">select</a> and <a href=\"chip-group.html\">chip group</a> states; an invalid time is marked with <code>aria-invalid</code>."},
    "responsive": ["The three-column row of Every, From and Until stays one row at every width; the controls shrink.", "Below 28rem of field space, time inputs hide the clock icon to leave room for the time.", "Text is 16px, so a phone does not zoom in on a field. Only below 19rem of field space, a 320px phone, do the day and times shrink to 12px."],
    "theming": "Controls use the input tokens, so both themes follow.",
    "a11y": {"role": "A group of labelled controls; Who goes is a <code>radiogroup</code> named by its legend.",
             "keys": [("Tab", "Moves through the fields in reading order."), ("Arrow keys", "Move between the Who goes chips."), ("Space", "Chooses the focused chip.")], "focus": RING,
             "labelling": "Every field has a visible label. An invalid time points to the message above the fields with <code>aria-describedby</code>.",
             "contrast": [("Label", "--color-fg-default", "--color-bg-surface", 4.5), ("Placeholder", "--color-fg-subtle", "--color-bg-surface", 3.0)],
             "motion": "None.", "touch": "Controls are at least 44px."},
    "content": ["Placeholders show an example: “Swimming lesson, church, soccer…”, “So we can allow for travel”.", "Days are spelled in full."],
    "dos": [(box(FIELDS, "26rem"), "Keep the same order in the sheet and the pane.", box(FIELDS, "26rem").replace("Activity", "What"), "A different name for a field in each surface is two forms to learn."),
            (box(FIELDS, "26rem"), "Ask Where as an optional field with a reason in its placeholder.", box(FIELDS.replace("So we can allow for travel", ""), "26rem"), "A bare Where does not say why we ask.")],
    "code": '<div class="plan-fields">…</div>',
    "classes": [(".plan-fields", "The stack of fields."), (".plan-fields__when", "The row of Every, From and Until.")],
    "sources": ["pages/setup-plans/adding", "dialogs/plan-editor/default"],
    "drift": "none. The pane and sheet share the same labelled controls.",
}

# ------------------------------------------------------------------ plan pane ----
PANE_CODE = """<section class="plan-pane" aria-labelledby="plan-pane-title">
  <h2 class="plan-pane__title" id="plan-pane-title">Change Swimming</h2>
  <div class="plan-pane__fields" role="group" aria-labelledby="plan-pane-title">…plan fields…</div>
  <div class="plan-pane__actions">
    <button class="btn" type="button">Save changes</button>
    <button class="btn btn--ghost" type="button">Cancel</button>
    <button class="btn btn--ghost btn--icon plan-pane__remove" type="button" aria-label="Remove Swimming">…</button>
  </div>
</section>"""
plan_pane = {
    "slug": "plan-pane", "name": "Plan pane", "group": "Oggio",
    "lead": "The add or change form that sits beside the saved plans in setup from XL.",
    "native": "A <code>&lt;section&gt;</code> containing the plan editor",
    "overview": "<p>Only the weekly plans step uses it, and only from XL. It holds the <a href=\"plan-fields.html\">plan fields</a> and a secondary button, so Finish stays the one primary action. "
                "Choosing a row's Change button fills the pane and outlines that row (see <a href=\"plan-row.html\">plan row</a>); Remove in the pane removes the plan at once, with no confirm and no Undo. "
                "Below XL the pane is hidden and the same fields open in the <a href=\"dialog.html\">sheet</a>. The Plans tab never uses the pane.</p>",
    "anatomy": {"figure": box(PANE_EDIT, "26rem"), "callouts": [(5, 6), (5, 50), (30, 92), (92, 92)],
                "parts": [("Heading", "Add a plan, or Change {title}."), ("Fields", "The plan fields."), ("Save and Cancel", "Secondary and ghost."), ("Remove", "An icon button in the danger tone.")]},
    "variants": [{"title": "Add", "html": box(PANE_ADD, "26rem"), "caption": "A blank form with a secondary Add plan button.", "code": PANE_CODE},
                 {"title": "Change", "html": box(PANE_EDIT, "26rem"), "caption": "Save changes, Cancel and Remove."},
                 {"title": "Invalid", "html": box(PANE_INVALID, "26rem"), "caption": "The message above the fields; From and Until are marked."},
                 {"title": "Saving", "html": box(PANE_BUSY, "26rem"), "caption": "Read-only, with a busy button."}],
    "sizes": {"na": "One size; it takes 1.15 of the two columns."},
    "states": {"na": "Add (blank), change, invalid and saving are shown above; the button is disabled while Activity is blank."},
    "responsive": ["Below XL it is not in the page: the list shows with an Add a plan tile that opens the sheet.", "From XL the step widens to the wide content width and the list and the pane sit side by side."],
    "theming": "A card on <code>--color-bg-surface</code> with a hairline ring.",
    "a11y": {"role": "A <code>section</code> named by its heading, with a group of labelled fields.",
             "keys": [("Tab", "Rows' Change buttons, then the fields, then Add plan or Save changes, Cancel and Remove, then Finish.")], "focus": RING,
             "labelling": "Remove is named “Remove {title}”. A message is an alert and takes focus.",
             "contrast": [("Heading", "--color-fg-default", "--color-bg-surface", 4.5), ("Remove icon", "--color-danger-fg", "--color-bg-surface", 4.5)],
             "motion": "None.", "touch": "Buttons are at least 44px."},
    "content": ["“Add a plan” and “Change {title}”.", "Save changes, Cancel; Remove is only an icon with its name."],
    "dos": [(box(PANE_EDIT, "26rem"), "Keep the button secondary so Finish stays the one primary.", box(PANE_EDIT.replace('class="btn"', 'class="btn btn--primary"'), "26rem"), "Two primary buttons ask the family to choose between finishing and adding."),
            (box(PANE_EDIT, "26rem"), "Name the icon-only Remove after its plan.", box(PANE_EDIT.replace('aria-label="Remove Swimming"', 'aria-label="Remove"'), "26rem"), "A bare “Remove” does not say which plan.")],
    "code": PANE_CODE,
    "classes": [(".plan-panes", "The two-column wrapper."), (".plan-pane / __title / __fields / __actions / __remove", "The pane and its parts."), (".plan-add-tile", "The tile below XL.")],
    "sources": ["pages/setup-plans/adding", "pages/setup-plans/editing", "pages/setup-plans/invalid", "pages/setup-plans/saving"],
    "drift": "none. The design shows Remove as an icon only; we keep its accessible name.",
}

# ------------------------------------------------------------------ week at a glance ----
week_glance = {
    "slug": "week-glance", "name": "Week at a glance", "group": "Oggio",
    "lead": "The week as seven strips that show where picks can and cannot go.",
    "native": "A decorative <code>&lt;section&gt;</code>; the plan list is the accessible source",
    "overview": "<p>On Plans from MD. Each day is a strip from 08:00 to 20:00; a plan is a block named with who goes, with a paler band of 30 minutes either side for travel. It sits under the list at MD and beside it from LG.</p>",
    "anatomy": {"figure": box(GLANCE, "26rem"), "callouts": [(5, 5), (5, 20), (60, 56)],
                "parts": [("Heading and line", "What the shading means."), ("Axis", "08:00, 12:00, 16:00, 20:00."), ("Block and band", "A plan and its travel time.")]},
    "variants": [{"html": box(GLANCE, "26rem"), "caption": "Three plans.", "code": '<section class="week-glance" aria-labelledby="wg-title">…<div class="week-glance__chart" aria-hidden="true">…</div></section>'}],
    "sizes": {"na": "One size."}, "states": {"na": "Not interactive."},
    "responsive": ["Hidden below MD.", "Straight under the list at MD, before Evenings for two; sticky beside both from LG."],
    "theming": "<code>--color-bg-subtle</code> card; blocks use the brand accent, bands <code>--color-accent-subtle</code>.",
    "a11y": {"role": "The chart is <code>aria-hidden</code>; every block has a <code>title</code>.", "keys": [], "focus": "Not focusable.",
             "labelling": "The list beside it says the same things in text.",
             "contrast": [("Day label", "--color-fg-muted", "--color-bg-subtle", 4.5)], "motion": "None.", "touch": "Not interactive."},
    "content": ["“Shaded time is kept clear, with time either side for travel.” The real time is the trip, or 15 minutes when we don’t know the place, so no number is given."],
    "dos": [(box(GLANCE, "26rem"), "Treat it as a picture of the list.", box(GLANCE.replace('aria-hidden="true"', ""), "26rem"), "Read aloud, the strips repeat every plan twice."),
            (box(GLANCE, "26rem"), "Show it from MD, beside or under the list.", box(GLANCE.replace('class="week-glance"', 'class="week-glance" style="display:block"'), "26rem"), "On a phone it pushes the list down for a picture of the same plans.")],
    "code": '<section class="week-glance">…</section>',
    "classes": [(".week-glance", "The card."), (".week-glance__chart / __axis / __day / __track / __block / __buffer", "The strips.")],
    "sources": ["pages/plans/default", "pages/plans/limit"], "drift": "none.",
}

COMPONENTS = [plan_fields, plan_pane, week_glance]
