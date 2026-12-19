"""Pattern pages: how Oggio's components combine to do a job."""
from kit import icon, art, confidence, wordmark
from mockparts import part

CHECK = icon("check", "icon chip__check")
X = icon("x")
PENCIL = icon("pencil")
TRASH = icon("trash")
INFO = icon("info")
OK = icon("check-circle")
ALERT = icon("alert-circle")
ALERT_LG = icon("alert-circle", "icon icon--lg")
WARN = icon("alert-triangle")
SPIN = icon("loader", "icon spin")
CLOCK = icon("clock")


def link(slug, text):
    return f'<a href="../components/{slug}.html">{text}</a>'


def ex(markup, caption=""):
    """A live example on the canvas. pattern_page() fills {n}."""
    cap = f'<div class="ds-example__caption"><span>{caption}</span></div>' if caption else ""
    return ('<div class="ds-example"><div class="ds-example__canvas ds-example__canvas--canvas">'
            f'<div class="ds-block">{markup}</div></div>{cap}</div>')


def contain(markup, height="20rem", caption=""):
    """For fixed or full-height specimens."""
    cap = f'<div class="ds-example__caption"><span>{caption}</span></div>' if caption else ""
    return f'<div class="ds-example"><div class="ds-contain ds-force" style="height: {height}">{markup}</div>{cap}</div>'


def block(markup):
    return f'<div class="ds-block">{markup}</div>'


def table(heads, rows):
    head = "".join(f'<th scope="col">{h}</th>' for h in heads)
    body = "".join("<tr>" + "".join(f"<td>{c}</td>" for c in r) + "</tr>" for r in rows)
    return f'<div class="ds-table-wrap"><table class="ds-table"><thead><tr>{head}</tr></thead><tbody>{body}</tbody></table></div>'


def btn(label, cls="", attrs=""):
    return f'<button class="btn {cls}" type="button" {attrs}>{label}</button>'


def field(key, label, value="", error="", attrs=""):
    fid = key + "-{n}"
    bad = f' aria-invalid="true" aria-describedby="{fid}-error"' if error else ""
    msg = f'<span class="field__error" id="{fid}-error">{ALERT}{error}</span>' if error else ""
    return (f'<div class="field"><label class="field__label" for="{fid}">{label}</label>'
            f'<input class="input" id="{fid}" type="text" value="{value}" autocomplete="off"{bad} {attrs}>{msg}</div>')


def alert(title, text="", cls=""):
    """One sentence is one line; with a second one, the first is a heading."""
    body = f'<p class="alert__title">{title}</p><p>{text}</p>' if text else f"<p>{title}</p>"
    return f'<div class="alert alert--danger {cls}">{ALERT}<div class="alert__body">{body}</div></div>'

def toast(tone, ic, text, action=""):
    act = f'<button class="toast__action" type="button">{action}</button>' if action else ""
    return (f'<div class="toast toast--{tone}">{ic}<div class="toast__body"><p class="toast__text">{text}</p></div>{act}'
            f'<button class="close" type="button" aria-label="Dismiss">{X}</button></div>')


