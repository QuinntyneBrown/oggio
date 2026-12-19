"""Oggio product components: brand, shells, onboarding choices, picks, calendar and household rows."""
import sys
from mockparts import part
from pathlib import Path

from kit import ICONS, art, confidence, icon, mark, wordmark
from specs.c_inputs import appearance

sys.path.insert(0, str(Path(__file__).resolve().parents[3] / "mocks" / "src"))
import score as S  # noqa: E402  the mock builder's score data, mark and badge

# ------------------------------------------------------------------ helpers ----
DEF = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')
SELECTED = ("Selected", 'data-state="selected"')
DISABLED = ("Disabled", "disabled")

NO_KEYS: list = []
NO_FOCUS = "Nothing here takes focus; controls placed inside keep their own focus ring."
NO_TOUCH = "Not a target of its own; controls placed inside keep their own target size."
NO_MOTION = "No motion of its own."
LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")]
RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."

TEXT = ("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5)
MUTED = ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5)
ON_SURFACE = ("Text on surface", "--color-fg-default", "--color-bg-surface", 4.5)
MUTED_SURFACE = ("Muted text on surface", "--color-fg-muted", "--color-bg-surface", 4.5)
RING_PAGE = ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)


def a11y(role, labelling, contrast, keys=NO_KEYS, focus=NO_FOCUS, motion=NO_MOTION, touch=NO_TOUCH):
    return {"role": role, "keys": keys, "focus": focus, "labelling": labelling, "contrast": contrast,
            "motion": motion, "touch": touch}


def block(markup, extra=""):
    return f'<div class="ds-block{extra}">{markup}</div>'


def frame(markup, height="28rem"):
    return f'<div class="ds-contain ds-force" style="height: {height}">{markup}</div>'


def btn(cls, label, attrs=""):
    return f'<button class="btn {cls}" type="button" {attrs}>{label}</button>'


# -------------------------------------------------------------- brand mark ----
BRAND_LINK = ('<a class="wordmark{size}" href="#" aria-label="Oggio, Today"><span aria-hidden="true">oggi</span>'
              + wordmark().split('</span>', 1)[1][:-len('</span>')] + '</a>')


def sized_mark(token):
    return f'<span style="--mark-size: var({token})">{mark()}</span>'


brand_mark = {
    "slug": "brand-mark",
    "name": "Brand mark",
    "group": "Oggio",
    "lead": "A ring around one hot pink dot, and the wordmark that ends in it: oggi plus the mark as the final o.",
    "native": "Inline SVG",
    "overview": "<p>Use the <b>wordmark</b> to name the product: welcome, app chrome and the onboarding rail. Use the <b>mark</b> alone "
                "where Oggio speaks for itself: beside the reason a pick fits, and muted on a day with nothing to suggest.</p>",
    "anatomy": {
        "figure": wordmark("xl"),
        "callouts": [(40, 25), (60, 25), (66, 70)],
        "parts": [("Letters", "<code>oggi</code> in the brand face, hidden from assistive technology."),
                  ("Ring", "<code>--color-brand-ring</code>."),
                  ("Dot", "<code>--color-brand-dot</code>, hot pink in both themes.")],
    },
    "variants": [
        {"html": f'{wordmark()}{mark()}{mark("mark--muted")}',
         "caption": "Wordmark, mark, and the muted mark for a quiet day.",
         "code": '<span class="wordmark" role="img" aria-label="Oggio"><span aria-hidden="true">oggi</span><svg aria-hidden="true">…</svg></span>\n'
                 '<svg class="mark mark--muted" aria-hidden="true">…</svg>'},
        {"title": "As a home link", "html": BRAND_LINK.format(size=" wordmark--lg"),
         "caption": "In the app chrome the wordmark links to Today and its name says so."},
    ],
    "sizes": {"note": "Wordmark: default in the phone top bar, <code>--lg</code> in the side rail, <code>--xl</code> on onboarding. Welcome, Explore, sign-up and sign-in use 28px (<code>--font-size-wordmark-md</code>) and 32px from 768px. "
                      "The mark takes <code>--mark-size</code>, defaulting to <code>--size-mark</code>.",
              "html": f'{wordmark()}{wordmark("lg")}{wordmark("xl")}{sized_mark("--icon-size-xs")}{mark()}{sized_mark("--size-mark-lg")}'},
    "states": {"na": "The mark is a picture. When the wordmark is a link it keeps its colour on hover and takes the global focus ring."},
    "responsive": ["The mark is fixed size. The wordmark size is chosen per place; only Welcome, Explore, sign-up and sign-in grow it, from 28px to 32px at 768px.",
                   "While a page opens, the wordmark stands alone at the size and place that page gives it, so it does not move when the page arrives.",
                   "The wordmark never wraps.", "The dot and ring are sized in <code>em</code>, so they follow the letters."],
    "theming": "Ring, dot and letters are semantic tokens, so dark theme needs no second asset. The ring follows the letters and the dot keeps its pink. The muted mark has a faint ring.",
    "themes": f'{wordmark("lg")}{mark()}{mark("mark--muted")}',
    "a11y": a11y("The wordmark is <code>role=\"img\"</code>, or a link. The standalone mark is decorative (<code>aria-hidden</code>).",
                 "Name it <code>Oggio</code>; as a link, <code>Oggio, Today</code>. Never let the letters be read without the final o.",
                 [("Wordmark on page", "--color-fg-default", "--color-bg-canvas", 3)],
                 keys=LINK_KEYS, focus="Only the linked wordmark is focusable; it takes the global focus ring.",
                 touch="The linked wordmark is as tall as its text, at least 24px."),
    "content": ["Write the name as \"Oggio\" in text.", "The mark is not a bullet, status dot or loading spinner."],
    "dos": [
        (wordmark("lg"), "Use the drawn wordmark, which carries the name \"Oggio\".",
         '<span class="wordmark wordmark--lg">oggio</span>', "Typing it in the brand face loses the ring and dot."),
        (block(f'<p class="why">{mark()}<span>Ada loves animals, a 6-minute drive away.</span></p>'),
         "The small mark signals Oggio's own reasoning.",
         block(f'<p class="why">{mark("mark--muted")}<span>Ada loves animals, a 6-minute drive away.</span></p>'),
         "The muted mark means nothing to suggest, not a quieter reason."),
    ],
    "code": '<a class="wordmark wordmark--lg" href="/today" aria-label="Oggio, Today">\n  <span aria-hidden="true">oggi</span><svg aria-hidden="true">…</svg>\n</a>',
    "classes": [(".mark", "Ring and dot; size from <code>--mark-size</code>."), (".mark--muted", "Faint ring, for quiet days."),
                (".wordmark", "Letters plus inline mark."), (".wordmark--lg / --xl", "Larger sizes.")],
    "sources": ["pages/welcome/default", "pages/today/default", "pages/today/empty", "pages/setup-about/default"],
}


# --------------------------------------------------------------- app shell ----
def nav_links(current="Today"):
    out = []
    for label, ic in (("Today", "home"), ("Ahead", "calendar"), ("Plans", "repeat"), ("Household", "users")):
        cur = ' aria-current="page"' if label == current else ""
        out.append(f'<a href="#"{cur}>{icon(ic)}{label}</a>')
    return out


SIDE = (f'<aside class="app__side"><div class="app__brand">{BRAND_LINK.format(size=" wordmark--lg")}</div>'
        f'<nav class="side-nav" aria-label="Primary">{"".join(nav_links())}</nav>'
        '<p class="app__household">Maya’s household · Ottawa</p></aside>')
MAIN = ('<div class="app__main"><div class="page"><p class="page-title">Two good things today, Maya.</p>'
        '<p class="page-sub">Saturday 13 June</p></div></div>')
BOTTOM = f'<nav class="bottom-nav" aria-label="Primary"><ul>{"".join(f"<li>{a}</li>" for a in nav_links())}</ul></nav>'
TOP = part("pages/today/default", "app__top", 0)
APP_WIDE = frame(f'<div class="app">{TOP}{MAIN}</div>')
APP_PHONE = frame(f'<div class="app" style="display: flex; flex-direction: column">{TOP}{MAIN}{BOTTOM}</div>')

app_shell = {
    "slug": "app-shell",
    "name": "App shell",
    "group": "Oggio",
    "lead": "The frame around Today, Ahead, Plans and Household: a top navigation from MD, bottom tabs on phones.",
    "native": "<code>&lt;header&gt;</code>, <code>&lt;main&gt;</code>, <code>&lt;nav&gt;</code>",
    "overview": "<p>Every app page sits in this shell. It holds four destinations and one content column. Onboarding and welcome do not use it. A family that has signed in also gets an <a href=\"account-entry.html\">account entry</a>: an avatar link at the end of the <a href=\"top-navigation.html\">top navigation</a>. It is a fifth destination but not a tab. A household with no account sees no avatar.</p>",
    "anatomy": {
        "figure": APP_WIDE,
        "callouts": [(28, 16), (34, 39), (42, 86), (72, 62)],
        "parts": [("Brand", "Linked wordmark."), ("Primary navigation", "The four destinations as pills; the current one has <code>aria-current</code>."),
                  ("Right slot", "The date on Today; the avatar when signed in."), ("Main", "<code>.page</code> limits the width; <code>.page--wide</code> for Today.")],
    },
    "variants": [
        {"title": "From MD: top navigation", "html": APP_WIDE, "caption": "One header over the content, with the household line and appearance switch in a footer.",
         "code": '<div class="app">\n  <header class="app__top">…</header>\n'
                 '  <main id="main" class="app__main"><div class="page">…</div></main>\n  <footer class="app__foot">…</footer>\n  <nav class="bottom-nav" aria-label="Primary">…</nav>\n</div>'},
        {"title": "Phone: header and bottom tabs", "html": APP_PHONE, "caption": "Wordmark and date on top (the tabs show only from MD), tabs fixed at the bottom."},
    ],
    "sizes": {"na": "One layout; widths come from the viewport."},
    "states": {"na": "The shell has no states. Link states belong to the side and bottom navigation."},
    "responsive": ["Below <code>--layout-breakpoint-md</code> the header shows the wordmark and right slot, and the fixed bottom tabs show.",
                   "From 768px the header also shows the four tabs, the footer shows, and the bottom tabs are hidden.",
                   "The header, content and footer share one maximum width and are centred.",
                   "The main area pads its bottom by the tab bar height on phones so nothing hides behind it."],
    "theming": "The header sits on the canvas with a hairline under it from MD.",
    "a11y": a11y("Landmarks: <code>header</code>, <code>nav aria-label=\"Primary\"</code>, one <code>main</code>. A skip link precedes the shell.",
                 "Both navigations are named Primary; only one is displayed at a time, so only one is exposed. The wordmark link is <code>Oggio, Today</code>.",
                 [TEXT, MUTED, ("Muted text on canvas", "--color-fg-muted", "--color-bg-canvas", 4.5), RING_PAGE],
                 keys=LINK_KEYS, focus="DOM order: header, main, footer, bottom tabs.",
                 touch="Header pills and tabs are at least <code>--target-comfortable</code> tall."),
    "content": ["Destinations are one word: Today, Ahead, Plans, Household.", "The footer reads \"Maya’s household · Ottawa\" beside the appearance switch, from MD."],
    "dos": [
        (frame(f'<div class="app" style="display: block">{BOTTOM}</div>', "8rem"), "Keep the same four destinations in the same order everywhere.",
         frame('<div class="app" style="display: block"><nav class="bottom-nav" aria-label="Primary"><ul>'
               + "".join(f"<li>{a}</li>" for a in nav_links()[:2]) + '<li><a href="#">' + icon("trash") + 'Delete</a></li></ul></nav></div>', "8rem"),
         "Do not put actions in the tab bar."),
        (block('<div class="page"><p class="page-title">Every week</p><p class="page-sub">Picks always leave room for these.</p></div>'),
         "Keep content inside <code>.page</code> with one title.",
         block('<div class="page"><p class="page-title">Every week</p><p class="page-title">Your household</p></div>'),
         "Two page titles mean two pages."),
    ],
    "code": '<div class="app">\n  <header class="app__top">…</header>\n  <main class="app__main">…</main>\n  <footer class="app__foot">…</footer>\n  <nav class="bottom-nav" aria-label="Primary">…</nav>\n</div>',
    "classes": [(".app", "Column."), (".app__top / __top-inner / __top-end", "Header."), (".app__foot", "Footer, from MD."), (".app__main", "Content column."),
                (".page / .page--wide", "Content width."), (".page-head / .page-title / .page-sub", "Page heading block."), (".page-title--tab", "The larger title of Ahead, Plans and Household: 52px from XL."),
                (".banner-slot", "Sticky slot above the content for banners.")],
    "sources": ["pages/today/default", "pages/today/signed-in", "pages/household/default", "pages/plans/default"],
}


# -------------------------------------------------------- onboarding shell ----
def back(attrs=""):
    return (f'<a class="onboard__back" href="#" aria-label="Back to the previous question" {attrs}>{icon("arrow-left")}'
            '<span class="onboard__word" aria-hidden="true">Back</span></a>')


def privacy(attrs=""):
    return f'<button class="onboard__privacy" type="button" aria-label="Privacy" {attrs}>{icon("shield")}<span class="onboard__word">Privacy</span></button>'


ONBOARD_COL = (
    f'<div class="onboard__col"><header class="onboard__top">{back()}'
    '<div class="onboard__progress" role="progressbar" aria-label="Question 2 of 7" aria-valuenow="25" aria-valuemin="0" aria-valuemax="100" style="--value: 25%"><span></span></div>'
    f'<span class="onboard__count" aria-hidden="true">2/7</span>{privacy()}</header>'
    '<div class="onboard__content"><p class="question">Tell us about your partner</p><p class="lead question-lead">Picks should be fun for both of you, not just the kids.</p>'
    '<div class="question-body"><div class="field field--narrow"><label class="field__label" for="pn-{n}">First name</label>'
    '<input class="input" id="pn-{n}" type="text" value="Luca"></div></div></div>'
    '<footer class="onboard__footer"><div class="onboard__bar">'
    '<p class="onboard__live" role="status" aria-live="polite" aria-atomic="true">3 interests picked for Luca</p>'
    + btn("btn--primary btn--lg", "Continue") + '</div></footer></div>')
ASIDE = (f'<aside class="onboard__aside" aria-label="Setup steps"><div class="onboard__brand">{wordmark("xl")}{appearance(compact=True)}</div><p class="onboard__aside-title">Setting up your household</p>'
         f'<ol class="onboard__steps"><li data-done><span class="onboard__num">{icon("check")}</span>About you<span class="visually-hidden"> (done)</span></li>'
         '<li aria-current="step"><span class="onboard__num">2</span>Your partner</li><li><span class="onboard__num">3</span>Children</li>'
         '<li><span class="onboard__num">4</span>Faith</li><li><span class="onboard__num">5</span>Where you live</li>'
         '<li><span class="onboard__num">6</span>Getting about</li><li><span class="onboard__num">7</span>Weekly plans</li></ol>'
         '<div class="onboard__foot"><p class="onboard__note">Your answers save as you go. Close the tab and you\'ll come back to this question.</p><p class="onboard__of">2 <span>of 7</span></p></div></aside>')
ONBOARD_PHONE = f'<div class="ds-contain" style="height: 32rem"><div class="onboard">{ONBOARD_COL}</div></div>'

