"""Components extracted from the My Account mocks: the account avatar, the account entry in the shell, the account header
and the settings section.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
LINK_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>", "Follows the link.")]
BUTTON_KEYS = [("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order."), ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates.")]
NONE_KEYS: list = []


def block(markup):
    return f'<div class="ds-block ds-force">{markup}</div>'


def frame(markup, height="30rem"):
    return f'<div class="ds-contain ds-force" style="height: {height}">{markup}</div>'


def wide(markup, height="30rem"):
    return f'<div class="ds-contain ds-force" style="height: {height}">{markup}</div>'


# ---------------------------------------------------------------- avatar ----
AV_TOP = part("pages/account/default", "account-avatar", 0)
AV_RAIL = '<span class="account-avatar account-avatar--rail" aria-hidden="true">M</span>'  # retired with the sidebar entry
AV_PROFILE = part("pages/account/default", "account-avatar", 1)
AV_PHOTO = part("pages/account/with-photo", "account-avatar", 1)
AV_SKEL = part("pages/account/loading", "account-avatar", 1)
AVATAR_CODE = """<span class="account-avatar account-avatar--profile" aria-hidden="true">M</span>

<!-- Keep the initial if the image fails or takes more than three seconds. -->
<span class="account-avatar account-avatar--profile" aria-hidden="true">M
  <img src="https://lh3.googleusercontent.com/…" alt="" width="72" height="72" referrerpolicy="no-referrer" decoding="async">
</span>"""

account_avatar = {
    "slug": "account-avatar",
    "name": "Account avatar",
    "group": "Oggio",
    "lead": "A round picture of the signed-in family member: Google’s photo, or the first letter of their name.",
    "native": "<code>&lt;span&gt;</code> with an <code>&lt;img&gt;</code> inside",
    "overview": "<p>It shows who is signed in, in the <a href=\"account-entry.html\">account entry</a> of the shell and in the "
                "<a href=\"account-header.html\">account header</a>. It is decorative: the name sits beside it, or the link around it is named “My account”. "
                "The photo comes from Google at sign-in and Oggio keeps only its address. For a person who is not the signed-in account, "
                "such as the people in a household, use the plain <a href=\"avatar.html\">avatar</a>.</p>",
    "anatomy": {
        "figure": block(AV_PROFILE),
        "callouts": [(44, 28), (56, 68)],
        "parts": [("Circle", "<code>--color-accent-subtle</code> fill, clipping the photo to a circle."),
                  ("Initial or photo", "The uppercase initial stays visible unless the photo loads within three seconds.")],
    },
    "variants": [
        {"title": "Initial", "html": block(AV_PROFILE), "caption": "No photo from Google, or it failed to load, or it took more than 3 seconds.", "code": AVATAR_CODE},
        {"title": "Google photo", "html": block(AV_PHOTO), "caption": "The photo fills the circle, cropped to fit. It has an empty <code>alt</code> and no referrer."},
        {"title": "Loading", "html": block(AV_SKEL), "caption": "A skeleton circle of the same size, so nothing shifts when the account arrives."},
    ],
    "sizes": {"note": "34px in the top bar, 36px in a sidebar entry and 72px in the account header (<code>--size-avatar-top</code>, <code>--size-avatar-rail</code>, <code>--size-avatar-profile</code>).",
              "html": block(AV_TOP + AV_RAIL + AV_PROFILE)},
    "states": {"na": "The avatar is not a control. The current and hover rings belong to the <a href=\"account-entry.html\">account entry</a> that wraps it."},
    "responsive": ["Reserve the circle before loading the image so the surrounding text stays in place.", "When the signed-in member changes, clear the old image and use the new member’s initial while the photo loads."],
    "theming": "Fill and letter use <code>--color-accent-subtle</code> and <code>--color-fg-accent</code> in both themes. The photo is not recoloured.",
    "tokens": ["--size-avatar-top", "--size-avatar-rail", "--size-avatar-profile"],
    "a11y": {
        "role": "Decorative: <code>aria-hidden=\"true\"</code> on the circle and <code>alt=\"\"</code> on the image.",
        "keys": NONE_KEYS, "focus": "Not focusable. The link or entry around it takes focus.",
        "labelling": "The name is the label, written beside it, or the link around it is named “My account”. The picture is never the only way to know who is signed in.",
        "contrast": [("Letter on the circle", "--color-fg-accent", "--color-accent-subtle", 4.5)],
        "motion": "No motion. The loading circle shimmers; reduced motion stops it.",
        "touch": "Not a target. The 34px avatar sits in a 44px link.",
    },
    "content": ["One letter, uppercase, from the Google name; the part of the email before “@” when Google gave no name.",
                "Never a photo of anyone but the signed-in family member."],
    "dos": [
        (block(AV_PHOTO), "Give the image fixed width and height so nothing shifts.", block(AV_PHOTO.replace('width="72" height="72" ', "")),
         "An image with no size moves the header when it loads."),
        (block(AV_PROFILE), "Fall back to the letter when the photo fails.", block(AV_PROFILE.replace("M", "", 1)),
         "An empty circle looks broken."),
    ],
    "code": AVATAR_CODE,
    "classes": [(".account-avatar", "34px circle."), (".account-avatar--rail / --profile", "36px and 72px."), (".account-avatar--skeleton", "Loading circle.")],
    "sources": ["pages/account/default", "pages/account/with-photo", "pages/account/loading"],
    "drift": "none. The plain avatar stays for household members; this one adds the photo and the fixed sizes of the shell.",
}

# ----------------------------------------------------------------- entry ----
# Retired with the family sidebar (L2-239): hand-written, because no mock builds the sidebar entry any more.
RAIL = ('<div class="app__household"><a class="account-entry" href="#" aria-current="page"><span class="visually-hidden">My account: </span>'
        '<span class="account-avatar account-avatar--rail" aria-hidden="true">M</span><span class="account-entry__text">'
        '<span class="account-entry__name">Maya Rossi</span><span class="account-entry__line">Maya’s household · Ottawa</span></span></a></div>')
RAIL_OFF = '<div class="app__household"><p>Maya’s household · Ottawa</p></div>'
LINK = part("pages/today/signed-in", "account-link")
LINK_CUR = part("pages/account/default", "account-link")
ENTRY_CODE = """<!-- phone top bar, below MD -->
<header class="app__top">…wordmark…
  <span class="app__top-end">
    <span class="app__date">Saturday 13 June</span>
    <a class="account-link" href="/account" aria-label="My account"><span class="account-avatar" aria-hidden="true">M</span></a>
  </span>
