"""Components extracted from the family sign-up and sign-in mocks: the Google button and the auth page.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")]
LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]


def block(markup):
    return f'<div class="ds-block ds-force">{markup}</div>'


def frame(markup, height="34rem"):
    return f'<div class="ds-contain ds-force" style="height: {height}">{markup}</div>'


# ------------------------------------------------------------ google button ----
G_DEFAULT = part("pages/sign-in/default", "btn--google")
G_BUSY = part("pages/sign-in/signing-in", "btn--google")
G_OFF = part("pages/sign-up/unconfigured", "btn--google")
G_STATE = G_DEFAULT.replace('<button class="btn btn--google btn--lg"', '<button class="btn btn--google btn--lg" {s}', 1)
G_BUSY_STATE = G_BUSY.replace('aria-busy="true" aria-disabled="true"', "{s}", 1)
G_CODE = """<button class="btn btn--google btn--lg" type="button">
  <svg class="google-g" aria-hidden="true" viewBox="0 0 48 48">…</svg>Sign in with Google
</button>

<!-- busy: the G becomes a spinner, the label says what is happening -->
<button class="btn btn--google btn--lg" type="button" aria-busy="true" aria-disabled="true">
  <svg class="icon spin" aria-hidden="true">…</svg>Waiting for Google…
</button>
<p class="visually-hidden" role="status">Waiting for Google</p>"""

google_button = {
    "slug": "google-button",
    "name": "Google button",
    "group": "Actions",
    "lead": "The one way into an Oggio account: a white pill with Google’s G that says what Google is about to do.",
    "native": "Native <code>&lt;button&gt;</code>",
    "overview": '<p>Use it for “Sign up with Google”, “Sign in with Google” and “Use another Google account”, and nowhere else. It is Oggio’s own '
                'button with Google’s four-colour G as an inline image: no Google script loads on the page. It is a <a href="button.html">button</a> '
                'in a lighter outline, because a family’s first action on the page is “Find events”, not this. Next to it, “Sign up with {email}” is '
                'the accent <a href="button.html">button</a>.</p>',
    "anatomy": {
        "figure": block(G_DEFAULT),
        "callouts": [(37, 50), (60, 50), (90, 80)],
        "parts": [("Google G", "20px, decorative (<code>aria-hidden</code>). Replaced by a spinner while busy."),
                  ("Label", "Says the action and the mode: “Sign up with Google”, “Sign in with Google”."),
                  ("Container", "A white pill, 48px tall, a hairline outline and the full width of the column.")],
    },
    "variants": [
        {"html": block(G_DEFAULT), "caption": "Ready: the G and a verb phrase.", "code": G_CODE},
        {"title": "Waiting for Google", "html": block(G_BUSY),
         "caption": "Busy and disabled: a spinner replaces the G and the label reads “Waiting for Google…”. After Google answers, it reads “Signing you in…”."},
        {"title": "Switched off", "html": block(G_OFF),
         "caption": "Disabled at 45%, when sign-in is not configured. An alert under it says why."},
    ],
    "sizes": {"na": "One size: 48px tall, full width of its column."},
    "states": {"note": "Pointer and focus states are forced with <code>data-state</code>; pages get them from the pseudo-classes, <code>disabled</code> and <code>aria-busy</code>.",
               "columns": [("Default", ""), ("Hover", 'data-state="hover"'), ("Focus", 'data-state="focus"'), ("Disabled", "disabled")],
               "rows": [("Google button", G_STATE)],
               "extra": "<ul><li><b>Busy</b> keeps the width and the label and swaps the G for a spinner. It shows a progress cursor and stays legible. Keep focus and ignore clicks, Enter and Space until the request ends.</li></ul>"},
    "responsive": ["The button fills its column at every width, so it is a full-width thumb target on phones.",
                   "The label never wraps at 320px: “Use another Google account” fits in 280px.",
                   "From LG it keeps the 420px column of the auth page; it never stretches over the aside."],
    "theming": "It sits on <code>--color-bg-surface</code> with the <code>--color-border-control</code> outline of every white button. The G keeps Google’s own colours in both.",
    "a11y": {
        "role": "Native <code>&lt;button type=\"button\"&gt;</code>. No ARIA role.",
        "keys": BUTTON_KEYS,
        "focus": RING,
        "labelling": "The label is the name. The G and the spinner are <code>aria-hidden</code>. While busy it sets <code>aria-busy=\"true\"</code> and a "
                     "visually hidden <code>role=\"status\"</code> line announces “Waiting for Google” or “Signing you in” once per state. Focus stays on the button.",
        "contrast": [("Label on the button", "--color-fg-default", "--color-bg-surface", 4.5),
                     ("Outline on page", "--color-border-control", "--color-bg-canvas", 3),
                     ("Spinner on the button", "--color-fg-muted", "--color-bg-surface", 3),
                     ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)],
        "motion": "The spinner turns over <code>--duration-spin</code>; pressing scales to <code>--press-scale</code>. Reduced motion removes both.",
        "touch": "48px tall and the full width of the column, above the 44px target.",
    },
    "content": ["“Sign up with Google” on the sign-up page, “Sign in with Google” on the sign-in page.",
                "While busy: “Waiting for Google…” while the Google window is open, “Signing you in…” once Google has answered.",
                "After the no-account message: “Use another Google account”.",
                "On sign-up, show “We get your name, email, Google ID and photo link from Google. We never post or read your contacts.” beside the button."],
    "dos": [
        (block(G_DEFAULT), "Use the label to say sign up or sign in.", block(G_DEFAULT.replace("Sign in with Google", "Continue")),
         "“Continue” does not say whether an account will be made."),
        (block(G_BUSY), "Keep the label while busy and say what is happening.", block(G_BUSY.replace("Waiting for Google…", "Loading…")),
         "“Loading…” does not say what is loading."),
    ],
    "code": G_CODE,
    "classes": [(".btn--google", "A white pill with the G, full width."), (".google-g", "Google’s four-colour G, 20px."),
                ('aria-busy="true"', "Replace the G with the spinner. Set <code>aria-disabled</code> and ignore activation to retain keyboard focus."), ("data-state", "Documentation only.")],
    "sources": ["pages/sign-in/default", "pages/sign-in/signing-in", "pages/sign-up/default", "pages/sign-in/no-account", "pages/sign-up/unconfigured"],
    "drift": "the Oggio Admin sign-in has its own Google button with a different outline and an image file for the G; the family button inlines the G so no extra request is made.",
}

# ---------------------------------------------------------------- auth page ----
UP = part("pages/sign-up/default", "auth")
IN_CANCEL = part("pages/sign-in/cancelled", "auth")
IN_NONE = part("pages/sign-in/no-account", "auth")
IN_BUSY = part("pages/sign-in/signing-in", "auth")
ASIDE = part("pages/sign-up/default", "auth__aside")
AUTH_CODE = """<div class="auth">
  <div class="auth__col">
    <header class="auth__header">
      <a class="auth__home" href="/" aria-label="Back to oggio.app">…wordmark…</a>
      <a class="auth__back" href="/">…Back</a>
    </header>
    <main id="main" class="auth__scroll">
      <div class="auth__content">
        <h1 class="auth__title" tabindex="-1">Get a pick for your family, every day</h1>
        <p class="auth__lead">Sign up with Google, then tell us who’s in your family.</p>
        <div class="auth__actions"><button class="btn btn--google btn--lg" type="button">…</button></div>
        <p class="auth__note">…We get your name, email, Google ID and photo link from Google. We never post or read your contacts.</p>
        <p class="auth__switch">Already have an account? <a href="/sign-in">Sign in</a></p>
        <p class="auth__legal">By signing up you agree to Oggio’s <a href="/terms" target="_blank" rel="noopener noreferrer">terms<span class="visually-hidden"> (opens in a new tab)</span></a> and <a href="/privacy" target="_blank" rel="noopener noreferrer">privacy policy<span class="visually-hidden"> (opens in a new tab)</span></a>.</p>
      </div>
    </main>
  </div>
  <aside class="auth__aside" aria-hidden="true">
    <div class="auth__photo"><img src="…" alt=""><div class="auth__pick">…</div></div>
  </aside>