onboarding_shell = {
    "slug": "onboarding-shell",
    "name": "Onboarding shell",
    "group": "Oggio",
    "lead": "Keep Back, progress and the next action in view while the answers scroll.",
    "native": "<code>&lt;main&gt;</code> with a <code>&lt;form&gt;</code>",
    "overview": "<p>Use for the household setup groups only. Each screen asks the questions that belong together (a person’s name, age and interests; the cars and the travel limit), says why, and keeps the answers if the tab closes.</p>",
    "anatomy": {
        "figure": ONBOARD_PHONE,
        "callouts": [(12, 8), (50, 5), (94, 8), (80, 34), (82, 60), (89, 88)],
        "parts": [("Back", "Link to the previous question; icon only below MD."),
                  ("Progress", "Bar and <code>2/7</code> below 992px; <code>2 of 7</code> at the foot of the rail from 992px."),
                  ("Privacy", "What Oggio keeps, and deleting it all; icon only below MD."),
                  ("Group heading and reason", "<code>.question</code> is the page heading and receives focus on arrival."),
                  ("Answers", "The form in <code>.question-body</code>, with one or more form groups."),
                  ("Action bar", "One primary action, an optional Skip and a polite live count.")],
    },
    "variants": [
        {"title": "Single column", "html": ONBOARD_PHONE, "caption": "The column used below 992px.",
         "code": '<div class="onboard">\n  <aside class="onboard__aside" aria-label="Setup steps">…</aside>\n  <div class="onboard__col">\n'
                 '    <header class="onboard__top">…</header>\n    <main id="main" class="onboard__content">\n      <h1 class="question" tabindex="-1">Tell us about your partner</h1>\n'
                 '      <form id="step" class="question-body" novalidate>…</form>\n    </main>\n    <footer class="onboard__footer"><div class="onboard__bar">…</div></footer>\n  </div>\n</div>'},
        {"title": "With the step rail", "html": frame(f'<div class="onboard">{ASIDE}{ONBOARD_COL}</div>', "36rem"),
         "caption": "From 992px the seven sections are listed beside the question."},
    ],
    "sizes": {"na": "One layout; widths come from the viewport."},
    "states": {"note": "Only the shell's own controls, Back and Privacy, have states here. The fields and Continue have their own pages.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Back and Privacy", back("{s}") + privacy("{s}"))]},
    "responsive": ["Below 768px, one row holds Back, the progress bar, the count and Privacy, with Back and Privacy as 44px icons. There is no wordmark, so the question starts at the top. Stack the count, primary action and optional skip between 20px margins.",
                   "From 768px, show the words Back and Privacy, and centre the question between the header and the actions when it is shorter than that space. Keep the count on the left and place Skip before Continue on the right.",
                   "From 992px, list the steps in the left panel, with the wordmark and the appearance switch above them. Keep reading text within 36rem and give the answers up to <code>--layout-question-max</code> (880px)."],
    "theming": "Rail on <code>--color-bg-subtle</code>, bar on the canvas, progress and current step in <code>--color-brand-accent</code>, which is a light violet in dark.",
    "themes": ONBOARD_PHONE,
    "tokens": ["--color-brand-accent", "--size-progress", "--layout-question-max"],
    "a11y": a11y("A form in <code>main</code>. Progress is <code>role=\"progressbar\"</code>; the rail is a named <code>aside</code> with an ordered list.",
                 "Name the bar Question n of m, with a percentage of n ÷ (m + 1). Give Back the name <code>Back to the previous question</code>. Mark done steps with hidden (done) text and the current one with <code>aria-current=\"step\"</code>. Keep a polite status in the footer before its first update.",
                 [TEXT, MUTED, ("Muted text in rail", "--color-fg-muted", "--color-bg-subtle", 4.5), RING_PAGE],
                 keys=LINK_KEYS + [("<kbd>Enter</kbd> in a field", "Submits the step (Continue).")],
                 focus="The heading takes focus on arrival (<code>tabindex=\"-1\"</code>) and shows no outline.",
                 motion="The progress fill animates over <code>--duration-deliberate</code>; reduced motion removes it.",
                 touch="Back and Privacy are <code>--control-height-md</code> tall and at least as wide."),
    "content": ["Head the group with a plain question: \"Tell us about your partner\".", "Follow with the reason: \"Picks should be fun for both of you, not just the kids.\"",
                "Use the names already given."],
    "dos": [
        (block('<p class="question">How do you get about?</p><p class="lead question-lead">So we never pick something you can’t reach.</p>'),
         "A question, then why it is asked.",
         block('<p class="question">Travel settings</p>'), "A form title gives no reason to answer."),
        (block('<div class="cluster">' + btn("btn--ghost", "Skip this question") + btn("btn--primary", "Continue") + '</div>'),
         "Optional groups offer a quiet skip.",
         block('<div class="cluster">' + btn("btn--primary", "Finish later") + btn("btn--primary", "Continue") + '</div>'),
         "Two primaries blur the next step."),
    ],
    "code": '<main id="main" class="onboard__content">\n  <h1 class="question" tabindex="-1">Tell us about your partner</h1>\n  <p class="lead question-lead">Picks should be fun for both of you, not just the kids.</p>\n</main>',
    "classes": [(".onboard", "Full-height flex row."), (".onboard__aside", "Step rail from 992px."), (".onboard__col", "Question column."),
                (".onboard__top / __back / __progress / __count / __privacy", "Header row."), (".onboard__word", "The word beside an icon; not shown below MD, where the button's label names it."), (".onboard__brand", "Wordmark and appearance switch at the top of the rail."), (".onboard__foot / __of", "Rail foot: the save note and “n of m”."), (".onboard__live", "Live count beside the actions."), (".question / .question-lead / .question-body", "Content."),
                (".onboard__footer / __bar", "Actions, always in view.")],
    "sources": ["pages/setup-about/default", "pages/setup-partner/default", "pages/setup-plans/default"],
}


# ---------------------------------------------------------- welcome screen ----
ICONS.setdefault("user-check", '<circle cx="9" cy="7" r="4"/><path d="M2 21v-2a4 4 0 0 1 4-4h6a4 4 0 0 1 4 4v2m0-10 2 2 4-4"/>')
REVIEWED = f'<span class="score-reviewed">{icon("user-check")}Reviewed by Oggio</span>'
LANDING_IMG = "../../mocks/assets/charlie-brown-christmas.jpg"
LANDING_ALT = "A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live"


def landing_demo(*, resuming=False, deleted=False, reviewed=False):
    head_actions = (
        btn("btn--ghost btn--lg", "Start over") + btn("btn--accent btn--lg", "Carry on")
        if resuming else btn("btn--ghost btn--lg", "Sign in") + btn("btn--accent btn--lg", "Find events")
    )
    copy = (
        '<p class="landing__title">Welcome back, Maya.</p>'
        '<p class="landing__lead">You stopped at “Does your family follow a faith?”</p>'
        if resuming else ""
    )
    primary = btn("btn--primary btn--lg", "Carry on") if resuming else btn("btn--accent btn--lg", "Find events")
    foot = primary + (btn("btn--ghost", "Start over") if resuming else btn("btn--ghost", "I have an account · Sign in"))
    toast_html = (
        '<div class="toast-region" role="status" aria-live="polite" style="position: absolute;">'
        f'<div class="toast toast--info">{icon("info")}<div class="toast__body">'
        '<p class="toast__text">Everything’s deleted. Your household is gone from Oggio.</p></div></div></div>'
        if deleted else ""
    )
    ev_cls = "landing__event landing__event--after-copy" if resuming else "landing__event"
    score = S.badge(88, "favourite", word=True) if reviewed else S.badge(0, "new", word=True)
    why = (f'<div class="landing__reviewed">{REVIEWED}<p>“The 2023 reviews were about the old venue. We visited the new one in May.”</p></div>'
           if reviewed else "")
    return (
        f'<div class="landing"><header class="landing__header">{wordmark("lg")}'
        f'<div class="landing__head-actions">{head_actions}</div></header>'
        f'<div class="landing__scroll"><div class="landing__inner">{copy}'
        f'<article class="{ev_cls}"><div class="landing__media">'
        f'<img src="{LANDING_IMG}" alt="{LANDING_ALT}">'
        '<div class="landing__pills"><span class="landing__badge">Today’s pick</span>'
        f'<button class="score-pill" type="button" aria-haspopup="dialog">{score}</button></div></div>'
        '<div class="landing__details"><div class="landing__info">'
        '<div class="landing__date" aria-hidden="true"><span class="landing__dow">SAT</span><span class="landing__day">19</span></div>'
        '<div class="landing__meta-col"><p class="landing__event-title">Charlie Brown Christmas</p>'
        f'<ul class="landing__meta"><li>{icon("clock")}2:00 PM – 3:30 PM</li>'
        f'<li>{icon("map-pin")}Hugh’s Room Live, Toronto</li>'
        f'<li>{icon("ticket")}From $16.37</li></ul>{why}</div></div>'
        f'<div class="landing__action-md">{primary}</div></div></article></div></div>'
        f'<div class="landing__foot">{foot}</div>{toast_html}</div>'
    )


W_FIRST = frame(landing_demo(), "38rem")

welcome_screen = {
    "slug": "welcome-screen",
    "name": "Welcome screen",
    "group": "Oggio",
    "lead": "The front door: today’s featured local pick directly under the top bar, or where you left off.",
    "native": "<code>&lt;main&gt;</code>",
    "overview": "<p>Shown at <code>/</code> to a new visitor, to someone with setup unfinished, and after everything has been deleted. "
                "A finished household goes straight to Today. On first visit, the featured pick photo sits directly under the top bar with a screen-reader-only <code>h1</code>.</p>",
    "anatomy": {
        "figure": W_FIRST,
        "callouts": [(12, 8), (88, 8), (15, 28), (14, 83), (88, 83)],
        "parts": [("Wordmark", "Oggio wordmark in the top bar."),
                  ("Header action", "Sign in and Find events (or Start over + Carry on) from 576px. Below that, “I have an account · Sign in” sits under the main button."),
                  ("Featured photo", "Rounded hero photo. “Today’s pick” is on a white pill at its top left, and the <a href=\"oggio-score.html\">Oggio score</a> on one at its top right."),
                  ("Event details", "Date tile, title, and time, venue and price metadata."),
                  ("Primary action", "Inline beside the event from 768px; sticky bottom bar on phones.")],
    },
    "variants": [
            {"title": "Side panel", "html": '<div class="ds-contain ds-force" style="height: 22rem">' + part("pages/unsubscribe/default", "welcome-side") + "</div>",
             "caption": "<code>.welcome-side</code>: the illustration beside the message from 768px, on Unsubscribe and Export download."},
        {"title": "First visit", "html": W_FIRST, "caption": "Featured pick directly under the top bar with Find events.",
         "code": '<main id="main" class="landing">\n  <header class="landing__header">…</header>\n'
                 '  <div class="landing__scroll"><div class="landing__inner">\n    <h1 class="visually-hidden">Oggio — today’s pick</h1>\n'
                 '    <article class="landing__event">…</article>\n  </div></div>\n  <div class="landing__foot">…</div>\n</main>'},
        {"title": "Resume", "html": frame(landing_demo(resuming=True), "42rem"),
         "caption": "Shows “Welcome back, Maya.” and the quoted question above the featured pick."},
        {"title": "Reviewed score", "html": frame(landing_demo(reviewed=True), "42rem"),
         "caption": "When an admin set the score and gave a reason, “Reviewed by Oggio” and the quoted reason follow the facts."},
        {"title": "After deleting", "html": frame(landing_demo(deleted=True), "38rem"),
         "caption": "Shows the deletion confirmation toast over the first-visit landing screen."},
    ],
    "sizes": {"na": "One layout; aspect ratios, type and button placement follow the viewport."},
    "states": {"na": "A screen without states of its own; loading, error, resume, reviewed and deleted change the content inside it."},
    "responsive": ["Below 576px: header hides its button, photo is 4:3, and a full-width action sits in a sticky footer.",
                   "From 576px: top bar shows Find events (or Start over + Carry on) and the photo widens to 16:9.",
                   "From 768px: sticky bottom bar hides; event details and the 200px primary action sit side by side, and the wordmark grows from 28px to 32px.",
                   "From 992px: hero photo widens to 21:9 inside a 1280px max-width container."],
    "theming": "Canvas background, surface pills over the photo, accent-subtle date tile and brand-accent Find events pill in both themes.",
    "themes": frame(landing_demo(), "38rem"),
    "tokens": ["--color-brand-accent", "--color-fg-on-brand-accent", "--color-accent-subtle", "--color-fg-accent", "--radius-2xl"],
    "a11y": a11y("<code>main</code> with one <code>h1</code> (visually hidden on first visit, visible on resume). The date tile is decorative or paired with clear metadata.",
                 "Buttons name the action (“Find events”, “Carry on”, “Start over”). The hero photo carries descriptive <code>alt</code> text. The deleted toast uses <code>role=\"status\"</code>.",
                 [TEXT, MUTED, ("Accent button label", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5), ("Date tile text", "--color-fg-accent", "--color-accent-subtle", 4.5)],
                 keys=BUTTON_KEYS, focus="The action buttons are the only stops."),
    "content": ["Lead with one real local pick: photo, “Today’s pick”, date, title, time, venue and price.",
                "Use “Find events” on first visit, and “Carry on” / “Start over” when resuming."],
    "dos": [
        (block('<div class="cluster">' + btn("btn--ghost btn--sm", "Start over") + btn("btn--accent btn--sm", "Carry on") + '</div>'),
         "Pair a quiet Start over with Carry on when resuming.",
         block('<div class="cluster">' + btn("btn--accent btn--sm", "Sign in") + btn("btn--accent btn--sm", "Find events") + '</div>'),
         "Two accents compete. An account is optional, so Sign in stays the quiet button."),
        (block('<p class="landing__title">Welcome back, Maya.</p><p class="landing__lead">You stopped at “Does your family follow a faith?”</p>'),
         "Show the exact question where setup stopped.",
         block('<p class="landing__title">Welcome back.</p><p class="landing__lead">Setup is 42% complete.</p>'),
         "A percentage does not remind anyone what was asked."),
    ],
    "code": '<main id="main" class="landing">\n  <header class="landing__header">…</header>\n  <div class="landing__scroll">…</div>\n  <div class="landing__foot">…</div>\n</main>',
    "classes": [(".landing", "Full-height flex column."), (".landing__header / __head-actions", "Top bar."),
                (".landing__scroll / __inner", "Centred 1280px content area."), (".landing__title / __lead", "Resume heading and stopped-at line."),
                (".landing__event / __media", "Featured pick and its photo."),
                (".landing__pills / __badge", "The photo’s upper corners: the Today’s pick pill, and a <code>.score-pill</code> opposite. They wrap when both do not fit."),
                (".landing__reviewed", "Reviewed by Oggio and the quoted reason, under the facts."),
                (".landing__details / __info / __date / __meta / __action-md", "Event details row and desktop action."),
                (".landing__foot", "Sticky mobile action bar."), (".welcome / .welcome-layout", "Layout of the pages an email opens.")],
    "sources": ["pages/welcome/default", "pages/welcome/reviewed", "pages/welcome/resume", "pages/welcome/deleted"],
    "drift": "The section also retains <code>.welcome</code> / <code>.welcome-layout</code> for the pages an email opens and <code>.auth-layout</code> / <code>.auth-card</code>.",
}


# ------------------------------------------------------------- option card ----
def option(label, attrs="", checked=""):
    return (f'<label class="option-card" {attrs}><input type="radio" name="opt" value="{label}" {checked} {attrs}>{label}'
            f'<span class="option-card__tick">{icon("check")}</span></label>')


def options(labels, picked, cols2=False):
    cards = "".join(option(l, checked="checked" if l == picked else "") for l in labels)
    return f'<div class="option-grid{" option-grid--2" if cols2 else ""}" role="radiogroup" aria-label="Who’s at home?">{cards}</div>'


HOME = ["Just me", "Me and a partner", "Me and children", "Partner and children"]