</header>

<!-- sidebar foot, from MD -->
<div class="app__household">
  …appearance switch…
  <a class="account-entry" href="/account" aria-current="page">
    <span class="visually-hidden">My account: </span>
    <span class="account-avatar account-avatar--rail" aria-hidden="true">M</span>
    <span class="account-entry__text"><span class="account-entry__name">Maya Rossi</span><span class="account-entry__line">Maya’s household · Ottawa</span></span>
  </a>
</div>"""
RAIL_WRAP = '<div class="app__side" style="display: flex; position: static; height: auto; width: 14rem">{}</div>'


def rail(markup):
    return f'<div class="ds-contain ds-force" style="height: 12rem"><div class="adm" style="height: 100%"><aside class="app__side" style="display: flex; width: 14rem; height: 100%; position: static">{markup}</aside></div></div>'


account_entry = {
    "slug": "account-entry",
    "name": "Account entry",
    "group": "Oggio",
    "lead": "How a signed-in family reaches My Account: an avatar at the end of the top navigation. The sidebar entry with a name is retired with the sidebar.",
    "native": "Native <code>&lt;a&gt;</code>",
    "overview": "<p>It is a fifth destination of the <a href=\"app-shell.html\">app shell</a>, but not a tab: the four tabs stay Today, Ahead, Plans and Household. "
                "A household with no account sees no entry at all. At every width it is the <a href=\"account-avatar.html\">avatar</a> alone as a link, at the end of the <a href=\"top-navigation.html\">top navigation</a>. "
                "<b>Retired:</b> the sidebar entry with the avatar, name and household line (shown below for reference) went with the family sidebar; the household line is in the page footer.</p>",
    "anatomy": {
        "figure": rail(RAIL),
        "callouts": [(18, 70), (40, 80), (46, 92)],
        "parts": [("Avatar", "36px, the Google photo or the first letter."), ("Name", "The Google name, one line, cut with an ellipsis."),
                  ("Household line", "“{name}’s household · {place}”, one line, cut with an ellipsis.")],
    },
    "variants": [
        {"title": "Sidebar entry, current", "html": rail(RAIL), "caption": "On My Account the entry sits on a raised, outlined pill, as the current tab does.", "code": ENTRY_CODE},
        {"title": "Sidebar, no account", "html": rail(RAIL_OFF), "caption": "A household with no account shows only its household line: no avatar, no prompt."},
        {"title": "Phone avatar link", "html": block(LINK), "caption": "34px avatar in a 44px link named “My account”, after the date."},
        {"title": "Phone avatar link, current", "html": block(LINK_CUR), "caption": "On My Account the avatar carries a 2px ring with a 2px offset."},
    ],
    "sizes": {"na": "Two forms by place: avatar alone below MD, avatar and text from MD."},
    "states": {"note": "Pointer and focus states are forced with <code>data-state</code>.",
               "columns": [("Default", ""), ("Hover", 'data-state="hover"'), ("Focus", 'data-state="focus"')],
               "rows": [("Phone link", LINK.replace('<a class="account-link"', '<a class="account-link" {s}', 1))],
               "extra": "<ul><li><b>Current</b> is <code>aria-current=\"page\"</code>: a ring on the phone avatar, a raised pill on the sidebar entry.</li></ul>"},
    "responsive": ["Below MD the sidebar is hidden, so only the top-bar avatar is exposed; from MD the top bar is hidden and only the sidebar entry is exposed.",
                   "The bottom bar keeps four items at every width.", "The entry never adds a row to the sidebar’s <code>nav</code>; it is outside it."],
    "theming": "The pill uses <code>--color-bg-surface</code> and a hairline; hover uses <code>--color-bg-rail-hover</code>. The ring uses the focus ring colours in both themes.",
    "a11y": {
        "role": "A link. The sidebar entry sits outside the “Primary” <code>nav</code> and is not a tab.",
        "keys": LINK_KEYS, "focus": RING + " Order below MD: wordmark, avatar, page, bottom bar. From MD: wordmark, tabs, appearance, entry, page.",
        "labelling": "The phone link is named “My account”. The sidebar entry starts with a visually hidden “My account: ” and then its visible name and household line, so the visible text is in the name.",
        "contrast": [("Name on the current pill", "--color-fg-default", "--color-bg-surface", 4.5), ("Household line on the pill", "--color-fg-muted", "--color-bg-surface", 4.5),
                     ("Ring on page", "--color-focus-ring", "--color-bg-canvas", 3)],
        "motion": "The hover background fades over <code>--duration-fast</code>. Reduced motion removes the fade.",
        "touch": "Both are at least 44px tall; the phone avatar sits in a 44 × 44px link.",
    },
    "content": ["Phone: no visible text; the name is “My account”.", "Sidebar: the Google name, then “Maya’s household · Ottawa”."],
    "dos": [
        (rail(RAIL), "Put the entry below the appearance switch, outside the tabs.", rail(RAIL.replace('<span class="visually-hidden">My account: </span>', "")),
         "Without the hidden prefix the visible words are not in the name."),
        (block(LINK), "Keep the four tabs and add the avatar beside the date.", block(LINK.replace('aria-label="My account"', "")),
         "An avatar link with no name is announced as nothing."),
    ],
    "code": ENTRY_CODE,
    "classes": [(".account-link", "44px link around the phone avatar."), (".app__top-end", "Date and avatar, at the right of the top bar."),
                (".account-entry / __text / __name / __line", "Sidebar entry."), ('aria-current="page"', "On My Account.")],
    "sources": ["pages/account/default", "pages/today/signed-in", "pages/today/default"],
    "drift": "none.",
}

# ---------------------------------------------------------------- header ----
HEAD = part("pages/account/default", "account-header")
HEAD_LONG = HEAD.replace("Maya Rossi", "Anastasia-Marguerite Fontaine-Lefebvre-Rossi").replace("maya.rossi@gmail.com", "anastasia.marguerite.fontaine.lefebvre@gmail.com")
HEAD_SKEL = part("pages/account/loading", "account-header")
HEAD_CODE = """<header class="account-header">
  <span class="account-avatar account-avatar--profile" aria-hidden="true">M</span>
  <div class="account-header__text">
    <h1 class="account-header__name" tabindex="-1">Maya Rossi</h1>
    <p class="account-header__email">maya.rossi@gmail.com</p>
  </div>