</div>"""

auth_page = {
    "slug": "auth-page",
    "name": "Auth page",
    "group": "Oggio",
    "lead": "Sign up and sign in on one split page: a short column with one Google button, and from LG today’s pick beside it.",
    "native": "<code>&lt;main&gt;</code> inside a split <code>&lt;div&gt;</code>",
    "overview": "<p>Shown at <code>/sign-up</code> and <code>/sign-in</code>. One layout serves both modes and every state: the heading, one line of "
                "explanation, a <a href=\"google-button.html\">Google button</a>, an optional <a href=\"alert.html\">alert</a>, and a link to the other mode. "
                "The page is a way in, never a gate: Back returns to where the visitor came from, and Oggio works without an account. "
                "The aside repeats the pick that <a href=\"welcome-screen.html\">Welcome</a> features, so the visitor sees what they are signing up for.</p>",
    "anatomy": {
        "figure": frame(UP, "34rem"),
        "callouts": [(10, 11), (44, 11), (45, 26), (51, 74), (80, 85)],
        "parts": [("Wordmark", "A link named “Back to oggio.app”."), ("Back", "An arrow and a 14px word, quieter than a button, returning to the page the visitor came from."),
                  ("Heading and lead", "One <code>h1</code> and one line. They take focus on arrival."),
                  ("Google button and notes", "The button, an alert when something went wrong, the disclosure of what Google provides (sign-up only), the switch link and the terms line."),
                  ("Pick aside", "From LG only, hidden from assistive technology: the photo with the pick over its lower edge.")],
    },
    "variants": [
        {"title": "Sign up", "html": frame(UP), "caption": "Copy, the privacy line and the terms line are specific to sign-up.", "code": AUTH_CODE},
        {"title": "Waiting for Google", "html": frame(IN_BUSY, "30rem"), "caption": "The busy button keeps focus and ignores repeat activation. The mode link stays usable."},
        {"title": "Window closed", "html": frame(IN_CANCEL, "34rem"),
         "caption": "An alert with <code>role=\"alert\"</code> under the button; the button is ready again."},
        {"title": "No account for that email", "html": frame(IN_NONE, "34rem"),
         "caption": "Sign-in offers “Sign up with {email}” or “Use another Google account”. When the choice expires, the usual sign-in page replaces the email and both actions."},
    ],
    "sizes": {"note": "The content column is 420px at every width from XS up. From LG the aside takes 46% of the page, at most 720px.",
              "html": frame(UP, "34rem")},
    "states": {"na": "The page has no controls of its own. Its states are the states of the Google button and the alert, and the no-account variant above."},
    "responsive": ["Below LG there is one column and no aside; the photo is not requested.",
                   "The column is 420px wide and centred, with 20px side padding. At MD the wordmark grows from 28px to 32px, the heading from 34px to 44px (32px to 40px in the no-account state) and the lead from 15px to 17px.",
                   "The header’s sides are 20px, then 40px from MD and 56px from LG. It is 72px tall, 80px from MD, as on <a href=\"welcome-screen.html\">Welcome</a> and Explore.",
                   "From LG the page splits; the pick sits over the lower edge of a 28px rounded photo.",
                   "The content scrolls under a fixed header when it is taller than the screen, at 320px and at 200% zoom."],
    "theming": "The page sits on <code>--color-bg-canvas</code>; the aside card uses <code>--color-bg-surface</code>. The alert uses the danger tokens.",
    "themes": frame(UP),
    "tokens": ["--layout-auth", "--layout-auth-aside"],
    "a11y": {
        "role": "A page with a <code>&lt;header&gt;</code>, a <code>&lt;main&gt;</code> and a decorative <code>&lt;aside&gt;</code> that is <code>aria-hidden</code>.",
        "keys": LINK_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activate the Google button.")],
        "focus": RING + " The <code>h1</code> takes focus when the page opens; focus stays on the button when only the button changes.",
        "labelling": "One <code>h1</code>. The wordmark link is named “Back to oggio.app”. An alert is announced once through <code>role=\"alert\"</code>; "
                     "waiting is announced once through a visually hidden <code>role=\"status\"</code>. The aside photo has an empty <code>alt</code>.",
        "contrast": [("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5),
                     ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5),
                     ("Switch link on page", "--color-fg-accent", "--color-bg-canvas", 4.5),
                     ("Label on the pick card", "--color-fg-accent", "--color-bg-surface", 4.5),
                     ("Alert text on its tint", "--color-danger-fg", "--color-danger-bg", 4.5),
                     ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)],
        "motion": "No motion of its own. Reduced motion removes the busy spinner’s turning and the press scale.",
        "touch": "The wordmark link, Back, the Google button and the switch link are each at least 44px tall.",
    },
    "content": ["Sign up: “Get a pick for your family, every day”. Sign in: “Welcome back”.",
                "On sign-up, show “We get your name, email, Google ID and photo link from Google. We never post or read your contacts.”",
                "An alert says what happened in plain words and never which check failed.",
                "The aside shows the pick Welcome features; it does not say anything the page does not."],
    "dos": [
        (frame(IN_CANCEL, "34rem"), "Say what happened once, under the button.",
         frame(IN_CANCEL.replace("The Google window closed before you finished. Try again when you’re ready.", "Error 400: invalid_request"), "34rem"),
         "A code means nothing to a family."),
        (frame(UP), "Keep Back and the other mode in view.",
         frame(UP.replace('<a class="auth__back"', '<a hidden class="auth__back" style="display: none"')), "Sign-up must never feel like a gate."),
    ],
    "code": AUTH_CODE,
    "classes": [(".auth", "The split page, as tall as the screen."), (".auth__col / __header / __home / __back", "The content side and its top bar."),
                (".auth__scroll / __content", "The scrolling area and its 420px column."), (".auth__icon", "The tile above the no-account heading."),
                (".auth__title / __lead", "Heading and lead."), (".auth__actions", "The stack of buttons."), (".auth__alert", "Spacing for an alert under the button."),
                (".auth__note / __switch / __legal", "The privacy line, the mode link and the terms line."),
                (".auth__aside / __photo / __pick", "The pick aside, from LG.")],
    "sources": ["pages/sign-up/default", "pages/sign-up/signing-in", "pages/sign-in/cancelled", "pages/sign-in/no-account", "pages/sign-in/signing-in"],
    "drift": "none. The Oggio Admin sign-in uses a similar split, kept separate because its aside names the admin pick and it has no mode switch.",
}

COMPONENTS = [google_button, auth_page]