option_card = {
    "slug": "option-card",
    "name": "Option card",
    "group": "Oggio",
    "lead": "A large radio button for the few big choices in setup.",
    "native": "<code>&lt;input type=\"radio\"&gt;</code> inside a <code>&lt;label&gt;</code>",
    "overview": "<p>Use for two to four exclusive answers that shape what comes next, such as who is at home or whether to add another child. "
                "Use chips for longer lists.</p>",
    "anatomy": {
        "figure": block(option("Me and a partner", checked="checked")),
        "callouts": [(36, 50), (91, 50)],
        "parts": [("Label", "The whole card is the label; the invisible radio covers it."), ("Tick", "Empty circle, filled when selected; decorative.")],
    },
    "variants": [
        {"note": "Stacked on phones, two per row from 576px.", "html": block(options(HOME, "Me and a partner")),
         "caption": "Who’s at home.",
         "code": '<div class="option-grid" role="radiogroup" aria-labelledby="q">\n  <label class="option-card"><input type="radio" name="home" value="Just me">Just me'
                 '<span class="option-card__tick"><svg class="icon" aria-hidden="true">…</svg></span></label>\n</div>'},
        {"title": "Yes or no", "html": block(options(["Yes", "No"], "Yes", cols2=True)), "caption": "<code>.option-grid--2</code> keeps two columns on phones."},
    ],
    "sizes": {"na": "One size, <code>--control-height-xl</code> tall."},
    "states": {"note": "Hover, focus and selected are forced with <code>data-state</code>; real pages use <code>:hover</code>, <code>:focus-visible</code> and <code>:checked</code>.",
               "columns": [DEF, HOVER, FOCUS, SELECTED, DISABLED], "rows": [("Option", block(option("Just me", "{s}")))],
               "extra": "<ul><li><b>Disabled</b> blocks input while the step saves, and dims the card to 45%.</li></ul>"},
    "responsive": ["One column below 576px, two from 576px.", "<code>.option-grid--2</code> is always two columns.", "Long labels wrap; the tick stays on the right."],
    "theming": "Surface background; selection is a doubled <code>--color-accent</code> border and a filled tick.",
    "themes": block(options(["Yes", "No"], "Yes", cols2=True)),
    "a11y": a11y("Native radios in a <code>role=\"radiogroup\"</code> labelled by the question.",
                 "The card text is the radio's name. The tick is <code>aria-hidden</code>.",
                 [ON_SURFACE, ("Selected border on page", "--color-accent", "--color-bg-canvas", 3), RING_PAGE],
                 keys=[("<kbd>Tab</kbd>", "Enters the group at the checked option."), ("Arrow keys", "Move and select."), ("<kbd>Space</kbd>", "Selects.")],
                 focus="The card is outlined when its radio has <code>:focus-visible</code>.",
                 motion="Border and shadow transition over <code>--duration-fast</code>; reduced motion removes it.",
                 touch="The whole card is the target, at least <code>--control-height-xl</code> tall."),
    "content": ["Short, parallel answers: \"Just me\", \"Me and a partner\".", "No full stops."],
    "dos": [
        (block(options(["Yes", "No"], "Yes", cols2=True)), "A few exclusive answers, each a big target.",
         block(options(["Animals", "Swimming", "Lego", "Books"], "Lego", cols2=True)), "Interests are multi-select; use chips."),
        (block(options(["Just me", "Me and a partner"], "Just me")), "Name each household plainly.",
         block(options(["Option A: I live on my own without anyone else", "Option B: two adults"], "Option B: two adults")),
         "Long, coded labels are slow to compare."),
    ],
    "code": '<div class="option-grid option-grid--2" role="radiogroup" aria-labelledby="q">\n  <label class="option-card"><input type="radio" name="more" value="Yes" checked>Yes<span class="option-card__tick">…</span></label>\n</div>',
    "classes": [(".option-grid / --2", "Layout."), (".option-card", "Label and card."), (".option-card__tick", "Selection indicator.")],
    "sources": ["pages/setup-about/default", "pages/setup-children/default", "pages/setup-children/limit"],
}


# -------------------------------------------------------------- chip group ----
def toggle(label, pressed=False, attrs=""):
    return (f'<button class="chip" type="button" aria-pressed="{"true" if pressed else "false"}" {attrs}>'
            f'{icon("check", "icon chip__check")}{label}</button>')


def chip_radio(label, checked="", attrs="", cls="", name="chip"):
    return (f'<label class="chip{cls}" {attrs}><input type="radio" name="{name}" value="{label}" {checked} {attrs}>'
            f'{icon("check", "icon chip__check")}{label}</label>')


def group(chips, label="What Luca enjoys"):
    return block(f'<div class="chip-group" role="group" aria-label="{label}">{chips}</div>')


INTERESTS = toggle("Animals") + toggle("Nature walks") + toggle("Live music", True) + toggle("Cooking", True)
MORE = '<button class="chip chip--more" type="button" aria-expanded="false">More…</button>'
FAITH = block('<fieldset role="radiogroup"><legend class="visually-hidden">Faith</legend><div class="chip-tiles">'
              + "".join(chip_radio(l, "checked" if l == "Catholic" else "", cls=" chip--tile", name="faith") for l in ("Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh")) + '</div></fieldset>')

chip_group = {
    "slug": "chip-group",
    "name": "Chip group",
    "group": "Oggio",
    "lead": "Chips that wrap, for interests, and tiles of one size, for faith.",
    "native": "Toggle <code>&lt;button aria-pressed&gt;</code> or radios in <code>&lt;label&gt;</code>",
    "overview": "<p>Use a flowing group of toggle chips when several answers apply, and radio chips when one does. "
                "Tiles suit a longer set of single answers, such as faith: each has the same size, so none stands out. "
                "For a few answers that need an icon or a description, use <a href=\"choice-card.html\">choice cards</a>.</p>",
    "anatomy": {
        "figure": group(INTERESTS + MORE),
        "callouts": [(12, 18), (52, 18), (87, 18)],
        "parts": [("Chip", "A pill, <code>--control-height-md</code> tall."), ("Check", "Appears before the label when chosen, so selection is not colour alone."),
                  ("More…", "<code>.chip--more</code> reveals the rest of the catalogue.")],
    },
    "variants": [
        {"title": "Pick any", "html": group(INTERESTS + MORE), "caption": "Interests, with More….",
         "code": '<div class="chip-group">\n  <button class="chip" type="button" aria-pressed="true"><svg class="icon chip__check" aria-hidden="true">…</svg>Live music</button>\n'
                 '  <button class="chip chip--more" type="button" aria-expanded="false">More…</button>\n</div>'},
        {"title": "Pick one, tiles", "html": FAITH, "caption": "Two columns, then three from SM. The check is at the right."},
    ],
    "sizes": {"note": "Default chips are <code>--control-height-md</code>. Tiles are <code>--control-height-lg</code>, then <code>--control-height-xl</code> from SM, with a squarer corner.",
              "html": toggle("Lego") + block('<div class="chip-tiles">' + chip_radio("Buddhist", "checked", cls=" chip--tile") + '</div>')},
    "states": {"note": "Forced with <code>data-state</code>; real chips use <code>aria-pressed</code> or <code>:checked</code>.",
               "columns": [DEF, HOVER, FOCUS, SELECTED, DISABLED],
               "rows": [("Toggle", toggle("Lego", attrs="{s}")), ("Tile", chip_radio("Catholic", attrs="{s}", cls=" chip--tile"))],
               "extra": "<ul><li><b>Disabled</b> dims radio chips to 45%. Disabled toggle buttons dim the same way.</li>"
                        "<li><b>More…</b> has its own subtle hover fill and is never selected.</li></ul>"},
    "responsive": ["Flowing chips wrap; a chip's label never does.", "Tiles are two equal columns, then three from SM. A long label wraps."],
    "theming": "Chosen chips take <code>--color-accent</code> fill with <code>--color-fg-on-accent</code> text, which flips in dark theme.",
    "themes": group(INTERESTS + MORE),
    "tokens": ["--color-accent", "--color-fg-on-accent", "--color-bg-surface", "--color-border-default", "--control-height-md"],
    "a11y": a11y("A labelled <code>role=\"group\"</code> of toggle buttons, or a <code>fieldset role=\"radiogroup\"</code> of radios. More… moves focus to the first chip it adds.",
                 "Each chip's text is its name; the check is <code>aria-hidden</code>. More… sets <code>aria-expanded</code>.",
                 [ON_SURFACE, ("Chosen label", "--color-fg-on-accent", "--color-accent", 4.5), ("More… on page", "--color-fg-accent", "--color-bg-canvas", 4.5), RING_PAGE],
                 keys=[("<kbd>Tab</kbd>", "Moves between toggle chips; enters a radio group once."), ("<kbd>Space</kbd>, <kbd>Enter</kbd>", "Toggles a chip button."),
                       ("Arrow keys", "Move and select in a radio group.")],
                 focus=RING, motion="Colour transitions over <code>--duration-fast</code>; reduced motion removes it.",
                 touch="At least <code>--control-height-md</code>, above the 24px minimum."),
    "content": ["One or two words from the catalogue: \"Live music\", \"Dinosaurs\".", "Say how many may be chosen: \"Pick any\"."],
    "dos": [
        (group(toggle("Swimming", True) + toggle("Dinosaurs") + toggle("Lego"), "What Leo enjoys"), "Short, parallel nouns.",
         group(toggle("Leo really likes going swimming", True), "What Leo enjoys"), "A sentence does not scan as a choice."),
        (group(INTERESTS + MORE), "Show a starter set and offer More….",
         group(MORE + toggle("Animals"), "What Luca enjoys"), "More… belongs after the chips it extends."),
    ],
    "code": '<fieldset role="radiogroup"><legend class="visually-hidden">Faith</legend>\n  <div class="chip-tiles">\n    <label class="chip chip--tile"><input type="radio" name="faith" value="Catholic" checked>…Catholic</label>\n  </div>\n</fieldset>',
    "classes": [(".chip-group", "Wrapping row."), (".chip-tiles", "Two, then three equal columns."), (".chip--tile", "One tile."), (".chip--more", "Reveal control.")],
    "sources": ["pages/setup-partner/default", "pages/setup-children/default", "pages/setup-faith/default"],
}


# ------------------------------------------------------ add button, danger ----
def add(label, attrs=""):
    return f'<button class="add-dashed" type="button" {attrs}>{icon("plus")}{label}</button>'


add_button = {
    "slug": "add-button",
    "name": "Add button",
    "group": "Oggio",
    "lead": "A dashed button that adds one more item under a list.",
    "native": "Native <code>&lt;button&gt;</code>",
    "overview": "<p>Use under a short list to add another of the same thing. It looks like an empty slot. For a page's main add action use a primary button.</p>",
    "anatomy": {
        "figure": block(add("Add a child")),
        "callouts": [(34, 40), (60, 40), (6, 40)],
        "parts": [("Plus icon", "Decorative."), ("Label", "\"Add\" and the thing."), ("Dashed container", "<code>--control-height-lg</code> tall.")],
    },
    "variants": [{"html": block(add("Add a plan")), "caption": "One variant.",
                  "code": '<button class="add-dashed" type="button"><svg class="icon" aria-hidden="true">…</svg>Add a plan</button>'}],
    "sizes": {"na": "48px tall and as wide as its container. Under the child cards it is 56px with their corners, until XL."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS, DISABLED],
               "rows": [("Add", block(add("Add a plan", "{s}")))],
               "extra": "<ul><li><b>Disabled</b> is 45% opaque; say why nearby, for example at a limit.</li></ul>"},
    "responsive": ["Full width on phones. “Add a plan” is as wide as its words from SM, and gives way to the form beside the list from XL."],
    "theming": "Transparent with a <code>--color-border-control</code> dashed border; hover fills with <code>--color-bg-subtle</code>. The words say it is a button, so the border may be pale.",
    "a11y": a11y("Native <code>button type=\"button\"</code>.", "The visible label is the name.",
                 [TEXT, RING_PAGE], keys=BUTTON_KEYS, focus=RING,
                 motion="Background transition over <code>--duration-fast</code>; reduced motion removes it.",
                 touch="<code>--control-height-lg</code> tall."),
    "content": ["\"Add a plan\", \"Add a child\": name what is added.", "Not \"New\" or \"+\" alone."],
    "dos": [
        (block(add("Add a child")), "Say what will be added.", block(add("Add")), "\"Add\" alone is ambiguous under a list."),
        (block(add("Add a plan")), "One add slot at the end of the list.",
         block(add("Add a plan") + add("Add a child")), "Stacked dashed slots compete and read as empty content."),
    ],
    "code": '<button class="add-dashed" type="button">…Add a plan</button>',
    "classes": [(".add-dashed", "The button."), (".child-add / .plan-add", "Its place under the child cards and the weekly plans.")],
    "sources": ["pages/setup-children/default", "pages/setup-children/limit", "pages/setup-plans/default"],
}


def danger(label, attrs=""):
    return f'<button class="link-danger" type="button" {attrs}>{icon("trash")}{label}</button>'


danger_link = {
    "slug": "danger-link",
    "name": "Danger link",
    "group": "Oggio",
    "lead": "A small red text button for removing one item from inside a form or dialog.",
    "native": "Native <code>&lt;button&gt;</code>",
    "overview": "<p>Use for a secondary destructive action beside the item it affects. It acts, so it is a button, not a link. "
                "Confirm before anything is lost.</p>",
    "anatomy": {
        "figure": danger("Remove plan"),
        "callouts": [(36, 30), (64, 30)],
        "parts": [("Trash icon", "Decorative, <code>--icon-size-sm</code>."), ("Label", "<code>--color-danger-fg</code>; underlines on hover.")],
    },
    "variants": [{"html": danger("Remove plan"), "caption": "One variant.",
                  "code": '<button class="link-danger" type="button"><svg class="icon" aria-hidden="true">…</svg>Remove plan</button>'}],
    "sizes": {"na": "One size."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS, DISABLED],
               "rows": [("Remove", danger("Remove plan", "{s}"))]},
    "responsive": ["Sizes to its label and aligns to the start of a flex column."],
    "theming": "Only the text colour, <code>--color-danger-fg</code>, which lightens in dark theme.",
    "a11y": a11y("Native <code>button type=\"button\"</code>.", "The label names what is removed; the icon is <code>aria-hidden</code>.",
                 [("Label on page", "--color-danger-fg", "--color-bg-canvas", 4.5), ("Label on surface", "--color-danger-fg", "--color-bg-surface", 4.5), RING_PAGE],
                 keys=BUTTON_KEYS, focus=RING, touch="At least <code>--target-comfortable</code> (44px) tall."),
    "content": ["\"Remove plan\": verb and object.", "Keep \"Delete everything\" for the household, on a quiet danger button."],
    "dos": [
        (danger("Remove plan"), "Name what goes.", danger("Remove"), "Remove what?"),
        (block('<div class="cluster cluster--between">' + danger("Remove plan") + btn("btn--primary", "Save") + '</div>'),
         "Keep it quiet and apart from Save.",
         block('<div class="cluster">' + danger("Save changes") + '</div>'), "Red and a trash icon are only for destructive actions."),
    ],
    "code": '<button class="link-danger" type="button">…Remove plan</button>',
    "classes": [(".link-danger", "Red text button with icon.")],
    "sources": [],
    "drift": "Comes from the mocks' starter CSS; no mock uses it. Forced-hover and disabled rules were added.",
}


# ------------------------------------------------------------- status pill ----
def pill(text, ic="check-circle"):
    return f'<p class="status-pill" role="status">{icon(ic)}{text}</p>'