def plan_row(day, time, until, title, who, place):
    return (f'<li class="plan-row"><span class="plan-row__when" aria-hidden="true"><span class="plan-row__day">{day}</span>'
            f'<span class="plan-row__time">{time}</span></span><div class="plan-row__body"><p class="plan-row__title truncate">{title}</p>'
            f'<p class="plan-row__meta"><span>{who}</span><span>{CLOCK}<span class="visually-hidden">{day}, </span>{time} – {until}</span>'
            f'<span class="truncate">{place}</span></p></div>'
            f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Change {title}">{PENCIL}</button></li>')


def day(name, date, pick, level="", after=""):
    cls = "day day--today" if name == "Today" else "day" if pick else "day day--none"
    if pick:
        body = f'<span class="day__pick">{pick}</span>'
    else:
        body = '<span class="day__pick day__pick--none">A day at home</span><span class="day__note">Nothing fits yet</span>'
    tags = (confidence(level) if level else "") + (f'<span class="tag">{after}</span>' if after else "")
    more = f'<span class="day__more"><a href="#">View outings<span class="sr-only"> for {name}, {date}</span></a></span>'
    tags = f'<div class="day__foot"><span class="day__tags">{tags}</span>{more}</div>' if tags else ""
    return (f'<li class="{cls}"><div><span class="day__name">{name}</span><span class="day__date">{date}</span></div>'
            f'<div class="day__body">{body}{tags}</div></li>')


def dialog(key, title, desc, footer, top="", body="", sm=True, role="alertdialog", stack=False):
    size = " dialog__panel--sm" if sm else ""
    foot = " dialog__footer--stack" if stack else ""
    tid, did = f"dt-{key}-{{n}}", f"dd-{key}-{{n}}"
    described = f' aria-describedby="{did}"' if desc else ""
    text = f'<p class="dialog__desc" id="{did}">{desc}</p>' if desc else ""
    return (f'<div class="backdrop"></div><div class="dialog" role="{role}" aria-labelledby="{tid}"{described}>'
            f'<div class="dialog__panel{size}"><div class="dialog__header"><h4 class="dialog__title" id="{tid}">{title}</h4>'
            f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close">{X}</button></div>'
            f'<div class="dialog__body">{top}{text}{body}</div><div class="dialog__footer{foot}">{footer}</div></div></div>')


ROWS = ('<ul class="rows">'
        + plan_row("Tue", "16:00", "17:00", "Swimming", "Leo", "Plant Recreation Centre")
        + plan_row("Sat", "09:00", "10:00", "Ballet", "Ada", "Studio Mouvement, New Edinburgh")
        + "</ul>")

DAYS = ('<ol class="days">'
        + day("Today", "Sat 13", "Animal tales storytime, Rockcliffe Park branch", "verified", "After Ballet")
        + day("Tomorrow", "Sun 14", "Sunday songs and stories, Vanier branch", "likely", "After Mass")
        + day("Monday", "Mon 15", "")
        + "</ol>")

SIDE_NAV = "".join(
    f'<a href="#"{cur}>{icon(ic)}{label}</a>' for label, ic, cur in
    (("Today", "home", ""), ("Ahead", "calendar", ""), ("Plans", "repeat", ' aria-current="page"'), ("Household", "users", "")))
BOTTOM_NAV = "".join(
    f'<li><a href="#"{cur}>{icon(ic)}{label}</a></li>' for label, ic, cur in
    (("Today", "home", ' aria-current="page"'), ("Ahead", "calendar", ""), ("Plans", "repeat", ""), ("Household", "users", "")))

SKELETON_ROW = ('<li class="plan-row"><span class="skeleton skeleton--row" style="width: var(--space-14)"></span>'
                '<span class="plan-row__body"><span class="skeleton skeleton--text" style="width: 40%"></span>'
                '<span class="skeleton skeleton--text" style="width: 70%"></span></span></li>')


def empty_card(title, text, action=""):
    return (f'<div class="empty-card"><h4 class="empty-card__title">{title}</h4><p>{text}</p>'
            f'{btn(action) if action else ""}</div>')


def page_error(title, text, actions):
    return (f'<div class="page-error"><span class="page-error__icon">{ALERT_LG}</span>'
            f'<h4 class="page-error__title">{title}</h4><p>{text}</p><div class="cluster">{actions}</div></div>')


# ------------------------------------------------------------------- forms ----
FORMS = {
    "slug": "forms",
    "name": "Forms",
    "lead": "One group of related questions at a time in setup, one short sheet for a plan. Validation on submit, answers never lost. Changing an answer clears its error.",
    "overview": "<p>Oggio has two kinds of form. <b>Setup</b> asks the related questions together on one screen (seven at most) inside the "
                f"{link('onboarding-shell', 'onboarding shell')}. The <b>plan form</b> is a short form in a {link('dialog', 'sheet')}, or, in setup from XL, a {link('plan-pane', 'pane')} beside the saved plans. "
                "Both use the same fields, the same error messages and the same rule: whatever goes wrong, the answer stays as typed.</p>",
    "when": table(["Need", "Use"], [
        ["One decision, a few fixed answers", f"{link('option-card', 'Option cards')} (radio)"],
        ["Any number from a set", f"{link('chip-group', 'Chip group')}"],
        ["Free text, a name or an age", f"{link('text-field', 'Text field')} with a visible {link('form-field', 'label')}"],
        ["Several related fields edited together", f"A form in a {link('dialog', 'dialog')}"],
    ]),
    "structure": "<p>Question, lead, fields, then one primary button. In setup the button sits in a sticky bar; in a dialog it sits in the footer.</p>"
                 + ex('<p class="question">First, who’s this for?</p><p class="lead question-lead">We’ll use your name to shape every pick.</p>'
                      '<form class="question-body stack">' + field("fname", "Your first name", "Maya")
                      + '<fieldset><legend>Who goes</legend><div class="chip-group">'
                      + "".join(f'<label class="chip"><input type="checkbox" name="who"{c}>{CHECK}{p}</label>'
                                for p, c in (("Maya", " checked"), ("Luca", ""), ("Leo", ""), ("Ada", "")))
                      + '</div></fieldset><div class="onboard__bar">' + btn("Continue", "btn--primary btn--lg")
                      + '<p class="onboard__live" role="status">3 interests picked for Luca</p></div></form>'),
    "states": "<h3>Invalid field</h3><p>Nothing is validated while typing. On Continue, a bad value gets <code>aria-invalid</code> and a message "
              "under the field, linked with <code>aria-describedby</code>.</p>"
              + ex(field("age", "Age in years", "18", "Enter an age from 0 to 17."))
              + "<h3>Invalid step</h3><p>When no single text field is at fault (nothing chosen), a summary alert sits above the question and takes focus.</p>"
              + ex(alert("Choose an option.", cls="form-summary"))
              + "<h3>Save failed</h3><p>The same place, saying the answer is kept. Continue retries.</p>"
              + ex(alert("Couldn’t save. Please try again.", "Your answer is still here.", "form-summary"))
              + "<h3>Submitting</h3><p>The button is busy and disabled and fields are read-only, so a second press sends nothing.</p>"
              + ex(field("busy", "Your first name", "Maya", attrs="readonly") + '<div class="form-actions">'
                   + btn("Saving…", "btn--primary", 'aria-busy="true" disabled') + "</div>")
              + "<h3>Not ready</h3><p>Where an empty form cannot mean anything (no plan name, no place), the primary stays disabled until it can.</p>"
              + ex('<div class="form-actions">' + btn("Add plan", "btn--primary", "disabled") + "</div>"),
    "responsive": [
        "Below 48rem the setup button is full width in a sticky bottom bar; from 48rem it sits at the end of the bar.",
        "Option cards stack in one column and pair up from 36rem.",
        "The plan editor is a bottom sheet on phones and a centred dialog from 48rem.",
    ],
    "accessibility": "<ul><li>Every control has a visible label or a <code>legend</code>; placeholders are examples only.</li>"
                     "<li>Errors are announced (<code>role=\"alert\"</code> in the mocks) and are never colour alone: icon and text.</li>"
                     "<li>Move focus to the step summary, or to the first invalid field, after a failed submit.</li>"
                     "<li>Use <code>autocomplete</code> where it applies (<code>given-name</code>, <code>postal-code</code>) and <code>inputmode=\"numeric\"</code> for ages.</li></ul>",
    "content": [
        "Ask a question as a question: “How old is Leo?”",
        "An error says how to fix it: “Enter an age from 0 to 17.”",
        "The busy label names the work: “Saving…”, “Adding plan…”.",
    ],
    "dos": [
        (block(field("do", "Age in years", "18", "Enter an age from 0 to 17.")), "Keep the value and say what is allowed.",
         block(field("dont", "Age in years", "", "Invalid input.")), "Clear the field and report a code-like error."),
        (block(btn("Saving…", "btn--primary", 'aria-busy="true" disabled')), "Lock the button while saving.",
         block(btn("Continue", "btn--primary") + " " + btn("Continue", "btn--primary")), "Leave a second press able to send again."),
    ],
    "sources": ["pages/setup-about/default", "pages/setup-about/invalid", "pages/setup-about/error", "pages/setup-about/submitting",
                "pages/setup-about/invalid", "pages/setup-partner/invalid", "dialogs/plan-editor/invalid"],
}

# ---------------------------------------------------------------- feedback ----
FEEDBACK = {
    "slug": "feedback",
    "name": "Feedback and loading",
    "lead": "Say what is happening next to where it happens: skeletons while reading, a busy button while writing, a toast once it is done.",
    "overview": "<p>Every action gets one answer, in one place. Skeletons stand in for content being fetched, a busy button stands for a write "
                "in flight, and the result appears as a toast on success or an alert where the work failed.</p>",
    "when": table(["Moment", "Use"], [
        ["Page content loading", f"{link('skeleton', 'Skeleton')} shaped like the content, plus one {link('inline-message', 'status line')}"],
        ["A write in flight", f"Busy {link('button', 'button')} with an -ing label"],
        ["It worked and the page changed", f"{link('toast', 'Toast')}"],
        ["It failed and the form is open", f"{link('alert', 'Alert')} above the form or in the dialog"],
        ["The page could not load", f"{link('error-page', 'Page error')}"],
        ["A lasting fact about this view", f"{link('status-pill', 'Status pill')} or {link('inline-message', 'hint')}"],
    ]),
    "structure": "<p>A loading view keeps the real page heading and replaces only what is unknown.</p>"
                 + ex('<p class="page-title">Every week</p><p class="page-sub">Picks always leave room for these.</p>'
                      f'<ul class="rows" aria-hidden="true">{SKELETON_ROW * 2}</ul><p class="hint">{SPIN}Loading your plans…</p>'),
    "states": "<h3>Write in flight</h3>"
              + ex('<div class="cluster">' + btn("Keep it", attrs="disabled") + btn("Remove plan", "btn--danger", 'aria-busy="true" disabled') + "</div>")
              + "<h3>Done</h3><p>Removing a plan offers Undo on the toast.</p>"
              + ex(toast("success", OK, "Swimming removed. Picks can use that time again.", "Undo"))
              + "<h3>Failed</h3>"
              + ex(alert("Couldn't update your plans. Please try again.", "Your plan is still here."))
              + "<h3>Degraded</h3><p>An optional feature gave up and the standard result stands.</p>"
              + ex(toast("warning", WARN, "Local wording is unavailable."))
              + "<h3>Confirmed in place</h3>"
              + ex(f'<p class="status-pill">{OK}Found you near Ottawa</p>')
              + "<h3>File uploads in Oggio Admin</h3><p>Each file keeps its own result. A batch carries on after one file fails.</p>"
              + table(["Result", "Show", "Announce"], [
                  ["File not suitable", "What to choose instead, and Remove", "File name and reason"],
                  ["Uploading", "A progress bar named for the file", "Nothing"],
                  ["Added", "Added, with a check icon", "File name and “added”"],
                  ["Not accepted by the server", "The reason, Retry and Remove", "File name and reason"],
              ])
              + "<p>Add each result to one <code>role=\"log\"</code> region so it is read once. Retry sends only its own file and keeps focus "
                "if it fails again.</p>"
              + "<h3>Sign-in in Oggio Admin</h3><p>The Google button stays in one place. The message below it explains what happened.</p>"
              + table(["State", "Action", "Message"], [
                  ["Checking the session", "Continue with Google, disabled", "None"],
                  ["Waiting for Google", "Busy button: Waiting for Google…", "None"],
                  ["Google failed", "Continue with Google", "Danger alert: try again"],
                  ["Session ended or signed out", "Continue with Google", "Info alert, or a toast after signing out"],
                  ["Account not invited", "Use another Google account", "The heading and text name the account"],
                  ["Session check failed", "Try again", "Danger alert"],
                  ["Google not set up", "Continue with Google, disabled", "Warning alert: contact the team"],
              ]),
    "responsive": [
        "Skeletons follow the content layout, so the Today side column is skeletoned only from 48rem, where it shows.",
        "Toasts span the width on phones, 96px above the bottom plus the safe area, clear of the tabs; from 48rem they are centred and capped.",
        "Leave room to scroll the last action clear of an open toast, so keyboard focus is never under it.",
    ],
    "accessibility": "<ul><li>Hide skeletons with <code>aria-hidden</code> and give the wait one <code>role=\"status\"</code> line.</li>"
                     "<li>Toasts are announced politely; failures use <code>role=\"alert\"</code>.</li>"
                     "<li>A busy button uses <code>aria-busy</code> and <code>disabled</code>. Its label is visually replaced by the spinner but stays its name.</li>"
                     "<li>Reduced motion stops the shimmer.</li></ul>",
    "content": [
        "Status lines say what is being done: “Checking this morning’s listings…”.",
        "Success says the effect: “Plan added. Picks now work around Ballet.”",
        "Failure says what is still safe: “Swimming is still saved.”",
    ],
    "dos": [
        (block(f'<p class="hint">{SPIN}Loading your answers…</p>'), "Name what is loading.",
         block('<span class="spinner spinner--lg" role="img" aria-label="Loading"></span>'), "Show a bare spinner over a whole page."),
        (block(alert("Couldn’t delete. Please try again.", "Nothing was erased.")), "Keep a failure where the action is until it is dealt with.",
         block(toast("danger", ALERT, "Error.")), "Put a failure in a message that disappears."),
    ],
    "sources": ["pages/today/loading", "pages/plans/loading", "pages/household/loading", "dialogs/remove-plan/busy",
                "dialogs/remove-plan/failed", "notifications/plan-toast/with-action", "notifications/today-toast/warning",
                "pages/admin-sign-in/default", "pages/admin-sign-in/denied",
                "dialogs/admin-upload/uploading", "dialogs/admin-upload/mixed",
                "pages/admin-import/uploading", "pages/admin-import/checking", "pages/admin-import/submitting", "dialogs/admin-import-undo/busy"],
}

# ------------------------------------------------------------ empty states ----
EMPTY = {
    "slug": "empty-states",
    "name": "Empty and error states",
    "lead": "Nothing to show is a normal day, not a failure. A failure says what is safe and how to try again.",
    "overview": "<p>Keep the two apart. An <b>empty</b> view is calm, explains why and may offer a next step. "
                "An <b>error</b> view is marked with the danger icon and always offers Try again.</p>",
    "when": table(["Situation", "Use"], [
        ["A list or range with nothing in it", "An empty card (<code>.empty-card</code>) with one action"],
        ["Nothing worth doing today", "The quiet day (<code>.quiet-day</code>): a sentence, what was checked, what looks good next"],
        ["One day with no pick in a list", "A muted row: “A day at home”"],
        ["A page failed to load", f"{link('error-page', 'Page error')}"],
        ["The whole app failed to load", f"The unavailable page, on the {link('welcome-screen', 'welcome layout')}"],
    ]) + f"<p>The centred {link('empty-state', 'empty state')} is in the core set; no mock uses it yet.</p>",
    "structure": "<p>The page heading and its primary action stay; the empty card takes the list’s place. The card has a button only when the heading does not already offer the same one.</p>"
                 + ex('<div class="page-head"><div><p class="page-title">Every week</p><p class="page-sub">Picks always leave room for these.</p></div>'
                      + btn('Add<span class="visually-hidden"> a weekly plan</span>', "btn--primary") + "</div>"
                      + empty_card("No regular plans", "Add lessons, clubs or services and we’ll pick around them, travel included.")),
    "states": "<h3>Quiet day</h3>"
              + ex('<div class="quiet-day"><h4 class="page-title">Nothing worth going out for today.</h4>'
                   "<p>We checked 14 listings within a 25-minute drive. None suited Leo and Ada around Ada’s Ballet. A slow day at home is a fine plan, Maya.</p>"
                   '<a class="next-card" href="#">' + art("art--thumb art--sm", "leaf")
                   + '<span class="next-card__text"><span class="next-card__kicker">Tomorrow looks good</span>'
                   '<span class="next-card__title truncate">Sunday songs and stories</span></span></a></div>')
              + "<h3>Empty range</h3>"
              + ex(empty_card("Nothing nearby fits yet", "No event near you suits your family in the next 7 days. We look for new ones "
                                                         "every morning. You can also search everything in your area.", "Find events"))
              + "<h3>Page error</h3>"
              + ex(page_error("We couldn’t check today’s plans.", "Your household is safe. Usually this is a connection blip.",
                              btn("Try again", "btn--primary") + '<a class="btn" href="#">See the week ahead</a>')),
    "responsive": [
        "Empty cards and errors keep the content column width; their actions wrap.",
        "The unavailable page is a single full-height column.",
    ],
    "accessibility": "<ul><li>Page errors use <code>role=\"alert\"</code>; empty states are ordinary content.</li>"
                     "<li>Illustrations and icons are <code>aria-hidden</code>; the heading carries the meaning.</li>"
                     "<li>Keep a heading in the outline so the view can be found.</li></ul>",
    "content": [
        "Empty: what is not there, why, what next.",
        "Error: what failed, what is safe, Try again.",
        "Never invent a filler pick and never blame the person.",
    ],
    "dos": [
        (block(empty_card("No regular plans", "Add lessons or clubs and we’ll pick around them.", "Add a plan")), "Explain and offer the next step.",
         block(empty_card("No data", "There are 0 items.", "OK")), "State a count and offer a dead end."),
        (block(page_error("Couldn’t load your answers.", "Nothing has changed.", btn("Try again", "btn--primary"))), "Say what is safe and offer a retry.",
         block(page_error("Something went wrong.", "Request failed with status 500.", "")), "Show a status code with no way forward."),
    ],
    "sources": ["pages/today/empty", "pages/plans/empty", "pages/ahead/empty", "pages/today/error", "pages/plans/error",
                "pages/household/error", "pages/unavailable/default",
                "pages/admin-import/empty", "pages/admin-import/preview-empty", "pages/admin-import/no-results"],
}

# -------------------------------------------------------------- navigation ----
NAVIGATION = {
    "slug": "navigation",
    "name": "Navigation and page structure",
    "lead": "Four destinations, a rail on wide screens and tabs on phones. Setup is a straight line with Back.",
    "overview": "<p>The app has four places: <b>Today</b>, <b>Ahead</b>, <b>Plans</b> and <b>Household</b>. Setup sits outside that shell and "
                "moves one group at a time. A family that has signed in also has an avatar entry to My Account, which is not a tab. There are no breadcrumbs, sub-tabs or pagination in the mocks.</p>",
    "when": table(["Need", "Use"], [
        ["Move between the four places", f"{link('top-navigation', 'Top navigation')} from 48rem, {link('bottom-navigation', 'bottom tabs')} below"],
        ["Reach My Account (signed in only)", f"{link('account-entry', 'Account entry')}: avatar at the end of the top navigation. It is not a tab."],
        ["Switch the range of one view", f"{link('segmented-control', 'Segmented control')} of links"],
        ["Edit one household answer", f"A {link('row-link', 'row link')} to that setup question"],
        ["Step through setup", f"{link('onboarding-shell', 'Onboarding shell')}: Back, progress, {link('stepper', 'step list')}"],
        ["A short task over a page", f"{link('dialog', 'Dialog')}, not a new page"],
    ]),
    "structure": "<p>Skip link, navigation, then one main region: page title, optional subtitle and page action, content.</p>"
                 + contain('<div class="app adm"><div class="app__side"><div class="app__brand">' + wordmark("lg") + "</div>"
                           f'<nav class="side-nav" aria-label="Example rail">{SIDE_NAV}</nav>'
                           '<p class="app__household">Maya’s household · Ottawa</p></div>'
                           '<div class="app__body"><div class="app__main"><div class="page"><div class="page-head"><div>'
                           '<p class="page-title">Every week</p><p class="page-sub">Picks always leave room for these.</p></div>'
                           + btn('Add<span class="visually-hidden"> a weekly plan</span>', "btn--primary")
                           + f"</div>{ROWS}</div></div></div></div>", "28rem", "The Oggio Admin shell from 48rem; the family app uses the top navigation instead")
                 + "<h3>Oggio Admin</h3><p>Admin uses the same shell with three destinations: <b>Events</b>, <b>Home page</b> and <b>Admins</b>. "
                   "Image details keep Events current. An account button replaces the household line.</p>"
                 + table(["Part", "Below 48rem", "From 48rem"], [
                     ["Destinations", "Bottom tabs", "Top navigation (family app), side rail (Admin)"],
                     ["Account button", "Avatar in the header", "Avatar at the end of the top navigation (family app); avatar, name and email at the foot of the rail (Admin)"],
                     ["Account panel", "Email, appearance and Sign out", "Email and Sign out"],
                     [f"{link('appearance-switch', 'Appearance')}", "In the account panel", "In the rail, above the account button"],
                 ]),
    "states": "<h3>Phone tabs</h3>"
              + contain(f'<div class="app__top">{wordmark()}<span class="app__date">Saturday 13 June</span></div>'
                        f'<nav class="bottom-nav" aria-label="Example tabs"><ul>{BOTTOM_NAV}</ul></nav>', "12rem",
                        "The current place has <code>aria-current=\"page\"</code> and a heavier icon")
              + "<h3>Range switch</h3>"
              + ex('<div class="range-bar"><nav class="seg" aria-label="Range"><a class="seg__item" href="#" aria-current="page">Next 7 days</a>'
                   '<a class="seg__item" href="#">Next 30 days</a></nav>' + btn(f"{INFO}How sure?", "btn--ghost btn--sm") + "</div>")
              + "<h3>Setup</h3>"
              + ex('<div class="onboard__top"><a class="onboard__back" href="#" aria-label="Back to the previous question">'
                   + icon("arrow-left") + '<span class="onboard__word" aria-hidden="true">Back</span></a>'
                   '<div class="onboard__progress" role="progressbar" aria-label="Question 1 of 7" aria-valuenow="12.5" aria-valuemin="0" '
                   'aria-valuemax="100" style="--value: 12.5%"><span></span></div><span class="onboard__count" aria-hidden="true">1/7</span>'
                   '<button class="onboard__privacy" type="button" aria-label="Privacy">' + icon("shield") + '<span class="onboard__word">Privacy</span></button></div>'),
    "responsive": [
        "Below 48rem: top bar with the wordmark, content, fixed bottom tabs with room left under the content.",
        "From 48rem: the rail replaces both; it widens from 75rem.",
        "Setup shows a progress bar below 62rem, and the step list with a count from 62rem.",
        "Admin shows one appearance switch at every width.",
    ],
    "accessibility": "<ul><li>Each page starts with a skip link to <code>#main</code> and has one <code>h1</code> (hidden on the Today loading view).</li>"
                     "<li>Both navigations are labelled “Primary”; only the visible one is in the accessibility tree.</li>"
                     "<li>Current place is shown by shape, fill or stroke weight as well as colour, and by <code>aria-current</code>.</li>"
                     "<li>Setup questions take focus (<code>tabindex=\"-1\"</code>) when the step changes.</li>"
                     "<li>Escape closes the Admin account panel and returns focus to the account button.</li></ul>",
    "content": [
        "Destination names are one word and the same in rail and tabs.",
        "Page titles say what the view holds: “Coming up”, “Every week”, “Your household”.",
        "Back is named in full for assistive technology: “Back to the previous question”.",
    ],
    "dos": [
        (block(f'<nav class="side-nav" aria-label="Example, do">{SIDE_NAV}</nav>'), "Mark exactly one current place.",
         block('<nav class="side-nav" aria-label="Example, don’t">' + SIDE_NAV.replace(' aria-current="page"', "") + "</nav>"),
         "Leave the person to guess where they are."),
    ],
    "sources": ["pages/today/default", "pages/plans/default", "pages/ahead/default", "pages/ahead/month", "pages/household/default",
                "pages/setup-about/default"],
}

# ----------------------------------------------------------------- dialogs ----
KEEP = btn("Keep it") + btn("Remove plan", "btn--danger")
DIALOGS = {
    "slug": "dialogs",
    "name": "Dialogs and overlays",
    "lead": "A dialog for a short task or a confirmation: a bottom sheet on phones, centred from tablet up.",
    "overview": "<p>Oggio has four dialogs: the plan editor, Remove plan, Delete household and “How sure are we?”. Each sits over an inert page "
                "with a backdrop. Drawers, popovers and tooltips exist in the component set but the mocks do not use them.</p>",
    "when": table(["Need", "Use"], [
        ["Edit a small thing without leaving", f"{link('dialog', 'Dialog')} with a form"],
        ["Confirm something that removes data", "Alert dialog (<code>role=\"alertdialog\"</code>)"],
        ["Explain terms", "Dialog with one Got it button"],
        ["Report success", f"{link('toast', 'Toast')}, not a dialog"],
        ["A multi-step task", "Pages, as setup does"],
    ]) + "<p>One dialog at a time: Remove this plan leads from the editor to the confirmation, which replaces it.</p>"
       + "<h3>Confirm a public change</h3><p>Before Oggio Admin changes Welcome, the dialog shows the new photo and names both events: "
         "“Family print workshop becomes the first thing every visitor sees. It replaces Seashore safari.” Cancel comes first. "
         "The main button says Put it live.</p>"
       + "<h3>After the action</h3><p>Closing a dialog returns focus to the button that opened it. If the action removed that button, "
         "move focus to the result.</p>"
       + table(["In Oggio Admin", "Focus goes to"], [
           ["Alt text saved or cover changed", "That photo"],
           ["Photo deleted", "The next photo, or the event title if none remains"],
           ["Deletion undone", "The restored photo"],
           ["Undo refused, expired or dismissed", "The event title"],
           ["Member removed or invitation cancelled", "The Admins title"],
           ["Home page pick discarded or published", "The live choice in the list"],
           ["Dialog opened from a menu", "The button that opens the menu"],
           ["Work failed", "The button that started it"],
       ]),
    "structure": "<p>Header with title and Close, scrolling body, footer with actions. The safe action is focused first.</p>"
                 + contain(dialog("base", "Remove Swimming?", "Leo’s Tue 16:00 slot will be free for picks again.", KEEP), "20rem"),
    "states": "<h3>Busy</h3><p>Every button, including Close, is disabled and Escape waits.</p>"
              + contain(dialog("busy", "Remove Swimming?", "Leo’s Tue 16:00 slot will be free for picks again.",
                               btn("Keep it", attrs="disabled") + btn("Remove plan", "btn--danger", 'aria-busy="true" disabled'))
                        .replace('aria-label="Close"', 'aria-label="Close" disabled'), "20rem")
              + "<h3>Failed</h3><p>The dialog stays open with an alert above the text.</p>"
              + contain(dialog("failed", "Remove Swimming?", "Leo’s Tue 16:00 slot will be free for picks again.", KEEP,
                               top=alert("Couldn't update your plans. Please try again.", "Swimming is still saved.")), "24rem")
              + "<h3>Explainer</h3>"
              + contain(dialog("sure", "How sure are we?", "Picks firm up as the day gets closer.", btn("Got it", "btn--primary btn--lg"),
                               body='<ul class="explain">' + "".join(
                                   f"<li>{confidence(level)}<span>{text}</span></li>" for level, text in (
                                       ("verified", "Checked again today."), ("likely", "Listed recently, not yet rechecked."),
                                       ("early", "Expect it to change."))) + "</ul>",
                               sm=False, role="dialog", stack=True), "24rem"),
    "responsive": [
        "Below 48rem the panel is a bottom sheet, up to 92% of the viewport height, with full-width footer buttons.",
        "From 48rem it is centred; footer buttons sit in a row, except stacked footers (plan editor, explainer).",
        "The body scrolls; the footer stays visible.",
    ],
    "accessibility": "<ul><li><code>aria-modal=\"true\"</code>, labelled by the title and described by the text; the page beneath is <code>inert</code>.</li>"
                     "<li>Escape and Close dismiss, except while busy.</li>"
                     "<li>In the app, trap focus in the dialog and return it to the trigger on close. Static mocks cannot show this.</li>"
                     "<li>Focus Keep it or Cancel first. The failed mocks focus the destructive button as a retry; take care that Enter is then destructive.</li></ul>",
    "content": [
        "Title a confirmation as a question naming the thing: “Remove Swimming?”",
        "Name the consequence, and say when it cannot be undone.",
        "The confirm button repeats the verb: “Delete everything”, never “OK”.",
    ],
    "dos": [
        (block('<div class="cluster cluster--end">' + KEEP + "</div>"), "Label both choices with what they do.",
         block('<div class="cluster cluster--end">' + btn("No") + btn("Yes", "btn--primary") + "</div>"), "Ask yes or no and style deletion as the happy path."),
        (block(btn(f"{TRASH}Delete everything", "btn--danger-quiet")), "Open a destructive confirmation with a quiet button.",
         block(btn(f"{TRASH}Delete everything", "btn--danger btn--lg btn--block")), "Make deletion the loudest thing on a page."),
    ],
    "sources": ["dialogs/plan-editor/default", "dialogs/plan-editor/busy", "dialogs/remove-plan/default", "dialogs/remove-plan/failed",
                "dialogs/delete-household/default", "dialogs/how-sure/default",
                "pages/admin-event-images/selected", "dialogs/admin-delete-image/cover", "notifications/admin-image-notice/deleted",
                "dialogs/admin-set-home/default", "dialogs/admin-set-home/failed",
                "dialogs/admin-override-score/invalid", "dialogs/admin-revert-score/default",
                "dialogs/admin-import-format/default", "dialogs/admin-import-undo/default", "dialogs/admin-import-undo/confirm", "dialogs/admin-import-undo/conflict"],
}

# ------------------------------------------------------------------ tables ----
def admin_event(title, venue, status):
    live = " adm-published" if status == "Published" else ""
    return (f'<li class="adm-row"><span class="adm-summary"><b>{title}</b><small>{venue}</small>'
            f'<span class="adm-compact">1 image · {status}</span></span>'
            f'<span class="adm-col"><b>1</b> image</span><span class="adm-col"><span class="adm-status{live}">{status}</span></span></li>')


def admin_member(name, email, role, seen, label=""):
    return (f'<li class="adm-member"><div class="adm-identity"><span class="adm-avatar" aria-hidden="true">{"".join(w[0] for w in name.split())}</span><div><b>{name}</b><small>{email}</small></div></div>'
            f'<span>{role}</span><small>{label}{seen}</small></li>')


# Admin rows live in admin.css, which the other examples do not need.
ADMIN_ROWS = ('<link rel="stylesheet" href="../assets/admin.css"><div class="adm"><ul role="list">'
              + admin_event("Seashore safari", "Sat 13 Jun · Hove Lagoon", "Published")
              + admin_event("Storytime", "Sat 13 Jun · Jubilee Library", "Draft")
              + '</ul><ul role="list">'
              + admin_member("Tom Okafor", "tom@example.org", "Editor", "Yesterday", '<span class="adm-last">Last signed in: </span>')
              + admin_member("Pat Taylor", "pat@example.org", "Invited", "Invited 1 Jun")
              + "</ul></div>")

TABLES = {
    "slug": "tables",
    "name": "Data tables and lists",
    "lead": "Oggio shows its data as lists: plan rows by week, a card per day ahead, and event and member rows in Admin.",
    "overview": "<p>The family app has no data table. A family has a handful of plans and at most 30, so rows beat columns: no sorting, filtering, "
                "selection or pagination.</p>"
                "<p>The one long list is Find outings, which can hold hundreds of matches. It is a "
                f"{link('outing-list', 'virtually scrolled outing list')}: one list to the last match, never a Show more button or pages.</p>"
                "<p>Oggio Admin lists events and members as rows that gain columns on wide screens. Narrow rows keep every field.</p>"
                "<p>Admin Events can hold thousands of events. It is one virtually scrolled list as well: “412 of 1,240” above it in "
                "<code>.adm-listhead</code>, only the rows near the screen in the page, and an <code>aria-hidden</code> "
                "<code>.adm-spacer</code> keeping the height of the rest. See the <a href=\"../../mocks/pages/admin-events/scrolled.html\">scrolled mock</a>.</p>",
    "when": table(["Data", "Use"], [
        ["Weekly plans", f"{link('plan-row', 'Plan rows')}, ordered by day then time"],
        ["The next 7 days", f"{link('day-list', 'Day list')}"],
        ["The next 30 days", f"{link('date-picker', 'Month grid')} with a {link('day-panel', 'day panel')}"],
        ["Household answers", f"{link('row-link', 'Row links')}"],
        ["Search results, possibly hundreds", f"{link('outing-list', 'Outing list')}, virtually scrolled"],
        ["Events and members in Oggio Admin", "Admin rows, below"],
        ["Events in Oggio Admin, possibly thousands", "Admin rows, virtually scrolled, with the count above"],
        ["A comparison across several columns", f"{link('table', 'Table')} (core set, unused)"],
    ]),
    "structure": "<h3>Plan rows</h3>" + ex(ROWS) + "<h3>Day list</h3>" + ex(DAYS)
                 + "<h3>Admin rows</h3><p>An event always says Published or Draft. A member always shows a last sign-in or invitation time. "
                   "Resize the window to compare the stacked and column layouts.</p>" + ex(ADMIN_ROWS),
    "states": "<h3>Loading</h3>" + ex(f'<ul class="rows" aria-hidden="true">{SKELETON_ROW * 2}</ul><p class="hint">{SPIN}Loading your plans…</p>')
              + "<h3>Empty</h3>" + ex(empty_card("No regular plans", "Add lessons, clubs or services and we’ll pick around them."))
              + "<h3>At the limit</h3><p>Add is disabled and the reason is written beside it.</p>"
              + ex(btn("Add", "btn--primary", 'disabled aria-describedby="limit-{n}"')
                   + '<p class="hint" id="limit-{n}">You can keep up to 30 weekly plans.</p>'),
    "responsive": [
        "Rows keep one layout at every width; long titles and places truncate.",
        "Each day is a card: a fixed day column beside the pick on phones, the day above the pick from MD. Confidence and tags wrap.",
        "Admin rows move status and time under the title on narrow screens. Never hide a field that the wide columns show.",
        "A time without its column heading carries a label: “Last signed in: Yesterday”.",
        "A virtually scrolled list measures its rows again when the width changes, so the reserved height follows the new layout.",
        "The month view puts the chosen day beside the grid from 62rem and below it otherwise.",
    ],
    "accessibility": "<ul><li>Use real lists: <code>ul</code> for plans, <code>ol</code> for days.</li>"
                     "<li>The day and time tile is <code>aria-hidden</code>; the meta line repeats it with the full day name in the mocks "
                     "(shortened to the tile’s day in these examples).</li>"
                     "<li>Each row’s button is named for its row: “Change Ballet”.</li>"
                     "<li>A virtually scrolled row gives its place with <code>aria-posinset</code> and <code>aria-setsize</code> (“3 of 412”). "
                     "The row holding keyboard focus, and its neighbours, stay in the page, so Tab and Shift+Tab reach every row in order.</li>"
                     "<li>A truncated value needs its full text somewhere reachable; the mocks use <code>title</code>, which touch and keyboard users cannot open.</li></ul>",
    "content": [
        "Times in rows use the 24-hour clock with an en dash: 16:00 – 17:00.",
        "A day without a pick says “A day at home”, then “Nothing fits yet”.",
    ],
    "dos": [
        (block('<ol class="days">' + day("Monday", "Mon 15", "") + "</ol>"), "Keep every day in the list, even a quiet one.",
         block('<ol class="days">' + day("Sunday", "Sun 14", "Sunday songs and stories", "likely")
               + day("Tuesday", "Tue 16", "Lego builders", "likely") + "</ol>"), "Skip days, which reads as missing data."),
    ],
    "sources": ["pages/plans/default", "pages/plans/loading", "pages/plans/limit", "pages/ahead/default", "pages/ahead/month",
                "pages/household/default", "pages/admin-events/default", "pages/admin-events/review", "pages/admin-events/scrolled", "pages/admin-admins/default",
                "pages/admin-import/default", "pages/admin-import/errors"],
}

# ----------------------------------------------------------- notifications ----
NOTIFICATIONS = {
    "slug": "notifications",
    "name": "Notifications",
    "lead": "Toasts confirm what just happened. A banner slot is reserved for lasting conditions; no mock uses it yet.",
    "overview": "<p>Every notification in the mocks is a toast on Today or Plans. There is no notification centre and no push: with no accounts, "
                "messages only concern the screen in front of the person.</p>",
    "when": table(["Message", "Use"], [
        ["Result of an action, or a change since last visit", f"{link('toast', 'Toast')}"],
        ["A condition that stays true, such as being offline", f"{link('alert', 'Banner')} in <code>.banner-slot</code> (not yet mocked)"],
        ["A failure that blocks the task", f"{link('alert', 'Alert')} where the task is"],
        ["A decision is needed", f"{link('dialog', 'Dialog')}"],
    ]),
    "structure": "<p>One region at the foot of the screen holds the toasts, newest at the bottom. Each has a tone icon, one sentence, "
                 "at most one action and Dismiss.</p>"
                 + contain('<div class="toast-region">'
                           + toast("success", OK, "Swimming removed. Picks can use that time again.", "Undo")
                           + toast("success", OK, "Plan added. Picks now work around Swim team.", "See week") + "</div>", "20rem", "Stacked toasts"),
    "states": "<h3>Tones</h3>"
              + ex('<div class="stack stack--sm">' + toast("success", OK, "You’re all set, Maya. Here’s today.", "OK")
                   + toast("info", icon("repeat"), "Picks updated around your plans.", "See week")
                   + toast("warning", WARN, "Local wording is unavailable.") + "</div>")
              + "<p>The mocks have no danger toast: failures stay in place.</p>"
              + "<h3>Banner slot</h3><p>A proposed use of the reserved slot, shown with the warning alert.</p>"
              + ex('<div class="banner-slot"><div class="alert alert--warning"><div class="alert__body">'
                   '<p>You’re offline. Showing this morning’s picks.</p></div></div></div>'),
    "responsive": [
        "Phones: full width, above the bottom tabs.",
        "From 48rem: centred in the content area, past the rail, at a capped width.",
        "A banner spans the top of the content and sticks while scrolling.",
    ],
    "accessibility": "<ul><li>The region is <code>role=\"status\"</code> with <code>aria-live=\"polite\"</code> and does not take focus.</li>"
                     "<li>The mocks close a toast after 4.5 s without interaction, including Undo. That is short for WCAG 2.2.1 when the action "
                     "exists nowhere else: pause on hover and focus, and lengthen or keep toasts that carry an action.</li>"
                     "<li>Dismiss is an icon button named “Dismiss”.</li></ul>",
    "content": [
        "One or two short sentences: what happened and what it changes.",
        "Action labels are a word or two: Undo, See week, OK.",
    ],
    "dos": [
        (block(toast("success", OK, "Plan added. Picks now work around Ballet.", "See week")), "Say the effect and offer one next step.",
         block(toast("success", OK, "Success! The operation was completed successfully and your data has been saved.")), "Pad the message and say nothing."),
    ],
    "sources": ["notifications/today-toast/success", "notifications/today-toast/info", "notifications/today-toast/warning",
                "notifications/plan-toast/success", "notifications/plan-toast/with-action", "notifications/plan-toast/stacked",
                "notifications/admin-score-notice/success", "notifications/admin-score-notice/danger",
                "notifications/admin-import-feedback/success", "notifications/admin-import-feedback/stacked", "notifications/admin-import-feedback/persistent"],
}

# ----------------------------------------------------------------- content ----
CONTENT = {
    "slug": "content",
    "name": "Content and tone",
    "lead": "Warm, plain and honest: short sentences, real reasons, no filler and no hype.",
    "overview": "<p>Oggio talks like a neighbour who has checked the listings. It says what it found, why it fits and how sure it is.</p>",
    "when": "<p>Apply this to every string: titles, buttons, reasons, errors, toasts and empty states.</p>"
            + table(["Kind", "Formula", "Example"], [
                ["Reason", "Name loves interest, n-minute drive or walk away.", "Ada loves animals, a 6-minute drive away."],
                ["Error", "What failed. What is safe.", "Couldn’t delete. Please try again. Nothing was erased."],
                ["Empty", "What is not there, why, what next.", "Nothing fits yet. We check again every morning."],
                ["Button", "Verb plus object, sentence case.", "Add plan, See the listing, Delete everything"],
                ["Confidence", "One of three words.", "Verified, Likely, Early look"],
            ]),
    "structure": "<p>A pick shows the voice end to end: facts, title, place, reason, confidence, action.</p>"
                 + ex('<article class="pick"><p class="meta"><span><span class="visually-hidden">When: </span>11:00 AM – 11:45 AM</span>'
                      '<span><span class="visually-hidden">Travel: </span>6 min drive</span><span><span class="visually-hidden">Price: </span>Free</span></p>'
                      '<h4 class="pick__title">Animal tales storytime</h4><p class="pick__where">Rockcliffe Park branch, Ottawa Public Library</p>'
                      '<p class="why"><span>Ada loves animals, a 6-minute drive away. It starts after Ada’s Ballet.</span></p>'
                      f'<p class="verified">{OK}Verified today</p>'
                      '<a class="btn btn--primary btn--lg" href="#">See the listing<span class="visually-hidden"> for Animal tales storytime</span></a></article>'),
    "states": "<h3>Honest labels</h3><p>Anything less than certain, or not real, says so.</p>"
              + ex('<div class="cluster">' + confidence("verified") + confidence("likely") + confidence("early")
                   + f'<p class="verified verified--sample">{INFO}Sample only</p></div>'),
    "responsive": [
        "Copy is the same at every width; shorten the sentence rather than swapping it per breakpoint.",
        "Headings balance across lines and body text keeps a readable measure.",
    ],
    "accessibility": "<ul><li>Sentence case; uppercase only through the overline style, never typed.</li>"
                     "<li>Add hidden context where a short label is ambiguous: “Add<span class=\"visually-hidden\"> a weekly plan</span>”.</li>"
                     "<li>Say when a link opens a new tab.</li><li>Never rely on colour or an icon to carry a word’s meaning.</li></ul>",
    "content": [
        "Use first names and “your family”; avoid “users” and “data” except under “Your data”.",
        "Contractions are fine; use the curly apostrophe (’).",
        "Picks use h:mm AM – h:mm PM; rows and plans use the 24-hour clock. This difference comes from the mocks.",
        "Prices read “Free”, “$4” or “Check price”; travel reads “6 min drive” or “a 6-minute drive”.",
        "Dates read “Saturday 13 June”.",
    ],
    "dos": [
        (block('<p class="why"><span>Leo loves science, a 14-minute drive away.</span></p>'), "Give the real reason, with a name and a distance.",
         block('<p class="why"><span>You’ll absolutely love this amazing event!</span></p>'), "Sell the pick."),
        (block(btn("Add plan", "btn--primary")), "Name the action.",
         block(btn("SUBMIT", "btn--primary")), "Use shouting, generic labels."),
    ],
    "sources": ["pages/today/default", "pages/today/sample", "pages/today/empty", "pages/welcome/default", "dialogs/how-sure/default"],
}

# ---------------------------------------------------------------- browsing ----
from mockparts import part  # noqa: E402  specimens lifted from the built mocks

_T = "pages/today/default"
_BROWSE = (part(_T, "vibe") + part(_T, "carousel", 0) + part(_T, "chip-row", 1)
           + '<section class="browse browse--today" aria-label="Everything else on today"><div class="browse__rows">'
           + part(_T, "carousel", 1) + part(_T, "carousel", 2) + "</div></section>" + part(_T, "today-all"))
_GRID = '<ul class="event-grid">' + "".join(f"<li>{part('pages/today-carousel/default', 'event-card', i)}</li>" for i in range(5)) + "</ul>"
_SEE_ALL = (part("pages/today-carousel/default", "back-link") + '<p class="page-title">This afternoon</p>'
            '<p class="page-sub">Starts between noon and 5 · 34 events today</p>' + _GRID)

BROWSING = {
    "slug": "browsing",
    "name": "Browsing more events",
    "lead": "Under today's picks, everything else that is on: carousels to scan sideways, and a page for all of one.",
    "overview": "<p>The picks answer “what should we do today?”. The browse section answers “what else is on?”. It is second on the page and "
                "second to load, and it never competes with the picks: no reasons, no confidence, no primary button. The Oggio team decides the "
                "carousels and their order in Admin; nothing on Today says how a carousel was made.</p>",
    "when": table(["Need", "Use"], [
        ["One or two considered choices", f"{link('pick-strip', 'Pick strip')}"],
        ["A themed handful to scan", f"{link('event-carousel', 'Event carousel')} of {link('poster-card', 'poster cards')}"],
        ["The household's best of the week", f"The Top 10 row of ranked {link('poster-card', 'poster cards')}"],
        ["A vibe or a time of the week", f"{link('chip-row', 'Chip row')}"],
        ["Every event of one theme", "See all: the same cards in a grid"],
        ["A week or a month to plan", f"{link('outing-list', 'Outing list')} on Ahead"],
    ]),
    "structure": "<p>Under the picks and the line that names who they are for: \u201cPick your vibe\u201d and its chips, the Top 10 for the week, the \u201cWhen\u201d chips, "
                 "then the carousels in the team's order with no visible heading, count or closing line, then \u201cAll collections\u201d. Source credit shows once, under the carousels.</p>"
                 + "<h3>Films in theatres</h3><p>Place a date-only film row between the picks and carousels. It can stand alone. "
                   "Use a 48 × 72 decorative poster, wrapping title, Canadian certificate, runtime and opening date. "
                   "Keep one focusable link per row with a visible ring. Enter opens Film. Never imply travel, a showtime or a reservation. "
                   "Use Oggio title art and a provincial rating credit for reviewed releases. Link to the advisory from Film. Hide the group when no releases fit. The optional external search starts with an empty place.</p>"
                 + ex(part("pages/today/films", "film-list"), "A Canadian theatrical opening. The family picks the cinema.")
                 + ex(_BROWSE, "Browsing on Today: vibe, Top 10, When, then the carousels as poster rows.")
                 + "<h3>See all</h3><p>“See all” opens the carousel's page. Today stays the current tab. The back link "
                   "returns to the same place on Today, with focus on the link that was used.</p>"
                 + ex(_SEE_ALL, "Every event of one carousel, in its order."),
    "states": "<h3>Loading</h3><p>The picks are already on screen and usable. Placeholders hold the height of three carousels.</p>"
              + ex(part("pages/today/carousels-loading", "browse").replace('class="browse"', 'class="browse" style="margin-top: 0; padding-top: 0; border-top: 0"'))
              + "<h3>Failed</h3><p>Only the section fails. Try again repeats only its request.</p>"
              + ex(part("pages/today/carousels-error", "browse").replace('class="browse"', 'class="browse" style="margin-top: 0; padding-top: 0; border-top: 0"'))
              + "<h3>Nothing qualifies</h3><p>No heading and no empty state: Today shows the picks alone. The same holds on a quiet day and "
                "beside a sample pick.</p>"
              + "<h3>See all: loading, failed, nothing left</h3>"
              + ex(part("pages/today-carousel/loading", "event-grid"), "Placeholders in the same grid, in a region labelled “Finding events”.")
              + ex(part("pages/today-carousel/error", "page-error"), "The title stays; the retry does not reload the page.")
              + ex(part("pages/today-carousel/empty", "empty"), "A carousel that was paused, or has fewer than three events left."),
    "responsive": [
        "The section spans the full page width at every breakpoint, below the picks.",
        "Below 768px each track runs to both screen edges and about 2.2 posters show; there are no scroll buttons. 3.25 show from 576px and 5.25 from 992px.",
        "From 768px round chevrons sit over the edges that have more to scroll.",
        "See all: 2 columns, 3 from 576px, 4 from 992px, 5 from 1200px.",
        "With fifteen carousels at 320px and at 200% zoom nothing overlaps and only tracks scroll sideways.",
    ],
    "accessibility": "<ul><li>The section keeps a heading for screen readers only; each carousel is a region named by its own <code>h2</code>.</li>"
                     "<li>While loading, the placeholders are hidden and the group is labelled “Finding more for today” with <code>aria-busy</code>.</li>"
                     "<li>When the carousels arrive their count is announced once, politely. The picks above do not move.</li>"
                     "<li>The failure is <code>role=\"alert\"</code> and its button is the next stop after the picks.</li>"
                     "<li>No carousel moves by itself. Scroll buttons jump without animation when reduced motion is asked for.</li>"
                     "<li>Returning from See all restores the scroll position and puts focus on the “See all” link.</li></ul>",
    "content": [
        "Hidden heading: “Everything else on today”. Vibe heading: “Pick your vibe”. Top 10: “Top 10 for you this week”, “Ranked for your household”.",
        "Announced count: “38 more events within a 25-minute drive”, “1 more event within a 20-minute walk”. An event in two carousels counts once.",
        "Nothing left after the chips: “Nothing in our collections matches that yet.” with “Clear filters”.",
        "Loading label: “Finding more for today”. Failure: “We couldn’t load the rest of today.” and “Your picks above are fine.”",
        "See all: “34 events today”, “11 events this weekend” on the weekend row; when it is gone, “Nothing left here today.”",
        "Rows from the household’s own records: “Because you saved {event}”, “Just the two of you” with “Because you booked a sitter last Friday”. The heart on a poster saves an event.",
        "“Coming up this weekend” is the one row about other days: Saturday and Sunday, never today, left out on Sundays. Ahead keeps the forecast of one outing a day with its confidence.",
    ],
    "dos": [
        (block(part("pages/today/carousels-error", "empty")), "Fail the section and keep the picks.",
         block('<div class="page-error" role="alert"><p class="page-error__title">Something went wrong.</p>'
               '<p>We couldn’t load Today.</p>' + btn("Try again", "btn--primary") + "</div>"),
         "A full-page error for a secondary request hides picks that loaded fine."),
        (block(part("pages/today/no-match", "today-nomatch")), "Say when the chips leave nothing, and offer Clear filters.",
         block('<p class="browse__end"><span>Loading more…</span></p>'), "An empty space after a chip reads as broken."),
    ],
    "sources": ["pages/today/films", "pages/film/default", "pages/admin-film-feed/default", "pages/today/default", "pages/today/one", "pages/today/picks-only", "pages/today/carousels-loading", "pages/today/carousels-error", "pages/today/vibe", "pages/today/no-match",
                "pages/today-carousel/default", "pages/today-carousel/loading", "pages/today-carousel/error", "pages/today-carousel/empty"],
}

# ------------------------------------------------------------- importing ----
def imported(state, cls):
    """A part of an Admin import mock, inside the admin scope its styles need."""
    markup = part(f"pages/admin-import/{state}", cls).replace('href="#file"', 'href="#"')
    return ('<link rel="stylesheet" href="../assets/admin.css"><div class="adm ds-force" style="display: block; width: 100%">'
            f'<div class="imp">{markup}</div></div>')


def format_help():
    """The Format dialog's field list and example, lifted from its mock."""
    body = part("dialogs/admin-import-format/default", "dialog__body").replace('id="example"', 'id="example-{n}"')
    return f'<div class="ds-block">{body}</div>'


IMPORTS = {
    "slug": "imports",
    "name": "Importing events",
    "lead": "Bring a file of events into Oggio Admin: choose, check, preview, import, and undo if it was wrong.",
    "overview": "<p>Import events sits under Sources. Every file and row is accepted. Nothing is written until the admin has seen the preview, and a finished import "
                "can be undone for as long as its events are unchanged.</p>",
    "when": table(["Step", "Use"], [
        ["Choose a file and where events go", f"{link('file-upload', 'File upload')} and {link('import-checks', 'Import checks')}"],
        ["Upload, check, import", f"{link('import-progress', 'Import progress')}"],
        ["Review rows before writing", f"{link('import-table', 'Import table')} in the preview panel"],
        ["Report the outcome", f"{link('import-stats', 'Import stats')}, then a {link('toast', 'toast')}"],
        ["Find an earlier upload", f"Upload history, an {link('import-table', 'Import table')}"],
        ["Read the file format, or undo", f"{link('dialog', 'Dialog')}"],
    ]),
    "structure": "<h3>Choose</h3>" + ex(imported("default", "imp-grid"))
                 + "<h3>Preview</h3>" + ex(imported("preview", "imp-panel"))
                 + "<h3>Outcome</h3>" + ex(imported("success", "imp-panel")),
    "states": "<h3>Upload failed</h3>" + ex(imported("upload-failed", "imp-panel"))
              + "<h3>Nothing to read</h3><p>The file is accepted and kept. This is not an error.</p>" + ex(imported("unread", "imp-panel"))
              + "<h3>Cancelled part way</h3><p>What was written is counted, and the rest can be retried.</p>" + ex(imported("stopped", "imp-panel"))
              + "<h3>No history</h3>" + ex(imported("empty", "imp-list"))
              + "<h3>File format</h3><p>The body of the Format dialog: each field with its type and rule, then an example.</p>"
              + ex(format_help()),
    "responsive": [
        "From 992px the picker sits beside the checks list; below it they stack.",
        "Tables become stacked cards below 992px, with every value still labelled.",
        "Below 992px Admin swaps its side rail for bottom tabs on this page.",
    ],
    "accessibility": "<ul><li>Progress is a native <code>progress</code> with a polite percentage.</li>"
                     "<li>A failed step is <code>role=\"alert\"</code> and says what happened to the data.</li>"
                     "<li>Undo is confirmed in a dialog whose safe button, Keep it, takes focus.</li>"
                     "<li>Success toasts pause on hover or focus; errors stay until dismissed.</li></ul>",
    "content": [
        "Say the state of the data at every step: “nothing imported yet”, “Nothing was imported”, “4 events saved as drafts”.",
        "Name the file in panels, dialogs and row actions.",
        "Primary buttons carry the number and the result: “Import 12 events as drafts”.",
    ],
    "dos": [
        (block(btn("Import 12 events as drafts", "btn--primary")), "Say how many and where they go.",
         block(btn("Submit", "btn--primary")), "Hide what the button will write."),
    ],
    "sources": [f"pages/admin-import/{s}" for s in ("default", "uploading", "checking", "preview", "errors", "submitting", "success",
                                                   "stopped", "upload-failed", "import-failed", "unread", "empty")]
               + ["dialogs/admin-import-format/default", "dialogs/admin-import-undo/default", "notifications/admin-import-feedback/success"],
}

PATTERNS = [FORMS, FEEDBACK, EMPTY, NAVIGATION, DIALOGS, TABLES, NOTIFICATIONS, BROWSING, IMPORTS, CONTENT]