</header>"""

account_header = {
    "slug": "account-header",
    "name": "Account header",
    "group": "Oggio",
    "lead": "The top of My Account: the 72px avatar, the name as the page heading, and the email under it.",
    "native": "<code>&lt;header&gt;</code> with an <code>&lt;h1&gt;</code>",
    "overview": "<p>Use it once, at the top of My Account. The name is the page’s <code>h1</code> and takes focus when the page opens. Name, email and photo all come from Google "
                "and cannot be changed here; the <a href=\"settings-section.html\">Sign-in section</a> says so.</p>",
    "anatomy": {
        "figure": block(HEAD),
        "callouts": [(8, 50), (40, 25), (40, 80)],
        "parts": [("Avatar", "72px <a href=\"account-avatar.html\">account avatar</a>."), ("Name", "The <code>h1</code>, brand type, up to two lines."),
                  ("Email", "Muted, wraps instead of cutting off.")],
    },
    "variants": [
        {"title": "Default", "html": block(HEAD), "caption": "Avatar, name and email.", "code": HEAD_CODE},
        {"title": "Long name and email", "html": block(HEAD_LONG), "caption": "The name wraps over at most two lines and the email wraps; the avatar stays 72px."},
        {"title": "Loading", "html": block(HEAD_SKEL), "caption": "After 200ms show a circle and two lines in the reserved space. Keep the <code>h1</code> and the “Loading your account…” status visually hidden."},
    ],
    "sizes": {"na": "One size. The name is 30px on phones, 40px from MD and 46px from XL; the gap to the avatar grows from 16px to 24px at MD."},
    "states": {"na": "The header is not interactive. Loading is shown above."},
    "responsive": ["The avatar and text stay on one row at every width; the text takes the rest of the row.", "A 60-character email wraps at 320px."],
    "theming": "Text uses the default and muted foreground tokens in both themes.",
    "a11y": {
        "role": "A <code>&lt;header&gt;</code> that is not a landmark when inside <code>main</code>; its <code>h1</code> names the page.",
        "keys": NONE_KEYS, "focus": "The <code>h1</code> has <code>tabindex=\"-1\"</code> and takes focus when the page opens from the shell.",
        "labelling": "The avatar is decorative. The <code>h1</code> is the name.",
        "contrast": [("Name on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Email on page", "--color-fg-muted", "--color-bg-canvas", 4.5)],
        "motion": "No motion; the loading skeleton does not shimmer under reduced motion.",
        "touch": "Not a target.",
    },
    "content": ["Name as Google gave it; the part of the email before “@” when there is none.", "Email in full, lower case, never shortened."],
    "dos": [
        (block(HEAD_LONG), "Let the name and email wrap.", block(HEAD_LONG.replace('class="account-header__name"', 'class="account-header__name" style="overflow: hidden; text-wrap: nowrap; text-overflow: ellipsis; display: block"')),
         "A name cut off with an ellipsis hides who is signed in."),
        (block(HEAD), "Make the name the one <code>h1</code>.", block(HEAD.replace("<h1", "<p").replace("</h1>", "</p>")), "Without an <code>h1</code> the page has no heading."),
    ],
    "code": HEAD_CODE,
    "classes": [(".account-header", "Row of avatar and text."), (".account-header__name", "The <code>h1</code>, clamped to two lines."), (".account-header__email", "The email.")],
    "sources": ["pages/account/default", "pages/account/loading"],
    "drift": "none.",
}

# ------------------------------------------------------ settings section ----
SEC_SIGNIN = part("pages/account/default", "settings", 0)
SEC_PREFS = part("pages/account/default", "settings", 1)
SEC_DEVICES = part("pages/account/default", "settings", 2)
SEC_SKEL = part("pages/account/loading", "settings", 0)
SEC_CODE = """<section class="settings" aria-labelledby="s1">
  <div class="settings__head"><h2 class="settings__title" id="s1">Sign-in</h2><!-- optional action --></div>
  <ul class="settings__list">
    <li class="setting-row setting-row--stack">
      <span class="setting-row__icon setting-row__icon--card" aria-hidden="true">…</span>
      <span class="setting-row__text"><span class="setting-row__label">Google</span><span class="setting-row__hint">maya.rossi@gmail.com · since June 2</span></span>
      <a class="settings__action" href="https://myaccount.google.com" target="_blank" rel="noopener noreferrer">
        Manage on Google<span class="icon" aria-hidden="true">↗</span>
        <span class="visually-hidden"> (opens in a new tab)</span>
      </a>
    </li>
  </ul>
  <p class="settings__note">Oggio has no password of its own.</p>