status_pill = {
    "slug": "status-pill",
    "name": "Status pill",
    "group": "Oggio",
    "lead": "A green inline confirmation that something worked, placed where it happened.",
    "native": "<code>&lt;p role=\"status\"&gt;</code>",
    "overview": "<p>Use for a short success that stays on the page, such as a found location. "
                "Use an alert for problems and a toast for passing news.</p>",
    "anatomy": {
        "figure": block(pill("Found you near Ottawa")),
        "callouts": [(5, 30), (40, 30)],
        "parts": [("Icon", "A check circle, decorative."), ("Message", "One sentence on <code>--color-success-bg</code>, with the corners of a field.")],
    },
    "variants": [{"html": block(pill("Found you near Ottawa")),
                  "caption": "Success only.", "code": '<p class="status-pill" role="status"><svg class="icon" aria-hidden="true">…</svg>Found you near Ottawa</p>'}],
    "sizes": {"na": "48px tall, like a field or a button, and as wide as its container."},
    "states": {"na": "Not interactive; it is present or absent."},
    "responsive": ["Fills its container and wraps long messages."],
    "theming": "<code>--color-success-bg</code> and <code>--color-success-fg</code> in both themes.",
    "a11y": a11y("<code>role=\"status\"</code> announces politely when the region updates. Where it replaces the button that was pressed, as on Where you live, it takes focus instead (<code>tabindex=\"-1\"</code>).", "The text carries the meaning; icon and colour only repeat it.",
                 [("Message on pill", "--color-success-fg", "--color-success-bg", 4.5)]),
    "content": ["Say what happened: \"Found you near Ottawa\".", "No \"Success!\" prefix."],
    "dos": [
        (block(pill("Found you near Ottawa")), "A specific result.", block(pill("Success!")), "Says nothing about what worked."),
        (block(pill("Found you near Ottawa")), "Name the place, so a wrong guess is easy to see.",
         block(pill("Couldn’t save. Please try again.", "alert-circle")), "A failure in success green misleads; use a danger alert."),
    ],
    "code": '<p class="status-pill" role="status">…Found you near Ottawa</p>',
    "classes": [(".status-pill", "The box.")],
    "sources": ["pages/setup-location/located"],
}


# --------------------------------------------------------------- pick card ----
LICENCE = ('<small class="attribution">Contains information licensed under the <a href="#">Open Government Licence – City of Ottawa</a>. '
           'Branch locations © <a href="#">OpenStreetMap contributors</a>.</small>')


def listing(title, cls="btn--primary btn--lg"):
    return f'<a class="btn {cls}" href="#">See the listing{icon("arrow-up-right")}<span class="visually-hidden"> for {title} (opens in a new tab)</span></a>'


def pick(title, where, why, price="Free", sample=False, extra=""):
    check = (f'<p class="verified verified--sample">{icon("info")}Sample only</p><p class="text-caption">Samples have no listing page.</p>'
             if sample else f'<p class="verified">{icon("badge-check")}Verified today</p>{listing(title)}')
    return (f'<article class="pick" aria-labelledby="pick-{{n}}">{art("art--pick")}'
            f'<p class="meta"><span>{icon("ticket")}<span class="visually-hidden">Price: </span>{price}</span></p>'
            f'<p class="pick__title" id="pick-{{n}}">{title}</p><p class="pick__where">{where}</p>'
            f'<p class="why">{mark()}<span><span class="visually-hidden">Why it fits: </span>{why}</span></p>{check}{extra}</article>')


STORY = ("Animal tales storytime", "Rockcliffe Park branch, Ottawa Public Library",
         "Ada loves animals, a 6-minute drive away. It starts after Ada’s Ballet.")
PICK = block(pick(*STORY, extra=LICENCE))

pick_card = {
    "slug": "pick-card",
    "name": "Pick card",
    "group": "Oggio",
    "lead": "One of today's picks: picture, facts, why it fits, an add button and the listing.",
    "native": "<code>&lt;article&gt;</code>",
    "overview": "<p>Use it for each of today\'s picks, in the Today design before the <a href=\"pick-strip.html\">pick strip</a>. It answers what, where, what it costs, why this family and how sure, and ends with the <a href=\"add-to-plans-button.html\">add button</a>, a listing link and the separate Save event button. Saving for suggestions never reserves time. "
                "<b>Today design adopted:</b> the 4:3 rounded picture, the ages line and the add button are new; the card is the same for both picks, and the compact <a href=\"pick-summary.html\">pick summary</a> is no longer used on Today. The markup below is the earlier lead pick; the strip above is current (<code>.pick-card</code>).</p>",
    "anatomy": {
        "figure": PICK,
        "callouts": [(50, 18), (20, 54), (58, 60), (93, 70), (26, 74), (76, 82), (50, 97)],
        "parts": [("Illustration", "Decorative landscape; listings have no photo."), ("Meta", "Price and other short facts."),
                  ("Title and place", "The heading names the article."), ("Why it fits", "The mark, then one reason."),
                  ("Check", "<code>.verified</code>: when the listing was checked."), ("Listing", "Primary link, opens in a new tab."),
                  ("Attribution", "Licence text for the data.")],
    },
    "variants": [
        {"title": "Verified", "html": PICK, "caption": "The everyday pick.",
         "code": '<article class="pick" aria-labelledby="pick-1">\n  <div class="art art--pick" aria-hidden="true">…</div>\n  <p class="meta">…</p>\n'
                 '  <h2 class="pick__title" id="pick-1">Animal tales storytime</h2>\n  <p class="pick__where">…</p>\n  <p class="why">…</p>\n'
                 '  <p class="verified">…Verified today</p>\n  <a class="btn btn--primary btn--lg" href="…">See the listing…</a>\n</article>'},
        {"title": "Sample and unknown price",
         "html": block(pick("Family splash", "Community pool", "Leo loves swimming, a 4-minute drive away.", sample=True))
                 + block(f'<p class="meta"><span>{icon("ticket")}<span class="visually-hidden">Price: </span>Check price</span></p>'),
         "caption": "Sample picks are marked and have no listing link."},
    ],
    "sizes": {"na": "One size; it fills its column."},
    "states": {"na": "The card is not interactive. Its link and buttons take the button states."},
    "responsive": ["The illustration is wider and shallower (16:8) from 768px.",
                   "In <code>.today-grid</code> from 992px the pick takes two thirds and the side column one third.",
                   "Long titles and places wrap."],
    "theming": "No card surface: text sits on the canvas, and the illustration and tags follow their tokens.",
    "tokens": ["--color-fg-default", "--color-bg-canvas", "--color-accent", "--color-fg-on-accent"],
    "a11y": a11y("An <code>article</code> labelled by its title.",
                 "Hidden prefixes \"Price:\" and \"Why it fits:\" give the icons' meaning; the link names its event and says it opens a new tab.",
                 [TEXT, MUTED, ("Check line on page", "--color-success-fg", "--color-bg-canvas", 4.5), ("Sample line on page", "--color-warning-fg", "--color-bg-canvas", 4.5)],
                 keys=LINK_KEYS, focus="The listing link, any button and the licence links, in that order.",
                 touch="The listing link is a full button."),
    "content": ["Reason: \"{Name} loves {interest}, a {n}-minute {drive|walk} away.\"", "Prices read <code>Free</code>, <code>$4</code> or <code>Check price</code>.",
                "Times read <code>11:00 AM – 11:45 AM</code>."],
    "dos": [
        (block(f'<p class="why">{mark()}<span>Ada loves animals, a 6-minute drive away.</span></p>'), "A reason about this family.",
         block(f'<p class="why">{mark()}<span>Don’t miss this amazing event!</span></p>'), "Promotion is not a reason."),
        (block(f'<p class="verified verified--sample">{icon("info")}Sample only</p>'), "Mark samples as samples.",
         block(f'<p class="verified">{icon("badge-check")}Verified today</p><p class="text-caption">Samples have no listing page.</p>'),
         "Never claim a check that did not happen."),
    ],
    "code": '<article class="pick" aria-labelledby="pick-1">…</article>',
    "classes": [(".pick / __title / __where", "Card."), (".art / --pick", "Illustration."), (".meta", "Fact line."), (".why", "Reason."),
                (".verified / --sample", "Check line."), (".attribution", "Licence text."), (".tag / --warning", "Small labels."),
                (".today-grid / .side-col", "Today layout.")],
    "sources": ["pages/today/default", "pages/today/sample", "pages/today/edge"],
}
pick_card["variants"].insert(0, {"title": "In the strip (current)", "html": f'<div class="ds-block ds-force" style="max-width: 26rem">{part("pages/today/default", "pick-strip", 0)}</div>', "caption": "The 4:3 picture, details, reason, ages, add button, listing link and Save event. The quiet save button keeps focus through Saving…, Event saved and Retry save. Include the event title in its accessible name."})


# ------------------------------------------------------------ pick summary ----
def mini(title, when, where, why):
    return (f'<article class="pick-mini" aria-labelledby="mini-{{n}}"><div class="pick-mini__head">{art("art--thumb", "leaf")}<div>'
            f'<p class="pick-mini__title" id="mini-{{n}}">{title}</p><p class="pick-mini__meta">{when}</p><p class="pick-mini__meta">{where}</p></div></div>'
            f'<p class="why">{mark()}<span><span class="visually-hidden">Why it fits: </span>{why}</span></p>'
            f'<div class="cluster cluster--between"><p class="verified">{icon("badge-check")}Verified today</p>{listing(title, "btn--sm")}</div></article>')


DINO = ("Dinosaur dig and Lego build", "2:00 PM – 3:30 PM · 14 min drive · Free", "Main branch, Ottawa Public Library",
        "Leo loves dinosaurs, a 14-minute drive away.")
MINI = block(mini(*DINO))
SAMPLE = (f'<div class="sample-card"><span class="verified">{icon("badge-check")}Verified today</span><span class="sample-card__title">Animal tales storytime</span>'
          f'<span class="pick-mini__meta">11:00 AM · 6 min drive · Free</span><span class="why">{mark()}<span>Ada loves animals, a 6-minute drive away.</span></span></div>')

pick_summary = {
    "slug": "pick-summary",
    "name": "Pick summary",
    "group": "Oggio",
    "lead": "A compact second pick, and the sample card on welcome.",
    "native": "<code>&lt;article&gt;</code>",
    "overview": "<p><b>No longer used on Today</b> (the second pick is now a full <a href=\"pick-card.html\">pick card</a> in the swiper). Kept for reference. <code>.pick-mini</code> sat under \"Also good today\". "
                "<code>.sample-card</code> previews a pick on the welcome side panel.</p>",
    "anatomy": {
        "figure": MINI,
        "callouts": [(8, 29), (63, 29), (61, 63), (84, 87)],
        "parts": [("Thumbnail", "Decorative art."), ("Title and facts", "Time, travel, price and place."),
                  ("Why it fits", "Same formula as the pick card."), ("Check and link", "Verified line and a small secondary button.")],
    },
    "variants": [
        {"title": "Second pick", "html": MINI, "caption": "Separated from what is above by a hairline.",
         "code": '<article class="pick-mini" aria-labelledby="pick-2">\n  <div class="pick-mini__head">…<h3 class="pick-mini__title" id="pick-2">…</h3></div>\n  <p class="why">…</p>\n</article>'},
        {"title": "Sample card", "html": block(SAMPLE), "caption": "A still preview; nothing in it can be pressed."},
    ],
    "sizes": {"na": "One size; it fills its column."},
    "states": {"na": "Not interactive itself; the link inside takes the button states."},
    "responsive": ["Sits below the main pick on phones and in the side column from 992px.", "The check line and button wrap onto two rows when narrow."],
    "theming": "The summary sits on the canvas; the sample card is a raised surface with <code>--shadow-3</code>.",
    "tokens": ["--color-success-fg"],
    "a11y": a11y("An <code>article</code> labelled by its title. The sample card is inside an <code>aria-hidden</code> panel.",
                 "The link names its event.", [TEXT, MUTED, ON_SURFACE, MUTED_SURFACE],
                 keys=LINK_KEYS, focus="Only the listing link.", touch="The small button is 44px tall."),
    "content": ["Facts on one line, joined by \" · \".", "Keep the reason to one sentence."],
    "dos": [
        (MINI, "A quieter, secondary link: the main pick keeps the primary.",
         block(f'<article class="pick-mini" aria-label="Dinosaur dig and Lego build"><p class="pick-mini__title">Dinosaur dig and Lego build</p>{listing("Dinosaur dig", "btn--primary btn--lg")}</article>'),
         "A large primary here competes with today's pick."),
        (block('<p class="pick-mini__meta">2:00 PM – 3:30 PM · 14 min drive · Free</p>'), "Time, travel and price, scannable.",
         block('<p class="pick-mini__meta">This runs in the afternoon and it does not cost anything to attend.</p>'), "Prose hides the facts."),
    ],
    "code": '<div class="sample-card">\n  <span class="verified">…</span>\n  <span class="sample-card__title">Animal tales storytime</span>\n</div>',
    "classes": [(".pick-mini / __head / __title / __meta", "Second pick."), (".sample-card / __title", "Welcome preview."),
                (".event / __title", "Event card; no mock uses it.")],
    "sources": ["pages/today/default", "pages/welcome/default"],
}


# --------------------------------------------------------------- next card ----
def next_card(title="Sunday songs and stories", why="Luca loves live music, a 9-minute drive away. It starts after Mass.",
              kicker="Tomorrow looks good", attrs=""):
    return (f'<a class="next-card" href="#" {attrs}>{art("art--thumb art--sm", "leaf")}<span class="next-card__text">'
            f'<span class="next-card__kicker">{kicker}</span><span class="next-card__title truncate">{title}</span>'
            f'<span class="next-card__why truncate" title="{why}">{why}</span></span>{icon("chevron-right")}</a>')


next_card_spec = {
    "slug": "next-card",
    "name": "Next card",
    "group": "Oggio",
    "lead": "On a quiet day, one link to the next good thing.",
    "native": "<code>&lt;a&gt;</code>",
    "overview": "<p>Use when today has nothing worth going out for, to point forward to tomorrow. The whole card is one link to Ahead.</p>",
    "anatomy": {
        "figure": block(next_card()),
        "callouts": [(8, 46), (44, 47), (56, 60), (94, 46)],
        "parts": [("Thumbnail", "Small decorative art."), ("Kicker", "Green line saying when."),
                  ("Title and reason", "Each truncated to one line."), ("Chevron", "Shows it goes somewhere.")],
    },
    "variants": [{"html": block(next_card()), "caption": "One variant.",
                  "code": '<a class="next-card" href="/forecast">\n  <div class="art art--thumb art--sm art--leaf" aria-hidden="true">…</div>\n'
                          '  <span class="next-card__text"><span class="next-card__kicker">Tomorrow looks good</span>…</span>\n</a>'}],
    "sizes": {"na": "One size; it fills its column."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS], "rows": [("Link", '<div class="ds-block" style="width: 16rem">' + next_card(attrs="{s}") + "</div>")]},
    "responsive": ["The text column shrinks and truncates; thumbnail and chevron keep their size."],
    "theming": "Surface with a hairline that strengthens on hover.",
    "a11y": a11y("A single native link.", "The name is the kicker, title and reason together; art and chevron are hidden. Truncated text is still read in full.",
                 [ON_SURFACE, MUTED_SURFACE, ("Kicker on surface", "--color-success-fg", "--color-bg-surface", 4.5), RING_PAGE],
                 keys=LINK_KEYS, focus=RING, motion="Border transition over <code>--duration-fast</code>; reduced motion removes it.",
                 touch="The whole card is the target."),
    "content": ["Kicker says when: \"Tomorrow looks good\".", "Title first in importance; it may be cut off, so lead with the distinctive words."],
    "dos": [
        (block(next_card()), "Offer one next good thing.",
         block(next_card() + next_card("Lego builders", "Leo loves Lego, a 14-minute drive away.", "Tuesday")), "A list belongs on Ahead."),
        (block(next_card()), "Say when and why.",
         block(next_card("See more", "Tap here", "Link")), "Generic text gives no reason to open it."),
    ],
    "code": '<a class="next-card" href="/forecast">…</a>',
    "classes": [(".next-card", "The link."), (".next-card__text / __kicker / __title / __why", "Text column."), (".truncate", "One-line ellipsis.")],
    "sources": ["pages/today/empty"],
}


