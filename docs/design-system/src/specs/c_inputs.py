"""Link, menu and the form controls."""
from mockparts import part
from kit import icon

BASE = [("Default", ""), ("Hover", 'data-state="hover"'), ("Focus", 'data-state="focus"'),
        ("Active", 'data-state="active"'), ("Disabled", "disabled")]
FIELD = BASE + [("Read-only", "readonly"), ("Invalid", 'aria-invalid="true"')]
INTERESTS = ["Animals", "Painting", "Swimming"]


def appearance(compact=False, attrs=""):
    out = ""
    for value, label, ic in (("light", "Light", "sun"), ("dark", "Dark", "moon"), ("system", "Auto", "monitor")):
        checked = " checked" if value == "system" else ""
        extra = f' {attrs}' if attrs and value == "light" else ""
        aria = f' aria-label="{label}"' if compact else ""
        text = "" if compact else f"<span>{label}</span>"
        out += f'<label class="appearance__option"><input type="radio" name="appearance" value="{value}"{checked}{aria}{extra}>{icon(ic)}{text}</label>'
    cls = "appearance appearance--compact" if compact else "appearance"
    return f'<div class="{cls}" role="radiogroup" aria-label="Appearance">{out}</div>'


def block(html):
    return f'<div class="ds-block">{html}</div>'


def lab(text, suffix=""):
    return f'<label class="field__label" for="f{{n}}{suffix}">{text}</label>'


def field(label, control, extra="", cls="", suffix=""):
    return block(f'<div class="field{cls}">{lab(label, suffix)}{control}{extra}</div>')


def inp(attrs, suffix="", cls="input"):
    return f'<input class="{cls}" id="f{{n}}{suffix}" {attrs}>'


def area(attrs, text="", suffix=""):
    return f'<textarea class="textarea" id="f{{n}}{suffix}" {attrs}>{text}</textarea>'


def sel(attrs="", suffix="", options=("Saturday", "Sunday"), cls="select"):
    return f'<select class="{cls}" id="f{{n}}{suffix}" {attrs}>' + "".join(f"<option>{o}</option>" for o in options) + "</select>"


def err(text, suffix="-e"):
    return f'<span class="field__error" id="f{{n}}{suffix}">{icon("alert-circle")}{text}</span>'


def choice(kind, text, attrs="", small=""):
    body = f'<span class="choice__text"><span>{text}</span><small>{small}</small></span>' if small else f"<span>{text}</span>"
    name = 'name="pick" ' if kind == "radio" else ""
    return f'<label class="choice"><input type="{kind}" {name}{attrs}>{body}</label>'


def group(legend, inner):
    return block(f"<fieldset><legend>{legend}</legend>{inner}</fieldset>")


def switch(text, attrs="", first=False):
    control = f'<input type="checkbox" role="switch" {attrs}>'
    words = f"<span>{text}</span>"
    return f'<label class="switch">{words + control if first else control + words}</label>'


def item(text, ic="", attrs="", cls="", tail="", role="menuitem"):
    return (f'<li role="none"><button class="menu__item{cls}" type="button" role="{role}" {attrs}>'
            f'{icon(ic) if ic else ""}{text}{tail}</button></li>')


GO = icon("chevron-right", "icon menu__go")


def menu(label, items, height="20rem"):
    return (f'<div class="ds-contain ds-force" style="height: {height}"><div class="menu-anchor">'
            f'<button class="btn btn--sm" type="button" aria-haspopup="menu" aria-expanded="true">{label}{icon("chevron-down")}</button>'
            f'<ul class="menu" role="menu" aria-label="{label}">{items}</ul></div></div>')


PLAN_ITEMS = (item("Change", "pencil") + item("Skip this week", "calendar", 'aria-disabled="true"')
              + '<li class="menu__divider" role="separator"></li>' + item("Remove", "trash", cls=" menu__item--danger"))


def menu_row(text, ic, cls=""):
    return (f'<div class="ds-block" role="menu" aria-label="{text} state">'
            f'<button class="menu__item{cls}" type="button" role="menuitem" {{s}}>{icon(ic)}{text}</button></div>')


def day(num, name, dot="", pressed="false", attrs="", title=""):
    cls = f" cal__dot--{dot}" if dot else ""
    label = name + (f", {title}" if title else "")
    shown = f'<span class="cal__pick" aria-hidden="true">{title}</span>' if title else ""
    return (f'<div class="cal__cell"><button class="cal__day" type="button" aria-pressed="{pressed}" aria-label="{label}" {attrs}>{num}'
            f'<span class="cal__dot{cls}" aria-hidden="true"></span></button>{shown}</div>')


CAL = ('<div class="ds-block"><div class="cal" role="group" aria-label="15 to 21 June">'
       + "".join(f'<span class="cal__dow" aria-hidden="true">{d[0]}<span>{d[1:]}</span></span>' for d in ("Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"))
       + day(15, "Monday 15 June: No picks") + day(16, "Tuesday 16 June: Likely", "likely", title="Lego builders")
       + day(17, "Wednesday 17 June: Likely", "likely", title="Pyjama storytime")
       + day(18, "Thursday 18 June: No picks") + day(19, "Friday 19 June: Early look", "early", "true", title="Family movie night")
       + day(20, "Saturday 20 June: Verified", "verified", title="Saturday farm visit")
       + day(21, "Sunday 21 June: Early look", "early", title="Paper boat regatta") + "</div></div>")

WEEKDAYS = group("Every", '<div class="weekday-grid">' + "".join(
    f'<label class="chip"><input type="radio" name="day" value="{d}" aria-label="{d}" {"checked" if d == "Saturday" else ""}>{d[:2]}</label>'
    for d in ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]) + "</div>")

TIMES = block('<div class="time-grid">'
              f'<div class="field">{lab("From", "a")}{inp("type=\"time\" value=\"09:00\"", "a")}</div>'
              f'<div class="field">{lab("Until", "b")}{inp("type=\"time\" value=\"10:00\"", "b")}</div></div>')


def rng(attrs="", value=25, label="Furthest you’ll drive", output=True):
    out = f'<output class="range-field__value" for="f{{n}}" aria-hidden="true">{value} min</output>' if output else ""
    return block(f'<div class="range-field"><div class="range-field__head">{lab(label)}{out}</div>'
                 f'<input class="range" id="f{{n}}" type="range" min="5" max="60" step="5" value="{value}" aria-valuetext="{value} minutes" {attrs}>'
                 '<div class="range-field__ends" aria-hidden="true"><span>Round the corner</span><span>An hour</span></div></div>')


def options(kind, names, checked=()):
    return "".join(f'<label class="chip"><input type="{kind}" name="who" value="{v}" {"checked" if v in checked else ""}>{icon("check", "icon chip__check")}{v}</label>'
                   for v in names)


def cards(values, checked):
    return "".join(f'<label class="option-card"><input type="radio" name="home" value="{v}" {"checked" if v == checked else ""}>{v}'
                   f'<span class="option-card__tick">{icon("check")}</span></label>' for v in values)


SUMMARY = (f'<div class="alert alert--danger form-summary" role="alert">{icon("alert-circle")}<div class="alert__body">'
           '<p class="alert__title">Check two answers.</p><ul><li><a href="#">Add your first name</a></li>'
           '<li><a href="#">Enter an age from 0 to 17</a></li></ul></div></div>')

ACTIONS = ('<div class="ds-block"><div class="form-actions"><button class="btn btn--ghost" type="button">Cancel</button>'
           '<button class="btn btn--primary" type="submit">Add plan</button></div></div>')

FIELD_TOKENS_NOTE = ("Every field reads <code>--field-bg</code> (from <code>--color-bg-surface</code>) and <code>--field-border</code> "
                     "(from <code>--color-border-strong</code>); both follow the theme.")

TEXT_CONTRAST = [("Value on field", "--color-fg-default", "--color-bg-surface", 4.5),
                 ("Field border on page", "--color-border-strong", "--color-bg-canvas", 3),
                 ("Error border on page", "--color-danger-solid", "--color-bg-canvas", 3),
                 ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)]
