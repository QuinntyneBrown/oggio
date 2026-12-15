"""My Account and the avatar entry in the app shell (L2-169 to L2-181).

Source: Magic Patterns project Oggio, design "Landing", screen "My Account" (frame mH3X7iKHJqG7ghJ57hrXb1) and the shared
AppShell (AccountAvatar, the account entry in the sidebar, the avatar in the phone header). The design's states
(dialog, toast, emailPick, push) belong to later areas; this one adds default, with-photo, loading, error, signing-out and
sign-out-failed, and a signed-in variant of Today, Ahead, Plans and Household.

The sections "Your morning pick", "Signed in on" and "Your data" are drawn as designed so the page is whole. They are
specified later (see L2-169), and their controls link nowhere yet.
"""
import re

GOOGLE_G = None  # taken from auth.py so the G is one image


def register(g):
    screen, add, icon, P, note = g["screen"], g["add"], g["icon"], g["P"], g["note"]
    app, ACCOUNT, status, page_error = g["app"], g["ACCOUNT"], g["status"], g["page_error"]
    account_avatar, account_entry, account_link = g["account_avatar"], g["account_entry"], g["account_link"]
    toast, toast_region, RENDER, SCREENS = g["toast"], g["toast_region"], g["RENDER"], g["SCREENS"]
    import auth
    G = auth.GOOGLE.replace('class="google-g"', 'class="google-g"')
    EMAIL, NAME = ACCOUNT["email"], ACCOUNT["name"]

    REQS = ("L2-169 L2-170 L2-171 L2-172 L2-173 L2-174 L2-175 L2-176 L2-177 L2-178 L2-179 L2-180 L2-181 "
            "L2-076 L2-078 L2-079 L2-080 L2-082 L2-083 L2-085 L2-086 L2-089 L2-109")
    screen("account", "page", "My Account", ["default", "with-photo", "loading", "error", "signing-out", "sign-out-failed"], route="/account",
           reqs=REQS, opens_from="today",
           na={"empty": "A signed-in account always has a name and an email, so there is nothing to be empty."})

    def header(photo=False, skeleton=False):
        if skeleton:
            return f'''<h1 class="visually-hidden" tabindex="-1">My account</h1>
        <div class="account-header" aria-hidden="true">
          {account_avatar("profile", skeleton=True)}
          <div class="account-header__text" style="flex: 1;"><span class="skeleton skeleton--title" style="width: 60%; height: 2rem;"></span><span class="skeleton skeleton--text" style="width: 45%;"></span></div>
        </div>'''
        return f'''<header class="account-header">
          {account_avatar("profile", photo)}
          <div class="account-header__text">
            <h1 class="account-header__name" tabindex="-1">{NAME}</h1>
            <p class="account-header__email">{EMAIL}</p>
          </div>
        </header>'''

    def signin(loading=False):
        if loading:
            row = ('<li class="setting-row" aria-hidden="true"><span class="setting-row__icon skeleton skeleton--circle"></span>'
                   '<span class="setting-row__text"><span class="skeleton skeleton--text" style="width: 30%;"></span><span class="skeleton skeleton--text" style="width: 55%;"></span></span></li>')
        else:
            row = f'''<li class="setting-row setting-row--stack">
              <span class="setting-row__icon setting-row__icon--card">{G}</span>
              <span class="setting-row__text"><span class="setting-row__label">Google</span><span class="setting-row__hint">{EMAIL} · since {ACCOUNT["since"]}</span></span>
              <a class="settings__action" href="https://myaccount.google.com" target="_blank" rel="noopener noreferrer">Manage on Google{icon("external-link")}<span class="visually-hidden"> (opens in a new tab)</span></a>
            </li>'''
        return f'''<section class="settings" aria-labelledby="acc-signin">
            <div class="settings__head"><h2 class="settings__title" id="acc-signin">Sign-in</h2></div>
            <ul class="settings__list">{row}</ul>
            <p class="settings__note">Oggio has no password of its own. Your name and photo come from Google — change them there.</p>
          </section>'''

    def pref(pid, label, hint, on, extra=""):
        chk = " checked" if on else ""
        return (f'<li class="setting-row{" setting-row--stack" if extra else ""}"><span class="setting-row__text"><span class="setting-row__label" id="{pid}-l">{label}</span>'
                f'<span class="setting-row__hint" id="{pid}-h">{hint}</span></span>{extra}'
                f'<label class="switch"><input type="checkbox" role="switch" aria-labelledby="{pid}-l" aria-describedby="{pid}-h"{chk}></label></li>')

    def morning(loading=False):
        if loading:
            rows = "".join('<li class="setting-row" aria-hidden="true"><span class="setting-row__text"><span class="skeleton skeleton--text" style="width: 40%;"></span><span class="skeleton skeleton--text" style="width: 65%;"></span></span></li>' for _ in range(2))
        else:
            times = "".join(f'<option{" selected" if t == "07:00" else ""}>{t}</option>' for t in ("06:30", "07:00", "07:30", "08:00", "09:00"))
            sel = f'<select class="select" aria-label="Email time" style="width: auto; min-height: var(--target-comfortable);">{times}</select>'
            rows = (pref("acc-email", "Email me today’s pick", f"Every morning at 07:00, to {EMAIL}", True, sel)
                    + pref("acc-push", "Notifications on this device", "Your browser will ask first", False)
                    + pref("acc-week", "Sunday look-ahead", "The week’s best bets, Sunday at 18:00", True))
        return f'''<section class="settings" aria-labelledby="acc-morning">
            <div class="settings__head"><h2 class="settings__title" id="acc-morning">Your morning pick</h2></div>
            <ul class="settings__list">{rows}</ul>
          </section>'''

    def devices(loading=False):
        if loading:
            rows = '<li class="setting-row" aria-hidden="true"><span class="setting-row__icon skeleton skeleton--circle"></span><span class="setting-row__text"><span class="skeleton skeleton--text" style="width: 45%;"></span><span class="skeleton skeleton--text" style="width: 35%;"></span></span></li>'
            act = ""
        else:
            def dev(name, where, when, phone, current=False):
                tag = f'<span class="setting-row__tag">{icon("check")}This device</span>' if current else ""
                return (f'<li class="setting-row"><span class="setting-row__icon">{icon("smartphone" if phone else "laptop")}</span>'
                        f'<span class="setting-row__text"><span class="setting-row__label">{name}</span><span class="setting-row__hint">{where} · {when}</span></span>{tag}</li>')
            rows = (dev("Chrome on Mac", "Ottawa", "Active now", False, True) + dev("Safari on iPhone", "Ottawa", "2 hours ago", True)
                    + dev("Chrome on Android", "Gatineau", "3 days ago", True))
            act = '<button class="settings__action" type="button">Sign out of other devices</button>'
        return f'''<section class="settings" aria-labelledby="acc-devices">
            <div class="settings__head"><h2 class="settings__title" id="acc-devices">Signed in on</h2>{act}</div>
            <ul class="settings__list">{rows}</ul>
          </section>'''

    def signout(state="ready"):
        if state == "busy":
            btn = f'<button class="btn btn--secondary btn--lg" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Signing out…</button><p class="visually-hidden" role="status">Signing out</p>'
        else:
            btn = f'<button class="btn btn--secondary btn--lg" type="button" data-mock-href="{P("welcome", "signed-out")}">{icon("log-out")}Sign out</button>'
        return f'''<section class="account__signout" aria-labelledby="acc-signout">
            <h2 class="settings__title" id="acc-signout">Sign out</h2>
            <p class="settings__text">Your household stays saved. Sign back in with Google any time.</p>
            {btn}
          </section>'''

    def data():
        return f'''<section class="account__panel" aria-labelledby="acc-data">
            <h2 class="settings__title" id="acc-data">Your data</h2>
            <p class="settings__text">Everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.</p>
            <button class="btn btn--ghost" type="button">{icon("download")}Download my data</button>
            <hr>
            <p>Closing your account deletes it all. Only want to start your household again? Do that from Household.</p>
            <button class="btn btn--danger-quiet" type="button">{icon("trash")}Delete account</button>
          </section>'''

    def body(*, photo=False, loading=False, so="ready", extra=""):
        return f'''      <div class="page page--wide account">
        {header(photo, loading)}
        <div class="account__grid">
          <div class="account__sections">
          {signin(loading)}
          {morning(loading)}
          {devices(loading)}
          </div>
          <div class="account__side">
          {signout(so)}
          {data()}
          </div>
        </div>
        {extra}
      </div>'''

    NOTE = note("The three sections below Sign-in are drawn as designed and specified by later requirements (L2-169).", "top: 5rem; right: 1rem;")
    add("account", "default", "My Account for a signed-in family: avatar, name and email from Google, then Sign-in, the sections later areas own, Sign out and Your data. The account entry is current in the shell.",
        app("account", body()), NOTE)
    add("account", "with-photo", "The same page when Google gave a photo: the photo replaces the initial in the header and in the shell's avatar.",
        app("account", body(photo=True), photo=True))
    add("account", "loading", "Skeleton header and rows while the account loads; Sign out stays ready.",
        app("account", body(loading=True, extra=status("Loading your account…"))))
    add("account", "error", "The account could not be loaded: one alert with Try again, and Sign out so a family is never stuck.",
        app("account", f'''      <div class="page">
        <h1 class="page-title" tabindex="-1">My account</h1>
        {page_error("Couldn’t load your account.", "Nothing has changed. Try again, or sign out if that’s what you came to do.",
                    f'<button class="btn btn--primary" type="button" data-mock-href="{P("account", "loading")}">{icon("refresh")}Try again</button>'
                    f'<button class="btn btn--secondary" type="button" data-mock-href="{P("welcome", "signed-out")}">{icon("log-out")}Sign out</button>')}
      </div>'''))
    add("account", "signing-out", "Sign out was activated: the button is busy and disabled and reads Signing out….",
        app("account", body(so="busy")))
    add("account", "sign-out-failed", "Sign out did not finish: the page stays, the button is ready and a message says so.",
        app("account", body()) + toast_region(toast("danger", "Couldn’t sign you out. Please try again."), alert=True))

    # The signed-in shell on the four tabs (L2-173, L2-174). Built from each page's default so the two never drift.
    HOUSE = re.compile(r'<div class="app__household">\s*<p>(.*?)</p>\s*(<div class="appearance appearance--compact".*?</div>)\s*</div>', re.S)
    TOP = re.compile(r'(<header class="app__top">)(.*?</a>)(.*?)(</header>)', re.S)
    for sid, kind in (("today", "Today"), ("ahead", "Ahead"), ("plans", "Plans"), ("household", "Household")):
        desc, doc = RENDER[(sid, "default")]
        doc, n1 = HOUSE.subn(lambda m: f'<div class="app__household">\n      {m.group(2)}\n      {account_entry(sid, m.group(1))}\n    </div>', doc, count=1)
        doc, n2 = TOP.subn(lambda m: f'{m.group(1)}{m.group(2)}<span class="app__top-end">{m.group(3)}{account_link(sid)}</span>{m.group(4)}', doc, count=1)
        assert n1 == 1 and n2 == 1, (sid, n1, n2)
        if sid == "household":
            old = "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them."
            assert old in doc
            doc = doc.replace(old, "Your household is saved to your Oggio account, so it opens wherever you sign in. Closing your account is on My Account.")
            doc = doc.replace("Delete everything", "Delete everything")
        SCREENS[sid]["states"].insert(1, "signed-in")
        # document() puts the state name and links in the mock bar, so render again from the default body.
        body_html = doc[doc.index('<div class="app">'):doc.index('<nav class="mock-bar"')]
        body_html = body_html[:body_html.rindex("</div>") + 6]
        add(sid, "signed-in", f"The signed-in shell: the same four tabs and an avatar entry to My Account, in the phone top bar and at the foot of the sidebar. Without an account there is no avatar (default).", body_html)