# -------------------------------------------------------- confidence meter ----
LEVELS = [("verified", "The organiser’s listing was checked again today and it fits everyone’s plans."),
          ("likely", "Listed recently and a good fit, but not yet checked again for that day."),
          ("early", "An early look from listings further out. Expect it to change.")]
ALL = "".join(confidence(level) for level, _ in LEVELS)
EXPLAIN = block('<ul class="explain">' + "".join(f"<li>{confidence(c)}<span>{t}</span></li>" for c, t in LEVELS) + "</ul>")

confidence_meter = {
    "slug": "confidence-meter",
    "name": "Confidence meter",
    "group": "Oggio",
    "lead": "Three bars and a word: Verified, Likely or Early look.",
    "native": "<code>&lt;span&gt;</code> with a text label",
    "overview": "<p>Use beside any future pick to say how firm it is. It is not a rating of quality.</p>",
    "anatomy": {
        "figure": confidence("likely"),
        "callouts": [(36, 30), (62, 30)],
        "parts": [("Bars", "Three of rising height; filled ones show the level. Decorative."), ("Label", "The level in words.")],
    },
    "variants": [
        {"html": ALL, "caption": "Three bars green, two ink, one faint.",
         "code": '<span class="confidence confidence--likely"><span class="confidence__bars" aria-hidden="true"><i></i><i></i><i></i></span>Likely</span>'},
        {"title": "Explained", "html": EXPLAIN, "caption": "The \"How sure are we?\" dialog, and the \"How sure?\" panel beside the days on Ahead."},
    ],
    "sizes": {"na": "One size."},
    "states": {"na": "Not interactive; the level is a variant, not a state."},
    "responsive": ["Never wraps.", "In <code>.explain</code> the meters take a fixed column so the sentences align. In a panel narrower than 19rem each sentence goes under its meter."],
    "theming": "Verified uses success colours; Likely and Early use foreground greys, so both themes keep the order.",
    "a11y": a11y("Text with decorative bars; no <code>meter</code> role.", "The word carries the level; the bars are <code>aria-hidden</code>, so colour is never the only cue.",
                 [MUTED, ("Verified label", "--color-success-fg", "--color-bg-canvas", 4.5), ("Likely bars", "--color-fg-default", "--color-bg-canvas", 3),
                  ("Early bar", "--color-fg-subtle", "--color-bg-canvas", 3)]),
    "content": ["Only these labels: Verified, Likely, Early look.", "No percentages or scores."],
    "dos": [
        (ALL, "Always pair the bars with the word.",
         '<span class="confidence confidence--likely" role="img" aria-label="Likely"><span class="confidence__bars" aria-hidden="true"><i></i><i></i><i></i></span></span>',
         "Bars alone are a puzzle."),
        (confidence("early"), "Use the agreed wording.",
         '<span class="confidence confidence--early"><span class="confidence__bars" aria-hidden="true"><i></i><i></i><i></i></span>20% match</span>',
         "A score implies precision Oggio does not have."),
    ],
    "code": '<span class="confidence confidence--verified">…Verified</span>',
    "classes": [(".confidence", "Base."), (".confidence--verified / --likely / --early", "Level."), (".confidence__bars", "The three bars."),
                (".legend", "Row of keys."), (".explain", "List explaining the levels."), (".sure / __title / __lead", "Panel around the list, from 768px.")],
    "sources": ["pages/ahead/default", "pages/today/default", "dialogs/how-sure/default"],
}


# ---------------------------------------------------------------- day list ----
def day_score(value):
    mark_, word = ("favourite", "Family favourite") if value > 88 else ("worth", "Worth the trip")
    return (f'<span class="score-badge">{S.mark(mark_)}<b><span class="sr-only">Oggio score </span>{value}'
            f'<span class="sr-only">, {word}</span></b></span>')


def day(name, date, title, tags="", note="", score=None, outings=0):
    """One day's card: a title on its own means a day with nothing on."""
    cls = "day day--today" if name == "Today" else "day" if tags else "day day--none"
    hide = (f'<button class="ni-button day__hide" type="button" aria-label="Not interested: {title}" title="Not interested">{icon("more")}</button>'
            if tags else "")
    more = (f'<span class="day__more">{day_score(score) if score else ""}<a href="#">View {outings} outings'
            f'<span class="sr-only"> for {name}, {date}</span>{icon("chevron-right")}</a></span>') if outings else ""
    foot = f'<div class="day__foot"><span class="day__tags">{tags}</span>{more}</div>' if tags else ""
    return (f'<li class="{cls}"><div><span class="day__name">{name}</span><span class="day__date">{date}</span></div>'
            f'<div class="day__body"><span class="day__pick{"" if tags else " day__pick--none"}">{title}</span>{hide}'
            f'<span class="day__note">{note}</span>{foot}</div></li>')


def after(what):
    return f'<span class="tag">{icon("repeat")}{what}</span>'


DAYS = [day("Today", "Sat 13", "Animal tales storytime, Rockcliffe Park branch", confidence("verified") + after("After Ballet"),
            "Plus Dinosaur dig and Lego build at 2:00 PM", 91, 42),
        day("Tomorrow", "Sun 14", "Sunday songs and stories, Vanier branch", confidence("likely") + after("After Mass"),
            "Ada loves music, a 9-minute drive away.", 84, 41),
        day("Monday", "Mon 15", "A day at home", note="Nothing fits yet")]
DAY_LIST = block(f'<ol class="days">{"".join(DAYS)}</ol>')


def stacked(*days):
    """The cards in one column, for a figure too narrow for the columns a wide window gives them."""
    return block(f'<ol class="days" style="grid-template-columns: minmax(0, 1fr)">{"".join(days)}</ol>')


BLANK = ('<li class="day"><div><div class="skeleton skeleton--text" style="width: 5rem"></div></div>'
         '<div class="day__body"><div class="skeleton skeleton--title"></div><div class="skeleton skeleton--text" style="width: 55%"></div></div></li>')

day_list = {
    "slug": "day-list",
    "name": "Day list",
    "group": "Oggio",
    "lead": "Seven days in order, one card each, including quiet days. Today leads the list.",
    "native": "Ordered list",
    "overview": "<p>Use for the next seven days on Ahead. Every day appears in order so a quiet day is visible, not missing.</p>",
    "anatomy": {
        "figure": DAY_LIST,
        "callouts": [(18, 9), (30, 14), (57, 23), (15, 26), (48, 30)],
        "parts": [("Day and date", "Beside the pick on phones, above it from 768px."), ("Pick", "Title and place in the brand face."),
                  ("Line", "Today's other pick, or why this one fits."), ("Confidence and tag", "How firm it is, and the weekly plan it follows."),
                  ("Score and outings", "The Oggio score, and the way to everything else that day. \"Not interested\" is the ⋯ in the corner.")],
    },
    "variants": [{"html": DAY_LIST + "<h4>Loading</h4>" + block(f'<ol class="days" aria-hidden="true">{BLANK * 3}</ol>'),
                  "caption": "Verified, likely and a day at home. While the forecast loads, seven blank cards hold the places and a status line under them says what is happening.",
                  "code": '<ol class="days">\n  <li class="day day--today">\n    <div><span class="day__name">Today</span><span class="day__date">Sat 13</span></div>\n    <div class="day__body">\n'
                          '      <span class="day__pick">Animal tales storytime, Rockcliffe Park branch</span>\n      <button class="ni-button day__hide" type="button" aria-label="Not interested: …">⋯</button>\n'
                          '      <span class="day__note">Plus Dinosaur dig and Lego build at 2:00 PM</span>\n'
                          '      <div class="day__foot"><span class="day__tags">…</span><span class="day__more">…</span></div>\n    </div>\n  </li>\n</ol>'}],
    "themes": stacked(*DAYS),
    "sizes": {"na": "One density."},
    "states": {"na": "The card is not interactive. Its button and links take their own states."},
    "responsive": ["Phones show one card per day, with the date beside the pick. From MD, Today spans the full width with a larger title, and the next six days sit two to a row, or three from XL.",
                   "Confidence, score and outings line up at the foot of each card. They share a line when it is wide enough."],
    "theming": "Each day is a card with a hairline. Today has an ink outline. A day at home has the subtle fill at 60% and no hairline.",
    "a11y": a11y("An ordered list; each item reads day, date, pick, line, confidence, score.",
                 "\"View 42 outings\" and \"Not interested\" name their day or event in hidden text. Today's item has <code>aria-current=\"date\"</code>.",
                 [ON_SURFACE, MUTED_SURFACE, ("Tag text", "--color-fg-muted", "--color-bg-subtle", 4.5)],
                 keys=LINK_KEYS, focus="Not interested, the score, then View outings, day by day.",
                 touch="Each control is at least 44px tall, also where it looks smaller."),
    "content": ["Today, Tomorrow, then weekday names; dates as <code>Sat 13</code>.", "The line is one sentence: \"Plus {event} at {time}\" today, otherwise the reason.",
                "A quiet day reads \"A day at home\" and \"Nothing fits yet\"."],
    "dos": [
        (stacked(*DAYS), "Keep empty days in the sequence.",
         stacked(DAYS[0], day("Friday", "Fri 19", "Family movie night, Main branch", confidence("early"), "An 8-minute drive that fits your schedule.", 66, 33)),
         "Skipped days look like missing data."),
        (stacked(DAYS[2]), "A calm, plain quiet day.",
         stacked(day("Monday", "Mon 15", "ERROR: 0 results", note="No data")), "Nothing on is not an error."),
    ],
    "code": '<ol class="days"><li class="day"><div>…</div><div class="day__body">…</div></li></ol>',
    "classes": [(".days", "The list."), (".day / --today / --none", "A card; today; a day at home."), (".day__name / __date", "The day."), (".day__body", "Everything about the pick."),
                (".day__pick / --none / __note", "Title and line."), (".day__foot / __tags / __more", "Confidence and tag, then score and outings."), (".day__hide", "The ⋯ in the corner."),
                (".heading-bar", "Puts the page title and the range switch on one row from MD."), (".range-bar", "Range switch row above the list."), (".month-intro", "Note above the month view.")],
    "sources": ["pages/ahead/default", "pages/ahead/loading", "pages/ahead/empty"],
}


# --------------------------------------------------------------- day panel ----
def panel(date, title, level="", none=False, key="a", more=""):
    cls = " day-panel__pick--none" if none else ""
    facts = f'<p class="day-panel__facts">{confidence(level)}{day_score(66)}</p>' if level else ""
    return block(f'<section class="day-panel" aria-labelledby="panel-{key}-{{n}}"><p class="day-panel__date" id="panel-{key}-{{n}}">{date}</p>'
                 f'<p class="day-panel__pick{cls}">{title}</p>{facts}{more}</section>')


DETAILS = ('<p class="day-panel__line">Main branch · 6:30 PM – 8:15 PM</p><p class="day-panel__line">8 min drive · Free</p>'
           '<p class="day-panel__line">An 8-minute drive that fits your schedule.</p>'
           f'<div class="day-panel__foot"><span class="verified verified--ask">{icon("info")}Check source</span>'
           f'<a class="btn btn--sm" href="#">See the listing{icon("arrow-up-right")}</a></div>'
           '<a class="btn btn--sm btn--block" href="#">Browse 33 outings on this day</a>')
PANEL = panel("Friday 19 June", "Family movie night", "early", more=DETAILS)

day_panel = {
    "slug": "day-panel",
    "name": "Day panel",
    "group": "Oggio",
    "lead": "One card for the day chosen in the month grid.",
    "native": "<code>&lt;section&gt;</code>",
    "overview": "<p>Use with the month grid. Choosing a day replaces the card's content. The date, the title and the confidence are announced; the details wait to be read.</p>",
    "anatomy": {
        "figure": PANEL,
        "callouts": [(27, 15), (39, 22), (33, 30), (48, 41), (28, 62), (70, 76)],
        "parts": [("Date", "Names the section."), ("Pick", "The event's title."), ("Confidence and score", "How firm it is, and the Oggio score."),
                  ("Details", "Place and time, travel and price, why it fits."), ("Listing", "When it was checked, and its source."), ("Browse", "Every other outing that day.")],
    },
    "variants": [{"html": PANEL + panel("Monday 15 June", "Nothing yet — we’ll keep looking.", none=True, key="b"), "caption": "With a pick, and without.",
                  "code": '<section class="day-panel" aria-label="Friday 19 June">\n  <div aria-live="polite">\n    <h2 class="day-panel__date">Friday 19 June</h2>\n'
                          '    <h3 class="day-panel__pick">Family movie night</h3>\n    <p class="day-panel__facts">…</p>\n  </div>\n  <p class="day-panel__line">Main branch · 6:30 PM – 8:15 PM</p>\n  …\n</section>'}],
    "sizes": {"na": "One size; it fills its column. Padding grows from 20px to 24px from 1200px."},
    "states": {"na": "Not interactive; the days in the grid hold the states."},
    "responsive": ["Under the grid on phones. From 768px it shares that row with the confidence key. From 992px both move beside the grid, in the side region of <code>.page-grid--month</code>."],
    "theming": "A <code>--color-bg-surface</code> card with a hairline, like the days of the week.",
    "tokens": ["--color-fg-default"],
    "a11y": a11y("A labelled region. <code>aria-live=\"polite\"</code> is on the date, title and confidence alone.", "The date heading names it.",
                 [ON_SURFACE, MUTED_SURFACE], keys=LINK_KEYS, focus="The score, the listing, Share, Not interested, then Browse.",
                 touch="Each control is at least 44px tall."),
    "content": ["Date in full: \"Friday 19 June\".", "With no pick: \"Nothing yet — we’ll keep looking.\"", "The day's second pick follows the first under a hairline, with the same facts."],
    "dos": [
        (panel("Monday 15 June", "Nothing yet — we’ll keep looking.", none=True), "Say there is nothing yet, kindly.",
         panel("Monday 15 June", ""), "A blank panel looks broken."),
        (PANEL, "Show how sure the pick is.", panel("Friday 19 June", "Family movie night", more=DETAILS), "Without a level an early look reads as confirmed."),
    ],
    "code": '<section class="day-panel" aria-label="Friday 19 June">…</section>',
    "classes": [(".day-panel", "Container."), (".day-panel__date / __pick / __pick--none", "The day and its event."), (".day-panel__facts", "Confidence, plan and score."),
                (".day-panel__line", "One line of details."), (".day-panel__foot", "When it was checked, and the listing.")],
    "sources": ["pages/ahead/month"],
}


# --------------------------------------------------------------- coming up ----
def up(date, title, level=""):
    none = "" if level else " coming-up__pick--none"
    return (f'<li><span class="coming-up__date">{date}</span><span class="coming-up__pick{none}">{title}</span>'
            f'{confidence(level) if level else ""}</li>')


def more(attrs="", label="Whole week →"):
    return f'<a class="coming-up__more" href="#" {attrs}>{label}</a>'


def coming(items, link=True):
    return block('<section class="coming-up" aria-labelledby="up-{n}"><p class="section-label" id="up-{n}">Coming up</p>'
                 f'<ul class="coming-up__list">{items}</ul>{more() if link else ""}</section>', " ds-force")


UP = coming(up("Sun 14", "Sunday songs and stories", "likely") + up("Mon 15", "A day at home") + up("Tue 16", "Lego builders", "likely"))

