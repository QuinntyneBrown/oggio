"""Components extracted from the Swipe view of Admin Events: the View switch, the Swipe deck and the inline image control
(L2-407 to L2-411).

Every specimen is lifted from a built mock with mockparts.part(). All three are Oggio Admin components.
"""
import re
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BAD, BUTTON_KEYS, DEF, FOCUS, GOOD, HOVER, MUTED, MUTED_SURFACE, ON_SURFACE, RING, a11y  # noqa: E402

PAGE = "pages/admin-events/"
DISABLED = ("Disabled", "disabled")
ON_INK = ("Chosen view, and the message, on ink", "--color-fg-on-accent", "--color-accent", 4.5)
ON_GREEN = ("“Tag” label on green", "--color-fg-inverse", "--color-success-solid", 4.5)
ON_BAR = ("Bar text on the tag bar", "--color-fg-default", "--color-bg-subtle", 4.5)
BAD_ON_BAR = ("Tag rule message on the tag bar", "--color-danger-fg", "--color-bg-subtle", 4.5)
ON_WASH = ("“Generate image” on its pill", "--color-fg-accent", "--color-accent-subtle", 4.5)
ON_VIOLET = ("“Save image” on violet", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5)
SAVED = ("“Image saved” on its pill", "--color-success-fg", "--color-success-bg", 4.5)
ACCENT_SURFACE = ("“Generate image” on the card’s pill", "--color-fg-accent", "--color-bg-surface", 4.5)
TINTS = [(f"{c.title()} tag text on a pressed toggle", f"--color-tag-{c}-fg", f"--color-tag-{c}-bg", 4.5) for c in ("sand", "sun", "leaf", "sky", "rose", "ink")]


def adm(markup, width="100%"):
    return f'<div class="adm ds-block ds-force" style="display: block; width: {width}; max-width: 100%">{markup}</div>'


def changed(markup, old, new):
    """Change a specimen for a do/don't, and fail loudly if the mock no longer holds what is being changed."""
    if old not in markup:
        raise SystemExit(f"c_swipe: {old!r} is not in the specimen")
    return markup.replace(old, new)


def without(markup, cls):
    """Take every element with class `cls` out of a specimen."""
    while True:
        found = None
        for m in re.finditer(r"<([a-zA-Z][\w-]*)\b([^<>]*)>", markup):
            classes = re.search(r'class="([^"]*)"', m.group(2))
            if classes and cls in classes.group(1).split():
                found = m
                break
        if found is None:
            return markup
        tag, depth, pos = found.group(1), 1, found.end()
        step = re.compile(rf"<(/?){tag}\b[^<>]*>")
        while depth:
            n = step.search(markup, pos)
            depth += -1 if n.group(1) else 1
            pos = n.end()
        markup = markup[:found.start()] + markup[pos:]


def rows(*items):
    """Rows of the Events list without their columns and menu, so the picture, the title and the control read at any width."""
    slim = "".join(changed(without(without(row, "adm-col"), "adm-actions"), 'class="adm-row"', 'class="adm-row" style="grid-template-columns: minmax(0, 1fr)"')
                   for row in items)
    return adm('<ul class="adm-list">' + slim + "</ul>")


# ------------------------------------------------------------ view switch ----
LIST = part(PAGE + "default", "adm-view")
SWIPE = part(PAGE + "swipe", "adm-view")
HEADING = part(PAGE + "default", "adm-viewbar")
LAYERS = '<svg class="icon icon--sm" aria-hidden="true" viewBox="0 0 24 24"><path d="m12 2 10 5-10 5L2 7z"/><path d="m2 17 10 5 10-5"/><path d="m2 12 10 5 10-5"/></svg>'
CHOICE = ('<div class="adm-view" role="radiogroup" aria-label="View {n}">'
          '<button type="button" role="radio" aria-label="%s" aria-checked="%s" {s}><span>' + LAYERS + '<span class="adm-view__word">%s</span></span></button></div>')
VIEW_CODE = """<div class="adm-view" role="radiogroup" aria-label="View">
  <button type="button" role="radio" aria-label="List" aria-checked="true"><span><svg class="icon icon--sm" aria-hidden="true">…</svg><span class="adm-view__word">List</span></span></button>
  <button type="button" role="radio" aria-label="Swipe" aria-checked="false" tabindex="-1"><span><svg class="icon icon--sm" aria-hidden="true">…</svg><span class="adm-view__word">Swipe</span></span></button>
</div>"""