</section>"""

settings_section = {
    "slug": "settings-section",
    "name": "Settings section",
    "group": "Oggio",
    "lead": "A titled list of one-line settings: a label and hint on the left, one control or tag on the right.",
    "native": "<code>&lt;section&gt;</code> with a list",
    "overview": "<p>My Account is built from these sections: Sign-in, Your morning pick and Signed in on. Each is a heading, an optional action beside it, a hairline-ruled list of "
                "<code>.setting-row</code>s and an optional note. A row has an optional round icon, a label with a hint, and at its end a link, a <a href=\"switch.html\">switch</a>, a "
                "<a href=\"select.html\">select</a> or a tag. It is for settings and facts about the account; for a list of answers that each open a question use <a href=\"row-link.html\">row link</a>.</p>",
    "anatomy": {
        "figure": block(SEC_SIGNIN),
        "callouts": [(5, 12), (5, 45), (12, 62), (80, 60), (5, 88)],
        "parts": [("Heading", "An <code>h2</code> naming the section."), ("Icon", "Optional 40px round tile. The four-colour G is decorative. The text names Google."),
                  ("Label and hint", "The label is semibold; the hint is muted and wraps."), ("End control", "A link, switch, select or tag."),
                  ("Note", "Optional muted line under the list.")],
    },
    "variants": [
        {"title": "With an icon and a link", "html": block(SEC_SIGNIN), "caption": "Google supplies the name and photo. The date shows when the account was created, including the year for an older account.", "code": SEC_CODE},
        {"title": "With switches and a select", "html": block(SEC_PREFS), "caption": "Each switch is named by its label and described by its hint."},
        {"title": "With a heading action and a tag", "html": block(SEC_DEVICES), "caption": "The action sits at the end of the heading; the tag marks the current row."},
        {"title": "Loading", "html": block(SEC_SKEL), "caption": "Skeleton rows keep the heading and the note, so nothing shifts."},
    ],
    "sizes": {"na": "One size. Rows are at least 44px tall with 12px of padding above and below (16px from MD)."},
    "states": {"na": "A row has no state of its own; its control does. See the switch, select and button pages."},
    "responsive": ["“Manage on Google” sits below the text under 576px and at the end of the row from 576px. The time select also stacks on XS.",
                   "The list fills its column; from LG the page puts three sections in the 8-column main region."],
    "theming": "Rules use <code>--color-border-default</code>; icon tiles use <code>--color-bg-subtle</code>; the tag uses the success tokens.",
    "a11y": {
        "role": "A <code>&lt;section&gt;</code> named by its <code>h2</code> with <code>aria-labelledby</code>; the list is a native <code>&lt;ul&gt;</code>.",
        "keys": BUTTON_KEYS, "focus": RING,
        "labelling": "A switch is named by <code>aria-labelledby</code> pointing to the label and described by the hint. An external link adds a visually hidden “(opens in a new tab)”. Icons are <code>aria-hidden</code>.",
        "contrast": [("Label on page", "--color-fg-default", "--color-bg-canvas", 4.5), ("Hint on page", "--color-fg-muted", "--color-bg-canvas", 4.5),
                     ("Action on page", "--color-fg-accent", "--color-bg-canvas", 4.5), ("Tag text on its tint", "--color-success-fg", "--color-success-bg", 4.5),
                     ("Icon on its tile", "--color-fg-muted", "--color-bg-subtle", 3)],
        "motion": "Action hover fades over <code>--duration-fast</code>. Reduced motion removes the fade.",
        "touch": "Every action, switch and select is at least 44px tall.",
    },
    "content": ["Headings are short nouns: “Sign-in”, “Your morning pick”, “Signed in on”.", "A hint says what is true now: “Every morning at 07:00, to maya.rossi@gmail.com”.",
                "Say where a thing can be changed when it cannot be changed here."],
    "dos": [
        (block(SEC_SIGNIN), "Say what Oggio does not hold, and where to change it.", block(SEC_SIGNIN.replace("Oggio has no password of its own. Your name and photo come from Google — change them there.", "")),
         "Without the note a family looks for a password field."),
        (block(SEC_PREFS), "Name each switch by its label.", block(SEC_PREFS.replace('aria-labelledby="acc-email-l" ', "")), "An unnamed switch is announced as just “switch”."),
    ],
    "code": SEC_CODE,
    "classes": [(".settings / __head / __title", "Section and heading."), (".settings__list", "Ruled list."), (".settings__note / __text", "Muted lines."),
                (".settings__action", "A quiet link-style action, 44px tall."), (".setting-row / __icon / __text / __label / __hint / __tag / __end", "A row and its parts."),
                (".setting-row--stack", "Lets the end control wrap below the text on XS.")],
    "sources": ["pages/account/default", "pages/account/loading"],
    "drift": "none. Later requirements for morning pick preferences, devices and data build on these rows.",
}

COMPONENTS = [account_avatar, account_entry, account_header, settings_section]