coming_up = {
    "slug": "coming-up",
    "name": "Coming up",
    "group": "Oggio",
    "lead": "A short preview of the next days beside today's pick.",
    "native": "<code>&lt;section&gt;</code> with a list",
    "overview": "<p><b>Removed from Today</b> by the Today design, which has no side column; Ahead shows the week. The component is kept for reference.</p>",
    "anatomy": {
        "figure": UP,
        "callouts": [(22, 15), (3, 28), (50, 28), (27, 34), (26, 82)],
        "parts": [("Section label", "Names the section."), ("Date", "A fixed column."), ("Pick", "Short title, or \"A day at home\"."),
                  ("Confidence", "Under the title."), ("Whole week", "Link to Ahead.")],
    },
    "variants": [{"html": UP, "caption": "Three of the next days.",
                  "code": '<section class="coming-up" aria-labelledby="coming-up">\n  <h2 class="section-label" id="coming-up">Coming up</h2>\n'
                          '  <ul class="coming-up__list">…</ul>\n  <a class="coming-up__more" href="/forecast">Whole week →</a>\n</section>'}],
    "sizes": {"na": "One density."},
    "states": {"note": "Only the link is interactive. Forced with <code>data-state</code>; it takes the global link hover.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Whole week", more("{s}"))]},
    "responsive": ["Hidden below 768px.", "Fills the side column; titles wrap beside the date."],
    "theming": "Hairline rows on the canvas; the link uses the global link colours.",
    "themes": UP,
    "tokens": ["--color-fg-link", "--color-fg-muted"],
    "a11y": a11y("A labelled section holding a list.", "The link text names the destination.",
                 [TEXT, MUTED, ("Link on page", "--color-fg-link", "--color-bg-canvas", 4.5), RING_PAGE],
                 keys=LINK_KEYS, focus=RING, touch="The link is <code>--target-comfortable</code> tall."),
    "content": ["Dates as <code>Sun 14</code>.", "Titles without the branch, to stay on one or two lines."],
    "dos": [
        (coming(up("Sun 14", "Sunday songs and stories", "likely"), link=True), "Short rows that lead to the full week.",
         coming(up("Sun 14", "Sunday songs and stories, Vanier branch, 1:00 PM, after Mass, free, 9 minute drive", "likely"), link=False),
         "Full details belong on Ahead."),
        (coming(up("Mon 15", "A day at home")), "Show quiet days.", coming(up("Mon 15", "")), "An empty cell reads as a fault."),
    ],
    "code": '<li><span class="coming-up__date">Sun 14</span><span class="coming-up__pick">Sunday songs and stories</span>…</li>',
    "classes": [(".coming-up", "Hidden below MD."), (".coming-up__list / __date / __pick / --none", "Rows."), (".coming-up__more", "Link to Ahead.")],
    "sources": ["pages/today/default", "pages/today/edge"],
}


# ---------------------------------------------------------------- plan row ----
def change(title, attrs=""):
    return f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Change {title}" {attrs}>{icon("pencil")}</button>'


def row(day_, start, end, full, title, who, place=""):
    where = f'<span class="truncate" title="{place}">{icon("map-pin")}{place}</span>' if place else ""
    return (f'<li class="plan-row"><span class="plan-row__when" aria-hidden="true"><span class="plan-row__day">{day_}</span><span class="plan-row__time">{start}</span></span>'
            f'<div class="plan-row__body"><p class="plan-row__title truncate">{title}</p><p class="plan-row__meta"><span>{who}</span>'
            f'<span>{icon("clock")}<span class="visually-hidden">{full}, </span>{start} – {end}</span>{where}</p></div>{change(title)}</li>')


SWIM = row("Tue", "16:00", "17:00", "Tuesday", "Swimming", "Leo", "Plant Recreation Centre")
BALLET = row("Sat", "09:00", "10:00", "Saturday", "Ballet", "Ada", "Studio Mouvement, New Edinburgh")
ROWS = block(f'<ul class="rows">{SWIM}{BALLET}</ul>')

plan_row = {
    "slug": "plan-row",
    "name": "Plan row",
    "group": "Oggio",
    "lead": "One weekly commitment: when, what, who, where and a way to change it.",
    "native": "List item with a <code>&lt;button&gt;</code>",
    "overview": "<p>Use in the weekly plans list on Plans and in setup, ordered Monday to Sunday then by start time. Only the button is interactive. On Plans the button opens the <a href=\"dialog.html\">sheet</a>; in setup from XL it fills the <a href=\"plan-pane.html\">plan pane</a> and the row is outlined.</p>",
    "anatomy": {
        "figure": ROWS,
        "callouts": [(5, 25), (32, 24), (72, 43), (95, 25)],
        "parts": [("When tile", "Day and start time; hidden from assistive technology."), ("Title", "One line, truncated."),
                  ("Meta", "Who, full day and times, place."), ("Change", "Icon button named after the plan.")],
    },
    "variants": [{"html": ROWS, "caption": "With places.",
                  "code": '<ul class="rows"><li class="plan-row">\n  <span class="plan-row__when" aria-hidden="true">…</span>\n  <div class="plan-row__body">…</div>\n'
                          '  <button class="btn btn--ghost btn--icon" type="button" aria-label="Change Swimming">…</button>\n</li></ul>'},
                 {"title": "Selected", "html": block(part("pages/setup-plans/editing", "plan-row", 0)), "caption": "While the <a href=\"plan-pane.html\">plan pane</a> shows this plan (<code>aria-current=\"true\"</code>): outlined on a surface, from XL in setup."},
                 {"title": "Without a place", "html": block(f'<ul class="rows">{row("Fri", "17:30", "20:00", "Friday", "Dinner at Nonna’s", "Everyone")}</ul>'),
                  "caption": "<i>Where</i> is optional."}],
    "sizes": {"na": "One density."},
    "states": {"note": "The row itself does not react; these are the states of its Change button.",
               "columns": [DEF, HOVER, FOCUS, DISABLED], "rows": [("Change", change("Swimming", "{s}"))]},
    "responsive": ["The body shrinks and the meta wraps; tile and button keep their size.", "Long titles and places end in an ellipsis."],
    "theming": "Hairline rows; the tile uses <code>--color-bg-subtle</code>.",
    "themes": ROWS,
    "a11y": a11y("Items of a list.", "The button is <code>Change {title}</code>. The tile is hidden, so the meta repeats the day in visually hidden text.",
                 [TEXT, MUTED, ("Day in tile", "--color-fg-muted", "--color-bg-subtle", 4.5), RING_PAGE],
                 keys=BUTTON_KEYS, focus=RING, touch="The icon button is at least 44px square."),
    "content": ["Times as <code>16:00 – 17:00</code>.", "Who is a first name or \"Everyone\"."],
    "dos": [
        (block(f'<ul class="rows">{SWIM}{BALLET}</ul>'), "Order by day, then time.",
         block(f'<ul class="rows">{BALLET}{SWIM}</ul>'), "Random order makes the week hard to check."),
        (change("Swimming"), "Name the button after its plan.",
         '<button class="btn btn--primary" type="button">Edit</button>', "Repeated \"Edit\" primaries shout and do not say what they change."),
    ],
    "code": '<li class="plan-row">…<button class="btn btn--ghost btn--icon" type="button" aria-label="Change Swimming">…</button></li>',
    "classes": [(".rows", "Ruled list."), (".plan-row", "Row."), (".plan-row__when / __day / __time", "Tile."),
                (".plan-row__body / __title / __meta", "Text."), (".truncate", "Ellipsis.")],
    "sources": ["pages/plans/default", "pages/plans/limit", "pages/setup-plans/default"],
}


# ---------------------------------------------------------------- row link ----
def link_row(label, value, attrs=""):
    return (f'<a class="row-link" href="#" {attrs}><span class="row-link__text"><span class="row-link__label">{label}</span>'
            f'<span class="row-link__value truncate">{value}</span></span>{icon("chevron-right")}</a>')


def link_list(*pairs):
    return block('<ul class="rows">' + "".join(f"<li>{link_row(*p)}</li>" for p in pairs) + "</ul>")


HH = link_list(("You", "Maya"), ("Children", "Leo, 8 · Ada, 5"), ("Getting about", "One car · up to 25 min"))
PANEL = f'<div class="ds-block" style="max-width: 22rem;">{part("pages/household-edit/default", "edit-other")}</div>'

row_link = {
    "slug": "row-link",
    "name": "Row link",
    "group": "Oggio",
    "lead": "A whole row that opens one saved answer for editing.",
    "native": "<code>&lt;a&gt;</code> in a list",
    "overview": "<p>Use on Household, one per answer. The row shows the current value and leads to the question that changes it.</p>",
    "anatomy": {
        "figure": link_list(("Faith", "Catholic")),
        "callouts": [(12, 22), (18, 56), (94, 36)],
        "parts": [("Label", "What the answer is."), ("Value", "The current answer, truncated to one line."), ("Chevron", "Decorative.")],
    },
    "variants": [
            {"title": "Grouped answers", "html": '<div class="ds-block">' + part("pages/household/default", "answers-groups") + "</div>",
             "caption": "<code>.answers-group</code>: rows under small group titles, label beside value from 576px."},{"html": HH, "caption": "A ruled list of answers.",
                  "code": '<ul class="rows"><li><a class="row-link" href="/setup/name">\n  <span class="row-link__text"><span class="row-link__label">You</span>'
                          '<span class="row-link__value truncate">Maya</span></span><svg class="icon" aria-hidden="true">…</svg>\n</a></li></ul>'},
            {"title": "Compact, in a side panel", "html": PANEL,
             "caption": "<code>.row-link--compact</code> in <code>.rows--inner</code>: lines only between the rows, the small type at every width and the value on one line.",
             "code": '<ul class="rows rows--inner"><li><a class="row-link row-link--compact" href="/household/edit/partner">…</a></li></ul>'}],
    "sizes": {"na": "One density, and a compact variant for a side panel."},
    "states": {"note": "Forced with <code>data-state</code>. The compact row brightens on its panel instead of darkening on the page.", "columns": [DEF, HOVER, FOCUS], "rows": [("Row", block(link_row("You", "Maya", "{s}"))), ("Compact", '<div class="edit-other" style="min-width: 14rem;">' + link_row("You", "Maya", "{s}").replace('class="row-link"', 'class="row-link row-link--compact"') + "</div>")]},
    "responsive": ["The text starts and ends with the lines around the row; the hover colour reaches 12px past them. A long value is truncated and the chevron stays.", "From 768px the label is 15px and the value 17px. The compact row stays at 14px and 16px."],
    "theming": "Transparent on the canvas; hover uses <code>--color-bg-row-hover</code>. The compact row sits on <code>--color-bg-subtle</code> and mixes in <code>--color-bg-surface</code> on hover.",
    "themes": HH,
    "tokens": ["--color-fg-default", "--color-border-default"],
    "a11y": a11y("Native link.", "The name is label plus value, for example \"Faith Catholic\", also where the value is cut off. The chevron is hidden.",
                 [TEXT, MUTED, ("Value on hover", "--color-fg-default", "--color-bg-subtle", 4.5), RING_PAGE],
                 keys=LINK_KEYS, focus=RING, motion="Background transition over <code>--duration-fast</code>; reduced motion removes it.",
                 touch="The whole row is the target, well above 44px."),
    "content": ["Labels: You, Partner, Children, Faith, Where you live, Getting about.", "Values use \" · \" between parts."],
    "dos": [
        (link_list(("Where you live", "Ottawa")), "Show the current answer.",
         link_list(("Where you live", "Edit")), "The person has to open it to learn anything."),
        (link_list(("Children", "Leo, 8 · Ada, 5")), "One summary line.",
         block('<ul class="rows"><li><a class="row-link" href="#"><span class="row-link__text"><span class="row-link__label">Children</span>'
               '<span class="row-link__value">Leo, 8, who loves science, swimming and space; Ada, 5, who loves animals, art and dance</span></span></a></li></ul>'),
         "Every detail at once buries the answer and drops the chevron."),
    ],
    "code": '<a class="row-link" href="/setup/faith">…</a>',
    "classes": [(".row-link", "The link."), (".row-link--compact", "In a side panel."), (".row-link__text / __label / __value", "Text."), (".rows", "Ruled list."), (".rows--inner", "Lines only between the rows."),
                (".data-section", "\"Your data\" block under the list.")],
    "sources": ["pages/household/default", "pages/household/edge", "pages/household-edit/default"],
}


# ------------------------------------------------------------- outing list ----
LISTING_LINK = ('<a class="btn btn--sm" href="#">See the listing{arrow}'
                '<span class="visually-hidden"> for {title} (opens in a new tab)</span></a>')


def outing(title, n, total, day="Sat, Jun 13", price="Free", when="10:00 am – 11:00 am",
           where="Plant Recreation Centre · 4 min drive", ages="All ages", attrs=""):
    free = ' class="event__free"' if price == "Free" else ""
    link = LISTING_LINK.format(arrow=icon("arrow-up-right"), title=title)
    return (f'<li aria-posinset="{n}" aria-setsize="{total}"><article class="event" aria-label="{title}" {attrs}>'
            f'<p class="event__when"><time>{day}</time><span{free}>{price}</span></p>'
            f'<h3 class="event__title">{title}</h3>'
            f'<p class="meta"><span>{icon("clock")}{when}</span></p>'
            f'<p class="meta"><span>{icon("map-pin")}{where}</span></p>'
            f'<p class="text-caption">{ages}</p>'
            f'<div class="event__foot"><p class="verified">{icon("badge-check")}Verified today</p>{link}</div>'
            f'</article></li>')


def reserved(height, label):
    return f'<li class="outings__reserved" aria-hidden="true" style="height: {height}">{label}</li>'


OUTING_A = outing("Family splash", 1, 196)
OUTING_B = outing("Dinosaur dig workshop", 2, 196, price="$12", when="1:30 pm – 3:00 pm",
                  where="Canadian Museum of Nature · 14 min drive", ages="Ages 6–10")
OUTING_C = outing("Saturday drop-in: build, paint and tell stories", 3, 196, price="Check price", when="10:30 am · end unlisted",
                  where="St-Laurent branch, Ottawa Public Library · 24 min drive", ages="Ages 4–12")
OUTINGS = block(f'<ol class="outings" aria-label="Outing results">{OUTING_A}{OUTING_B}'
                f'{reserved("6rem", "Rows 2–66 reserved · not in the page")}</ol>')
OUTINGS_MID = block(f'<ol class="outings" aria-label="Outing results">{reserved("5rem", "Rows 1–32 reserved")}'
                    f'{outing("Animal tales storytime", 97, 196, day="Sun, Jun 14", when="11:00 am – 11:45 am", where="Rideau branch · 6 min drive", ages="Ages 3–6")}'
                    f'{outing("Leisure skate", 98, 196, day="Sun, Jun 14", when="1:00 pm – 2:30 pm", where="Minto Skating Centre · 12 min drive")}'
                    f'{reserved("5rem", "Rows 34–66 reserved")}</ol>')


def outing_state(attrs):
    return outing("Family splash", 1, 196, attrs=attrs).replace("<li ", '<li style="list-style: none" ', 1)


