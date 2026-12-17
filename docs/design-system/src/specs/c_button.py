"""Button — the template every component spec follows."""
from kit import icon

PLUS = icon("plus")
TRASH = icon("trash")
X = icon("x")

# State columns: (heading, attributes put where {s} is in each row template).
STATES = [("Default", ""), ("Hover", 'data-state="hover"'), ("Focus", 'data-state="focus"'),
          ("Active", 'data-state="active"'), ("Disabled", "disabled"), ("Loading", 'aria-busy="true"')]


def b(cls, label):
    return f'<button class="btn {cls}" type="button" {{s}}>{label}</button>'


COMPONENTS = [{
    "slug": "button",                      # matches "/* == component: button ==" in components.css
    "name": "Button",
    "group": "Actions",                    # Actions | Inputs | Navigation | Containers | Data display | Feedback | Oggio
    "lead": "Pill-shaped actions: continue, save, add, delete. One ink primary per view.",
    "native": "Native <code>&lt;button&gt;</code>",
    "overview": "<p>Use a button when activating it changes something. Use a <a href=\"link.html\">link</a> when it only takes the person somewhere. "
                "Oggio's buttons are pills; the primary is ink, the brand accent is violet for the front-door call to action, and everything else is quieter so the one next step is obvious.</p>"
                "<ul><li><b>Primary</b>: the one action the view exists for.</li><li><b>Accent</b>: the violet front-door action on the landing page (e.g. Find events).</li><li><b>Secondary</b>: another action of equal weight.</li>"
                "<li><b>Ghost</b>: Back, Skip, close and other low emphasis actions.</li><li><b>Danger</b>: confirming a destructive action inside a dialog.</li>"
                "<li><b>Quiet danger</b>: opening that dialog from a page.</li><li><b>Tile</b>: an action with an icon that stands beside a field, with a field's size and corners.</li></ul>",
    "anatomy": {
        "figure": f'<button class="btn btn--primary" type="button">{PLUS}Add a plan</button>',
        "callouts": [(36, 22), (54, 22), (68, 68)],
        "parts": [("Leading icon (optional)", "<code>--icon-size-sm</code>, inherits the label colour, <code>aria-hidden</code>."),
                  ("Label", "A verb phrase in sentence case; also the accessible name."),
                  ("Container", "48px tall, fully rounded, <code>--space-6</code> side padding, 1px border.")],
    },
    "variants": [
        {"note": "Variants change emphasis, not meaning.",
         "html": '<button class="btn btn--primary" type="button">Primary</button><button class="btn btn--accent" type="button">Find events</button><button class="btn" type="button">Secondary</button>'
                 '<button class="btn btn--ghost" type="button">Ghost</button><button class="btn btn--link" type="button">Link</button>'
                 '<button class="btn btn--danger" type="button">Danger</button><button class="btn btn--danger-quiet" type="button">Quiet danger</button>',
         "caption": "Ink primary, violet brand accent, outlined secondary, borderless ghost, two levels of danger.",
         "code": '<button class="btn btn--primary" type="button">Continue</button>\n<button class="btn btn--accent" type="button">Find events</button>\n<button class="btn btn--ghost" type="button">Skip this question</button>'},
        {"title": "Icon, tile and block",
         "html": f'<button class="btn btn--primary" type="button">{PLUS}Add a plan</button>'
                 f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close">{X}</button>'
                 f'<div class="ds-block"><button class="btn btn--tile" type="button">{icon("locate")}Use my location</button></div>'
                 '<div class="ds-block"><button class="btn btn--accent btn--block" type="button">Find events</button></div>',
         "caption": "Icon-only buttons need an aria-label."},
    ],
    "sizes": {"note": "Small is 44px (inside rows and cards); medium, the default, and large are 48px. Every size has a 15px semibold label. "
                      "<code>.btn--lg</code> marks a page's main action and currently matches the default.",
              "html": '<button class="btn btn--primary btn--sm" type="button">Small · 44px</button>'
                      '<button class="btn btn--primary" type="button">Default · 48px</button>'
                      '<button class="btn btn--primary btn--lg" type="button">Large · 48px</button>'},
    "states": {"note": "Pointer and focus states are forced with <code>data-state</code>; real pages get them from the pseudo-classes, <code>disabled</code> and <code>aria-busy</code>.",
               "columns": STATES,
               "rows": [("Primary", b("btn--primary", "Save")), ("Accent", b("btn--accent", "Find events")), ("Secondary", b("", "Change")), ("Ghost", b("btn--ghost", "Back")),
                        ("Link", b("btn--link", "Why?")), ("Danger", b("btn--danger", "Delete")), ("Quiet danger", b("btn--danger-quiet", "Remove")),
                        ("Icon", f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close" {{s}}>{X}</button>')],
               "extra": "<ul><li><b>Loading</b> keeps the width, swaps the label for a spinner and ignores further presses.</li>"
                        "<li><b>Signing out…</b> keeps the visible label beside the spinner. With reduced motion, static dots replace the spinner. Set <code>aria-busy</code> and <code>aria-disabled</code> together, keep focus on the button and ignore repeated activation.</li>"
                        "<li><b>Disabled</b> is 45% opaque and not focusable.</li></ul>"},
    "responsive": [
        "Below <code>--layout-breakpoint-md</code> (768px) onboarding, welcome and sheet actions are full width, primary nearest the thumb.",
        "From 768px the onboarding bar puts the primary on the right with a minimum of <code>--layout-action-min</code>.",
        "Labels do not wrap; shorten a label that would at 360px.",
    ],
    "theming": "Every variant sets the component tokens <code>--btn-bg</code>, <code>--btn-fg</code>, <code>--btn-border</code>, "
               "<code>--btn-bg-hover</code> and <code>--btn-bg-active</code> from semantic tokens. In dark theme the accent flips to cream with ink text.",
    "a11y": {
        "role": "Native <code>&lt;button type=\"button\"&gt;</code>, or <code>type=\"submit\"</code> inside a form. No ARIA role.",
        "keys": [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."),
                 ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")],
        "focus": "A 2px <code>--color-focus-ring</code> outline with a 2px offset, on <code>:focus-visible</code> only.",
        "labelling": "The visible label is the name. Icon-only buttons set <code>aria-label</code> to the verb. A loading button sets <code>aria-busy</code>. When its text changes, the accessible name follows the visible label.",
        "contrast": [("Label on primary", "--color-fg-on-accent", "--color-accent", 4.5),
                     ("Label on accent", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5),
                     ("Ghost label on page", "--color-fg-muted", "--color-bg-canvas", 4.5),
                     ("Label on danger", "--color-fg-on-danger", "--color-danger-solid", 4.5),
                     ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)],
        "motion": "Colour transitions over <code>--duration-fast</code>; pressing scales to <code>--press-scale</code>. Reduced motion removes both.",
        "touch": "Every size is at least 44px tall, above the 24px minimum of WCAG 2.5.8.",
    },
    "content": ["Verb phrases in sentence case: \"Continue\", \"Add a plan\", \"Delete everything\". Never \"OK\" or \"Submit\".",
                "Destructive labels name what is lost.", "Do not change the label while loading; put progress text nearby in a live region."],
    "dos": [
        ('<button class="btn btn--ghost" type="button">Skip this question</button><button class="btn btn--primary" type="button">Continue</button>',
         "One ink primary with a quiet way past it.",
         '<button class="btn btn--primary" type="button">Skip</button><button class="btn btn--primary" type="button">Continue</button>',
         "Two primaries compete."),
        (f'<button class="btn btn--danger-quiet" type="button">{TRASH}Delete everything</button>', "Open the confirmation with the quiet danger style.",
         f'<button class="btn btn--danger" type="button">{TRASH}Delete everything</button>',
         "A solid danger button on a settings page reads as the main action."),
    ],
    "code": '<button class="btn btn--primary btn--lg" type="submit">Continue</button>\n'
            '<button class="btn btn--ghost btn--icon" type="button" aria-label="Close"><svg class="icon" aria-hidden="true">…</svg></button>\n'
            '<button class="btn btn--primary" type="submit" aria-busy="true">Save</button>',
    "classes": [(".btn", "Base: outlined pill."), (".btn--primary / --accent / --ghost / --link / --danger / --danger-quiet", "Variant."),
                (".btn--sm / --lg", "Size."), (".btn--icon", "Square icon-only; needs <code>aria-label</code>."),
                (".btn--tile", "Full width, with a field's corners."), (".btn--block", "Full-width pill."), ('aria-busy="true"', "Loading."), ("data-state", "Documentation only.")],
    "sources": ["pages/welcome/default", "pages/setup-about/submitting", "pages/household/default", "dialogs/plan-editor/default", "dialogs/delete-household/default"],
    "drift": "<code>.btn:disabled</code> was 50% in the starter layer and 45% in the product layer (now 45% everywhere); ghost hover now applies to the forced hover state too.",
}]
