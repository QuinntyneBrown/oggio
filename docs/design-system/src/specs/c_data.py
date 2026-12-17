"""Data display and Feedback components."""
from kit import icon, mark, wordmark

CHECK = icon("check", "icon chip__check")
X = icon("x", "icon icon--sm")
PLUS = icon("plus")
INFO = icon("info")
OK = icon("check-circle")
WARN = icon("alert-triangle")
BAD = icon("alert-circle")
SPIN = icon("loader", "icon spin")

NA_STATIC = "It is not interactive, so it has no pointer or focus states."
DEFAULT = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')


def block(markup):
    return '<div class="ds-block">' + markup + "</div>"


def states_na(reason=NA_STATIC):
    return {"na": reason}


# ------------------------------------------------------------------ table ----
def table(head, rows, caption="Weekly plans", cls="table"):
    return block('<div class="table-wrap"><table class="' + cls + '"><caption class="visually-hidden">' + caption + "</caption>"
                 "<thead><tr>" + head + "</tr></thead><tbody>" + rows + "</tbody></table></div>")


HEAD = '<th scope="col">Plan</th><th scope="col">Day</th><th scope="col">Who</th>'
ROWS = ('<tr><td>Swimming lesson</td><td>Tue 4:00 PM</td><td>Leo</td></tr>'
        '<tr><td>Ballet</td><td>Sat 9:00 AM</td><td>Ada</td></tr>'
        '<tr><td>Mass</td><td>Sun 10:00 AM</td><td>Everyone</td></tr>')
SORT_HEAD = ('<th scope="col" aria-sort="ascending"><button type="button">Plan</button></th>'
             '<th scope="col">Who</th><th scope="col" class="num">Minutes</th><th scope="col"><span class="visually-hidden">Actions</span></th>')


def action_row(name, who, minutes, state=""):
    return ("<tr " + state + "><td>" + name + "</td><td>" + who + '</td><td class="num">' + minutes + "</td>"
            '<td><div class="row-actions"><button class="btn btn--ghost btn--sm" type="button">Change<span class="visually-hidden"> '
            + name + "</span></button></div></td></tr>")


TABLE = {
    "slug": "table", "name": "Table", "group": "Data display",
    "lead": "Rows and columns for comparing the same facts across several items.",
    "native": "Native <code>&lt;table&gt;</code>",
    "overview": "<p>Use a table when people compare values down a column. No Oggio mock needs one: weekly plans and the days ahead are "
                "lists, which read better on a phone. It is part of the core set for denser views.</p>",
    "anatomy": {
        "figure": table(HEAD, ROWS).replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(8, 14), (30, 28), (70, 56)],
        "parts": [("Wrapper", "<code>.table-wrap</code>: border, <code>--radius-lg</code> corners and horizontal scroll."),
                  ("Header cells", "Sunken background, label type, never wrapped."),
                  ("Body rows", "Hairline dividers; a subtle tint on hover.")],
    },
    "variants": [
        {"note": "One density. A caption, visible or visually hidden, names every table.",
         "html": table(HEAD, ROWS), "caption": "Default.",
         "code": '<div class="table-wrap">\n  <table class="table">\n    <caption class="visually-hidden">Weekly plans</caption>\n'
                 '    <thead><tr><th scope="col">Plan</th><th scope="col">Day</th></tr></thead>\n'
                 '    <tbody><tr><td>Ballet</td><td>Sat 9:00 AM</td></tr></tbody>\n  </table>\n</div>'},
        {"title": "Sortable, numeric and row actions",
         "html": table(SORT_HEAD, action_row("Ballet", "Ada", "60") + action_row("Swimming lesson", "Leo", "60")),
         "caption": "<code>aria-sort</code> draws the arrow. Row actions appear on hover or focus within the row, and are always shown on touch screens."},
        {"title": "Selectable",
         "html": table('<th scope="col"><span class="visually-hidden">Select</span></th><th scope="col">Plan</th>',
                       '<tr aria-selected="true"><td><input type="checkbox" checked aria-label="Select Ballet"></td><td>Ballet</td></tr>'
                       '<tr><td><input type="checkbox" aria-label="Select Mass"></td><td>Mass</td></tr>'),
         "caption": "The tint comes from <code>aria-selected</code>; the checkbox is what tells a screen reader."},
        {"title": "Loading, empty and error",
         "html": table(HEAD, '<tr aria-hidden="true">' + '<td><span class="skeleton skeleton--text"></span></td>' * 3 + "</tr>", "Loading weekly plans")
                 + table(HEAD, '<tr><td colspan="3">No regular plans</td></tr>', "Weekly plans, empty")
                 + table(HEAD, '<tr><td colspan="3"><span class="inline-status inline-status--danger">' + BAD + "We couldn’t load your plans.</span></td></tr>",
                         "Weekly plans, error"),
         "caption": "Keep the header so the columns do not move."},
    ],
    "sizes": {"na": "One row density; there is no small or large modifier."},
    "states": {"note": "Rows can be hovered or selected. The sort button and row actions take keyboard focus.",
               "columns": [DEFAULT, HOVER, ("Selected", 'aria-selected="true"')],
               "rows": [("Row", table(HEAD, "<tr {s}><td>Ballet</td><td>Sat 9:00 AM</td><td>Ada</td></tr>")),
                        ("With actions", table(SORT_HEAD, action_row("Ballet", "Ada", "60", "{s}")))],
               "extra": "<p>Focus uses the focus ring on the sort button and the row action; expandable rows are not supported.</p>"},
    "responsive": ["The wrapper scrolls sideways when the columns do not fit; the page does not.",
                   "Header cells do not wrap, so keep headings to a word or two.",
                   "Where there is no hover, row actions stay visible.",
                   "Prefer a list below <code>--layout-breakpoint-md</code> (768px) when each row is read on its own."],
    "theming": "Surface, sunken header, border and hover tint are semantic tokens; a selected row uses <code>--color-accent-subtle</code>.",
    "a11y": {
        "role": "Native table with <code>&lt;caption&gt;</code> and <code>&lt;th scope&gt;</code>. Put <code>aria-sort</code> on the sorted header only.",
        "keys": [("<kbd>Tab</kbd>", "Moves through sort buttons, checkboxes and row actions."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Sorts or activates.")],
        "focus": "A <code>--color-focus-ring</code> outline. Focusing a row action reveals it.",
        "labelling": "Name row actions with the row: \"Change Ballet\".",
        "contrast": [("Cell text", "--color-fg-default", "--color-bg-surface", 4.5),
                     ("Header text", "--color-fg-muted", "--color-bg-surface-sunken", 4.5),
                     ("Selected row text", "--color-fg-default", "--color-accent-subtle", 4.5)],
        "motion": "Row actions fade over <code>--duration-fast</code>; reduced motion removes the fade.",
        "touch": "Actions use 44px buttons and do not depend on hover.",
    },
    "content": ["Headings are short nouns in sentence case.", "Times use <code>h:mm AM</code>; prices are \"Free\", \"$4\" or \"Check price\".",
                "Right-align numbers with <code>.num</code>."],
    "dos": [
        (table(HEAD, '<tr><td>Ballet</td><td>Sat 9:00 AM</td><td>Ada</td></tr>'), "One fact in each column.",
         table('<th scope="col">Details</th>', "<tr><td>Ballet, Saturday 9:00 AM, Ada</td></tr>"), "A one-column table is a list."),
        (table('<th scope="col">Plan</th><th scope="col" class="num">Minutes</th>', '<tr><td>Ballet</td><td class="num">60</td></tr><tr><td>Mass</td><td class="num">75</td></tr>'),
         "Numbers line up on the right.",
         table('<th scope="col">Plan</th><th scope="col">Minutes</th>', "<tr><td>Ballet</td><td>60</td></tr><tr><td>Mass</td><td>75 min or so</td></tr>"),
         "Ragged values cannot be compared."),
    ],
    "code": '<th scope="col" aria-sort="ascending"><button type="button">Plan</button></th>\n<td class="num">60</td>\n<td><div class="row-actions">…</div></td>',
    "classes": [(".table-wrap", "Border, corners and sideways scroll."), (".table", "Base table."), (".num", "Right-aligned tabular numbers."),
                (".row-actions", "Revealed on row hover and focus."), ("aria-sort", "Sort arrow."), ('aria-selected="true"', "Selected tint.")],
    "sources": [],
}

# ------------------------------------------------------------------- list ----
def item(title, meta, lead="", trail="", tag="li", cls="list__item", attrs=""):
    return ("<" + tag + ' class="' + cls + '" ' + attrs + ">" + lead + '<div class="list__body"><p class="list__title">' + title
            + '</p><p class="list__meta">' + meta + "</p></div>" + trail + "</" + tag + ">")


def link_item(title, meta, attrs=""):
    return item(title, meta, trail=icon("chevron-right"), tag="a", cls="list__item list__item--interactive", attrs='href="#" ' + attrs)


LIST_TWO = block('<ul class="list">' + item("Swimming lesson", "Leo · Tue 4:00–5:00 PM") + item("Ballet", "Ada · Sat 9:00–10:00 AM") + "</ul>")

LIST = {
    "slug": "list", "name": "List", "group": "Data display",
    "lead": "A vertical run of similar items, each with a title and a line of detail.",
    "native": "Native <code>&lt;ul&gt;</code> / <code>&lt;li&gt;</code>",
    "overview": "<p>Use a list for items read one at a time, such as plans or answers. Use a <a href=\"table.html\">table</a> to compare columns. "
                "Rows are either the title-and-detail form shown here or any row component placed in an <code>&lt;li&gt;</code>, such as a <a href=\"row-link.html\">row link</a>; the Plans, Household and setup pages place their rows this way and the list draws the dividers.</p>",
    "anatomy": {
        "figure": LIST_TWO.replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(10, 30), (35, 30), (35, 68)],
        "parts": [("Item", "A row with <code>--space-3</code> / <code>--space-4</code> padding and a hairline divider."),
                  ("Title", "Label type."), ("Meta", "Small muted text.")],
    },
    "variants": [
        {"title": "Simple", "html": block('<ul class="list"><li class="list__item">Music</li><li class="list__item">Food</li><li class="list__item">Nature</li></ul>'),
         "caption": "One line each."},
        {"title": "Two-line", "html": LIST_TWO, "caption": "Title and detail.",
         "code": '<ul class="list">\n  <li class="list__item">\n    <div class="list__body">\n      <p class="list__title">Ballet</p>\n'
                 '      <p class="list__meta">Ada · Sat 9:00–10:00 AM</p>\n    </div>\n  </li>\n</ul>'},
        {"title": "With avatar or icon",
         "html": block('<ul class="list">' + item("Leo, 8", "Science, Swimming, Space", '<span class="avatar" aria-hidden="true">L</span>')
                       + item("Ottawa area", "Rounded to about 1 km", icon("map-pin")) + "</ul>"),
         "caption": "The leading element is decorative when the title names the item."},
        {"title": "Interactive",
         "html": block('<nav class="list" aria-label="Your answers">' + link_item("Children", "Leo, 8 · Ada, 5") + link_item("Faith", "Catholic") + "</nav>"),
         "caption": "Each row is one link. Make the links direct children so the dividers between them survive.",
         "code": '<nav class="list" aria-label="Your answers">\n  <a class="list__item list__item--interactive" href="#">\n'
                 '    <div class="list__body"><p class="list__title">Faith</p><p class="list__meta">Catholic</p></div>\n  </a>\n</nav>'},
    ],
    "sizes": {"na": "Rows take their height from their content."},
    "states": {"note": "Only interactive rows have states. There is no selected style; use radio buttons or checkboxes to choose.",
               "columns": [DEFAULT, HOVER, FOCUS],
               "rows": [("Interactive row", block('<nav class="list" aria-label="Answer {n}">' + link_item("Children", "Leo, 8 · Ada, 5", "{s}") + "</nav>"))]},
    "responsive": ["Full width at every size; the body shrinks and its text wraps.",
                   "With <code>columns</code>, rows sit in two columns from XL (75rem), as on Plans.",
                   "Leading and trailing elements keep their size."],
    "theming": "The list has no background of its own; dividers, hover tint and muted meta are semantic tokens.",
    "a11y": {
        "role": "<code>&lt;ul&gt;</code> for static items. Give the list a <code>label</code> when no heading or landmark names it. Interactive rows are links (go somewhere) or buttons (do something).",
        "keys": [("<kbd>Tab</kbd>", "Moves between interactive rows."), ("<kbd>Enter</kbd>", "Follows the link.")],
        "focus": "The global focus ring around the whole row.",
        "labelling": "The title and meta form the link name, so keep both short. Icons are <code>aria-hidden</code>.",
        "contrast": [("Title", "--color-fg-default", "--color-bg-canvas", 4.5), ("Meta", "--color-fg-muted", "--color-bg-canvas", 4.5),
                     ("Meta on hover", "--color-fg-muted", "--color-bg-subtle", 4.5)],
        "motion": "None.",
        "touch": "A two-line row is taller than 44px; give one-line links enough content or padding.",
    },
    "content": ["Title is the thing; meta is who and when, joined with \"·\".", "Keep one order of facts across rows."],
    "dos": [
        (block('<nav class="list" aria-label="Answer {n}">' + link_item("Faith", "Catholic") + "</nav>"), "The whole row is one target with one name.",
         block('<ul class="list">' + item("Faith", "Catholic", trail='<a class="link" href="#">Here</a>') + "</ul>"), "A small \"Here\" link says nothing."),
        (LIST_TWO, "The same facts in the same order.",
         block('<ul class="list">' + item("Leo swims", "Tuesdays after school") + item("Ballet", "9 to 10, Ada, Saturdays") + "</ul>"),
         "Changing patterns make rows hard to scan."),
    ],
    "code": '<ul class="list">\n  <li class="list__item"><div class="list__body"><p class="list__title">…</p><p class="list__meta">…</p></div></li>\n</ul>',
    "classes": [(".list", "Column with a hairline above, below and between rows."), (".list__item", "Row of the title-and-detail form."),
                (".list__item--interactive", "Hover tint for a link row."), (".list__body", "Flexible text column."),
                (".list__title / .list__meta", "Two-line text.")],
    "sources": [],
    "sources_note": "The title-and-detail form is part of the core set, styled from the mocks' starter kit. "
                    "The divided rows come from the Plans, Household and setup mocks.",
}