outing_list = {
    "slug": "outing-list",
    "name": "Outing list",
    "group": "Oggio",
    "lead": "Every outing that matches a search, in one virtually scrolled grid of cards.",
    "native": "<code>&lt;ol&gt;</code> with <code>aria-posinset</code> and <code>aria-setsize</code>",
    "overview": "<p>Use for the results of Find outings on Ahead and of Find events on Explore (L2-112, L2-283). All matches are one list that scrolls with the page: "
                "there is no Show more button and no pagination. Only the rows near the screen hold cards. Hidden, full-width spacers "
                "reserve the height of the other rows, so the scrollbar still covers the whole list.</p>"
                "<p>Use a plain list instead when there are only ever a few items, such as plans or the seven days ahead.</p>",
    "anatomy": {
        "figure": block(f'<ol class="outings" aria-label="Outing results">{OUTING_A}{reserved("4rem", "Rows 2–66 reserved")}</ol>'),
        "callouts": [(4, 20), (4, 31), (4, 62), (4, 84)],
        "parts": [("Date and price", "Date on the left; price on the right, green when free."),
                  ("Title", "The listing's own name, wrapped, never truncated."),
                  ("Verified and listing", "How fresh the facts are, and the organiser's page. Explore says “Last checked Jun 9” instead of “Verified today”."),
                  ("Reserved rows", "Spacers for rows not in the page. Empty in the product; dashed here only to show them.")],
    },
    "variants": [
        {"html": OUTINGS, "caption": "The top of the list: rows below the screen are reserved.",
         "code": '<ol class="outings" aria-label="Outing results" style="--columns: 3">\n'
                 '  <li aria-posinset="1" aria-setsize="196"><article class="event" aria-label="Family splash">…</article></li>\n'
                 '  <li class="spacer" aria-hidden="true" style="height: 2400px"></li>\n</ol>'},
        {"html": OUTINGS_MID, "caption": "Scrolled to the middle: spacers above and below the rendered rows.",
         "code": '<ol class="outings" aria-label="Outing results">\n  <li class="spacer" aria-hidden="true" style="height: 10100px"></li>\n'
                 '  <li aria-posinset="97" aria-setsize="196">…</li>\n  <li class="spacer" aria-hidden="true" style="height: 10400px"></li>\n</ol>'},
    ],
    "sizes": {"na": "One density. Columns follow the width, not a size option."},
    "states": {"note": "The card is not interactive; its listing link carries the states. A focused card stays in the page while it is scrolled away.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Card", block(outing_state("{s}")))]},
    "responsive": ["As many 21rem columns as fit, at least one: one on phones, two from about 720px of list width, three from about 1060px.",
                   "The column count is computed by the component and written to <code>--columns</code>, so it knows which cards share a row.",
                   "The window is one screen height above and below the visible part, at most 17 rows; the focused card's row and its neighbours are added.",
                   "A width change recalculates the reserved heights from the new rows."],
    "theming": "Cards are <code>.event</code> surfaces with a hairline border. Spacers have no paint of their own.",
    "tokens": ["--color-success-fg", "--radius-xl"],
    "a11y": a11y("An ordered list named \"Outing results\". Each card item has <code>aria-posinset</code> and <code>aria-setsize</code>, "
                 "so it reads \"3 of 196\" although only a few items are in the page. Spacers are <code>aria-hidden</code>.",
                 "Each card is an <code>article</code> named by its title. The listing link names its outing and says it opens a new tab.",
                 [ON_SURFACE, MUTED_SURFACE, ("Free price", "--color-success-fg", "--color-bg-surface", 4.5), RING_PAGE],
                 keys=[("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves to the next or previous card's links in order; the browser scrolls it into view and the window follows."),
                       ("<kbd>Enter</kbd>", "Opens the listing.")],
                 focus="Links take the global focus ring. The focused card and its neighbouring rows are never removed, so focus is never lost.",
                 motion="No motion of its own. Cards swap in as the page scrolls; nothing animates.",
                 touch="The listing link is at least 44px tall."),
    "content": ["Price reads \"Free\", \"$12\" or \"Check price\"; an unknown price is never shown as free.",
                "An unlisted end reads \"· end unlisted\"; a date with no time reads \"Date only · check start time\". A time that may be wrong ends with \"· check start time\" or \"· check opening hours\".",
                "The count above the list says how many: \"196 outings\". Never \"Show more (188 left)\"."],
    "dos": [
        (OUTINGS, "One list that scrolls to the last match.",
         block(f'<ol class="outings" aria-label="Outing results">{OUTING_A}{OUTING_B}</ol>'
               f'<button class="btn btn--block" type="button">Show more (188 left)</button>'),
         "A Show more button makes the last match dozens of presses away."),
        (block(f'<ol class="outings" aria-label="Outing results">{OUTING_C}</ol>'), "Announce each card's place in the whole list.",
         block(f'<ol class="outings" aria-label="Outing results">{OUTING_C.replace(" aria-posinset=\"3\" aria-setsize=\"196\"", "")}</ol>'),
         "Without posinset and setsize a screen reader counts only the cards in the page."),
    ],
    "code": '<ol class="outings" aria-label="Outing results">\n  <li aria-posinset="1" aria-setsize="196"><article class="event">…</article></li>\n'
            '  <li class="spacer" aria-hidden="true" style="height: 2400px"></li>\n</ol>',
    "classes": [(".outings", "The grid."), (".event / __title / __when / __free / __foot", "One card."),
                (".outings__reserved", "Mock-only visible stand-in for a spacer. The product uses an empty <code>li.spacer</code>.")],
    "sources": ["pages/ahead/outings", "pages/ahead/outings-scrolled", "pages/explore/results"],
}


# -------------------------------------------------------------- oggio score ----
ICONS.setdefault("cpu", '<rect x="5" y="5" width="14" height="14" rx="2"/><rect x="9" y="9" width="6" height="6" rx="1"/>'
                        '<path d="M9 2v3m6-3v3M9 19v3m6-3v3M2 9h3m-3 6h3m14-6h3m-3 6h3"/>')
SCORES = [(91, "favourite"), (71, "worth"), (44, "skip"), (0, "new")]
BADGES = '<div class="cluster">' + "".join(S.badge(n, t) for n, t in SCORES) + "</div>"
BADGES_WORD = '<div class="cluster">' + "".join(S.badge(n, t, word=True) for n, t in SCORES) + "</div>"
BADGES_SM = '<div class="cluster">' + "".join(S.badge(n, t, small=True) for n, t in SCORES) + "</div>"
MARKS = '<div class="cluster">' + "".join(S.mark(t, size) for size in ("sm", "", "lg", "xl") for t in ("favourite",)) + "</div>"
REVIEWED_ROW = f'<div class="cluster cluster--between">{S.badge(88, "favourite", word=True)}{REVIEWED}</div>'
REASON = block(f'<div class="landing__reviewed">{REVIEWED}<p>“The 2023 reviews were about the old venue. We visited the new one in May.”</p></div>')
PILL_ROW = ('<div class="cluster" style="padding: var(--space-4); border-radius: var(--radius-xl); background: var(--color-bg-subtle-hover)">'
            + "".join(f'<button class="score-pill" type="button" aria-haspopup="dialog">{S.badge(n, t, word=True)}</button>' for n, t in SCORES) + "</div>")
BADGE_CODE = ('<span class="score-badge">\n  <svg class="score-mark score-mark--favourite" aria-hidden="true" viewBox="0 0 100 100">\n'
              '    <circle class="score-mark__ring" cx="50" cy="50" r="41.5"/>\n    <circle class="score-mark__dot" cx="50" cy="50" r="17"/>\n  </svg>\n'
              '  <b><span class="sr-only">Oggio score </span>91</b>\n  <span class="score-badge__word">Favourite</span>\n</span>')

oggio_score = {
    "slug": "oggio-score",
    "name": "Oggio score",
    "group": "Oggio",
    "lead": "A mark and a number from 0 to 100 that say how good an event is for families.",
    "native": "<code>&lt;span&gt;</code> with inline SVG and a text number",
    "overview": "<p>Use it wherever an event is named: on a pick, in a list, in the admin event list. The ring is the Oggio mark. "
                "What sits in the middle is the verdict, so it reads at 16px without the number. It is not the "
                '<a href="confidence-meter.html">confidence meter</a>, which says how firm a listing is.</p>',
    "anatomy": {
        "figure": S.badge(91, "favourite", word=True),
        "callouts": [(40, 8), (46, 66), (56, 8)],
        "parts": [("Mark", "Disc, ring, barred ring or dashed ring. Decorative; the text carries the meaning."),
                  ("Number", "A whole number from 0 to 100, or New under five sources."),
                  ("Verdict word", "Optional. Favourite, Worth it or Mixed, on a pick.")],
    },
    "variants": [
        {"html": BADGES, "caption": "Family favourite (85 or more), Worth the trip (60 to 84), Not for most (under 60), Not enough to score.",
         "code": BADGE_CODE},
        {"title": "With the verdict word", "html": BADGES_WORD, "caption": "On today's pick the word sits beside the number."},
        {"title": "On a photo", "html": PILL_ROW, "caption": "On Welcome’s photo the score is a white pill, 32px tall and 36px from 768px. It opens the breakdown.",
         "code": '<button class="score-pill" type="button" aria-haspopup="dialog">\n  <span class="score-badge">…</span>\n</button>'},
        {"title": "Reviewed by Oggio", "html": REVIEWED_ROW, "caption": "When an admin set the number, families see that a person did, with the reason nearby."},
        {"title": "With the reason", "html": REASON, "caption": "The admin’s reason stands in quotation marks under the pill."},
    ],
    "sizes": {"note": "Small in lists, default on cards. The mark alone also comes large (48px) and extra large (64px) for the score card.",
              "html": f'<div class="stack">{BADGES_SM}{BADGES}{MARKS}</div>'},
    "states": {"na": "Not interactive on its own. Wrap it in a link or button to open the breakdown; that control keeps its own states."},
    "responsive": ["Never wraps; the title beside it truncates first.", "Lists use the small size at every width; picks use the default size with the word."],
    "theming": "The favourite disc uses the brand accent and the ring follows the brand ring, each around the logo's pink dot. The faint marks use the subtle foreground, so the four shapes keep their order in both themes.",
    "a11y": a11y("Text with a decorative SVG; no <code>meter</code> or <code>img</code> role.",
                 "The mark is <code>aria-hidden</code>. Hidden text makes the number read as “Oggio score 91, Family favourite”, or “New: not enough to score yet”. "
                 "With the verdict word shown, the word is the label. The four marks differ in shape, so colour is never the only cue.",
                 [TEXT, MUTED, ("Favourite disc on page", "--color-brand-accent", "--color-bg-canvas", 3),
                  ("Ring on page", "--color-brand-ring", "--color-bg-canvas", 3), ("Faint marks on page", "--color-fg-subtle", "--color-bg-canvas", 3),
                  ("Reviewed pill", "--color-fg-accent", "--color-accent-subtle", 4.5)],
                 touch="Not a target of its own. When it opens the breakdown, the wrapping control is at least 44 by 44px. On a photo the pill looks 32px tall, and 44px of it can be pressed."),
    "content": ["Whole numbers only, no decimals and no “/100”.", "Under five sources say New, never a guessed number.",
                "Verdicts are fixed: Family favourite, Worth the trip, Not for most, Not enough to score. Short words: Favourite, Worth it, Mixed.",
                "An overridden score says Reviewed by Oggio, never the admin's name."],
    "dos": [
        (BADGES, "Keep the mark and the number together.",
         '<div class="cluster">' + "".join(S.mark(t) for _, t in SCORES) + "</div>", "Marks alone leave the reader to learn a code."),
        (S.badge(0, "new"), "Say New when there is too little evidence.",
         S.badge(50, "skip"), "A middling guess reads as a real verdict."),
    ],
    "code": BADGE_CODE,
    "classes": [(".score-badge", "Mark and number in a row."), (".score-badge--sm", "For lists."), (".score-badge__word", "The verdict word."),
                (".score-mark", "The mark, 20px."), (".score-mark--favourite / --worth / --skip / --new", "Verdict."),
                (".score-mark--sm / --lg / --xl", "16, 48 and 64px."), (".score-pill", "The button around a badge on a photo."),
                (".score-reviewed", "The Reviewed by Oggio pill.")],
    "sources": ["pages/score-concept/default", "pages/welcome/default", "pages/welcome/reviewed", "pages/admin-events/default", "pages/admin-events/review", "pages/admin-event-score/default"],
}


def score_card(tier, value, source):
    return (f'<div class="score-card"><p class="score-card__value">{S.mark(tier, "xl")}<span><span class="sr-only">Oggio score </span>{value}</span></p>'
            f'<p class="score-card__verdict">{S.TIERS[tier][0]}</p><p class="score-card__source">{source}</p></div>')


def score_factor(label, weight, rating, reason):
    level = "favourite" if rating >= 85 else "worth" if rating >= 60 else "skip"
    return (f'<li><div class="score-factor__head"><p><b>{label}</b> <span>{weight}% of the score</span></p><b class="score-factor__rating">{rating}</b></div>'
            f'<div class="score-factor__bar score-factor__bar--{level}" role="img" aria-label="{rating} out of 100" style="--value: {rating}%"><span></span></div>'
            f'<p class="score-factor__why">{reason}</p></li>')


_dino = S.SCORES["dino"]
_cinema = S.SCORES["cinema"]
CPU = icon("cpu", "icon icon--sm")
CARD = block(score_card("favourite", 91, CPU + "Scored by the Oggio engine from 23 sources · updated this morning"))
CARD_NEW = block(score_card("new", "New", CPU + "Only 3 sources so far · we score from 5"))
CARD_SET = block(score_card("favourite", 88, icon("user-check", "icon icon--sm") + "Set by the Oggio team · engine said 84"))
FACTORS = block('<ul class="score-factors">' + "".join(
    score_factor(label, weight, rating, reason) for (label, weight), rating, reason in zip(S.FACTORS, _dino["ratings"], _dino["reasons"])) + "</ul>")
FACTORS_LOW = block('<ul class="score-factors">' + "".join(
    score_factor(label, weight, rating, reason)
    for (label, weight), rating, reason in list(zip(S.FACTORS, _cinema["ratings"], _cinema["reasons"]))[:3]) + "</ul>")