view_switch = {
    "slug": "view-switch",
    "name": "View switch",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Choose how one list is shown: as rows, or one card at a time.",
    "native": "<code>&lt;button role=\"radio\"&gt;</code> in a <code>role=\"radiogroup\"</code>",
    "overview": "<p>The Events heading has it before “Add event”. “List” shows the rows and “Swipe” the <a href=\"swipe-deck.html\">Swipe deck</a> in their place, on the same page: "
                "the heading, the search, the tools, the tabs and the counts stay. The address gains <code>view=swipe</code>, so a reload or a shared link opens the same view.</p>"
                "<p>It is a radio group, not tabs and not links: both views show the same events, and the choice is a setting of the page. "
                "For two pages use the <a href=\"segmented-control.html\">segmented control</a>.</p>",
    "anatomy": {"figure": adm(LIST, "auto"), "parts": [("Track", "A surface pill with a hairline, 44px high."), ("Chosen view", "An ink pill, 36px high, with its icon and, from 992px, its word."),
                                                       ("Other view", "Muted icon and word. The whole height of the track takes the press.")]},
    "variants": [
        {"title": "List chosen", "html": adm(LIST, "auto"), "caption": "The default.", "code": VIEW_CODE},
        {"title": "Swipe chosen", "html": adm(SWIPE, "auto")},
        {"title": "In the heading", "html": adm(HEADING), "caption": "Before “Add event”. Below 992px the two views show their icons alone, so the pair fits one line on a phone."},
    ],
    "sizes": {"na": "One size. Each choice is 44px high around a 36px pill. Below 992px it is a 44px square with the icon in the middle."},
    "states": {"note": "There is no disabled style: both views always work, even while the list loads.",
               "columns": [DEF, HOVER, FOCUS],
               "rows": [("Not chosen", CHOICE % ("Swipe", "false", "Swipe")), ("Chosen", CHOICE % ("Swipe", "true", "Swipe"))]},
    "responsive": ["From 992px each view shows its icon and its word.",
                   "Below 992px the two show their icons alone and keep their names: each radio is named with <code>aria-label</code>, the word is not rendered (<code>display: none</code>), and the view is a 44px square with the icon in the middle.",
                   "The switch never wraps inside, and it stays on one line with “Add event” at every width."],
    "theming": "The track is <code>--color-bg-surface</code> with the control border. The chosen pill is <code>--color-accent</code> with <code>--color-fg-on-accent</code>, so it is light on dark in the light theme and dark on light in the dark theme.",
    "themes": adm(SWIPE, "auto"),
    "a11y": a11y("A radio group named “View” with two radios. Only the chosen one is in the Tab order.",
                 "The group is named “View”; each radio is named “List” or “Swipe” with <code>aria-label</code>, so the name holds when the word is not shown. The icons are hidden from screen readers.",
                 [ON_INK, MUTED_SURFACE],
                 keys=[("<kbd>Tab</kbd>", "Moves to the chosen view, then on."), ("<kbd>←</kbd> <kbd>→</kbd> <kbd>↑</kbd> <kbd>↓</kbd>", "Choose the other view and move focus to it."),
                       ("<kbd>Space</kbd>", "Chooses the focused view.")],
                 focus=RING, motion="The pill’s colour fades over <code>--duration-fast</code>. The change between List and Swipe is animated where the browser can; reduced motion shows it at once.",
                 touch="Each choice is 44px high."),
    "content": ["One word each: “List”, “Swipe”. The same word is the radio’s name.", "The group’s name is “View”. It is not shown."],
    "dos": [
        (adm(HEADING), "Put it before the main action, so the view is chosen first.",
         adm(changed(HEADING, 'aria-checked="true"', 'aria-checked="false"'), "100%"), "With neither chosen, nothing says which view the page is in."),
        (adm(LIST, "auto"), "Two views of the same events.",
         adm(changed(LIST, "Swipe</span></span></button>", "Swipe</span></span></button><button type=\"button\" role=\"radio\" aria-label=\"Add event\" aria-checked=\"false\" tabindex=\"-1\"><span>" + LAYERS + "<span class=\"adm-view__word\">Add event</span></span></button>"), "auto"),
         "An action is not a view. Keep “Add event” a button."),
    ],
    "code": VIEW_CODE,
    "classes": [(".adm-view", "The track and radio group."), (".adm-view button", "One view; its inner <code>span</code> is the pill."), (".adm-view__word", "The view’s word, shown from 992px."), ('aria-checked="true"', "The chosen view."),
                (".adm-viewbar", "The switch and “Add event” on one line.")],
    "sources": [PAGE + "default", PAGE + "swipe", PAGE + "loading", PAGE + "swipe-loading"],
    "drift": "The design draws the switch at the right of the heading on wide screens and shows both words at every width. The mocks keep it with “Add event” under the title, where the button already was, and show the icons alone below 992px.",
}