CHOICE_CONTRAST = [("Label on page", "--color-fg-default", "--color-bg-canvas", 4.5),
                   ("Mark on accent", "--color-fg-on-accent", "--color-accent", 3),
                   ("Box border on page", "--color-border-strong", "--color-bg-canvas", 3),
                   ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)]
RING = "A <code>--focus-ring-width</code> <code>--color-focus-ring</code> outline."
TAB = ("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order.")


COMPONENTS = [
    {
        "slug": "link", "name": "Link", "group": "Actions",
        "lead": "Underlined text that takes you somewhere: a listing, a licence, another page.",
        "native": "Native <code>&lt;a href&gt;</code>",
        "overview": "<p>Use a link when activating it only navigates. If it changes something, use a <a href=\"button.html\">button</a>. "
                    "The element is styled directly, so no class is needed. A link that must read as the main action takes button classes, "
                    "as \"See the listing\" does on Today.</p>",
        "anatomy": {"figure": '<a href="#">Open Government Licence</a>', "callouts": [(46, 28), (54, 72)],
                    "parts": [("Text", "Names the destination, in <code>--color-fg-link</code>."),
                              ("Underline", "Hairline at rest, thick on hover, offset 0.15em.")]},
        "variants": [
            {"title": "Inline", "html": block('<p>Branch locations © <a href="#">OpenStreetMap contributors</a>.</p>'),
             "caption": "Inherits the size of the text around it.", "code": '<a href="#">OpenStreetMap contributors</a>'},
            {"title": "Standalone with icon", "html": f'<a class="cluster" href="#">{icon("map-pin")}Rockcliffe Park branch</a>',
             "caption": "The global reset makes an <code>svg</code> a block, so lay the icon out with <code>.cluster</code>."},
            {"title": "External", "html": '<a href="#" rel="noopener noreferrer">City of Ottawa open data licence<span class="visually-hidden"> (opens in a new tab)</span></a>',
             "caption": "Announce the new tab in the name.",
             "code": '<a href="https://…" target="_blank" rel="noopener noreferrer">Licence<span class="visually-hidden"> (opens in a new tab)</span></a>'},
        ],
        "sizes": {"na": "A link takes the font size of its context."},
        "states": {"note": "Links have no disabled state: remove the <code>href</code> or the link. Visited links keep the same colour, "
                           "and pressing has no style of its own.",
                   "columns": BASE[:4] + [("Visited", 'data-state="visited"')],
                   "rows": [("Inline", '<a href="#" {s}>See the listing</a>'),
                            ("With icon", f'<a class="cluster" href="#" {{s}}>{icon("arrow-up-right")}Event page</a>')]},
        "responsive": ["Wraps with its sentence.", "Give a standalone link its own line on narrow screens."],
        "theming": "<code>--color-fg-link</code> and <code>--color-fg-link-hover</code> follow the theme.",
        "a11y": {"role": "Native <code>&lt;a href&gt;</code>. No ARIA role.",
                 "keys": [TAB, ("<kbd>Enter</kbd>", "Follows the link.")],
                 "focus": RING,
                 "labelling": "The text says where it goes and makes sense out of context. Hidden text adds what sighted people see nearby.",
                 "contrast": [("Link on page", "--color-fg-link", "--color-bg-canvas", 4.5),
                              ("Hovered link on page", "--color-fg-link-hover", "--color-bg-canvas", 4.5),
                              ("Link on card", "--color-fg-link", "--color-bg-surface", 4.5)],
                 "motion": "None.",
                 "touch": "A text link is at least <code>--target-comfortable</code> (44px) tall. Padding makes the target and an equal negative margin keeps the line height. Drop the margin where links sit on neighbouring lines."},
        "content": ["Name the destination: \"See the listing\", never \"click here\".",
                    "Add the event's name in hidden text when several links read the same."],
        "dos": [
            ('<p>Contains information under the <a href="#">Open Government Licence</a>.</p>', "Link the words that name the destination.",
             '<p>For the licence, <a href="#">click here</a>.</p>', "\"Click here\" says nothing out of context."),
            ('<button class="btn btn--ghost" type="button">Skip this question</button>', "Skipping changes the flow, so it is a button.",
             '<a href="#">Delete everything</a>', "A link that destroys data looks harmless."),
        ],
        "code": '<a href="https://…" target="_blank" rel="noopener noreferrer">See the listing<span class="visually-hidden"> (opens in a new tab)</span></a>',
        "classes": [("a", "Styled by element."), (".cluster", "Lays out an icon beside the text."), ("data-state", "Documentation only.")],
        "sources": ["pages/today/default"],
    },
    {
        "slug": "menu", "name": "Menu", "group": "Actions",
        "lead": "A short list of actions that drops from a button.",
        "native": "ARIA menu button",
        "overview": "<p>Use a menu for three or more secondary actions on one item. With one or two, show buttons. "
                    "For choosing a value in a form, use <a href=\"select.html\">select</a>. The CSS styles the panel and items; "
                    "opening, closing and arrow keys need script.</p>",
        "anatomy": {"figure": menu("Plan options", PLAN_ITEMS), "callouts": [(8, 4), (4, 36), (4, 62)],
                    "parts": [("Menu button", "Carries <code>aria-haspopup</code> and <code>aria-expanded</code>."),
                              ("Panel", "At least 12rem wide, <code>--shadow-3</code>, at <code>--z-dropdown</code>."),
                              ("Item", "<code>--control-height-sm</code> tall, semibold, optional leading icon.")]},
        "variants": [
            {"title": "Icons, divider and danger item", "html": menu("Plan options", PLAN_ITEMS),
             "caption": "The destructive item comes last, after a divider.",
             "code": '<div class="menu-anchor">\n  <button class="btn" type="button" aria-haspopup="menu" aria-expanded="true">Plan options</button>\n'
                     '  <ul class="menu" role="menu" aria-label="Plan options">\n    <li role="none"><button class="menu__item" type="button" role="menuitem">Change</button></li>\n  </ul>\n</div>'},
            {"title": "Shortcuts", "html": menu("Plan actions", item("Add a plan", "plus", tail="<kbd>N</kbd>") + item("Refresh", "refresh", tail="<kbd>R</kbd>"), "12rem"),
             "caption": "A <code>kbd</code> is pushed to the end. Show one only if the shortcut exists."},
            {"title": "Actions that open something", "html": menu("Actions", item("Details", "pencil", tail=GO) + item("Find a date", "calendar", tail=GO)
                                                                 + item("<span>Put on the home page<small>Needs a cover image</small></span>", "home", 'aria-disabled="true"'), "14rem"),
             "caption": "An arrow ends an action that opens a page or a question. An unavailable action says why, and has no arrow."},
            {"title": "Checkable items", "html": menu("Show", item("Free only", "check", 'aria-checked="true"', role="menuitemcheckbox")
                                                      + item("Verified only", "", 'aria-checked="false"', role="menuitemcheckbox"), "12rem"),
             "caption": "There is no checked style: draw a check icon and set <code>aria-checked</code>."},
        ],
        "sizes": {"na": "One size."},
        "states": {"note": "Hover and keyboard focus both fill the row with <code>--color-bg-subtle</code>. The forced Focus column also shows the "
                           "global outline, which real keyboard focus removes. Disabled items use <code>aria-disabled</code> and stay focusable.",
                   "columns": BASE[:4] + [("Disabled", 'aria-disabled="true"')],
                   "rows": [("Item", menu_row("Change", "pencil")), ("Danger", menu_row("Remove", "trash", " menu__item--danger"))],
                   "extra": "<p>Expanded: the panel is in the DOM and visible; closed, it is <code>hidden</code>.</p>"},
        "responsive": ["The panel opens below the start edge of its button and does not flip; keep the button away from the end edge.",
                       "On phones prefer a bottom sheet for more than five actions."],
        "theming": "Panel uses <code>--color-bg-surface-raised</code> and <code>--color-border-default</code>.",
        "a11y": {"role": "APG Menu Button: <code>role=\"menu\"</code> with <code>menuitem</code> children; the button sets "
                         "<code>aria-haspopup=\"menu\"</code> and <code>aria-expanded</code>.",
                 "keys": [("<kbd>Enter</kbd>, <kbd>Space</kbd>, <kbd>↓</kbd>", "Opens and focuses the first item."),
                          ("<kbd>↑</kbd> / <kbd>↓</kbd>", "Moves between items, wrapping."),
                          ("<kbd>Home</kbd> / <kbd>End</kbd>", "First or last item."), ("Letter", "Type-ahead."),
                          ("<kbd>Esc</kbd>", "Closes and returns focus to the button."), ("<kbd>Tab</kbd>", "Closes and moves on.")],
                 "focus": "A background fill only (<code>outline: none</code>), which is faint against the panel.",
                 "labelling": "Name the menu after its button. Icons are <code>aria-hidden</code>.",
                 "contrast": [("Item on panel", "--color-fg-default", "--color-bg-surface-raised", 4.5),
                              ("Danger item on panel", "--color-danger-fg", "--color-bg-surface-raised", 4.5),
                              ("Item on focused row", "--color-fg-default", "--color-bg-subtle", 4.5)],
                 "motion": "Scales in over <code>--duration-fast</code>; reduced motion removes it.",
                 "touch": "Items are at least 44px tall."},
        "content": ["Verb first, sentence case: \"Change\", \"Skip this week\", \"Remove\".", "Keep to about seven items."],
        "dos": [
            (menu("Plan options", item("Change", "pencil") + '<li class="menu__divider" role="separator"></li>' + item("Remove", "trash", cls=" menu__item--danger"), "10rem"),
             "Separate the destructive item and put it last.",
             menu("Plan options", item("Remove", "trash") + item("Change", "pencil"), "10rem"), "Remove first, styled like any other item."),
            ('<button class="btn btn--ghost btn--sm" type="button">Change Ballet</button>', "A single action stays a visible button.",
             menu("More", item("Change", "pencil"), "8rem"), "A menu of one hides the only action."),
        ],
        "code": '<ul class="menu" role="menu" aria-label="Plan options">\n  <li role="none"><button class="menu__item" type="button" role="menuitem">Change</button></li>\n'
                '  <li class="menu__divider" role="separator"></li>\n  <li role="none"><button class="menu__item menu__item--danger" type="button" role="menuitem">Remove</button></li>\n</ul>',
        "classes": [(".menu-anchor", "Positioning parent of button and panel."), (".menu", "Floating panel."), (".menu__item", "Action row."),
                    (".menu__item--danger", "Destructive action."), (".menu__divider", "Section separator."), (".menu__go", "The arrow of an action that opens something."), ('aria-disabled="true"', "Unavailable item.")],
        "sources": [],
    },
    {
        "slug": "text-field", "name": "Text field", "group": "Inputs",
        "lead": "One line of typed text: a first name, an age, a place.",
        "native": "Native <code>&lt;input&gt;</code>",
        "overview": "<p>Use for short free answers. Wrap it in a <a href=\"form-field.html\">form field</a> for its label, help and error. "
                    "Use <a href=\"textarea.html\">textarea</a> for more than a line.</p>",
        "anatomy": {"figure": field("City or postal code", inp('type="text" placeholder="e.g. Ottawa or K1M"')), "callouts": [(8, 20), (30, 68), (92, 68)],
                    "parts": [("Label", "Always visible."), ("Value or placeholder", "The placeholder is an example, not the label."),
                              ("Field", "48px tall, <code>--radius-md</code>, 1px <code>--color-border-strong</code>.")]},
        "variants": [
            {"title": "Text and number",
             "html": field("Your first name", inp('type="text" placeholder="e.g. Maya" autocomplete="given-name"', "a"), suffix="a")
                     + field("Age in years", inp('type="text" inputmode="numeric" value="8"', "b"), suffix="b"),
             "caption": "Ages use a text input with <code>inputmode=\"numeric\"</code>, which avoids spinner arrows.",
             "code": '<input class="input" id="age" type="text" inputmode="numeric">'},
            {"title": "Email, password with toggle",
             "html": field("Email", inp('type="email" autocomplete="email"', "a"), suffix="a")
                     + field("Password", '<div class="input-group">' + inp('type="password" autocomplete="current-password"', "b")
                             + '<button class="btn" type="button" aria-pressed="false">Show</button></div>', suffix="b"),
             "caption": "Core set only: Oggio has no accounts. The toggle needs script."},
            {"title": "Search, addons and counter",
             "html": block('<label class="visually-hidden" for="f{n}s">Search plans</label><div class="search">' + icon("locate")
                           + inp('type="search" placeholder="Search plans"', "s") + "</div>")
                     + field("Cost", '<div class="input-group"><span class="addon" aria-hidden="true">$</span>'
                             + inp('type="text" inputmode="decimal" aria-describedby="f{n}-u"', "p") + '<span class="addon" id="f{n}-u">CAD</span></div>', suffix="p")
                     + field("Activity", inp('type="text" maxlength="60" value="Ballet" aria-describedby="f{n}-c"', "c"),
                             '<span class="field__counter" id="f{n}-c">6 / 60</span>', suffix="c"),
             "caption": "<code>.search</code> places a leading icon; <code>.input-group</code> joins addons, such as the start of an address; <code>og-text-field</code> takes it as <code>prefix</code>. The counter needs script."},
        ],
        "sizes": {"note": "Small 44px, default 48px, large 56px.",
                  "html": field("Small", inp('type="text"', "a", "input input--sm"), suffix="a") + field("Default", inp('type="text"', "b"), suffix="b")
                          + field("Large", inp('type="text"', "c", "input input--lg"), suffix="c")},
        "states": {"note": "Pressing has no separate style. Read-only sinks the background and is used while a form saves.",
                   "columns": FIELD,
                   "rows": [("Empty", field("Your first name", inp('type="text" placeholder="e.g. Maya" {s}'))),
                            ("Filled", field("Your first name", inp('type="text" value="Maya" {s}'))),
                            ("Required", field("Your first name", inp('type="text" required {s}')))]},
        "responsive": ["Fills its container; <code>.field--narrow</code> limits short answers.", "Side by side fields use a grid, never fixed widths."],
        "theming": FIELD_TOKENS_NOTE,
        "a11y": {"role": "Native <code>&lt;input&gt;</code> with the matching <code>type</code>, <code>autocomplete</code> and <code>inputmode</code>.",
                 "keys": [TAB, ("<kbd>Enter</kbd>", "Submits the form.")],
                 "focus": RING + " The border takes the same colour.",
                 "labelling": "<code>label for</code>; help and error through <code>aria-describedby</code>; <code>aria-invalid</code> when rejected. "
                              "A required field sets <code>required</code>; say which are optional.",
                 "contrast": TEXT_CONTRAST + [("Placeholder on field", "--color-fg-subtle", "--color-bg-surface", 4.5)],
                 "motion": "Border colour transitions over <code>--duration-fast</code>.",
                 "touch": "At least 44px tall."},
        "content": ["Labels are short noun phrases: \"Your first name\".", "Placeholders give an example starting \"e.g.\".",
                    "Errors say what to type: \"Enter an age from 0 to 17.\""],
        "dos": [
            (field("City or postal code", inp('type="text" placeholder="e.g. Ottawa or K1M"')), "Visible label, example in the placeholder.",
             block('<input class="input" type="text" aria-label="City or postal code" placeholder="City or postal code">'), "The label vanishes as soon as typing starts."),
            (field("Age in years", inp('type="text" inputmode="numeric" value="8"'), cls=" field--narrow"), "Width hints at a short answer.",
             field("Age in years", inp('type="number" value="8"')), "Spinner arrows and scroll wheel changes invite mistakes."),
        ],
        "code": '<label class="field__label" for="first-name">Your first name</label>\n'
                '<input class="input" id="first-name" name="first-name" type="text" autocomplete="given-name">',
        "classes": [(".input", "Base field."), (".input--sm / --lg", "Size."), (".input-group / .addon", "Prefix or suffix."),
                    (".search", "Leading icon."), ('aria-invalid="true"', "Invalid."), ("readonly / disabled", "Native states.")],
        "sources": ["pages/setup-about/default", "pages/setup-location/default", "pages/setup-partner/invalid", "dialogs/plan-editor/default"],
    },
    {
        "slug": "textarea", "name": "Textarea", "group": "Inputs",
        "lead": "Several lines of text.",
        "native": "Native <code>&lt;textarea&gt;</code>",
        "overview": "<p>Core set: no Oggio screen asks for long text yet. Use it only when one line cannot hold the answer. "
                    "It shares the <a href=\"text-field.html\">text field</a> look.</p>",
        "anatomy": {"figure": field("Anything we should know?", area('rows="3"')), "callouts": [(8, 10), (40, 55), (95, 90)],
                    "parts": [("Label", "Always visible."), ("Text area", "Minimum height 2.5 times <code>--control-height-md</code>."),
                              ("Resize handle", "Vertical only.")]},
        "variants": [
            {"title": "Plain and with counter",
             "html": field("Anything we should know?", area('rows="3" maxlength="200" aria-describedby="f{n}-c"', "Ada naps after lunch."),
                           '<span class="field__counter" id="f{n}-c">21 / 200</span>'),
             "caption": "The counter is updated by script. Auto-grow is not implemented; people drag the handle.",
             "code": '<textarea class="textarea" id="note" rows="3" maxlength="200"></textarea>'},
        ],
        "sizes": {"na": "One size; set <code>rows</code> (at least 2) for more height."},
        "states": {"note": "Pressing has no separate style. A <code>readonly</code> textarea currently looks the same as an editable one.",
                   "columns": FIELD,
                   "rows": [("Empty", field("Note", area('rows="2" placeholder="e.g. Ada naps after lunch" {s}'))),
                            ("Filled", field("Note", area('rows="2" {s}', "Ada naps after lunch.")))]},
        "responsive": ["Fills its container and resizes only vertically, so it cannot cause sideways scrolling."],
        "theming": FIELD_TOKENS_NOTE,
        "a11y": {"role": "Native <code>&lt;textarea&gt;</code>.",
                 "keys": [TAB, ("<kbd>Enter</kbd>", "New line; does not submit.")],
                 "focus": RING,
                 "labelling": "<code>label for</code>; counter, help and error through <code>aria-describedby</code>.",
                 "contrast": TEXT_CONTRAST,
                 "motion": "Border colour transitions over <code>--duration-fast</code>.",
                 "touch": "Far above the minimum target."},
        "content": ["Say what helps and that it is optional.", "Never ask for more than picks need."],
        "dos": [
            (field('Anything we should know? <span class="optional">(optional)</span>', area('rows="3"')), "Mark it optional.",
             field("Tell us all about your family", area('rows="3"')), "An open demand for personal detail."),
            (field("Where", inp('type="text"')), "One line answers use a text field.",
             field("Where", area('rows="3"')), "A tall box for a place name."),
        ],
        "code": '<textarea class="textarea" id="note" rows="3"></textarea>',
        "classes": [(".textarea", "Base."), (".field__counter", "Character count."), ('aria-invalid="true"', "Invalid.")],
        "sources": [],
    },
    {
        "slug": "select", "name": "Select", "group": "Inputs",
        "lead": "One choice from a longer list, using the platform's own picker.",
        "native": "Native <code>&lt;select&gt;</code>",
        "overview": "<p>Core set. Oggio prefers visible choices (chips, option cards, weekday grid). Use a select only when the list is too long to show.</p>",
        "anatomy": {"figure": field("Day", sel()), "callouts": [(8, 20), (24, 68), (90, 68)],
                    "parts": [("Label", "Always visible."), ("Value", "The chosen option."), ("Chevron", "Drawn in CSS in the text colour.")]},
        "variants": [
            {"title": "Native and placeholder",
             "html": field("Day", sel(suffix="a"), suffix="a")
                     + field("Who goes", sel("required", "b", ("Choose someone", "Leo", "Ada")).replace("<option>Choose", '<option value="">Choose'), suffix="b"),
             "caption": "An empty-value first option with <code>required</code> acts as the placeholder.",
             "code": '<select class="select" id="who" required>\n  <option value="">Choose someone</option>\n  <option>Leo</option>\n</select>'},
            {"title": "Pill",
             "html": '<select class="select select--pill" aria-label="Email time"><option>07:00</option><option>07:30</option></select>',
             "caption": "<code>.select--pill</code>: a short choice beside a switch, such as the email time on My Account. 44px tall and as wide as its value.",
             "code": '<select class="select select--pill" aria-label="Email time">…</select>'},
        ],
        "sizes": {"na": "48px, or 44px as a pill."},
        "states": {"note": "Pressing opens the platform list, which is not styled. A select has no read-only state.",
                   "columns": BASE + [("Invalid", 'aria-invalid="true"')],
                   "rows": [("Select", field("Day", sel("{s}")))]},
        "responsive": ["Fills its container. Phones show their own picker."],
        "theming": FIELD_TOKENS_NOTE,
        "a11y": {"role": "Native <code>&lt;select&gt;</code>; no custom listbox.",
                 "keys": [TAB, ("<kbd>↑</kbd> / <kbd>↓</kbd>", "Changes the choice."), ("<kbd>Space</kbd>, <kbd>Alt</kbd>+<kbd>↓</kbd>", "Opens the list."),
                          ("Letter", "Jumps to an option."), ("<kbd>Esc</kbd>", "Closes the list.")],
                 "focus": RING,
                 "labelling": "<code>label for</code>; error through <code>aria-describedby</code>.",
                 "contrast": TEXT_CONTRAST,
                 "motion": "Border colour transitions over <code>--duration-fast</code>.",
                 "touch": "48px tall."},
        "content": ["Options in a natural order.", "The placeholder says what to do: \"Choose someone\"."],
        "dos": [
            (field("Day", sel(options=("Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"))), "A list worth folding away.",
             field("Cars", sel(options=("None", "One"))), "Two options hidden behind a picker; show chips."),
            (field("Who goes", sel(options=("Leo", "Ada", "Everyone"))), "Label outside the control.",
             block('<select class="select" aria-label="Who goes"><option>Who goes</option><option>Leo</option></select>'), "The label posing as an option can be chosen."),
        ],
        "code": '<select class="select" id="day">\n  <option>Saturday</option>\n</select>',
        "classes": [(".select", "Base with chevron."), ('aria-invalid="true"', "Invalid."), ("disabled", "Unavailable.")],
        "sources": [],
    },
    {
        "slug": "checkbox", "name": "Checkbox", "group": "Inputs",
        "lead": "A yes or no, or any number of picks from a short list.",
        "native": "Native <code>&lt;input type=\"checkbox\"&gt;</code>",
        "overview": "<p>Use when the choice takes effect on save. For an immediate setting use a <a href=\"switch.html\">switch</a>. "
                    "Oggio's interest pickers use chips instead; no mock uses a checkbox.</p>",
        "anatomy": {"figure": choice("checkbox", "Free things only", "checked"), "callouts": [(8, 30), (50, 30)],
                    "parts": [("Box", "<code>--space-5</code> square, <code>--radius-xs</code>, accent when checked."),
                              ("Label", "Wraps the input, so the whole row toggles. Keep the text in an element so it dims when disabled.")]},
        "variants": [
            {"title": "Single", "html": block(choice("checkbox", "Free things only")),
             "code": '<label class="choice"><input type="checkbox"><span>Free things only</span></label>'},
            {"title": "Group with descriptions",
             "html": group("What Leo enjoys", choice("checkbox", "Science", "checked", "Clubs, experiments, museums") + choice("checkbox", "Swimming")),
             "caption": "<code>fieldset</code> and <code>legend</code> name the group."},
        ],
        "sizes": {"na": "One size."},
        "states": {"note": "Hover and pressed have no style. Indeterminate is set by script (<code>input.indeterminate = true</code>). "
                           "A disabled checked box loses its visible tick.",
                   "columns": BASE + [("Checked", "checked"), ("Indeterminate", 'data-state="indeterminate"')],
                   "rows": [("Single", choice("checkbox", "Free only", "{s}")),
                            ("Already checked", choice("checkbox", "Free only", "checked {s}")),
                            ("Invalid", choice("checkbox", "I agree", 'aria-invalid="true" {s}'))]},
        "responsive": ["Stacks vertically; long labels wrap beside the box, which stays on the first line."],
        "theming": "Checked fill <code>--color-accent</code>, mark <code>--color-fg-on-accent</code>; in dark theme the fill is cream with an ink tick.",
        "a11y": {"role": "Native checkbox; groups in <code>fieldset</code> with <code>legend</code>.",
                 "keys": [TAB, ("<kbd>Space</kbd>", "Toggles.")],
                 "focus": RING,
                 "labelling": "The wrapping label is the name; errors join through <code>aria-describedby</code>.",
                 "contrast": CHOICE_CONTRAST,
                 "motion": "Fill and border transition over <code>--duration-fast</code>.",
                 "touch": "The row is at least <code>--target-comfortable</code> (44px) tall."},
        "content": ["State the positive: \"Free things only\", not \"Don't show paid things\"."],
        "dos": [
            (group("What Ada enjoys", choice("checkbox", "Animals") + choice("checkbox", "Art")), "A legend asks the question once.",
             block(choice("checkbox", "Does Ada enjoy animals?") + choice("checkbox", "Does Ada enjoy art?")), "Each row repeats the question."),
            (block(choice("checkbox", "Free things only")), "Positive wording.",
             block(choice("checkbox", "Don’t hide paid things")), "A double negative."),
        ],
        "code": '<fieldset>\n  <legend>What Ada enjoys</legend>\n  <label class="choice"><input type="checkbox" name="interests" value="art"><span>Art</span></label>\n</fieldset>',
        "classes": [(".choice", "Row: control and label."), (".choice__text", "Label with a <code>small</code> description."), ('aria-invalid="true"', "Invalid border.")],
        "sources": [],
    },
    {
        "slug": "radio-group", "name": "Radio group", "group": "Inputs",
        "lead": "Exactly one choice from a few, all visible.",
        "native": "Native <code>&lt;input type=\"radio\"&gt;</code>",
        "overview": "<p>Onboarding uses radios in richer skins: choice cards (who's at home, cars), tiles (faith) and chips (who goes). "
                    "The plain round radio is the fallback. See chip and option card for their own states.</p>",
        "anatomy": {"figure": group("Cars in the household", choice("radio", "None") + choice("radio", "One", "checked")), "callouts": [(30, 6), (3, 44), (16, 74)],
                    "parts": [("Legend", "The question."), ("Radio", "<code>--space-5</code> circle with a centre dot when checked."),
                              ("Label", "The whole row selects.")]},
        "variants": [
            {"title": "Vertical", "html": group("Cars in the household", choice("radio", "None") + choice("radio", "One", "checked") + choice("radio", "Two or more")),
             "code": '<fieldset role="radiogroup">\n  <legend>Cars in the household</legend>\n  <label class="choice"><input type="radio" name="cars" value="one" checked><span>One</span></label>\n</fieldset>'},
            {"title": "Horizontal", "html": group("Another child?", f'<div class="cluster">{choice("radio", "Yes", "checked")}{choice("radio", "No")}</div>')},
            {"title": "Card style", "html": group("Who’s at home?", '<div class="option-grid">' + cards(["Just me", "Me and a partner", "Me and my kids"], "Me and my kids") + "</div>"),
             "caption": "Option cards, as in onboarding."},
            {"title": "Chips", "html": group("Cars in the household", '<div class="chip-group">' + options("radio", ["None", "One", "Two or more"], ("One",)) + "</div>")},
        ],
        "sizes": {"na": "One radio size; choose the card or chip skin for bigger targets."},
        "states": {"note": "Hover and pressed have no style on the plain radio. A disabled checked radio loses its visible dot.",
                   "columns": BASE + [("Checked", "checked")],
                   "rows": [("Radio", choice("radio", "One", "{s}")), ("Already checked", choice("radio", "One", "checked {s}")),
                            ("Invalid", choice("radio", "One", 'aria-invalid="true" {s}'))]},
        "responsive": ["Vertical by default; use a row only for two or three short labels.", "Chip and card grids set their own columns."],
        "theming": "Checked fill <code>--color-accent</code>, dot <code>--color-fg-on-accent</code>.",
        "a11y": {"role": "Native radios sharing a <code>name</code>, in a <code>fieldset role=\"radiogroup\"</code> with a <code>legend</code>.",
                 "keys": [("<kbd>Tab</kbd>", "Enters the group at the checked radio and leaves it."),
                          ("Arrow keys", "Move and select."), ("<kbd>Space</kbd>", "Selects the focused radio. In an optional question, clears it when it is already chosen.")],
                 "focus": RING + " Cards and chips draw it around the whole option.",
                 "labelling": "Legend names the group; each label names its radio. Mocks also use <code>role=\"radiogroup\"</code> with <code>aria-labelledby</code> the heading.",
                 "contrast": CHOICE_CONTRAST,
                 "motion": "Fill and border transition over <code>--duration-fast</code>.",
                 "touch": "Rows are at least 24px; chips 44px, cards 56px."},
        "content": ["The legend is a question or noun phrase.", "Include a way out where it is true: \"No faith\"."],
        "dos": [
            (group("Who’s at home?", choice("radio", "Just me") + choice("radio", "Me and a partner")), "One question, exclusive answers.",
             group("Who’s at home?", choice("radio", "Me") + choice("radio", "A partner") + choice("radio", "Kids")), "People need several of these at once."),
            (group("Cars in the household", choice("radio", "None") + choice("radio", "One", "checked")), "Pre-select only a common, safe answer.",
             group("Cars in the household", choice("radio", "One", "checked")), "A lone radio is not a choice."),
        ],
        "code": '<fieldset role="radiogroup">\n  <legend>Cars in the household</legend>\n  <label class="choice"><input type="radio" name="cars" value="one"><span>One</span></label>\n</fieldset>',
        "classes": [(".choice", "Plain radio row."), (".option-grid / .option-card", "Card style."), (".chip-group / .chip", "Chip style.")],
        "sources": ["pages/setup-about/default", "pages/setup-children/default", "pages/setup-driving/default", "pages/setup-faith/default", "dialogs/plan-editor/default"],
    },
    {
        "slug": "appearance-switch", "name": "Appearance switch", "group": "Inputs",
        "lead": "Light, dark or follow the device, applied at once.",
        "native": "Native radios in a <code>role=\"radiogroup\"</code>",
        "overview": "<p>The visitor's override for the theme (L2-109). The icon-only form sits in the sidebar and the setup side panel; the worded form sits on Household, which is how phones reach it. Auto is the default.</p>",
        "anatomy": {"figure": appearance(), "callouts": [(3, 30), (22, 30), (70, 30)],
                    "parts": [("Track", "A pill on the subtle surface with a hairline border."), ("Selected option", "Raised surface, heavier icon stroke."),
                              ("Option", "Icon and word; icon only when compact.")]},
        "variants": [
            {"title": "With words", "html": appearance(), "caption": "Full width on XS; sized to content from SM."},
            {"title": "Compact", "html": appearance(compact=True), "caption": "Icons with tooltips; Auto's reads “Match this device”."},
        ],
        "sizes": {"na": "One height; the compact form only drops the words."},
        "states": {"note": "Selection is applied as soon as it changes; there is no save step.",
                   "columns": [("Default", ""), ("Hover", 'data-state="hover"'), ("Focus", 'data-state="focus"')],
                   "rows": [("Compact", appearance(compact=True, attrs="{s}"))]},
        "responsive": ["The sidebar form appears from MD and the setup panel form from LG.", "The Household form fills its column, up to 22rem from SM."],
        "theming": "Track <code>--color-bg-subtle</code>, selected <code>--color-bg-surface</code>, in both forms.",
        "a11y": {"role": "Three native radios sharing a <code>name</code>, in a <code>role=\"radiogroup\"</code> named “Appearance”.",
                 "keys": [("<kbd>Tab</kbd>", "Enters the group at the checked radio and leaves it."), ("Arrow keys", "Move and select.")],
                 "focus": RING + " Drawn around the whole option.",
                 "labelling": "Each radio is named Light, Dark or Auto: by its text, or by <code>aria-label</code> when compact.",
                 "contrast": CHOICE_CONTRAST,
                 "motion": "Colour transitions over <code>--duration-fast</code>.",
                 "touch": "Options are at least 40px wide and as tall as a small control."},
        "content": ["The words are Light, Dark and Auto.", "Say what Auto does beside the worded form."],
        "dos": [
            (appearance(), "Offer Auto, and make it the default.", appearance(compact=True), "Do not use the icon form where there is room for words."),
            (appearance(compact=True), "Name every icon with a tooltip and a label.", appearance(), "Do not add a second switch beside an existing one on a phone."),
        ],
        "code": appearance(),
        "classes": [(".appearance", "The track."), (".appearance--compact", "Icon-only form."), (".appearance__option", "A label wrapping one radio.")],
        "sources": ["pages/household/default", "pages/today/default", "pages/setup-about/default"],
    },
    {
        "slug": "switch", "name": "Switch", "group": "Inputs",
        "lead": "An on or off setting that applies straight away.",
        "native": "Checkbox with <code>role=\"switch\"</code>",
        "overview": "<p>Core set: no mock uses one. Use a switch only when flipping it takes effect at once. If there is a Save button, use a <a href=\"checkbox.html\">checkbox</a>.</p>",
        "anatomy": {"figure": switch("Daily reminder", "checked"), "callouts": [(8, 30), (25, 30), (70, 30)],
                    "parts": [("Track", "<code>--size-switch-width</code> wide; accent when on."), ("Thumb", "Moves <code>--space-5</code> when on."),
                              ("Label", "Names the setting.")]},
        "variants": [
            {"title": "Label after or before", "html": switch("Daily reminder", "checked") + switch("Free things only", first=True),
             "code": '<label class="switch"><input type="checkbox" role="switch"><span>Daily reminder</span></label>'},
            {"title": "With description",
             "html": '<label class="switch"><input type="checkbox" role="switch"><span class="choice__text"><span>Daily reminder</span><small>One message each morning.</small></span></label>'},
        ],
        "sizes": {"na": "One size."},
        "states": {"note": "Hover and pressed have no style. Disabled fades the control to 50%; the label text is not dimmed.",
                   "columns": BASE + [("On", "checked")],
                   "rows": [("Off", switch("Reminder", "{s}")), ("Already on", switch("Reminder", "checked {s}"))]},
        "responsive": ["One per row; the label wraps beside the track."],
        "theming": "Track <code>--color-border-strong</code> off, <code>--color-accent</code> on; thumb <code>--color-bg-surface</code>.",
        "a11y": {"role": "<code>input type=\"checkbox\" role=\"switch\"</code>.",
                 "keys": [TAB, ("<kbd>Space</kbd>", "Toggles.")],
                 "focus": RING,
                 "labelling": "The label names the setting and does not change with the state.",
                 "contrast": [("Off track on page", "--color-border-strong", "--color-bg-canvas", 3),
                              ("On track on page", "--color-accent", "--color-bg-canvas", 3),
                              ("Thumb on off track", "--color-bg-surface", "--color-border-strong", 3),
                              ("Thumb on on track", "--color-bg-surface", "--color-accent", 3)],
                 "motion": "Thumb slides over <code>--duration-base</code>; reduced motion removes it.",
                 "touch": "The row is at least <code>--target-comfortable</code> tall."},
        "content": ["A noun phrase: \"Daily reminder\", not \"Turn on reminders\"."],
        "dos": [
            (switch("Daily reminder"), "Name the setting.", switch("Turn reminders off", "checked"), "On meaning off confuses."),
            (switch("Free things only"), "Applies the moment it flips.",
             switch("Free things only") + '<button class="btn btn--primary btn--sm" type="button">Save</button>', "A switch that waits for Save should be a checkbox."),
        ],
        "code": '<label class="switch"><input type="checkbox" role="switch" checked><span>Daily reminder</span></label>',
        "classes": [(".switch", "Label row."), (".switch input", "Track and thumb."), ("checked / disabled", "Native states.")],
        "sources": [],
    },
    {
        "slug": "form-field", "name": "Form field", "group": "Inputs",
        "lead": "The label, control, help and error that travel together.",
        "native": "Layout around a native control",
        "overview": "<p>Every text input, select and textarea sits in a <code>.field</code>. It fixes the order and spacing "
                    "(<code>--space-1-5</code>) so messages always appear in the same place.</p>",
        "anatomy": {"figure": field("Age in years", inp('type="text" value="18" aria-invalid="true" aria-describedby="f{n}-e"'),
                                    err("Enter an age from 0 to 17.")), "callouts": [(8, 10), (50, 50), (8, 86)],
                    "parts": [("Label", "<code>.field__label</code>, optionally with <code>.optional</code>."), ("Control", "Input, select or textarea."),
                              ("Help, error or counter", "Below the control, linked with <code>aria-describedby</code>.")]},
        "variants": [
            {"title": "Help and optional",
             "html": field("Age in years", inp('type="text" value="8" inputmode="numeric" aria-describedby="f{n}-h"', "a"),
                           '<span class="field__help" id="f{n}-h">0 to 17</span>', " field--narrow", "a")
                     + field('Where <span class="optional">(optional)</span>', inp('type="text" placeholder="So we can allow for travel"', "b"), suffix="b"),
             "code": '<div class="field">\n  <label class="field__label" for="age">Age in years</label>\n  <input class="input" id="age" aria-describedby="age-help">\n'
                     '  <span class="field__help" id="age-help">0 to 17</span>\n</div>'},
            {"title": "Error and counter",
             "html": field("Your first name", inp('type="text" aria-invalid="true" aria-describedby="f{n}-e"', "a"),
                           err("Add your first name so we know what to call you."), suffix="a")
                     + field("Activity", inp('type="text" value="Ballet" maxlength="60" aria-describedby="f{n}-c"', "b"),
                             '<span class="field__counter" id="f{n}-c">6 / 60</span>', suffix="b")},
            {"title": "Label row and person grid",
             "html": block('<div role="group" aria-labelledby="f{n}-l"><div class="label-row"><span class="field__label" id="f{n}-l">What Leo enjoys</span>'
                           '<span class="text-caption">Pick any</span></div><div class="chip-group">'
                           + "".join(f'<button class="chip" type="button" aria-pressed="false">{v}</button>' for v in INTERESTS) + "</div></div>")
                     + block(f'<div class="person-grid"><div class="field">{lab("Name", "n")}{inp("type=\"text\" value=\"Leo\"", "n")}</div>'
                             f'<div class="field">{lab("Age", "g")}{inp("type=\"text\" inputmode=\"numeric\" value=\"8\"", "g")}</div></div>'),
             "caption": "A label row heads a group of controls; the person grid keeps age narrow."},
        ],
        "sizes": {"na": "The wrapper has no sizes; <code>.field--narrow</code> limits width and the control sets its height."},
        "states": {"note": "The wrapper has no states of its own; these show the control inside it.",
                   "columns": FIELD,
                   "rows": [("With help", field("Age in years", inp('type="text" value="8" aria-describedby="f{n}-h" {s}'), '<span class="field__help" id="f{n}-h">0 to 17</span>')),
                            ("With error", field("Age in years", inp('type="text" value="18" aria-describedby="f{n}-e" {s}'), err("Enter an age from 0 to 17.")))]},
        "responsive": ["Full width of the form column.", "The person grid keeps two columns at every width; the age column is <code>--layout-col-age</code>."],
        "theming": "Label <code>--color-fg-default</code>, help muted, error <code>--color-danger-fg</code>.",
        "a11y": {"role": "No role; the native control carries it. Groups of controls use <code>fieldset</code> or <code>role=\"group\"</code>.",
                 "keys": [TAB],
                 "focus": "Drawn by the control.",
                 "labelling": "<code>label for</code>. Link help and error with <code>aria-describedby</code>; set <code>aria-invalid</code>; "
                              "new errors use <code>role=\"alert\"</code>. Errors pair an icon with text, not colour alone.",
                 "contrast": [("Label on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Help on page", "--color-fg-muted", "--color-bg-canvas", 4.5),
                              ("Error on page", "--color-danger-fg", "--color-bg-canvas", 4.5), ("Counter on page", "--color-fg-subtle", "--color-bg-canvas", 4.5)],
                 "motion": "None.",
                 "touch": "The control is at least 44px tall."},
        "content": ["Help comes before the mistake: \"0 to 17\".", "Errors are one sentence that says how to fix it.", "Mark optional fields, not required ones."],
        "dos": [
            (field("Age in years", inp('type="text" value="18" aria-invalid="true" aria-describedby="f{n}-e"'), err("Enter an age from 0 to 17.")),
             "The error sits under its field and says the range.",
             field("Age in years", inp('type="text" value="18" aria-invalid="true" aria-describedby="f{n}-e"'), err("Invalid input.")), "No way to know what to fix."),
            (field('Where <span class="optional">(optional)</span>', inp('type="text"')), "Optional is in the label.",
             field("Where", inp('type="text" placeholder="Optional"')), "The hint disappears on typing."),
        ],
        "code": '<div class="field">\n  <label class="field__label" for="place">City or postal code</label>\n'
                '  <input class="input" id="place" aria-invalid="true" aria-describedby="place-error">\n'
                '  <span class="field__error" id="place-error" role="alert">Try a supported city, postal code or device location.</span>\n</div>',
        "classes": [(".field", "Column wrapper."), (".field--narrow", "Short answers."), (".field__label / .optional", "Label."),
                    (".field__help / __error / __counter", "Messages."), (".label-row", "Heading with a side note."), (".person-grid", "Name and age.")],
        "sources": ["pages/setup-children/default", "pages/setup-location/invalid", "pages/setup-children/default", "dialogs/plan-editor/default"],
    },
    {
        "slug": "form-layout", "name": "Form layout", "group": "Inputs",
        "lead": "How fields, groups, errors and actions stack into a form.",
        "native": "Native <code>&lt;form&gt;</code>",
        "overview": "<p>One column by default. Onboarding asks one group of related questions per screen with actions in its own bar; dialogs put actions in the footer. "
                    "<code>.form-actions</code> serves a form that stands on a page. Related short fields may share a row.</p>",
        "anatomy": {"figure": block('<form class="stack" novalidate>' + SUMMARY + field("Your first name", inp('type="text"')) + ACTIONS + "</form>"),
                    "callouts": [(4, 8), (4, 58), (96, 88)],
                    "parts": [("Error summary", "An alert with a <code>--border-width-accent</code> danger edge."),
                              ("Fields", "Spaced with <code>.stack</code>."), ("Actions bar", "End aligned, primary last.")]},
        "variants": [
            {"title": "Form group", "html": '<div class="ds-block ds-force">' + part("pages/setup-about/default", "form-group") + "</div>",
             "caption": "<code>.form-group</code>: a fieldset with its legend, spaced from the group above."},
            {"title": "Single column",
             "html": block('<form class="stack stack--lg" novalidate>' + field("Activity", inp('type="text" placeholder="Swimming lesson, church, soccer…"', "a"), suffix="a")
                           + field("Where", inp('type="text" placeholder="So we can allow for travel"', "b"), suffix="b") + ACTIONS + "</form>"),
             "code": '<form class="stack stack--lg" novalidate>…<div class="form-actions">…</div></form>'},
            {"title": "Two column", "html": TIMES, "caption": "<code>.time-grid</code> pairs From and Until at every width."},
            {"title": "Inline",
             "html": block('<form class="cluster" novalidate><label class="field__label" for="f{n}">City</label>'
                           '<div><input class="input" id="f{n}" type="text"></div><button class="btn btn--primary" type="submit">Find</button></form>'),
             "caption": "For a single short field."},
            {"title": "Error summary", "html": block(SUMMARY), "caption": "Links jump to each field. Save failures show the same box without links."},
        ],
        "sizes": {"na": "Layout only; width comes from the page or dialog."},
        "states": {"note": "The form's states show on its submit button. While saving it is busy and fields are read-only.",
                   "columns": BASE + [("Submitting", 'aria-busy="true" disabled')],
                   "rows": [("Submit", '<button class="btn btn--primary" type="submit" {s}>Add plan</button>')],
                   "extra": "<ul><li><b>Invalid</b>: fields set <code>aria-invalid</code>, the summary appears and takes focus.</li>"
                            "<li><b>Failed</b>: \"Couldn’t save. Please try again.\" and the answers stay.</li></ul>"},
        "responsive": ["<code>.form-actions</code> wraps; its buttons are not stretched on phones.",
                       "Onboarding and dialog footers make actions full width below 768px."],
        "theming": "Summary uses the danger alert tokens; everything else comes from the parts.",
        "a11y": {"role": "Native <code>form</code> with <code>novalidate</code> and custom messages; <code>fieldset</code> and <code>legend</code> for groups.",
                 "keys": [TAB, ("<kbd>Enter</kbd>", "Submits from a text field.")],
                 "focus": "After a failed submit, move focus to the summary (<code>tabindex=\"-1\"</code>) or the message.",
                 "labelling": "Label every control; the summary is <code>role=\"alert\"</code>. A busy button hides its text behind the spinner, but the text (\"Saving…\") stays its accessible name.",
                 "contrast": [("Summary text", "--color-danger-fg", "--color-danger-bg", 4.5), ("Summary edge on page", "--color-danger-solid", "--color-bg-canvas", 3)],
                 "motion": "The busy spinner stops under reduced motion.",
                 "touch": "Buttons are at least 44px tall with <code>--space-3</code> between them."},
        "content": ["Say what happened and that the answer is safe: \"Your answer is still here.\"", "The submit label names the result: \"Add plan\"."],
        "dos": [
            (ACTIONS, "Primary last, at the end edge.",
             block('<div class="form-actions"><button class="btn btn--primary" type="submit">Add plan</button><button class="btn btn--primary" type="button">Cancel</button></div>'),
             "Two primaries, and Cancel in the main spot."),
            (field("Your first name", inp('type="text" value="Maya"')), "Keep the typed answer after a failed save.",
             field("Your first name", inp('type="text"')), "Clearing the field after an error loses work."),
        ],
        "code": '<form class="stack stack--lg" novalidate>\n  <div class="field">…</div>\n  <div class="form-actions">\n'
                '    <button class="btn btn--primary" type="submit">Add plan</button>\n  </div>\n</form>',
        "classes": [(".stack / .stack--lg", "Vertical rhythm."), (".form-actions", "Actions bar."), (".form-summary", "Error summary edge and spacing."),
                    (".time-grid", "Two columns."), (".cluster", "Inline form.")],
        "sources": ["dialogs/plan-editor/default", "dialogs/plan-editor/invalid", "pages/setup-about/error"],
    },
    {
        "slug": "slider", "name": "Slider", "group": "Inputs",
        "lead": "Pick roughly how far you would go.",
        "native": "Native <code>&lt;input type=\"range\"&gt;</code>",
        "overview": "<p>Use when an approximate value on a scale is enough. Oggio uses it for the furthest drive, 5 to 60 minutes in steps of 5, "
                    "with the value large above the track.</p>",
        "anatomy": {"figure": rng(), "callouts": [(8, 10), (92, 10), (45, 55), (8, 92)],
                    "parts": [("Label", "The question in short."), ("Value", "<code>output</code> in the brand font, updated by script."),
                              ("Track and thumb", "Browser native, tinted by <code>accent-color</code>."), ("End labels", "What the extremes mean.")]},
        "variants": [
            {"title": "With a scale", "html": '<div class="ds-block">' + part("pages/setup-driving/default", "range-field") + "</div>",
             "caption": "A <code>datalist</code> marks the stops on the track and <code>.range-scale</code> writes them under it; the current one is darker."},
            {"title": "Single with value and end labels", "html": rng(),
             "caption": "A range with two thumbs is not provided.",
             "code": '<input class="range" id="travel" type="range" min="5" max="60" step="5" value="25" aria-valuetext="25 minutes">'},
        ],
        "sizes": {"na": "One size, <code>--target-comfortable</code> tall."},
        "states": {"note": "Hover and pressed are the browser's own and cannot be forced. Disabled is 45% opaque.",
                   "columns": BASE,
                   "rows": [("Slider", rng("{s}"))]},
        "responsive": ["The track fills its container; end labels stay at each edge."],
        "theming": "<code>accent-color: var(--color-fg-accent)</code>; the unfilled track is drawn by the browser.",
        "a11y": {"role": "Native range (slider role). The visible <code>output</code> is <code>aria-hidden</code>; <code>aria-valuetext</code> carries the unit.",
                 "keys": [("<kbd>←</kbd> / <kbd>↓</kbd>, <kbd>→</kbd> / <kbd>↑</kbd>", "One step down or up."),
                          ("<kbd>Page Down</kbd> / <kbd>Page Up</kbd>", "Larger step."), ("<kbd>Home</kbd> / <kbd>End</kbd>", "Minimum or maximum.")],
                 "focus": RING + " Drawn flush around the control.",
                 "labelling": "<code>label for</code>; help through <code>aria-describedby</code>; update <code>aria-valuetext</code> with the value. "
                              "Arrow keys and a tap on the track are the alternatives to dragging.",
                 "contrast": [("Accent on page", "--color-fg-accent", "--color-bg-canvas", 3), ("End labels on page", "--color-fg-muted", "--color-bg-canvas", 4.5)],
                 "motion": "None.",
                 "touch": "44px tall hit area."},
        "content": ["Show the unit: \"25 min\".", "End labels are plain words: \"Round the corner\", \"An hour\"."],
        "dos": [
            (rng(), "Current value in words above the track.", rng(output=False), "No way to read the value."),
            (rng(label="Furthest you’ll travel", value=20), "A coarse scale suits an approximate answer.",
             field("Age in years", inp('type="range" min="0" max="120" value="38"', cls="range")), "An exact age is typed, not dragged."),
        ],
        "code": '<div class="range-field">\n  <div class="range-field__head"><label class="field__label" for="travel">Furthest you’ll drive</label>'
                '<output class="range-field__value" for="travel" aria-hidden="true">25 min</output></div>\n'
                '  <input class="range" id="travel" type="range" min="5" max="60" step="5" value="25" aria-valuetext="25 minutes">\n</div>',
        "classes": [(".range-field", "Wrapper."), (".range-field__head / __value", "Label and value."), (".range", "The control."),
                    (".range-field__ends", "End labels."), (".range-scale", "Stops under the track."), (".range-field__help", "What the value means, in a well.")],
        "sources": ["pages/setup-driving/default", "pages/setup-driving/walk"],
    },
    {
        "slug": "date-picker", "name": "Date picker", "group": "Inputs",
        "lead": "Choosing a day or time: the month grid, weekdays and start and end times.",
        "native": "Native date and time inputs; buttons for the grid",
        "overview": "<p>For a typed date use <code>input type=\"date\"</code>. Oggio's own pieces are the month grid on Ahead, where a dot shows "
                    "how sure a day's picks are, and the weekday and time controls for regular plans.</p>",
        "anatomy": {"figure": CAL, "callouts": [(15, 20), (56, 81), (79, 67)],
                    "parts": [("Weekday headings", "Decorative; each day's name says the weekday. One letter on phones, three from 768px."), ("Selected day", "<code>aria-pressed=\"true\"</code>, accent fill."),
                              ("Confidence dots", "Three for verified, two for likely, one for early look, none for no picks. The count works without colour. "
                               "From 1200px the day's event sits above them.")]},
        "variants": [
            {"title": "Month grid", "html": CAL, "caption": "One selected day. Ahead shows 30 days with blank cells before the first.",
             "code": '<div class="cal" role="group" aria-label="13 June to 12 July">\n  <span class="cal__dow" aria-hidden="true">M<span>on</span></span>\n  <div class="cal__cell">\n'
                     '    <button class="cal__day" type="button" aria-pressed="false" aria-label="Saturday 13 June: Verified, Animal tales storytime">13<span class="cal__dot cal__dot--verified" aria-hidden="true"></span></button>\n'
                     '    <span class="cal__pick" aria-hidden="true">Animal tales storytime</span>\n  </div>\n</div>'},
            {"title": "Native date", "html": field("Date", inp('type="date" value="2026-06-13"')),
             "caption": "Use a labelled native field for one date. On Plans, Sitter date accepts today or any of the previous 59 days at home. Keep the value on failure and clear it after confirmation."},
            {"title": "Weekday", "html": WEEKDAYS, "caption": "Radios drawn as a seven column chip grid."},
            {"title": "Start and end time", "html": TIMES},
        ],
        "sizes": {"na": "Day cells follow the width: square on phones, 5:4 from 768px and 88px tall from 1200px. They are never shorter than <code>--target-comfortable</code>."},
        "states": {"note": "Selected is the pressed row. Invalid applies to the date input, not to the grid.",
                   "columns": BASE,
                   "rows": [("Day", day(16, "Tuesday 16 June: Likely", "likely", attrs="{s}")),
                            ("Selected day", day(19, "Friday 19 June: Early look", "early", "true", "{s}")),
                            ("Date input", field("Date", inp('type="date" value="2026-06-13" {s}'))),
                            ("Invalid date", field("Date", inp('type="date" aria-invalid="true" aria-describedby="f{n}-e" {s}'), err("Choose a date.")))]},
        "responsive": ["Seven equal columns at every width. The gaps grow from 2px to 4px and 8px, so a day stays 44px wide on a phone.",
                       "From 1200px each day names its event on one line.", "<code>.page-grid--month</code> puts the chosen day under the grid, and beside it from 62rem."],
        "theming": "Selected uses <code>--color-accent</code>; every dot switches to <code>--color-fg-on-accent</code> there. "
                   "Verified and early dots keep their colour on the accent fill.",
        "a11y": {"role": "A <code>role=\"group\"</code> of toggle buttons, not an APG <code>grid</code>.",
                 "keys": [("<kbd>Tab</kbd>", "Moves through every day; there is no arrow key navigation."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Selects a day.")],
                 "focus": RING,
                 "labelling": "Each day's <code>aria-label</code> gives the date, the confidence and the event, so the dot's colour is not the only cue. "
                              "The number is the button's visible label. The event's title is drawn over the cell, outside the button, and hidden from assistive technology, which already has it in the name.",
                 "contrast": [("Day number", "--color-fg-default", "--color-bg-surface", 4.5), ("Selected day number", "--color-fg-on-accent", "--color-accent", 4.5),
                              ("Verified dot", "--color-success-solid", "--color-bg-surface", 3), ("Early dot", "--color-fg-subtle", "--color-bg-surface", 3),
                              ("Early dot on selected", "--color-fg-on-accent", "--color-accent", 3)],
                 "motion": "Border and fill transition over <code>--duration-fast</code>.",
                 "touch": "Day cells are at least 44px tall; on very narrow screens they are narrower than tall but above 24px."},
        "content": ["Name days in full in labels: \"Friday 19 June: Early look, Family movie night\".", "Weekday buttons show two letters and are named in full."],
        "dos": [
            (WEEKDAYS, "A weekly plan asks for a weekday.", field("Every", inp('type="date"')), "A calendar date for something that repeats."),
            (TIMES, "Two native time inputs, From and Until.", field("When", inp('type="text" placeholder="9 to 10"')), "Free text times cannot be checked."),
        ],
        "code": '<input class="input" type="date" id="date">\n<div class="time-grid">…</div>',
        "classes": [(".cal / .cal__dow / .cal__cell / .cal__day", "Month grid."), (".cal__pick", "The day's event, from 1200px."), (".cal__dot--verified / --likely / --early", "Confidence."),
                    (".page-grid--month", "Grid with the chosen day."), (".weekday-grid", "Seven chips."), (".time-grid", "From and Until."), ('aria-pressed="true"', "Selected day.")],
        "sources": ["pages/ahead/month", "dialogs/plan-editor/default", "dialogs/plan-editor/invalid"],
    },
]