score_breakdown = {
    "slug": "score-breakdown",
    "name": "Score breakdown",
    "group": "Oggio",
    "lead": "The score in large with where it came from, and the five factor ratings behind it.",
    "native": "<code>&lt;div&gt;</code> and <code>&lt;ul&gt;</code>",
    "overview": '<p>Use the card to state one event\'s <a href="oggio-score.html">Oggio score</a>, and the factor list to explain it. '
                "This is what opens when someone activates a score. The admin's Score tab uses the same parts with weights and contributions.</p>",
    "anatomy": {
        "figure": CARD,
        "callouts": [(1, 36), (36, 11), (1, 53), (1, 70)],
        "parts": [("Mark", "Extra large, the verdict's shape."), ("Number", "Or New."), ("Verdict", "In words."),
                  ("Source line", "Engine and source count, too few sources, or set by the team.")],
    },
    "variants": [
        {"html": CARD, "caption": "The engine's score."},
        {"title": "Not enough sources", "html": CARD_NEW, "caption": "No number until five sources."},
        {"title": "Set by the team", "html": CARD_SET, "caption": "The engine's number stays visible."},
        {"title": "Factors", "html": FACTORS, "caption": "Weight, rating, bar and the reason, in weight order.",
         "code": '<ul class="score-factors">\n  <li>\n    <div class="score-factor__head"><p><b>What families say</b> <span>35% of the score</span></p><b class="score-factor__rating">94</b></div>\n'
                 '    <div class="score-factor__bar score-factor__bar--favourite" role="img" aria-label="94 out of 100" style="--value: 94%"><span></span></div>\n'
                 '    <p class="score-factor__why">212 reviews…</p>\n  </li>\n</ul>'},
        {"title": "Low ratings", "html": FACTORS_LOW, "caption": "Bars under 60 are faint; 60 to 84 are ink; 85 and over take the accent."},
    ],
    "sizes": {"na": "One size; the card's padding grows from MD."},
    "states": {"na": "Not interactive. Loading shows a skeleton of the same layout."},
    "responsive": ["Card padding grows from 24px to 40px at MD.", "Below LG the card stacks above the factors; from LG they sit side by side.",
                   "The factor label wraps before its rating moves."],
    "theming": "The card sits on the subtle surface; bars reuse the mark's three colours, so a bar and a mark of the same verdict match in both themes.",
    "themes": CARD,
    "a11y": a11y("Text. Each bar is an image named by its rating.",
                 "The number is prefixed with hidden “Oggio score”. Each bar has <code>role=\"img\"</code> and “94 out of 100”; the rating is also printed, so the bar adds nothing a reader cannot see as text. "
                 "Say near the factors that the reasons were written by AI.",
                 [("Number on the card", "--color-fg-default", "--color-bg-subtle", 4.5), ("Source line on the card", "--color-fg-muted", "--color-bg-subtle", 4.5),
                  ("Disc on the card", "--color-brand-accent", "--color-bg-subtle", 3), ("Ring on the card", "--color-brand-ring", "--color-bg-subtle", 3),
                  ("Faint mark on the card", "--color-fg-subtle", "--color-bg-subtle", 3), MUTED]),
    "content": ["Factor names are fixed: What families say, Made for children, Value, Runs as listed, Easy to get to.",
                "One reason per factor, one or two short sentences, with a fact in it.",
                "Source lines: “Scored by the Oggio engine from 23 sources · updated this morning”, “Only 3 sources so far · we score from 5”, “Set by the Oggio team · engine said 84”."],
    "dos": [
        (CARD_SET, "Keep the engine's number beside an override.",
         block(score_card("favourite", 88, "Updated this morning")), "Hiding who set it makes a person's judgement look like the machine's."),
        (FACTORS_LOW, "Give every rating its reason.",
         block('<ul class="score-factors"><li><div class="score-factor__head"><p><b>What families say</b></p><b class="score-factor__rating">50</b></div>'
               '<div class="score-factor__bar score-factor__bar--skip" role="img" aria-label="50 out of 100" style="--value: 50%"><span></span></div></li></ul>'),
         "A bare number cannot be checked or argued with."),
    ],
    "code": '<div class="score-card">\n  <p class="score-card__value"><svg class="score-mark score-mark--favourite score-mark--xl">…</svg><span>91</span></p>\n'
            '  <p class="score-card__verdict">Family favourite</p>\n  <p class="score-card__source">Scored by the Oggio engine from 23 sources</p>\n</div>',
    "classes": [(".score-card / __value / __verdict / __source", "The card."), (".score-factors", "The list."),
                (".score-factor__head / __rating / __why", "One factor."), (".score-factor__bar", "The bar; <code>--value</code> sets its fill."),
                (".score-factor__bar--favourite / --skip", "85 and over; under 60.")],
    "sources": ["pages/score-concept/default", "pages/score-concept/overridden", "pages/score-concept/new", "pages/admin-event-score/default"],
}


# ---------------------------------------------------------- event carousel ----
def ecard(title, venue, line, photo, score, free=False, attrs=""):
    tier = S.tier_of(score or 0, S.MIN_SOURCES if score else 0)
    heard = "Oggio score: New" if score is None else f"Oggio score {score}"
    return (f'<a class="event-card" href="#" aria-label="{title}, {line}, {venue}, {heard}" {attrs}>'
            f'<span class="event-card__art"><img src="../../mocks/assets/carousels/{photo}.jpg" alt="" loading="lazy">'
            + ('<span class="event-card__free">Free</span>' if free else "")
            + f'<span class="event-card__score">{S.badge(score, tier, small=True)}</span></span>'
            f'<span class="event-card__meta">{line}</span><span class="event-card__title">{title}</span>'
            f'<span class="event-card__where">{venue}</span></a>')


ECARDS = [("Storytelling picnic", "Rideau Hall grounds", "12:00 PM · 4 min", "outdoors", 92, True),
          ("Family swim", "Plant Recreation Centre", "1:00 PM · 9 min · $6", "swim", 88, False),
          ("Dinosaur gallery tour", "Canadian Museum of Nature", "1:30 PM · 12 min · $17", "museum", 93, False),
          ("Paint a birdhouse", "Ottawa School of Art", "2:30 PM · 8 min · $12", "crafts", None, False),
          ("Family jazz hour", "National Arts Centre", "4:00 PM · 8 min · $15", "music", 89, False)]


def scroll_btn(way, title, attrs=""):
    return (f'<button class="carousel__btn" type="button" aria-label="Scroll {title} {way}" {attrs}>'
            f'{icon("chevron-left" if way == "back" else "chevron-right")}</button>')


def ecarousel(title, sub="", wide=False, count=0, cards=ECARDS, n="{n}"):
    every = (f'<a class="carousel__all" href="#">All {count}<span class="visually-hidden"> in {title}</span>{icon("chevron-right")}</a>'
             if count else "")
    items = "".join(f"<li>{ecard(*c)}</li>" for c in cards)
    if count:
        items += (f'<li class="carousel__more"><a href="#"><span class="carousel__more-icon">{icon("chevron-right")}</span>'
                  f'<span>See all {count}</span></a></li>')
    return block(f'<section class="carousel carousel--today{" carousel--wide" if wide else ""}" aria-labelledby="car-{n}">'
                 f'<div class="carousel__head"><div><p class="carousel__title" id="car-{n}">{title}</p>'
                 + (f'<p class="carousel__note">{sub}</p>' if sub else "")
                 + f'</div><div class="carousel__tools">{every}<span class="carousel__nav">{scroll_btn("back", title, "disabled")}'
                 f'{scroll_btn("forward", title)}</span></div></div><ul class="carousel__track">{items}</ul></section>', " ds-force")


CAROUSEL = ecarousel("This afternoon", "Starts between noon and 5", count=23)
CAROUSEL_WIDE = ecarousel("This afternoon", "Starts between noon and 5", wide=True, count=23, cards=ECARDS[:3])
CAROUSEL_SHORT = ecarousel("Because Leo loves swimming", cards=[ECARDS[1], ECARDS[0], ECARDS[4]])
ROW_SAVED = block(part("pages/today/default", "carousel", 10), " ds-force")
ROW_SITTER = block(part("pages/today/default", "carousel", 11), " ds-force")
ROW_WEEKEND = block(part("pages/today/default", "carousel", 14), " ds-force")
ROW_MIXED = block(part("pages/today/mixed", "carousel", 1), " ds-force")  # "Date night": an event, a film and a restaurant in turn
CAROUSEL_CODE = ('<section class="carousel carousel--today" aria-labelledby="c-free">\n  <div class="carousel__head">\n'
                 '    <div><h3 class="carousel__title" id="c-free">Free today</h3><p class="carousel__note">…</p></div>\n'
                 '    <div class="carousel__tools">\n      <a class="carousel__all" href="/today/carousels/free">All 19</a>\n'
                 '      <span class="carousel__nav">\n        <button class="carousel__btn" type="button" aria-label="Scroll Free today back" disabled>…</button>\n'
                 '        <button class="carousel__btn" type="button" aria-label="Scroll Free today forward">…</button>\n      </span>\n    </div>\n  </div>\n'
                 '  <ul class="carousel__track">\n    <li><a class="event-card" href="…" target="_blank" rel="noopener noreferrer">…</a></li>\n'
                 '    <li class="carousel__more"><a href="/today/carousels/free">See all 19</a></li>\n  </ul>\n</section>')
ONE_CARD = '<div style="width: var(--carousel-card-sm)">{}</div>'

event_carousel = {
    "slug": "event-carousel",
    "name": "Event carousel",
    "group": "Oggio",
    "lead": "A titled row of event cards that scrolls sideways, for browsing everything else on today.",
    "native": "<code>&lt;section&gt;</code> with a heading and a <code>&lt;ul&gt;</code> that scrolls",
    "overview": "<p>Use under today's picks, one carousel per theme, in the order the Oggio team set in Admin. A carousel is for browsing: "
                'the considered choice stays in the <a href="pick-card.html">pick card</a> above it. The same card fills the See all grid. '
                "With visibility rules on, show at least three events. With rules off, keep every live heading, including empty rows. Link collection titles to the first published source and keep All separate. "
                'A carousel filled “From tags” or “From a query” can hold three kinds in turn: an event, a <a href="carousel-film.html">film</a> and a '
                '<a href="carousel-place.html">restaurant</a>, each the size of an event card (L2-414).</p>',
    "anatomy": {
        "figure": CAROUSEL,
        "callouts": [(2, 13), (2, 20), (66, 16), (94, 9), (2, 31), (22, 31), (2, 66), (2, 72), (2, 83)],
        "parts": [("Title", "A heading. Names the region."), ("Note", "Optional. One short line."),
                  ("All link", "Only when there are more events than cards. Level with the title, not the note."), ("Scroll buttons", "From 768px. A 32px circle in a 44px target. Off at either end."),
                  ("Free label", "On the image, when the event is free."), ("Score", "Small Oggio score on the image."),
                  ("When, travel, price", "One line. Price is left out when free."), ("Event title", "Two lines at most."),
                  ("Venue", "One line.")],
    },
    "variants": [
        {"html": CAROUSEL, "caption": "Standard: 4:3 images. The last card leads to every event. It is 120px wide, or 140px at 16:10 in a wide row.", "code": CAROUSEL_CODE},
        {"title": "Wide", "html": CAROUSEL_WIDE, "caption": "Larger 16:10 cards for one or two carousels that lead the section."},
        {"title": "Published collection", "html": block(part("pages/today/live", "carousel"), " ds-force"),
         "caption": "Tab to the underlined title and press Enter to open the collection. All opens the combined list. Cards on other days include a date."},
        {"title": "Empty source", "html": block(part("pages/today/live", "carousel", 1), " ds-force"),
         "caption": "Keep the heading with a short message. Omit scroll controls."},
        {"title": "Because you saved…", "html": ROW_SAVED,
         "caption": "A personal row named after the event the household saved most recently. No note. Left out for a household that saved nothing."},
        {"title": "With a note from a sitter booking", "html": ROW_SITTER,
         "caption": "“Just the two of you”, with a note that says why it is here. Left out for a household that booked no sitter."},
        {"title": "Coming up this weekend", "html": ROW_WEEKEND,
         "caption": "A wide automatic row of events on Saturday and Sunday; each card leads with its weekday. Left out on Sundays and when fewer than three qualify."},
        {"title": "Events, films and restaurants", "html": ROW_MIXED,
         "caption": "“Date night”, filled from tags: one of each in turn, an event, a film, a restaurant, and a kind that has run out is passed over. All and See all count every card; its page says “12 to browse”."},
        {"title": "Everything fits", "html": CAROUSEL_SHORT, "caption": "With no more events than cards there is no All link and no last card."},
    ],
    "sizes": {"note": "Standard cards are 148px, 172px from 576px. Wide cards are 248px, 280px from 576px. The gap is 12px.",
              "html": f'<div class="stack">{CAROUSEL_SHORT}{CAROUSEL_WIDE}</div>'},
    "states": {"note": "Forced with <code>data-state</code>. Cards and the All link take the global focus ring.",
               "columns": [DEF, HOVER, FOCUS, DISABLED],
               "rows": [("Scroll button", scroll_btn("forward", "Free today", "{s}")),
                        ("Event card", ONE_CARD.format(ecard(*ECARDS[1], attrs="{s}")))]},
    "responsive": ["Below 768px the track runs to both screen edges, the first card lines up with the page margin, and the next card peeks in.",
                   "From 768px the track stays inside the page and the scroll buttons appear.",
                   "Only the track scrolls sideways; the page never does.",
                   "See all lays the same cards in a grid of 2, 3, 4 and 5 columns."],
    "theming": "Cards sit straight on the canvas with no surface of their own. The Free label and the score use the surface colour over the photo in both themes.",
    "themes": CAROUSEL_SHORT,
    "tokens": ["--carousel-card", "--carousel-card-sm", "--carousel-card-wide", "--carousel-card-wide-sm", "--carousel-card-end",
               "--carousel-ratio", "--art-ratio"],
    "a11y": a11y("A <code>section</code> labelled by its title, holding a list. Each card is one link.",
                 "The card's accessible name gives title, time, travel, price, venue and score, and says it opens in a new tab. "
                 "Scroll buttons are named “Scroll {title} back” and “Scroll {title} forward”. The photo is decorative.",
                 [TEXT, MUTED, ("Free label and score on their pill", "--color-fg-default", "--color-bg-surface", 4.5),
                  ("All link on page", "--color-fg-link", "--color-bg-canvas", 4.5), RING_PAGE],
                 keys=LINK_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd> on a scroll button", "Moves the track by 80% of its width.")],
                 focus=RING + " A card that takes focus scrolls fully into view.",
                 motion="Scroll buttons scroll smoothly, or jump when reduced motion is asked for. A carousel never moves by itself.",
                 touch="Scroll buttons are 44 by 44px. Every card is far larger than 44px."),
    "content": ["Titles are short and say why the events belong together: “Free today”, “Because Leo loves swimming”.",
                "One line for when, travel and price: <code>1:00 PM · 9 min · $6</code>. Free events drop the price and get the label.",
                "Say “All 23” and “See all 23” with the real number.",
                "Rows that read the household’s own records say so in the title or note: “Because you saved Meet the lambs”, “Because you booked a sitter last Friday”. They never name a sitter, a price or a date.",
                "A carousel that holds films or restaurants counts them with its events: “All 12”, and “12 to browse” on its page.",
                "Nothing tells families whether a carousel was hand-picked, automatic, personal, from tags or from a query."],
    "dos": [
        (CAROUSEL_SHORT, "Show a carousel from three events.",
         ecarousel("Because Leo loves swimming", cards=[ECARDS[1]]), "One card is not a carousel; leave it out."),
        (ONE_CARD.format(ecard(*ECARDS[0])), "Keep the card to the facts that help a family choose.",
         ONE_CARD.format(ecard("Storytelling picnic with songs, crafts and a walk for all ages", "Rideau Hall grounds, Sussex Drive entrance, Ottawa",
                               "12:00 PM – 1:30 PM · 4 min drive · Free", "outdoors", 92, True)),
         "Long text is cut off. Details belong on the listing."),
    ],
    "code": CAROUSEL_CODE,
    "classes": [(".browse / __title / __sub / __rows / __end", "The section on Today that holds the carousels."),
                (".carousel", "One carousel."), (".carousel--today", "The header of a row on Today."), (".carousel--wide", "Large cards."),
                (".carousel__head / __title / __note / __tools", "Heading row."), (".carousel__all", "All link."),
                (".carousel__nav / __btn", "Scroll buttons."), (".carousel__track", "The scrolling list."),
                (".carousel__more / __more-icon", "The See all card."),
                (".event-card", 'The <a href="event-card.html">event card</a>, documented on its own page.'),
                (".carousel-film / .carousel-place", 'The <a href="carousel-film.html">film</a> and <a href="carousel-place.html">restaurant</a> cards, on their own pages.'),
                (".event-grid", "The See all grid."), (".back-link", "The way back above a See all page.")],
    "sources": ["pages/today/default", "pages/today/no-saved", "pages/today/no-weekend", "pages/today/carousels-loading", "pages/today-carousel/default",
                "pages/today-carousel/saved", "pages/today-carousel/two-of-you", "pages/today-carousel/weekend", "pages/today/mixed",
                "pages/today-carousel/mixed", "pages/admin-carousel/default"],
    "drift": "the design hides the scroll buttons below 768px and so do we; its hover zoom is kept, and its Tailwind sizes became the carousel tokens.",
}


COMPONENTS = [brand_mark, app_shell, onboarding_shell, welcome_screen, option_card, chip_group, add_button, danger_link,
              status_pill, pick_card, pick_summary, next_card_spec, confidence_meter, day_list, day_panel, coming_up,
              outing_list, plan_row, row_link, oggio_score, score_breakdown,
              event_carousel]

# The anatomy frame centres its content; give block-level figures the full width so callouts line up.
for _c in COMPONENTS:
    if _c["slug"] not in ("brand-mark", "confidence-meter", "danger-link", "oggio-score"):
        _c["anatomy"]["figure"] = f'<div style="width: 100%">{_c["anatomy"]["figure"]}</div>'