# -------------------------------------------------------------- swipe deck ----
DECK = part(PAGE + "swipe-tags", "adm-swipe")
BAR_NONE = part(PAGE + "swipe", "adm-swipe__bar")
BAR_TWO = part(PAGE + "swipe-tags", "adm-swipe__bar")
BAR_NEW = part(PAGE + "swipe-new-tag", "adm-swipe__bar")
BAR_INVALID = part(PAGE + "swipe-new-tag-invalid", "adm-swipe__bar")
BAR_NUDGE = part(PAGE + "swipe-nudge", "adm-swipe__bar")
PROGRESS = part(PAGE + "swipe-tagged", "adm-swipe__progress")
STAGE = part(PAGE + "swipe-tags", "adm-swipe__stage")
STAGE_TAGGED = part(PAGE + "swipe-tagged", "adm-swipe__stage")
STAGE_ALREADY = part(PAGE + "swipe-already", "adm-swipe__stage")
STAGE_FAILED = part(PAGE + "swipe-save-failed", "adm-swipe__stage")
STAGE_RIGHT = part(PAGE + "swipe-drag-right", "adm-swipe__stage")
STAGE_LEFT = part(PAGE + "swipe-drag-left", "adm-swipe__stage")
STAGE_NEXT = part(PAGE + "swipe-drag-next", "adm-swipe__stage")
STAGE_LAST = part(PAGE + "swipe-no-image", "adm-swipe__stage")
STAGE_MANY = part(PAGE + "swipe-again", "adm-swipe__stage")
STAGE_END = part(PAGE + "swipe-end", "adm-swipe__stage")
STAGE_LOADING = part(PAGE + "swipe-loading", "adm-swipe__stage")
CONTROLS = part(PAGE + "swipe-tags", "adm-swipe__controls")
CONTROLS_NONE = part(PAGE + "swipe", "adm-swipe__controls")
CONTROLS_ONE = part(PAGE + "swipe-already", "adm-swipe__controls")
KEYS = part(PAGE + "swipe", "adm-swipe__keys")
TOGGLE = ('<button type="button" class="adm-swipe__tag adm-swipe__tag--rose" aria-pressed="%s" {s}><span>%sDate Night</span></button>')
DOT = '<span class="adm-swipe__dot"></span>'
TICK = '<svg class="icon icon--sm" aria-hidden="true" viewBox="0 0 24 24"><path d="M20 6 9 17l-5-5"/></svg>'
SKIP = '<button type="button" class="adm-swipe__skip" aria-label="Skip the event {n}" {s}><span>Skip</span><kbd aria-hidden="true">&lt;</kbd></button>'
GO = '<button type="button" class="adm-swipe__go" aria-label="Tag the event {n}" {s}><span>Tag 2 tags</span><kbd aria-hidden="true">&gt;</kbd></button>'
UNDO = ('<button type="button" class="adm-swipe__undo" aria-label="Undo last swipe {n}" {s}><svg class="icon icon--sm" aria-hidden="true" viewBox="0 0 24 24">'
        '<path d="M9 14 4 9l5-5"/><path d="M4 9h10.5a5.5 5.5 0 0 1 0 11H11"/></svg></button>')
CONTROL = '<div class="adm-swipe__controls">%s</div>'
DECK_CODE = """<section class="adm-swipe" aria-label="Swipe through events">
  <div class="adm-swipe__bar" role="group" aria-labelledby="swipe-bar-says">
    <div class="adm-swipe__barhead">
      <p id="swipe-bar-says" role="status">Swipe right adds Date Night, Rainy day</p>
      <button type="button" class="adm-text">Clear tags</button>
    </div>
    <div class="adm-swipe__pick">
      <div class="adm-swipe__tags">
        <button type="button" class="adm-swipe__tag adm-swipe__tag--rose" aria-pressed="true"><span>✓ Date Night</span></button>
        <button type="button" class="adm-swipe__tag adm-swipe__tag--ink" aria-pressed="false"><span><span class="adm-swipe__dot"></span>18+</span></button>
      </div>
      <form class="adm-swipe__new"><label><span class="sr-only">New tag</span><input type="text" placeholder="New tag"></label>
        <button type="submit" class="adm-text">Add</button></form>
    </div>
  </div>
  <div class="adm-swipe__progress">
    <p><b>1 of 9</b></p>
    <div class="progress adm-swipe__meter" role="progressbar" aria-label="Events swiped" aria-valuemin="0" aria-valuemax="9" aria-valuenow="0" style="--value: 0%"><div class="progress__bar"></div></div>
    <p class="adm-swipe__counts">0 tagged · 0 skipped</p>
  </div>
  <div class="adm-swipe__stage" data-graphics="css" data-glow="rose">
    <span class="adm-swipe__glow" aria-hidden="true"></span>
    <div class="adm-swipe__message"><p role="status">Tagged Date Night, Rainy day</p><button type="button" class="adm-swipe__undolink"><span>Undo</span></button></div>
    <div class="adm-swipe__stack">
      <div class="adm-swipe__behind adm-swipe__behind--2" aria-hidden="true"><img src="…" alt=""></div>
      <div class="adm-swipe__behind adm-swipe__behind--1" aria-hidden="true"><img src="…" alt=""></div>
      <article class="adm-swipe__card" aria-labelledby="swipe-title" data-drag="right">
        <div class="adm-swipe__photo"><img src="…" alt="…">… the inline image control …</div>
        <span class="adm-swipe__stamp adm-swipe__stamp--tag" aria-hidden="true">+ 2 tags</span>
        <span class="adm-swipe__stamp adm-swipe__stamp--skip" aria-hidden="true">Skip</span>
        <div class="adm-swipe__text">
          <h2 class="adm-swipe__title" id="swipe-title">Seashore safari with the Sea Life Trust</h2>
          <p class="adm-swipe__line">… <span>Sat 14 Jun · 11:00 – 12:30</span></p>
          <p class="adm-swipe__line">… <span>Hove Lagoon</span></p>
          <span class="adm-tags" role="list" aria-label="Tags">… up to four tags, then +1 …</span>
          <div class="adm-swipe__foot"><span class="adm-status adm-published">Published</span><a class="adm-swipe__site" href="…" target="_blank" rel="noopener">Organiser site</a><a class="adm-swipe__details" href="…">Details</a></div>
        </div>
      </article>
    </div>
  </div>
  <div class="adm-swipe__controls">
    <button type="button" class="adm-swipe__skip" aria-label="Skip Seashore safari with the Sea Life Trust" aria-keyshortcuts="&lt;">… <span>Skip</span><kbd aria-hidden="true">&lt;</kbd></button>
    <button type="button" class="adm-swipe__undo" aria-label="Undo last swipe" disabled>…</button>
    <button type="button" class="adm-swipe__go" aria-label="Tag 2 tags on Seashore safari with the Sea Life Trust: Date Night, Rainy day" aria-keyshortcuts="&gt;">… <span>Tag 2 tags</span><kbd aria-hidden="true">&gt;</kbd></button>
  </div>
  <p class="adm-swipe__keys">Drag the card, or press <kbd>&lt;</kbd> to skip and <kbd>&gt;</kbd> to tag · <kbd>U</kbd> undoes</p>
</section>"""