# ------------------------------------------------------- description-list ----
def dl(pairs):
    return '<dl class="dl">' + "".join("<dt>" + k + "</dt><dd>" + v + "</dd>" for k, v in pairs) + "</dl>"


ANSWERS = [("Partner", "Luca, 38"), ("Faith", "Catholic"), ("Getting about", "One car, up to 30 minutes")]

DESCRIPTION_LIST = {
    "slug": "description-list", "name": "Description list", "group": "Data display",
    "lead": "Labels and their values, such as the facts Oggio holds about a household.",
    "native": "Native <code>&lt;dl&gt;</code>",
    "overview": "<p>Use it for read-only facts about one thing. When each value can be changed, use an interactive <a href=\"list.html\">list</a>, "
                "as the Household page does with its own rows.</p>",
    "anatomy": {
        "figure": dl(ANSWERS), "callouts": [(18, 25), (62, 25), (38, 75)],
        "parts": [("Term", "Muted label type in a column as wide as the longest term."), ("Description", "The value, taking the rest."),
                  ("Gaps", "<code>--space-2</code> between rows, <code>--space-6</code> between columns.")],
    },
    "variants": [
        {"title": "Horizontal", "html": dl(ANSWERS), "caption": "The one built layout.",
         "code": '<dl class="dl">\n  <dt>Faith</dt><dd>Catholic</dd>\n</dl>'},
        {"title": "Vertical",
         "html": block('<dl class="stack stack--sm">' + "".join("<div><dt class=\"list__meta\">" + k + "</dt><dd>" + v + "</dd></div>" for k, v in ANSWERS[:2]) + "</dl>"),
         "caption": "There is no vertical modifier; stack the pairs with layout classes when space is tight."},
    ],
    "sizes": {"na": "One size; it inherits the surrounding text size."},
    "states": states_na(),
    "responsive": ["Terms never shrink below their content; values wrap in the remaining width.",
                   "With long terms at 360px, use the stacked layout."],
    "theming": "Terms use <code>--color-fg-muted</code>; values inherit the text colour.",
    "a11y": {
        "role": "Native <code>&lt;dl&gt;</code>, <code>&lt;dt&gt;</code>, <code>&lt;dd&gt;</code>.", "keys": [],
        "focus": "Nothing takes focus.", "labelling": "Each term labels the description after it. Give the list a heading.",
        "contrast": [("Term", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Value", "--color-fg-default", "--color-bg-canvas", 4.5)],
        "motion": "None.", "touch": "No targets.",
    },
    "content": ["Terms are short nouns without colons.", "Say what is stored, truthfully: \"rounded to about 1 km\".",
                "Write \"Not shared\" rather than leaving a value blank."],
    "dos": [
        (dl([("Faith", "Not shared")]), "An empty answer says so.", dl([("Faith", "")]), "A blank value looks broken."),
        (dl([("Where you live", "Ottawa area, rounded to about 1 km")]), "Says how precise the value is.",
         dl([("Where you live:", "45.42153, -75.69719")]), "Precision Oggio does not keep, and a stray colon."),
    ],
    "code": dl(ANSWERS[:2]),
    "classes": [(".dl", "Two-column grid."), ("dt", "Muted term."), ("dd", "Value, no indent.")],
    "sources": [],
}

# ----------------------------------------------------------------- avatar ----
def av(text, cls="", label=None):
    a11y = 'role="img" aria-label="' + label + '"' if label else 'aria-hidden="true"'
    return '<span class="avatar ' + cls + '" ' + a11y + ">" + text + "</span>"


GROUP = ('<span class="avatar-group" role="img" aria-label="Maya, Luca, Leo and 1 more">' + av("M") + av("L") + av("L") + av("+1") + "</span>")

AVATAR = {
    "slug": "avatar", "name": "Avatar", "group": "Data display",
    "lead": "A round initial, picture or icon that stands for a person.",
    "native": "<code>&lt;span&gt;</code>, or an <code>&lt;img&gt;</code> inside it",
    "overview": "<p>Use it beside a name to make people easy to find. Oggio has no photo uploads, so initials are the normal form. "
                "It is not a control. The signed-in family member has their own <a href=\"account-avatar.html\">account avatar</a>, which can show Google’s photo.</p>",
    "anatomy": {
        "figure": av("M", "avatar--lg", "Maya"), "callouts": [(44, 28), (56, 68)],
        "parts": [("Circle", "<code>--color-accent-subtle</code> fill; clips images."), ("Content", "One initial, an image or an icon.")],
    },
    "variants": [
        {"title": "Initials, icon and image",
         "html": av("M", label="Maya") + av(icon("users"), label="Everyone")
                 + av('<img alt="" src="data:image/svg+xml,%3Csvg xmlns=%27http://www.w3.org/2000/svg%27/%3E">', label="Luca"),
         "caption": "An image fills the circle and is cropped to fit. The example image is blank.",
         "code": '<span class="avatar" role="img" aria-label="Maya">M</span>'},
        {"title": "Group with overflow", "html": GROUP, "caption": "Overlapped, ringed in the surface colour, with a count for the rest."},
    ],
    "sizes": {"note": "Small is <code>--space-8</code>, default <code>--space-10</code>, large <code>--space-14</code>.",
              "html": av("M", "avatar--sm", "Maya") + av("M", label="Maya") + av("M", "avatar--lg", "Maya")},
    "states": states_na(),
    "responsive": ["Fixed size; it never shrinks in a flex row.", "A group does not wrap, so cap it and add a count."],
    "theming": "Fill and initial come from <code>--color-accent-subtle</code> and <code>--color-fg-accent</code>. The group ring matches the surface.",
    "a11y": {
        "role": "Decorative (<code>aria-hidden</code>) next to a visible name; otherwise <code>role=\"img\"</code> with <code>aria-label</code>.",
        "keys": [], "focus": "Not focusable.",
        "labelling": "Name the person, not the letter. A group gets one label listing who is in it.",
        "contrast": [("Initial on fill", "--color-fg-accent", "--color-accent-subtle", 4.5)],
        "motion": "None.", "touch": "No target; wrap it in a button or link if it must act.",
    },
    "content": ["One initial, uppercase.", "Do not use colour to tell people apart; show the name."],
    "dos": [
        (av("L") + "<span>Leo</span>", "The name sits beside the initial.", av("L") + av("L"), "Leo and Luca look the same."),
        (GROUP, "Three, then a count.", '<span class="avatar-group" role="img" aria-label="Six people">' + av("M") + av("L") + av("L") + av("A") + av("J") + av("S") + "</span>",
         "A long stack is unreadable."),
    ],
    "code": '<span class="avatar avatar--sm" aria-hidden="true">M</span>\n<span class="avatar-group" role="img" aria-label="Maya and Luca">…</span>',
    "classes": [(".avatar", "Base circle."), (".avatar--sm / --lg", "Size."), (".avatar-group", "Overlapping row.")],
    "sources": [],
}

# ------------------------------------------------------------------ badge ----
def badge(text, tone="", attrs=""):
    return '<span class="badge ' + tone + '" ' + attrs + ">" + text + "</span>"


COUNT = badge("3", "badge--count", 'role="img" aria-label="3 weekly plans"')

BADGE = {
    "slug": "badge", "name": "Badge", "group": "Data display",
    "lead": "A small non-interactive label for status or a count.",
    "native": "<code>&lt;span&gt;</code>",
    "overview": "<p>Use a badge to flag the status of one item. For how sure Oggio is about a listing, use the confidence meter instead. "
                "For something people can press, use a <a href=\"chip.html\">chip</a>.</p>",
    "anatomy": {
        "figure": badge("Sample only", "badge--warning"), "callouts": [(38, 30), (50, 68), (62, 30)],
        "parts": [("Dot", "Drawn by CSS in the text colour; hidden on counts."), ("Label", "Overline type, uppercased by CSS."),
                  ("Container", "A pill at least <code>--space-6</code> tall.")],
    },
    "variants": [
        {"title": "Tones", "html": badge("Saved") + badge("New", "badge--info") + badge("Verified", "badge--success")
                                    + badge("Sample only", "badge--warning") + badge("Cancelled", "badge--danger"),
         "caption": "The words carry the meaning; colour only supports it.", "code": '<span class="badge badge--warning">Sample only</span>'},
        {"title": "Solid and count", "html": badge("New", "badge--solid") + COUNT, "caption": "A count needs a label that says what it counts.",
         "code": '<span class="badge badge--count" role="img" aria-label="3 weekly plans">3</span>'},
    ],
    "sizes": {"na": "One size."},
    "states": states_na(),
    "responsive": ["Never wraps, so keep it to one or two words."],
    "theming": "Each tone uses its status background and foreground pair. In forced-colours mode it gains a system-colour border.",
    "a11y": {
        "role": "Plain text. No role, except <code>role=\"img\"</code> with a label to name a bare count.",
        "keys": [], "focus": "Not focusable.",
        "labelling": "Make the text understandable on its own. Uppercasing is visual only.",
        "contrast": [("Neutral", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Info", "--color-info-fg", "--color-info-bg", 4.5),
                     ("Success", "--color-success-fg", "--color-success-bg", 4.5), ("Warning", "--color-warning-fg", "--color-warning-bg", 4.5),
                     ("Danger", "--color-danger-fg", "--color-danger-bg", 4.5), ("Solid", "--color-fg-on-accent", "--color-info-solid", 4.5),
                     ("Count", "--color-fg-on-danger", "--color-danger-solid", 4.5)],
        "motion": "None.", "touch": "No target.",
    },
    "content": ["One or two words in sentence case: \"Sample only\".", "Do not invent certainty: use the API's labels."],
    "dos": [
        (badge("Sample only", "badge--warning"), "Words and colour agree.", badge("!", "badge--warning"), "A symbol and colour explain nothing."),
        (COUNT, "Count badges name what they count.", badge("3 things to look at", "badge--count"), "A sentence does not belong in a count."),
    ],
    "code": '<span class="badge badge--success">Verified</span>',
    "classes": [(".badge", "Neutral pill with a dot."), (".badge--info / --success / --warning / --danger", "Tone."),
                (".badge--solid", "Filled."), (".badge--count", "Numeric, no dot.")],
    "sources": [],
}

# ------------------------------------------------------------------- chip ----
def radio_chip(value, checked="", cls="", state="", group="who"):
    return ('<label class="chip ' + cls + '" ' + state + '><input type="radio" name="' + group + '" value="' + value + '" ' + checked + ">"
            + CHECK + value + "</label>")


def fieldset(legend, chips):
    return ('<fieldset class="ds-block"><legend class="visually-hidden">' + legend + '</legend><div class="cluster">' + chips + "</div></fieldset>")


WHO = fieldset("Who goes", radio_chip("Maya") + radio_chip("Leo", "checked") + radio_chip("Ada"))
REMOVABLE = ('<span class="chip">Swimming<button class="remove" type="button" aria-label="Remove Swimming">' + icon("x", "icon icon--sm") + "</button></span>")

CHIP = {
    "slug": "chip", "name": "Chip", "group": "Data display",
    "lead": "Compact pills for picking people, interests and other short answers.",
    "native": "<code>&lt;label&gt;</code> around a radio or checkbox, or a <code>&lt;button&gt;</code>",
    "overview": "<p>Use chips for short options seen at a glance. Selection chips wrap a real radio or checkbox, so the browser handles state and keys. "
                "For a read-only tag such as \"After Ballet\", use <code>.tag</code>.</p>",
    "anatomy": {
        "figure": '<label class="chip"><input type="checkbox" checked>' + CHECK + "Swimming</label>",
        "callouts": [(42, 25), (58, 25), (68, 70)],
        "parts": [("Check", "Shown only when selected, so selection is not colour alone."), ("Label", "The option; also the accessible name."),
                  ("Container", "A pill <code>--control-height-md</code> (44px) tall; the input covers all of it.")],
    },
    "variants": [
        {"title": "Single choice", "html": WHO, "caption": "Radios share a name.",
         "code": '<label class="chip">\n  <input type="radio" name="who" value="Leo" checked>\n  <svg class="icon chip__check" aria-hidden="true">…</svg>Leo\n</label>'},
        {"title": "Filter toggle",
         "html": '<button class="chip" type="button" aria-pressed="true">' + CHECK + "Free</button>"
                 '<button class="chip" type="button" aria-pressed="false">' + CHECK + "Indoors</button>",
         "caption": "Buttons with <code>aria-pressed</code> for filters that apply at once."},
        {"title": "Removable", "html": REMOVABLE, "caption": "The remove button has its own name."},
        {"title": "Static tag", "html": '<span class="tag">' + icon("clock") + "After Ballet</span>", "caption": "Not a chip: nothing to press."},
    ],
    "sizes": {"note": "Default is 44px. <code>.chip--tile</code> is a tile of 48px, 56px from SM, for a longer set where every answer has the same size. Its check is at the right.",
              "html": fieldset("Default size", radio_chip("One", "checked"))
                      + fieldset("Tiles", '<div class="chip-tiles">' + radio_chip("Catholic", "checked", "chip--tile", group="faith") + radio_chip("Jewish", "", "chip--tile", group="faith") + "</div>")},
    "states": {"note": "Hover, focus, selected and disabled are forced with <code>data-state</code>.",
               "columns": [DEFAULT, HOVER, FOCUS, ("Selected", 'data-state="selected"'), ("Disabled", 'data-state="disabled"')],
               "rows": [("Choice", '<label class="chip" {s}><input type="checkbox">' + CHECK + "Swimming</label>"),
                        ("Tile", '<label class="chip chip--tile" {s}><input type="checkbox">' + CHECK + "Catholic</label>")],
               "extra": "<p>In real pages disabled comes from the input's <code>disabled</code> attribute. A disabled <code>&lt;button class=\"chip\"&gt;</code> has no style.</p>"},
    "responsive": ["Chips wrap onto new lines inside a <code>.cluster</code>; a single chip never wraps its label."],
    "theming": "A chip sets <code>--chip-bg</code>, <code>--chip-fg</code> and <code>--chip-border</code>; selected swaps them to the accent, which flips in dark theme.",
    "a11y": {
        "role": "Native radio or checkbox inside a <code>fieldset</code> with a legend; filter buttons use <code>aria-pressed</code>.",
        "keys": [("<kbd>Tab</kbd>", "Moves to the radio group, checkbox or button."), ("Arrow keys", "Move and select within a radio group."),
                 ("<kbd>Space</kbd>", "Toggles a checkbox or button.")],
        "focus": "A focus ring around the whole pill when its input has keyboard focus.",
        "labelling": "The text is the name; the check icon is <code>aria-hidden</code>.",
        "contrast": [("Label", "--color-fg-default", "--color-bg-surface", 4.5), ("Selected label", "--color-fg-on-accent", "--color-accent", 4.5),
                     ("Focus ring", "--color-focus-ring", "--color-bg-canvas", 3)],
        "motion": "Colour changes over <code>--duration-fast</code>; reduced motion removes it.",
        "touch": "At least 44px tall. The remove button is only <code>--space-5</code> (20px), so keep clear space around it.",
    },
    "content": ["One or two words: a name, an interest, a number.", "Every option in a set is the same kind of thing."],
    "dos": [
        (WHO, "A named set of like options.",
         fieldset("Mixed", radio_chip("Leo", group="mix") + radio_chip("Delete everything", group="mix")), "An action is not an option."),
        (fieldset("Interests", '<label class="chip"><input type="checkbox" checked>' + CHECK + "Science</label>"), "Selected shows a check and a fill.",
         '<span class="chip">Science</span>', "A chip that cannot be pressed looks pressable."),
    ],
    "code": '<fieldset><legend>Who goes</legend>\n  <label class="chip"><input type="radio" name="who" value="Ada">…Ada</label>\n</fieldset>',
    "classes": [(".chip", "Base pill."), (".chip__check", "Check shown when selected."), (".chip--tile", "Tile."),
                (".remove", "Remove button inside a chip."), ('aria-pressed="true"', "Selected button."), ("data-state", "Documentation only.")],
    "sources": ["dialogs/plan-editor/default", "pages/setup-driving/default", "pages/setup-children/default"],
}

# ------------------------------------------------------------------ alert ----
def alert(tone, text, title="", role="", action="", after=""):
    """One line, or a heading with more under it. A warning has no icon."""
    ic = {"alert--danger": BAD, "alert--success": OK, "alert--warning": ""}.get(tone, INFO)
    head = '<p class="alert__title">' + title + "</p>" if title else ""
    act = '<div class="alert__actions">' + action + "</div>" if action else ""
    return ('<div class="alert ' + tone + '"' + (" " + role if role else "") + ">" + ic + '<div class="alert__body">' + head
            + "<p>" + text + "</p>" + act + "</div>" + after + "</div>")


CLOSED = "The Google window closed before you finished. Try again when you’re ready."
LEAVING = "Saving removes the saved answers for your partner and children. We’ll keep their weekly plans under Everyone."
FAIL = alert("alert--danger", "Your answer is still here.", "Couldn’t save. Please try again.")
LINE = alert("alert--danger", CLOSED)
AGAIN = '<button class="btn btn--secondary" type="button">' + icon("refresh") + "Try again</button>"
RELOAD = '<button class="btn btn--link" type="button" {s}>Reload</button>'
CLOSE = '<button class="close" type="button" aria-label="Dismiss" {s}>' + X + "</button>"

ALERT = {
    "slug": "alert", "name": "Alert", "group": "Data display",
    "lead": "A soft box that stays on the page: what happened and what is still safe.",
    "native": "<code>&lt;div&gt;</code> with a live-region role when new",
    "overview": "<p>Use an alert for a problem or a warning that must stay until dealt with, such as a failed save above a form. "
                "Use a <a href=\"toast.html\">toast</a> for a passing confirmation and a <a href=\"error-page.html\">page error</a> when nothing could load.</p>",
    "anatomy": {
        "figure": block(FAIL).replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(9, 34), (35, 34), (45, 70)],
        "parts": [("Icon", "A circle with an exclamation mark for a failure, <code>aria-hidden</code>. A warning has none."), ("Heading", "What happened."),
                  ("Text", "What is safe or what to do. What can be done about it comes after the text.")],
    },
    "variants": [
        {"title": "A failure is red", "html": block('<div class="stack">' + LINE + FAIL + "</div>"),
         "caption": "One sentence is one line. With a second sentence the first is a heading.",
         "code": '<div class="alert alert--danger" role="alert">\n  <svg class="icon" aria-hidden="true">…</svg>\n  <div class="alert__body"><p>' + CLOSED + '</p></div>\n</div>'},
        {"title": "A warning is violet", "html": block(alert("alert--warning", LEAVING)),
         "caption": "It says what a choice will do, before it does it. It has no icon.",
         "code": '<div class="alert alert--warning" role="status">\n  <div class="alert__body"><p>' + LEAVING + "</p></div>\n</div>"},
        {"title": "With something to do",
         "html": block('<div class="stack">' + alert("alert--danger", "Someone else changed these details. Reload to see theirs.", action=RELOAD.replace(" {s}", ""))
                       + alert("alert--danger", "The rest of your account is fine.", "Couldn’t load your devices.", action=AGAIN) + "</div>"),
         "caption": "The action ends one line, and stands under a heading and its text."},
        {"title": "Neutral and success, with Dismiss",
         "html": block('<div class="stack">' + alert("", "Picks leave room for your weekly plans.", after=CLOSE.replace(" {s}", "")) + alert("alert--success", "Plan added.") + "</div>"),
         "caption": "No mock uses these. A passing confirmation is a toast."},
        {"title": "Sticky page banner",
         "html": block('<div class="banner-slot" role="status">' + alert("alert--warning", "You’re offline. Picks may be out of date.") + "</div>"),
         "caption": "<code>.banner-slot</code> sticks to the top of the page and squares off the alert.",
         "code": '<div class="banner-slot" role="status">\n  <div class="alert alert--warning">…</div>\n</div>'},
    ],
    "sizes": {"note": "Two, chosen by what it says. One line has 12px above and below, 16px at the sides, 14px text and a 16px icon. "
                      "With a heading it has 16px all round, 15px text and a 20px icon. Both have 16px corners, no edge and no shadow, and fill their container.",
              "html": block('<div class="stack">' + LINE + FAIL + "</div>")},
    "states": {"note": "The box has no states. Its action and Dismiss do.",
               "columns": [DEFAULT, FOCUS],
               "rows": [("Dismiss", block(alert("", "Picks updated.", after=CLOSE))),
                        ("Action", block(alert("alert--danger", "Someone else changed these details.", action=RELOAD)))]},
    "responsive": ["Fills the column; text wraps beside the icon.", "The action stays at the end of the first line while the text wraps.",
                   "In dialogs it sits above the fields.", "The banner stays in view while the page scrolls."],
    "theming": "Each tone sets its background and its colour from the status tokens. The icon and the action take the colour of the text. "
               "In forced colours, where the background is dropped, the box gains an edge.",
    "a11y": {
        "role": "<code>role=\"alert\"</code> for a failure that just happened; <code>role=\"status\"</code> or none otherwise. Add the content after the region exists.",
        "keys": [("<kbd>Tab</kbd>", "Reaches the action and Dismiss."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")],
        "focus": "A failure after Continue or Save takes focus. Others leave it where it was. After dismissing, move focus to something sensible.",
        "labelling": "The heading and text are read; the icon is hidden. The close button is labelled \"Dismiss\".",
        "contrast": [("Danger", "--color-danger-fg", "--color-danger-bg", 4.5), ("Warning", "--color-warning-fg", "--color-warning-bg", 4.5),
                     ("Info", "--color-info-fg", "--color-info-bg", 4.5), ("Success", "--color-success-fg", "--color-success-bg", 4.5)],
        "motion": "None; it appears in place.",
        "touch": "The action and Dismiss are <code>--target-comfortable</code> (44px) tall without making the box taller.",
    },
    "content": ["Say what happened, then what is safe: \"Couldn’t delete. Please try again.\" \"Nothing was erased.\"", "No codes, no blame."],
    "dos": [
        (block(FAIL), "Reassures that nothing was lost.", block(alert("alert--danger", "Request failed.", "Error 500")), "Codes help no one here."),
        (block(alert("alert--danger", "Enter an activity, weekday and an end time after the start.")), "Names every thing to fix.",
         block(alert("alert--success", "Choose an option.")), "A success tone on a problem misleads."),
    ],
    "code": FAIL.replace(BAD, '<svg class="icon" aria-hidden="true">…</svg>').replace('<div class="alert alert--danger">', '<div class="alert alert--danger" role="alert">'),
    "classes": [(".alert", "The box, one line."), (".alert--danger / --warning / --success", "Tone. Without one it is neutral."),
                (".alert__body", "Text and action."), (".alert__title", "Heading. With it the box takes its larger size."),
                (".alert__actions", "What can be done about it."), (".close", "Dismiss button."), (".banner-slot", "Sticky banner holder.")],
    "sources": ["dialogs/plan-editor/failed", "dialogs/plan-editor/invalid", "pages/sign-in/cancelled", "pages/household-edit/removes", "pages/account/devices-error"],
}

# --------------------------------------------------------- inline-message ----
LOCK_HINT = '<p class="hint">' + icon("lock") + "Private to your family.</p>"
LOADING_HINT = '<p class="hint" role="status">' + SPIN + "Loading your plans…</p>"

INLINE = {
    "slug": "inline-message", "name": "Inline message", "group": "Data display",
    "lead": "A short line of help or status right where it applies.",
    "native": "<code>&lt;p&gt;</code> or <code>&lt;span&gt;</code>",
    "overview": "<p>Use <code>.hint</code> for quiet help or reassurance under a control, and <code>.inline-status</code> for a result beside one. "
                "Field validation errors belong to the form field. Larger problems get an <a href=\"alert.html\">alert</a>.</p>",
    "anatomy": {
        "figure": LOCK_HINT, "callouts": [(24, 28), (62, 68)],
        "parts": [("Icon (optional)", "<code>--icon-size-sm</code>, <code>aria-hidden</code>."), ("Text", "Small muted type.")],
    },
    "variants": [
        {"title": "Hint", "html": block('<div class="stack">' + LOCK_HINT + LOADING_HINT + "</div>"),
         "caption": "Reassurance, limits and loading captions.",
         "code": '<p class="hint"><svg class="icon" aria-hidden="true">…</svg>Private to your family.</p>'},
        {"title": "Inline status",
         "html": '<span class="inline-status">' + icon("clock") + "Not checked yet</span>"
                 '<span class="inline-status inline-status--success">' + OK + "Location saved</span>"
                 '<span class="inline-status inline-status--danger">' + BAD + "Couldn’t find that place</span>"
                 '<span class="inline-status"><span class="dot dot--pulse" aria-hidden="true"></span>Checking listings</span>',
         "caption": "Icon or dot, words and, for results, a tone.",
         "code": '<span class="inline-status inline-status--success" role="status">…Location saved</span>'},
    ],
    "sizes": {"na": "One size, small body text."},
    "states": states_na("It is text. Its variants are tones, shown above."),
    "responsive": ["A hint wraps beside its icon; keep an inline status short enough to stay on one line."],
    "theming": "Muted, success and danger foreground tokens; the dot takes the text colour.",
    "a11y": {
        "role": "Plain text for static help; <code>role=\"status\"</code> when it appears or changes.", "keys": [], "focus": "Not focusable.",
        "labelling": "Link help to its control with <code>aria-describedby</code>, as the disabled Add button does for the plan limit.",
        "contrast": [("Hint", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Success", "--color-success-fg", "--color-bg-canvas", 4.5),
                     ("Danger", "--color-danger-fg", "--color-bg-canvas", 4.5)],
        "motion": "The pulsing dot and spinning icon stop under reduced motion; the words remain.", "touch": "No target.",
    },
    "content": ["One sentence: \"You can keep up to 30 weekly plans.\"", "Loading captions name the thing and end with an ellipsis."],
    "dos": [
        ('<p class="hint">' + icon("info") + "You can keep up to 30 weekly plans.</p>", "Says why, next to the disabled button.",
         '<p class="hint">' + icon("info") + "Limit reached.</p>", "Which limit, and what is it?"),
        ('<span class="inline-status inline-status--success">' + OK + "Location saved</span>", "Icon, words and tone.",
         '<span class="inline-status inline-status--success"><span class="dot" aria-hidden="true"></span></span>', "A green dot alone says nothing."),
    ],
    "code": '<button class="btn" type="button" disabled aria-describedby="limit">Add</button>\n<p class="hint" id="limit">You can keep up to 30 weekly plans.</p>',
    "classes": [(".hint", "Muted help line."), (".inline-status", "Status beside content."), (".inline-status--success / --danger", "Tone."),
                (".dot / .dot--pulse", "Status dot.")],
    "sources": ["pages/plans/limit", "pages/plans/loading", "pages/setup-about/default", "pages/today/loading"],
}

# ------------------------------------------------------------------ toast ----
def toast(tone, ic, text, action="", a="", c="", t=""):
    act = '<button class="toast__action" type="button" ' + a + ">" + action + "</button>" if action else ""
    return ('<div class="toast toast--' + tone + '" ' + t + ">" + ic + '<div class="toast__body"><p class="toast__text">' + text + "</p></div>" + act
            + '<button class="close" type="button" aria-label="Dismiss" ' + c + ">" + X + "</button></div>")


UNDO = toast("success", icon("trash"), "Swimming removed. Picks can use that time again.", "Undo")
ADDED = toast("success", OK, "Plan added. Picks now work around Ballet.", "See week")

TOAST = {
    "slug": "toast", "name": "Toast", "group": "Feedback",
    "lead": "A short confirmation that floats above the page, with an optional way to act on it.",
    "native": "<code>&lt;div&gt;</code> in a live region",
    "overview": "<p>Use a toast to confirm something that already happened: a plan saved or removed, picks updated. "
                "Anything the person must read or fix belongs in an <a href=\"alert.html\">alert</a>.</p>",
    "anatomy": {
        "figure": block(UNDO).replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(8, 30), (35, 30), (78, 70), (93, 30)],
        "parts": [("Icon", "Says what kind of news it is."), ("Text", "One or two short sentences; a title is optional."),
                  ("Action (optional)", "\"Undo\" or \"See week\"."), ("Dismiss", "A labelled close button.")],
    },
    "variants": [
        {"title": "Tones",
         "html": block('<div class="stack">' + toast("info", icon("repeat"), "Plan changed. Picks now work around Swimming.", "See week")
                       + toast("success", OK, "You’re all set, Maya. Here’s today.") + toast("warning", WARN, "Local wording is unavailable.")
                       + toast("danger", BAD, "Couldn't update your plans. Please try again.", "Try again") + "</div>"),
         "caption": "Tone changes the icon colour; the surface stays inverse. The mocks use no danger toast.",
         "code": '<div class="toast-region" role="status" aria-live="polite">\n  <div class="toast toast--success">\n    <svg class="icon" aria-hidden="true">…</svg>\n'
                 '    <div class="toast__body"><p class="toast__text">Plan added. Picks now work around Ballet.</p></div>\n'
                 '    <button class="toast__action" type="button">See week</button>\n    <button class="close" type="button" aria-label="Dismiss">…</button>\n  </div>\n</div>'},
        {"title": "Stacked", "html": block('<div class="stack">' + UNDO + ADDED + "</div>"), "caption": "In the region they stack in a column."},
        {"title": "Title and progress bar",
         "html": block('<div class="toast toast--info">' + INFO + '<div class="toast__body"><p class="toast__title">Picks updated</p>'
                       '<p class="toast__text">Around your plans.</p></div><button class="close" type="button" aria-label="Dismiss">' + X
                       + '</button><span class="toast__progress" aria-hidden="true"></span></div>'),
         "caption": "<code>.toast__progress</code> is a static line at 60%; CSS does not animate it or time anything."},
    ],
    "sizes": {"na": "One size; the region sets the width."},
    "states": {"note": "The buttons have states. A toast leaving the screen takes <code>data-state=\"leaving\"</code>.",
               "columns": [DEFAULT, HOVER, FOCUS],
               "rows": [("Action", block(toast("success", OK, "Plan added.", "See week", a="{s}"))),
                        ("Dismiss", block(toast("success", OK, "Plan added.", c="{s}")))],
               "extra": "<p><b>Leaving</b> fades out and drifts down over <code>--duration-base</code>; remove the element afterwards.</p>"},
    "responsive": ["The <code>.toast-region</code> is fixed to the bottom, full width with side margins on phones.",
                   "From 768px it is centred and at most <code>--layout-toast-max</code> wide.",
                   "With bottom or side navigation on the page it moves to stay clear of it."],
    "theming": "The surface is <code>--color-bg-inverse</code>, so it is dark on the light theme and light on the dark one, with its own action and icon colours.",
    "a11y": {
        "role": "The region is <code>role=\"status\"</code> (polite); use <code>role=\"alert\"</code> for an error. It must exist before the toast is added.",
        "keys": [("<kbd>Tab</kbd>", "Reaches the action and dismiss."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")],
        "focus": "A toast never takes focus. Its focus ring uses the toast text colour.",
        "labelling": "The text is announced; the icon is hidden and the close button is \"Dismiss\". "
                     "Timing is script: pause it on hover and focus, and keep errors until dismissed.",
        "contrast": [("Text", "--color-fg-inverse", "--color-bg-inverse", 4.5), ("Action", "--color-toast-action", "--color-bg-inverse", 4.5),
                     ("Success icon", "--color-toast-success-icon", "--color-bg-inverse", 3),
                     ("Warning icon", "--color-toast-warning-icon", "--color-bg-inverse", 3),
                     ("Danger icon", "--color-toast-danger-icon", "--color-bg-inverse", 3)],
        "motion": "Slides up on entry; reduced motion makes entry and exit effectively instant.",
        "touch": "Action and dismiss are at least <code>--target-comfortable</code> tall.",
    },
    "content": ["Say what changed and what it means: \"Swimming removed. Picks can use that time again.\"", "One action, a short verb."],
    "dos": [
        (block(UNDO), "Removal can be undone from the toast.",
         block(toast("success", OK, "Success!")), "Says nothing about what happened."),
        (block(toast("warning", WARN, "Local wording is unavailable.")), "A quiet note that needs no decision.",
         block(toast("danger", BAD, "Delete everything?", "Delete")), "Decisions belong in a dialog."),
    ],
    "code": '<div class="toast-region" role="status" aria-live="polite">\n  <div class="toast toast--info">…</div>\n</div>',
    "classes": [(".toast-region / --top", "Fixed stack."), (".toast", "Inverse card."), (".toast--info / --success / --warning / --danger", "Icon colour."),
                (".toast__body / __title / __text", "Message."), (".toast__action", "Action."), (".close", "Dismiss."),
                (".toast__progress", "Static line."), ('data-state="leaving"', "Exit animation.")],
    "sources": ["notifications/plan-toast/success", "notifications/plan-toast/with-action", "notifications/plan-toast/stacked",
                "notifications/today-toast/warning"],
}

# ----------------------------------------------------------- progress-bar ----
def progress(value, label, cls=""):
    now = "" if value is None else ' aria-valuenow="' + str(value) + '" aria-valuemin="0" aria-valuemax="100"'
    style = "" if value is None else ' style="--value: ' + str(value) + '%;"'
    return ('<div class="progress ' + cls + '" role="progressbar" aria-label="' + label + '"' + now + style + '><div class="progress__bar"></div></div>')


PROGRESS = {
    "slug": "progress-bar", "name": "Progress bar", "group": "Feedback",
    "lead": "A thin bar showing how far a task has gone.",
    "native": "<code>&lt;div role=\"progressbar\"&gt;</code>",
    "overview": "<p>Use it for work with a known length, such as setup steps completed. The indeterminate form suits a wait of unknown length "
                "that spans the view. No mock uses it yet.</p>",
    "anatomy": {
        "figure": block(progress(60, "Setting up your household")).replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(80, 35), (30, 65)],
        "parts": [("Track", "<code>--space-2</code> tall, fully rounded."), ("Bar", "Width from <code>--value</code>.")],
    },
    "variants": [
        {"title": "Determinate with label and value",
         "html": block('<div class="stack stack--sm"><p class="cluster cluster--between"><span>Setting up your household</span><span>60%</span></p>'
                       + progress(60, "Setting up your household") + "</div>"),
         "caption": "Show the value in text too.",
         "code": '<div class="progress" role="progressbar" aria-label="Setup" aria-valuenow="60" aria-valuemin="0" aria-valuemax="100" style="--value: 60%">\n'
                 '  <div class="progress__bar"></div>\n</div>'},
        {"title": "Indeterminate", "html": block(progress(None, "Checking listings", "progress--indeterminate")),
         "caption": "Omit <code>aria-valuenow</code>. Under reduced motion it is a still, faded, full-width bar."},
        {"title": "Success and danger",
         "html": block('<div class="stack">' + progress(100, "Saved", "progress--success") + '<p class="inline-status inline-status--success">' + OK + "Saved</p>"
                       + progress(40, "Saving stopped", "progress--danger") + '<p class="inline-status inline-status--danger">' + BAD + "Saving stopped</p></div>"),
         "caption": "Always with words; colour alone is not the outcome."},
    ],
    "sizes": {"na": "One height; width follows the container."},
    "states": states_na(),
    "responsive": ["Fills its container at every width."],
    "theming": "Track is <code>--color-bg-subtle-hover</code>; the bar is the accent, or success and danger solids.",
    "a11y": {
        "role": "<code>role=\"progressbar\"</code> with <code>aria-valuenow</code>, <code>-min</code> and <code>-max</code>.", "keys": [],
        "focus": "Not focusable.", "labelling": "Name it with <code>aria-label</code> or <code>aria-labelledby</code>.",
        "contrast": [("Bar on page", "--color-accent", "--color-bg-canvas", 3), ("Success bar", "--color-success-solid", "--color-bg-canvas", 3),
                     ("Danger bar", "--color-danger-solid", "--color-bg-canvas", 3)],
        "motion": "Width eases over <code>--duration-slow</code>; the indeterminate loop stops under reduced motion.", "touch": "No target.",
    },
    "content": ["Label what is progressing, not \"Please wait\".", "Do not guess a percentage; use indeterminate."],
    "dos": [
        (block(progress(50, "Step 3 of 6")), "Value matches real steps.", block(progress(99, "Loading")), "A stuck 99% is a made-up number."),
        (block(progress(None, "Checking listings", "progress--indeterminate") + '<p class="hint">Checking this morning’s listings…</p>'),
         "Unknown length, named.", block(progress(None, "Loading", "progress--indeterminate") * 2), "Several loops compete."),
    ],
    "code": progress(60, "Setup"),
    "classes": [(".progress", "Track."), (".progress__bar", "Fill."), ("--value", "Percentage."), (".progress--indeterminate", "Looping bar."),
                (".progress--success / --danger", "Outcome colour.")],
    "sources": [],
}

# ---------------------------------------------------------------- spinner ----
def spinner(label, cls=""):
    return '<span role="status"><span class="spinner ' + cls + '" aria-hidden="true"></span><span class="visually-hidden">' + label + "</span></span>"


SPINNER = {
    "slug": "spinner", "name": "Spinner", "group": "Feedback",
    "lead": "A turning ring for a short wait with no known length.",
    "native": "<code>&lt;span&gt;</code> inside a status region",
    "overview": "<p>Use it for a brief wait in a small space. When the shape of the content is known, use a <a href=\"skeleton.html\">skeleton</a>. "
                "Buttons have their own loading state. The mocks show a spinning loader icon (<code>.icon.spin</code>) beside a hint instead of this ring.</p>",
    "anatomy": {
        "figure": spinner("Loading your plans", "spinner--lg"), "callouts": [(50, 25), (56, 68)],
        "parts": [("Arc", "The accent-coloured quarter that turns."), ("Ring", "The default border colour.")],
    },
    "variants": [
        {"title": "Alone", "html": spinner("Loading your plans"), "caption": "With hidden text.",
         "code": spinner("Loading your plans")},
        {"title": "Inline with text",
         "html": '<p class="inline-status" role="status"><span class="spinner" aria-hidden="true"></span>Checking the forecast…</p>'
                 '<p class="hint" role="status">' + SPIN + "Loading your answers…</p>",
         "caption": "The ring, or the loader icon the mocks use."},
    ],
    "sizes": {"note": "Default is <code>--space-5</code>; <code>.spinner--lg</code> is <code>--space-10</code> with a thicker ring. There is no small size.",
              "html": spinner("Loading") + spinner("Loading", "spinner--lg")},
    "states": states_na(),
    "responsive": ["Fixed size at every width; centre the large one in the area it stands for."],
    "theming": "Ring and arc are <code>--color-border-default</code> and <code>--color-accent</code>.",
    "a11y": {
        "role": "The ring is <code>aria-hidden</code>; a <code>role=\"status\"</code> wrapper holds the words.", "keys": [], "focus": "Not focusable.",
        "labelling": "Say what is loading: \"Loading your plans\".",
        "contrast": [("Arc on page", "--color-accent", "--color-bg-canvas", 3)],
        "motion": "One turn per <code>--duration-spin</code>. Under reduced motion it stands still, so the text must carry the message.",
        "touch": "No target.",
    },
    "content": ["Visible text where there is room.", "Use an ellipsis: \"Checking the forecast…\"."],
    "dos": [
        ('<p class="inline-status"><span class="spinner" aria-hidden="true"></span>Checking the forecast…</p>', "Says what the wait is for.",
         '<span class="spinner" aria-hidden="true"></span>', "A bare ring says nothing, and nothing at all to a screen reader."),
        (spinner("Loading", "spinner--lg"), "One spinner for one wait.", spinner("Loading") + spinner("Loading") + spinner("Loading"),
         "A row of spinners adds noise."),
    ],
    "code": spinner("Loading your plans"),
    "classes": [(".spinner", "Ring."), (".spinner--lg", "Large."), (".spin", "Spins the loader icon.")],
    "sources": [],
}

# --------------------------------------------------------------- skeleton ----
def sk(cls, style=""):
    return '<span class="skeleton ' + cls + '"' + (' style="' + style + '"' if style else "") + "></span>"


def busy(inner, label="Loading your plans"):
    return ('<div class="ds-block"><div class="stack stack--sm" aria-hidden="true">' + inner
            + '</div><p class="visually-hidden" role="status">' + label + "</p></div>")


CARD = busy(sk("skeleton--art") + sk("skeleton--text", "width: 50%;") + sk("skeleton--title", "width: 70%;") + sk("skeleton--text"), "Finding today’s picks")

SKELETON = {
    "slug": "skeleton", "name": "Skeleton", "group": "Feedback",
    "lead": "Grey shapes that hold the place of content while it loads.",
    "native": "<code>&lt;span aria-hidden=\"true\"&gt;</code>",
    "overview": "<p>Use skeletons when you know the shape of what is coming, so the page does not jump. Keep real headings and navigation, "
                "and add a text caption saying what is loading.</p>",
    "anatomy": {
        "figure": CARD.replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(50, 30), (30, 72), (40, 82)],
        "parts": [("Art block", "Keeps the illustration's aspect ratio."), ("Text line", "Set a width to vary lines."), ("Title line", "Taller and shorter.")],
    },
    "variants": [
        {"title": "Shapes",
         "html": block('<div class="stack" aria-hidden="true">' + sk("skeleton--title") + sk("skeleton--text")
                       + sk("skeleton--circle", "width: var(--space-10); height: var(--space-10);") + sk("skeleton--rect", "height: var(--space-10);")
                       + sk("skeleton--row") + "</div>"),
         "caption": "Title, text, circle, rectangle and row.", "code": '<span class="skeleton skeleton--text" style="width: 40%"></span>'},
        {"title": "Composed", "html": CARD + busy(sk("skeleton--row") + sk("skeleton--row")),
         "caption": "A pick card and plan rows. The container is busy and the shapes are hidden."},
    ],
    "sizes": {"na": "Each shape is sized to the content it replaces."},
    "states": states_na("It is a placeholder with one state: loading."),
    "responsive": ["Blocks fill their column, so they follow the real layout. A block with a set width is never wider than its column, also with enlarged text.", "The Today mock shows its second column only from 768px, as the content does."],
    "theming": "A sweep between <code>--color-bg-subtle</code> and <code>--color-bg-subtle-hover</code>.",
    "a11y": {
        "role": "Shapes are <code>aria-hidden</code> beside a status caption. Keep the caption out of any <code>aria-busy</code> element, which would hold it back.", "keys": [], "focus": "Not focusable.",
        "labelling": "The caption names the wait. Remove it when content arrives.",
        "contrast": [("Caption", "--color-fg-muted", "--color-bg-canvas", 4.5)],
        "motion": "Shimmers every <code>--duration-shimmer</code>; reduced motion shows flat blocks.", "touch": "No target.",
    },
    "content": ["Caption with the job: \"Checking this morning’s listings…\".", "Show about as many rows as expected."],
    "dos": [
        (CARD, "Matches the card that is coming.", busy(sk("skeleton--row")), "One bar for a whole card makes the page jump."),
        ('<div class="ds-block"><p class="list__title">Every week</p>' + sk("skeleton--row") + "</div>", "Keeps what is already known.",
         busy(sk("skeleton--title") + sk("skeleton--row")), "Greying out a fixed heading hides where you are."),
    ],
    "code": '<div>\n  <div aria-hidden="true"><span class="skeleton skeleton--row"></span></div>\n  <p class="hint" role="status">Loading your plans…</p>\n</div>',
    "classes": [(".skeleton", "Shimmering block."), (".skeleton--text / --title / --circle / --rect / --row / --art", "Shape.")],
    "sources": ["pages/today/loading", "pages/plans/loading", "pages/household/loading", "pages/ahead/loading", "pages/setup-about/loading"],
}

# ------------------------------------------------------------ empty-state ----
def empty(extra="", ic="calendar", title="No regular plans", text="Add lessons, clubs or services and we’ll pick around them, travel included.",
          action='<button class="btn btn--primary" type="button">' + PLUS + "Add a plan</button>"):
    return block('<div class="empty ' + extra + '"><span class="empty__icon">' + icon(ic, "icon icon--lg") + '</span><h3 class="empty__title">' + title
                 + '</h3><p class="empty__text">' + text + '</p><div class="empty__actions">' + action + "</div></div>")


EMPTY_CARD = block('<div class="empty-card"><h3 class="empty-card__title">No regular plans</h3><p>Add lessons, clubs or services and we’ll pick around them, '
                   'travel included.</p><button class="btn" type="button">' + PLUS + "Add a plan</button></div>")
QUIET = block('<section class="quiet-day">' + mark("mark--muted") + "<h1>Nothing worth going out for today.</h1><p>We checked 14 listings within a "
              "25-minute drive. None suited Leo and Ada around Ada’s Ballet. A slow day at home is a fine plan, Maya.</p></section>")

EMPTY = {
    "slug": "empty-state", "name": "Empty state", "group": "Feedback",
    "lead": "What shows when there is nothing yet: why, and what to do next.",
    "native": "<code>&lt;div&gt;</code> or <code>&lt;section&gt;</code> with a heading",
    "overview": "<p>Use it when a view loads successfully and has nothing to show. A failure is a <a href=\"error-page.html\">page error</a>.</p>"
                "<ul><li><b>Empty card</b>: inside a page that keeps its heading (Plans, Ahead).</li>"
                "<li><b>Quiet day</b>: Today with no pick. It is a real answer, told calmly.</li>"
                "<li><b>Centred empty</b>: the general form with an icon.</li></ul>",
    "anatomy": {
        "figure": empty().replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(42, 18), (30, 45), (25, 62), (30, 82)],
        "parts": [("Icon or mark", "Decorative."), ("Title", "What is empty."), ("Sentence", "Why, or what would fill it."), ("Action", "One next step.")],
    },
    "variants": [
        {"title": "Empty card", "html": EMPTY_CARD, "caption": "Subtle filled panel, left aligned.",
         "code": '<div class="empty-card">\n  <h2 class="empty-card__title">No regular plans</h2>\n  <p>Add lessons, clubs or services…</p>\n'
                 '  <button class="btn" type="button">Add a plan</button>\n</div>'},
        {"title": "Quiet day", "html": QUIET, "caption": "A muted Oggio mark; the mock follows it with a card for tomorrow."},
        {"title": "Centred, compact and error",
         "html": empty() + empty("empty--compact", "sparkles", "Nothing fits yet", "We check again every morning.",
                                 '<a class="btn" href="#">Review your household</a>')
                 + empty("empty--error", "alert-circle", "Couldn’t load your plans.", "Your household is safe.",
                         '<button class="btn" type="button">Try again</button>'),
         "caption": "<code>.empty--compact</code> tightens padding; <code>.empty--error</code> tints the icon for a failed panel."},
    ],
    "sizes": {"note": "Full, or compact for panels.",
              "html": empty() + empty("empty--compact")},
    "states": states_na("The container has no states; its action is a Button."),
    "responsive": ["Text is centred and at most 36 characters wide; actions wrap.",
                   "<code>.quiet-day</code> is capped at <code>--layout-content-max</code>."],
    "theming": "Panel and icon circle use subtle tokens; the muted mark uses the disabled foreground for its ring.",
    "a11y": {
        "role": "A heading and text. No live role unless it replaces content after a user action.",
        "keys": [("<kbd>Tab</kbd>", "Reaches the action.")], "focus": "The action shows the standard ring.",
        "labelling": "Icons and the mark are <code>aria-hidden</code>; the heading carries the message.",
        "contrast": [("Card text", "--color-fg-muted", "--color-bg-subtle", 4.5), ("Page text", "--color-fg-muted", "--color-bg-canvas", 4.5),
                     ("Icon", "--color-fg-accent", "--color-accent-subtle", 3)],
        "motion": "None.", "touch": "Actions are at least 44px tall.",
    },
    "content": ["Plain title, then an honest reason: \"We checked 14 listings…\".", "Never pad an empty view with sample content.",
                "One action, named with a verb."],
    "dos": [
        (EMPTY_CARD, "Explains the benefit and offers the step.", block('<div class="empty-card"><h3 class="empty-card__title">No data</h3></div>'), "A dead end."),
        (QUIET, "An honest nothing is fine.", empty("", "sparkles", "Oops! All gone!", "Come back later.", ""), "Jokes and no reason."),
    ],
    "code": '<div class="empty">\n  <span class="empty__icon">…</span>\n  <h2 class="empty__title">No regular plans</h2>\n  <p class="empty__text">…</p>\n'
            '  <div class="empty__actions">…</div>\n</div>',
    "classes": [(".empty", "Centred state."), (".empty__icon / __title / __text / __actions", "Parts."), (".empty--compact / --error", "Variant."),
                (".empty-card / __title", "Filled panel."), (".quiet-day", "No-pick day.")],
    "sources": ["pages/plans/empty", "pages/ahead/empty", "pages/today/empty"],
}

# ------------------------------------------------------------- error-page ----
def page_error(title, text, actions, live=True):
    return block('<div class="page-error"' + (' role="alert"' if live else "") + '><span class="page-error__icon">' + icon("alert-circle", "icon icon--lg")
                 + '</span><h2 class="page-error__title">' + title + "</h2><p>" + text + '</p><div class="cluster">' + actions + "</div></div>")


RETRY = '<button class="btn btn--primary" type="button">' + icon("refresh") + "Try again</button>"
TODAY_ERR = page_error("We couldn’t check today’s plans.", "Your household is safe. Usually this is a connection blip.",
                       RETRY + '<a class="btn" href="#">See the week ahead</a>', False)

ERROR = {
    "slug": "error-page", "name": "Error page", "group": "Feedback",
    "lead": "A view that could not load, with what is safe and one way to recover.",
    "native": "<code>&lt;div role=\"alert\"&gt;</code> inside <code>&lt;main&gt;</code>",
    "overview": "<p>Use it when a page's content fails to load. The shell and page heading stay, so people can go elsewhere. "
                "When the whole app cannot start, the Unavailable screen uses the welcome layout with the same copy rules. "
                "There is no 404 page: unknown routes go to Today.</p>",
    "anatomy": {
        "figure": TODAY_ERR.replace('class="ds-block"', 'class="ds-block" style="width: 100%;"'),
        "callouts": [(16, 16), (60, 34), (60, 58), (50, 82)],
        "parts": [("Icon", "Danger-tinted circle."), ("Title", "What failed."), ("Sentence", "What is safe."), ("Actions", "Retry first.")],
    },
    "variants": [
        {"title": "Retry and a way out", "html": TODAY_ERR, "caption": "Today.",
         "code": '<div class="page-error" role="alert">\n  <span class="page-error__icon">…</span>\n  <h2 class="page-error__title">We couldn’t check today’s plans.</h2>\n'
                 '  <p>Your household is safe. Usually this is a connection blip.</p>\n  <div class="cluster">…</div>\n</div>'},
        {"title": "Retry and delete",
         "html": page_error("Couldn’t load your answers.", "Nothing has changed. Try again, or delete everything if that’s what you came to do.",
                            RETRY + '<button class="btn btn--danger-quiet" type="button">' + icon("trash") + "Delete everything</button>", False),
         "caption": "Household keeps deletion reachable even when loading fails."},
    ],
    "sizes": {"na": "One size."},
    "states": states_na("The block has no states; its actions are Buttons, including their loading state."),
    "responsive": ["Left aligned in the page column; actions wrap onto a second line."],
    "theming": "Only the icon is tinted, with <code>--color-danger-bg</code> and <code>--color-danger-icon</code>; text stays calm.",
    "a11y": {
        "role": "<code>role=\"alert\"</code> so the failure is announced when it replaces the loading view. These specimens omit it.",
        "keys": [("<kbd>Tab</kbd>", "Reaches the actions."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")],
        "focus": "The standard ring; focus is not moved.", "labelling": "The icon is hidden; the title says what failed.",
        "contrast": [("Body text", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Icon", "--color-danger-icon", "--color-danger-bg", 3)],
        "motion": "None.", "touch": "Actions are at least 44px tall.",
    },
    "content": ["\"We couldn’t …\" or \"Couldn’t …\", then what is safe.", "No status codes or technical detail.", "Offer retry first."],
    "dos": [
        (TODAY_ERR, "Says what failed, what is safe, what to do.", page_error("Something went wrong.", "Error 503.", "", False), "No reassurance and no way on."),
        (page_error("We couldn’t load the forecast.", "Today’s picks still work. Try again in a moment.", RETRY, False), "Points to what still works.",
         page_error("Your connection failed.", "Check your router and reload.", RETRY, False), "Blames the person for an unknown cause."),
    ],
    "code": '<div class="page-error" role="alert">…</div>',
    "classes": [(".page-error", "Column of parts."), (".page-error__icon / __title", "Parts."), (".cluster", "Action row.")],
    "sources": ["pages/today/error", "pages/ahead/error", "pages/plans/error", "pages/household/error"],
}

COMPONENTS = [TABLE, LIST, DESCRIPTION_LIST, AVATAR, BADGE, CHIP, ALERT, INLINE, TOAST, PROGRESS, SPINNER, SKELETON, EMPTY, ERROR]