swipe_deck = {
    "slug": "swipe-deck",
    "name": "Swipe deck",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Review many events one card at a time: swipe right to add the picked tags, left to skip.",
    "native": "<code>&lt;section&gt;</code> with toggle buttons, an <code>&lt;article&gt;</code> and three buttons",
    "overview": "<p>Use it for a pass over a long list where each item needs one quick decision. Admin Events shows it in the place of the rows when “Swipe” is chosen in the "
                "<a href=\"view-switch.html\">View switch</a>. The deck holds the events the list shows, in the list’s order, and only the top card and the two behind it are in the page.</p>"
                "<p>The editor picks tags in the bar, then swipes. A right swipe adds every picked tag the event does not carry and saves at once; a left swipe changes nothing. "
                "A drag, the two big buttons and the keys <kbd>&lt;</kbd> and <kbd>&gt;</kbd> all do the same thing, and “Undo” takes the last swipe back. "
                "The card’s picture carries the <a href=\"inline-image.html\">inline image control</a>.</p>"
                "<p>The card’s text and buttons are ordinary page content. Where the browser can, graphics drawn behind and around the card add a tilt, a shift of the cards behind and a burst of colour; "
                "this page and the mocks show the plain CSS drawing every browser can fall back to.</p>",
    "anatomy": {"figure": adm(DECK), "parts": [
        ("Tag bar", "What a right swipe will add, “Clear tags”, every tag in use as a toggle, most used first, and “New tag” with “Add”."),
        ("Progress line", "“1 of 9”, a bar, and “0 tagged · 0 skipped”."),
        ("Stage", "A subtle panel, 540px high (600px from 576px), that clips the card as it leaves. A soft glow sits behind the card."),
        ("Cards behind", "The next two events, smaller and higher. Decoration: hidden from screen readers."),
        ("Card", "At most 380px wide and 460px high (500px from 576px). The picture takes 56% of its height."),
        ("Stamps", "“+ 2 tags” at the top left and “Skip” at the top right. They show while the card is dragged."),
        ("Message", "What the last swipe or undo did, with “Undo”, above the card. A failure is an alert in the same place."),
        ("Buttons", "“Skip”, “Undo last swipe” and “Tag 2 tags”, with the keys that do the same."),
        ("Keys line", "Says the keys. Hidden on a device with no keyboard.")]},
    "variants": [
        {"title": "Tag bar: nothing picked", "html": adm(BAR_NONE), "caption": "Every toggle shows its colour as a dot.", "code": DECK_CODE},
        {"title": "Tag bar: two picked", "html": adm(BAR_TWO), "caption": "A pressed toggle takes its tag’s colour, a tick and an ink ring. “Clear tags” appears."},
        {"title": "Tag bar: a new tag", "html": adm(BAR_NEW), "caption": "Typed text joins the bar, pressed. The tag exists once a swipe puts it on an event."},
        {"title": "Tag bar: a tag that breaks a rule", "html": adm(BAR_INVALID), "caption": "The message for the rule shows under the bar and nothing is added."},
        {"title": "Tag bar: a right swipe with nothing picked", "html": adm(BAR_NUDGE), "caption": "The bar turns to the accent wash and shakes once. The card still moves on."},
        {"title": "Progress line", "html": adm(PROGRESS), "caption": "Right after every swipe and undo."},
        {"title": "Card", "html": adm(STAGE), "caption": "The picture, the title on up to two lines, the day and time, the venue, the tags, “Published” or “Draft”, and “Details”."},
        {"title": "Card with five tags", "html": adm(STAGE_MANY), "caption": "Four tags, then “+1”. Long tags shorten."},
        {"title": "Last card, with no image", "html": adm(STAGE_LAST), "caption": "“No image yet”, and nothing behind it."},
        {"title": "Dragged right", "html": adm(STAGE_RIGHT), "caption": "The stamp counts the picked tags. The glow takes the first picked tag’s colour."},
        {"title": "Dragged right with nothing picked", "html": adm(STAGE_NEXT), "caption": "The stamp reads “Next” and the glow is green."},
        {"title": "Dragged left", "html": adm(STAGE_LEFT), "caption": "The stamp reads “Skip” and the glow is red."},
        {"title": "Tagged", "html": adm(STAGE_TAGGED), "caption": "The message names the tags added and offers “Undo”. The next card is already up."},
        {"title": "Already tagged", "html": adm(STAGE_ALREADY), "caption": "Nothing was sent, so there is nothing to undo in the message. This card has no tags."},
        {"title": "A save failed", "html": adm(STAGE_FAILED), "caption": "The card comes back and the counts do not change."},
        {"title": "End of the round", "html": adm(STAGE_END), "caption": "In the card’s place, with “Start again”, “Undo last” and “Back to list”."},
        {"title": "Loading", "html": adm(STAGE_LOADING), "caption": "One blank card pulses while the list loads."},
        {"title": "Buttons", "html": adm(CONTROLS + KEYS), "caption": "The right button reads “Tag 2 tags”."},
        {"title": "Buttons with one tag", "html": adm(CONTROLS_ONE), "caption": "It names the tag: “Tag Date Night”."},
        {"title": "Buttons with nothing picked", "html": adm(CONTROLS_NONE), "caption": "It reads “Next”. “Undo last swipe” is disabled until something is swiped."},
    ],
    "sizes": {"na": "One size. The card is <code>min(380px, 100%)</code> wide inside the stage’s 20px padding and 460px high, 500px from 576px. “Skip” and “Tag” are 56px high, “Undo last swipe” 48px, and every toggle 44px around a 32px pill."},
    "states": {"note": "A toggle says whether it is pressed with <code>aria-pressed</code>. While a card is leaving or a save is under way the buttons do nothing; they are not drawn disabled.",
               "columns": [DEF, HOVER, FOCUS, DISABLED],
               "rows": [("Toggle", TOGGLE % ("false", DOT)), ("Toggle, pressed", TOGGLE % ("true", TICK)), ("Skip", CONTROL % SKIP), ("Tag", CONTROL % GO),
                        ("Undo last swipe", CONTROL % UNDO)],
               "extra": "<p>Only “Undo last swipe” is ever disabled, until something is swiped. The column shows the others unchanged.</p>"},
    "responsive": ["The card is never wider than the stage less its padding: 310px on a 390px phone, 380px from 460px up.",
                   "Below 576px the toggles are one row that scrolls sideways and “New tag” sits under it. From 576px they wrap and “New tag” follows the last toggle.",
                   "Below 576px the key hints in the two buttons are hidden so the labels fit. On a device with no keyboard the keys line is hidden too.",
                   "The stage clips the dragged card, so nothing scrolls sideways at 390px or 1280px."],
    "theming": "The stage is <code>--color-bg-subtle</code> and the cards <code>--color-bg-surface</code> with <code>--shadow-3</code>. The glow is <code>--swipe-glow</code>: the brand accent at rest, the first picked tag’s colour on a right drag, "
               "<code>--color-success-solid</code> with nothing picked and <code>--color-danger-solid</code> on a left drag. The graphics read the same tokens, so the dark theme follows.",
    "themes": adm(STAGE_RIGHT),
    "a11y": a11y("A section named “Swipe through events”. The tag bar is a group of toggle buttons. The card is an article named by its title, a level-two heading. The cards behind, the stamps, the glow and the graphics are hidden from screen readers.",
                 "“Skip” and “Tag” name the event, and each name starts with the words on the button: “Skip Seashore safari…”, “Tag Rainy day on Seashore safari…”, “Tag 2 tags on Seashore safari…: Date Night, Rainy day”, or “Next event”. The message is announced once, politely; a failure is an alert. "
                 "The bar’s sentence is a status, so a change of picked tags is announced.",
                 [ON_SURFACE, MUTED_SURFACE, ON_BAR, BAD_ON_BAR, ON_GREEN, BAD, GOOD, ON_INK, MUTED, *TINTS],
                 keys=BUTTON_KEYS + [("<kbd>&lt;</kbd>, <kbd>,</kbd> or <kbd>←</kbd>", "Skip the top card."), ("<kbd>&gt;</kbd>, <kbd>.</kbd> or <kbd>→</kbd>", "Swipe it right."),
                                     ("<kbd>U</kbd>", "Undo the last swipe."),
                                     ("In a text box, a select, the View switch, a tab list, a menu, a dialog or the image control", "The keys do what they do there and no card moves. The same holds with Ctrl, Alt or the Command key.")],
                 focus=RING + " After a swipe the new card’s title can be reached as a heading; at the end of the round focus moves to its heading.",
                 motion="A dragged card follows the pointer and turns a little; released past 120px it flies off with spring motion and the next rises. The bar shakes once on a right swipe with nothing picked. "
                        "With reduced motion there is no tilt, shake, burst or fly-off: the next card shows at once.",
                 touch="Every toggle, “Clear tags”, “Add”, “Details” and “Undo” is 44px high. “Skip” and “Tag” are 56px. A sideways drag swipes; dragging up or down scrolls the page."),
    "content": ["The bar: “Pick tags to add with a right swipe”, then “Swipe right adds Date Night, Rainy day”. After a right swipe with nothing picked: “Pick tags first. A right swipe only moves on.”",
                "Messages: “Tagged Date Night, Rainy day”, “Already tagged Date Night”, “Removed Date Night, Rainy day”. Alerts: “Tags weren’t saved. Try again.”, “Couldn’t undo. Try again.”",
                "Stamps and the right button count past one tag: “+ Rainy day” and “Tag Rainy day”, “+ 2 tags” and “Tag 2 tags”, or “Next”.",
                "Progress: “12 of 84” and “3 tagged · 6 skipped”. The end: “That’s all 9 events” and “You tagged 3 and skipped 6 this round.”",
                "An empty card says “No image yet” and “No tags yet”.",
                "The keys line: “Drag the card, or press &lt; to skip and &gt; to tag · U undoes”. With nothing picked it says “to move on”."],
    "dos": [
        (adm(BAR_TWO), "Say what a right swipe will do before it is made.",
         adm(changed(BAR_TWO, "Swipe right adds Date Night, Rainy day", "Tags")), "A bar that only says “Tags” leaves the editor to work out what the pressed ones mean."),
        (adm(STAGE_TAGGED), "Say what was added and offer “Undo” at once.",
         adm(changed(STAGE_TAGGED, "Tagged Date Night, Rainy day", "Saved")), "“Saved” does not say what changed, and a pass of quick swipes needs a way back."),
        (adm(CONTROLS), "Give every swipe a button and a key.",
         adm(changed(CONTROLS, "<span>Skip</span>", "<span>No</span>")), "“No” and “Yes” judge the event. The buttons say what happens: skip it, or tag it."),
    ],
    "code": DECK_CODE,
    "classes": [(".adm-swipe", "The deck."), (".adm-swipe__bar / --nudge", "The tag bar, and after a right swipe with nothing picked."), (".adm-swipe__barhead", "The bar’s sentence and “Clear tags”."),
                (".adm-swipe__pick / __tags", "The toggles and “New tag”; the row that scrolls on a phone."),
                (".adm-swipe__tag / --sun --leaf --sky --rose --ink", "A toggle and its tag’s colour. Sand has no modifier."), (".adm-swipe__dot", "The colour dot of a toggle that is not pressed."),
                (".adm-swipe__new", "“New tag” and “Add”."), (".adm-swipe__progress / __meter / __counts", "The progress line."),
                (".adm-swipe__stage", "The panel. <code>data-glow</code> is go, skip or a tag colour; <code>data-graphics</code> says what draws the effects: webgpu, webgl or css."),
                (".adm-swipe__glow", "The glow behind the card."), (".adm-swipe__stack", "Holds the three cards."), (".adm-swipe__behind / --1 --2", "The next two cards."),
                (".adm-swipe__card / --loading", "The top card, and the blank card while loading. <code>data-drag</code> is right or left while it is held."),
                (".adm-swipe__photo / __nophoto", "The picture, or “No image yet”."), (".adm-swipe__stamp / --tag --skip", "The two stamps."),
                (".adm-swipe__text / __title / __line / __none / __foot / __site / __details", "The card’s text, the organiser’s site and Details."), (".adm-swipe__message / --alert", "The message, and a failure."),
                (".adm-swipe__undolink", "“Undo” in the message."), (".adm-swipe__controls", "The three buttons."), (".adm-swipe__skip / __undo / __go", "“Skip”, “Undo last swipe” and “Tag”."),
                (".adm-swipe__keys", "The keys line."), (".adm-swipe__end / __endmark / __endactions", "The end of the round.")],
    "sources": [PAGE + st for st in ("swipe", "swipe-tags", "swipe-new-tag", "swipe-new-tag-invalid", "swipe-nudge", "swipe-tagged", "swipe-already", "swipe-undone", "swipe-save-failed",
                                     "swipe-undo-failed", "swipe-drag-right", "swipe-drag-one", "swipe-drag-next", "swipe-drag-left", "swipe-no-image", "swipe-end", "swipe-again",
                                     "swipe-needs", "swipe-loading", "swipe-error", "swipe-no-results", "swipe-empty")],
    "drift": "The design’s toggles, “Clear tags” and “Add” are 32px high; here each is 44px around the same 32px pill. The design draws the graphics; the mocks and this page show the CSS drawing.",
}

# ------------------------------------------------------------ inline image ----
ROW_REGENERATE = part(PAGE + "needs", "adm-genimg", 0)
ROW_GENERATE = part(PAGE + "needs", "adm-genimg", 2)
ROW = {st: part(PAGE + "image-" + st, "adm-row", 3) for st in ("generating", "preview", "saving", "saved", "refused", "limit", "failed", "expired", "save-failed")}
ROW_REST = part(PAGE + "needs", "adm-row", 3)
CARD = {st: part(PAGE + "swipe-image-" + st, "adm-swipe__stage") for st in ("generating", "preview", "saved", "save-failed")}
CARD_REST = part(PAGE + "swipe-needs", "adm-swipe__stage")
PILL = '<button type="button" class="adm-genimg__btn%s" {s}><span>%s</span></button>'
PAD = '<div style="padding-block: 0.75rem">%s</div>'  # a row's control gives up its own height to the tags line
IMAGE_CODE = """<!-- On a row: the last item of the row's tags line, after the link that opens the event and never inside it. -->
<div class="adm-rowtags">
  <span class="adm-tags" role="list" aria-label="Tags">…</span>
  <button type="button" class="adm-rowtags__edit">… Edit tags</button>
  <div class="adm-genimg adm-genimg--row" data-no-swipe-keys>
    <button type="button" class="adm-genimg__btn" aria-label="Generate image for Midsummer lantern parade"><span>… Generate image</span></button>
  </div>
</div>

<!-- A preview that is not saved yet. -->
<div class="adm-genimg adm-genimg--row" data-no-swipe-keys>
  <button type="button" class="adm-genimg__btn adm-genimg__btn--save"><span>… Save image<span class="sr-only"> for Midsummer lantern parade</span></span></button>
  <button type="button" class="adm-genimg__btn adm-genimg__btn--discard"><span>Discard<span class="sr-only"> for Midsummer lantern parade</span></span></button>
  <p class="adm-genimg__note" role="status">Preview. Not saved yet.</p>
  <p class="adm-genimg__alert" role="alert">Image wasn’t saved. Try again.</p>
</div>

<!-- On the Swipe card: inside the picture. -->
<div class="adm-swipe__photo">
  <img src="…" alt="…">
  <div class="adm-genimg adm-genimg--card" data-no-swipe-keys>
    <span class="adm-flag adm-ink adm-genimg__unsaved" role="status">Not saved</span>
    … Save image, Discard …
  </div>
</div>"""

inline_image = {
    "slug": "inline-image",
    "name": "Inline image control",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Make an event’s picture where the event is listed, with one press, and save it or throw it away.",
    "native": "<code>&lt;button&gt;</code>s with a status and an alert",
    "overview": "<p>Use it on a row of the Events list and on the card of the <a href=\"swipe-deck.html\">Swipe deck</a>, so an event with no picture, or a poor one, is fixed without opening it. "
                "It asks for one picture with the prompt drafted from the event; no prompt is shown. To write a prompt or choose between two options, open the event and use the "
                "<a href=\"generate-image-panel.html\">Generate image panel</a>.</p>"
                "<p>Nothing is stored until “Save image”. The new picture shows in the picture’s own place as a preview. Saving makes it the cover and keeps the earlier images; “Discard” brings the earlier picture back. "
                "Each row works on its own, so several can be at work at once. It shows only where image generation is set up.</p>",
    "anatomy": {"figure": rows(ROW["save-failed"]), "parts": [
        ("Picture", "The row’s thumbnail or the card’s photo. It is veiled while the model works, and ringed in the accent while a preview waits."),
        ("Main button", "“Generate image” when the event has no cover, “Regenerate image” when it has one. A 32px pill in a 44px target."),
        ("Save image", "A violet pill. Focus moves here when the preview arrives."), ("Discard", "A quiet text button."),
        ("Note", "“Preview. Not saved yet.” on a row; a “Not saved” chip on the card."), ("Alert", "One line, in the danger colour, under the buttons.")]},
    "variants": [
        {"title": "Generate", "html": adm(PAD % ROW_GENERATE), "caption": "The event has no cover.", "code": IMAGE_CODE},
        {"title": "Regenerate", "html": adm(PAD % ROW_REGENERATE), "caption": "The event has a cover."},
        {"title": "Row: at rest", "html": rows(ROW_REST), "caption": "The control is the last item of the row’s tags line, at its end on a wide screen, so the row is no taller than without it. The row’s columns and menu are left out of these specimens."},
        {"title": "Row: generating", "html": rows(ROW["generating"]), "caption": "The button reads “Generating…” and is disabled. Only this row’s picture is veiled."},
        {"title": "Row: preview", "html": rows(ROW["preview"]), "caption": "The picture shows in the thumbnail with an accent ring."},
        {"title": "Row: saving", "html": rows(ROW["saving"])},
        {"title": "Row: saved", "html": rows(ROW["saved"]), "caption": "“Image saved” shows for a moment. The row now counts one image, and the button reads “Regenerate image”."},
        {"title": "Row: the model declined", "html": rows(ROW["refused"]), "caption": "The earlier picture stays."},
        {"title": "Row: the limit", "html": rows(ROW["limit"]), "caption": "The server’s own sentence."},
        {"title": "Row: any other failure", "html": rows(ROW["failed"])},
        {"title": "Row: the preview expired", "html": rows(ROW["expired"]), "caption": "A preview over an hour old is dropped."},
        {"title": "Row: a save failed", "html": rows(ROW["save-failed"]), "caption": "The preview stays and “Save image” can be pressed again."},
        {"title": "Card: at rest", "html": adm(CARD_REST), "caption": "Over the foot of the picture, on a surface pill."},
        {"title": "Card: generating", "html": adm(CARD["generating"])},
        {"title": "Card: preview", "html": adm(CARD["preview"]), "caption": "Marked “Not saved”."},
        {"title": "Card: saved", "html": adm(CARD["saved"])},
        {"title": "Card: a save failed", "html": adm(CARD["save-failed"]), "caption": "The alert sits on a surface so it reads over any picture."},
    ],
    "sizes": {"na": "One size. Every button is 44px high around a 32px pill with 12px text."},
    "states": {"note": "Disabled is how a button looks while its own request is under way.",
               "columns": [DEF, HOVER, FOCUS, DISABLED],
               "rows": [("Generate image", adm(PILL % ("", "Generate image"), "auto")), ("Save image", adm(PILL % (" adm-genimg__btn--save", "Save image"), "auto")),
                        ("Discard", adm(PILL % (" adm-genimg__btn--discard", "Discard"), "auto"))]},
    "responsive": ["At 1280px the control shares the line of the row’s tags, pushed to its end, and the row’s height does not change. A preview stays on that line.",
                   "At 390px the control follows “Edit tags” and wraps when there is no room. A preview takes at most two lines of its own under the tags: “Save image” and “Discard”, then the note.",
                   "An alert takes a full line under the buttons at every width.",
                   "On a row each button keeps its 44px target but takes only the height of the tags line, so nothing moves in the rows above or below."],
    "theming": "The main button is <code>--color-fg-accent</code> on <code>--color-accent-subtle</code>; on the card it sits on <code>--color-bg-surface</code> with <code>--shadow-2</code>. "
               "“Save image” is the brand accent. The veil is the surface colour at 62%, so it lightens the picture in the light theme and darkens it in the dark theme.",
    "themes": rows(ROW["save-failed"]),
    "a11y": a11y("Plain buttons in the page’s Tab order, after the link that opens the event. The control carries <code>data-no-swipe-keys</code>, so the Swipe keys do nothing while focus is in it, and a press or drag that starts on it never moves the card.",
                 "The main button is named “Generate image for {title}” or “Regenerate image for {title}”; “Save image” and “Discard” end with the title for screen readers. "
                 "“Generating…”, the note, “Image saved” and each alert are announced once.",
                 [ON_WASH, ON_VIOLET, SAVED, ACCENT_SURFACE, MUTED, BAD],
                 keys=BUTTON_KEYS,
                 focus=RING + " Focus moves to “Save image” when the preview arrives, and back to the main button after a save or a discard.",
                 motion="The spinner turns once every <code>--duration-spin</code>. Reduced motion stops it; the words still say what is happening.",
                 touch="Each button is 44px high."),
    "content": ["Buttons: “Generate image”, “Regenerate image”, “Generating…”, “Save image”, “Saving…”, “Discard”.",
                "Notes: “Preview. Not saved yet.” on a row, “Not saved” on the card, then “Image saved”.",
                "Alerts: “Nano Banana wouldn’t make this one. Open the event to write your own prompt.”, the server’s sentence for a limit, “Couldn’t generate an image. Try again.”, "
                "“This preview has expired. Generate again.” and “Image wasn’t saved. Try again.”"],
    "dos": [
        (rows(ROW["preview"]), "Show the new picture where the old one was, and say it is not saved.",
         rows(changed(ROW["preview"], "Preview. Not saved yet.", "")), "With no note, the picture looks stored and the editor moves on without saving."),
        (rows(ROW["refused"]), "Say what to do next when the model declines.",
         rows(changed(ROW["refused"], "Nano Banana wouldn’t make this one. Open the event to write your own prompt.", "Error.")), "“Error.” gives the editor nothing to try."),
    ],
    "code": IMAGE_CODE,
    "classes": [(".adm-genimg", "The control."), (".adm-genimg--row", "On a row: the last item of <code>.adm-rowtags</code>, at the end of the line from 768px."), (".adm-genimg--card", "On the Swipe card: over the foot of the picture."),
                (".adm-genimg__btn", "A button; its inner <code>span</code> is the pill."), (".adm-genimg__btn--save / --discard", "“Save image” and “Discard”."),
                (".adm-genimg__done", "“Image saved”."), (".adm-genimg__note", "“Preview. Not saved yet.”"), (".adm-genimg__unsaved", "The “Not saved” chip on the card."),
                (".adm-genimg__alert", "The alert line."), (".adm-veil", "The veil and spinner over a picture."), (".adm-thumb--busy / --preview", "A row’s thumbnail while generating, and with a preview.")],
    "sources": [PAGE + "needs", *(PAGE + "image-" + st for st in ("generating", "preview", "saving", "saved", "refused", "limit", "failed", "expired", "save-failed", "several", "unavailable")),
                PAGE + "swipe-needs", *(PAGE + "swipe-image-" + st for st in ("generating", "preview", "saving", "saved", "refused", "limit", "failed", "expired", "save-failed"))],
    "drift": "The design’s pills are 32px high with no larger target; here each button is 44px around the same pill. The design gives the control a line of its own under the row; here it shares the tags line. On a row the note comes before the alert, so the two never share a line.",
}

COMPONENTS = [view_switch, swipe_deck, inline_image]
