"""My Account, the avatar entry in the app shell, "Your morning pick", "Signed in on" and "Your data" (L2-169 to L2-223).

Source: Magic Patterns project Oggio, design "Landing", screen "My Account" (frame mH3X7iKHJqG7ghJ57hrXb1) and the shared
AppShell (AccountAvatar, the account entry in the sidebar, the avatar in the phone header). The design's states
(dialog, toast, emailPick, push) belong to later areas; this one adds default, with-photo, loading, error, signing-out and
sign-out-failed, and a signed-in variant of Today, Ahead, Plans and Household.

"Your morning pick" (L2-182 to L2-196) adds email-off, push-asking, push-on, push-blocked, push-unsupported and saving, the
account-toast message, and four artefacts the design does not draw: the morning email, the Sunday look-ahead email, the push
notification and the unsubscribe page. Those four are derived from Today and Ahead copy, marked as such in the README.
"Signed in on" (L2-197 to L2-209) adds devices-only-this, devices-loading, devices-error and devices-many, the dialog account-sign-out-others
(default, one, many, busy, failed) and the message "Signed out of your other devices." (account-toast, info). "Your data" is drawn as designed so the page
is whole and, with the delete dialog, is specified by L2-210 to L2-223.
"Your data" (L2-210 to L2-223) adds export-requesting, export-pending and export-failed, the account-toast messages download, download-pending and
download-failed, the dialog account-delete (default, busy, failed), and two derived artefacts the design does not draw: the export email and the page it opens (export-download).
"""
import re
from html import escape

GOOGLE_G = None  # taken from auth.py so the G is one image


def register(g):
    screen, add, icon, P, note = g["screen"], g["add"], g["icon"], g["P"], g["note"]
    app, ACCOUNT, page_error = g["app"], g["ACCOUNT"], g["page_error"]
    account_avatar, account_entry, account_link = g["account_avatar"], g["account_entry"], g["account_link"]
    mark, wordmark, welcome, N = g["mark"], g["wordmark"], g["welcome"], g["N"]
    PICK, DINO, WEEK, CONF, confidence = g["PICK_STORY"], g["PICK_DINO"], g["WEEK"], g["CONF_LABEL"], g["confidence"]
    toast, toast_region, RENDER, SCREENS = g["toast"], g["toast_region"], g["RENDER"], g["SCREENS"]
    D, dialog, failed = g["D"], g["dialog"], g["failed"]
    import auth
    G = auth.GOOGLE.replace('class="google-g"', 'class="google-g"')
    EMAIL, NAME = ACCOUNT["email"], ACCOUNT["name"]

    REQS = ("L2-169 L2-170 L2-171 L2-172 L2-173 L2-174 L2-175 L2-176 L2-177 L2-178 L2-179 L2-180 L2-181 "
            "L2-182 L2-183 L2-184 L2-185 L2-186 L2-187 L2-188 L2-193 L2-194 L2-195 L2-196 "
            "L2-197 L2-198 L2-199 L2-200 L2-201 L2-206 L2-208 L2-209 "
            "L2-210 L2-211 L2-213 L2-215 L2-219 L2-221 L2-222 "
            "L2-076 L2-078 L2-079 L2-080 L2-082 L2-083 L2-085 L2-086 L2-089 L2-109")
    DEVICE_STATES = ["devices-only-this", "devices-loading", "devices-error", "devices-many"]
    PUSH_STATES = ["email-off", "push-asking", "push-on", "push-blocked", "push-unsupported", "saving"]
    screen("account", "page", "My Account", ["default", "with-photo", "loading", "error", "signing-out", "sign-out-failed"] + PUSH_STATES + DEVICE_STATES + ["export-requesting", "export-pending", "export-failed"], route="/account",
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
        taste = ('<span class="skeleton skeleton--text" aria-hidden="true" style="width: 12rem"></span>' if loading else
                 f'<ul class="settings__list"><li><a class="row-link row-link--columns" href="{P("personalisation")}"><span class="row-link__text"><span class="row-link__label">Personalisation</span>'
                 f'<span class="row-link__value">What you’re into</span></span>{icon("chevron-right")}</a></li></ul>')
        return f'''<section class="settings" aria-labelledby="acc-signin">
            <div class="settings__head"><h2 class="settings__title" id="acc-signin">Sign-in</h2></div>
            <ul class="settings__list">{row}</ul>
            <p class="settings__note">Oggio has no password of its own. Your name and photo come from Google — change them there.</p>
            {taste}
          </section>'''

    def pref(pid, label, hint, on, extra="", *, busy=False, disabled=False):
        """One switch row of "Your morning pick" (L2-182). busy = saving or waiting for the browser; disabled = the browser cannot do it."""
        chk = " checked" if on else ""
        state = (' aria-busy="true" disabled' if busy else " disabled" if disabled else "")
        wait = f'{icon("loader", "icon spin")}' if busy else ""
        lost = icon("bell-off") if disabled else ""
        return (f'<li class="setting-row setting-row--pref{" setting-row--stack" if extra else ""}"><span class="setting-row__text"><span class="setting-row__label" id="{pid}-l">{label}</span>'
                f'<span class="setting-row__hint" id="{pid}-h">{wait}{lost}{hint}</span></span>{extra}'
                f'<label class="switch"><input type="checkbox" role="switch" aria-labelledby="{pid}-l" aria-describedby="{pid}-h"{chk}{state}></label></li>')

    TIMES = ("06:30", "07:00", "07:30", "08:00", "09:00")
    H_ON, H_OFF = "Every morning at 07:00, to " + EMAIL, "Off — you’ll see picks when you open Oggio"
    P_ON, P_ASK = "A nudge when today’s pick is ready, or changes", "Your browser will ask first"
    P_WAIT = "Waiting for your browser…"
    P_BLOCKED = "Blocked in this browser. Allow notifications for Oggio in your browser’s site settings."
    P_NONE = "This browser can’t show notifications."

    DIALOG_FOR = {1: "one", 2: "default", 5: "many"}

    def morning(loading=False, variant="default"):
        if loading:
            rows = "".join('<li class="setting-row" aria-hidden="true"><span class="setting-row__text"><span class="skeleton skeleton--text" style="width: 40%;"></span><span class="skeleton skeleton--text" style="width: 65%;"></span></span></li>' for _ in range(2))
        else:
            email_on = variant not in ("email-off", "saving")
            def sel(disabled=False):
                opts = "".join(f'<option{" selected" if t == "07:00" else ""}>{t}</option>' for t in TIMES)
                return (f'<select class="select select--pill" aria-label="Email time"{" disabled" if disabled else ""}>{opts}</select>')
            if variant == "saving":
                email = pref("acc-email", "Email me today’s pick", H_OFF, False, busy=True) + '<li class="visually-hidden" role="status">Saving</li>'
            else:
                email = pref("acc-email", "Email me today’s pick", H_ON if email_on else H_OFF, email_on, sel() if email_on else "")
            push = {
                "push-asking": pref("acc-push", "Notifications on this device", P_WAIT, False, busy=True),
                "push-on": pref("acc-push", "Notifications on this device", P_ON, True),
                "push-blocked": pref("acc-push", "Notifications on this device", P_BLOCKED, False, disabled=True),
                "push-unsupported": pref("acc-push", "Notifications on this device", P_NONE, False, disabled=True),
            }.get(variant) or pref("acc-push", "Notifications on this device", P_ASK, False)
            rows = email + push + pref("acc-week", "Sunday look-ahead", "The week’s best bets, Sunday at 18:00", True)
        return f'''<section class="settings" aria-labelledby="acc-morning">
            <div class="settings__head"><h2 class="settings__title" id="acc-morning">Your morning pick</h2></div>
            <ul class="settings__list">{rows}</ul>
          </section>'''

    # (name, city, when, phone) of the other devices; this one is Chrome on Mac, Ottawa, Active now.
    TWO = [("Safari on iPhone", "Ottawa", "2 hours ago", True), ("Chrome on Android", "Gatineau", "3 days ago", True)]
    ONE = TWO[:1]
    MANY = [("Safari on iPad", "Ottawa", "25 minutes ago", True), TWO[0], TWO[1],
            ("Edge on Windows", "Montréal", "12 days ago", False), ("Chrome on Android", "Gatineau", "29 days ago", True)]

    def dev(name, where, when, phone, current=False):
        tag = f'<span class="setting-row__tag">{icon("check")}This device</span>' if current else ""
        label = ", ".join(filter(None, (name, where, when, "This device" if current else "")))
        return (f'<li class="setting-row device-row" aria-label="{escape(label)}"><span class="setting-row__icon" aria-hidden="true">{icon("smartphone" if phone else "laptop")}</span>'
                f'<span class="setting-row__text"><span class="setting-row__label">{name}</span><span class="setting-row__hint">{where} · <time>{when}</time></span></span>{tag}</li>')

    def devices(variant="default", others=None):
        """variant: default | loading | error | only. others: the other devices listed (default is the design's two)."""
        others = TWO if others is None else others
        act = ""
        if variant == "loading":
            rows = ('<li class="setting-row" aria-hidden="true"><span class="setting-row__icon skeleton skeleton--circle"></span><span class="setting-row__text">'
                    '<span class="skeleton skeleton--text" style="width: 45%;"></span><span class="skeleton skeleton--text" style="width: 35%;"></span></span></li>'
                    '<li class="visually-hidden" role="status">Loading your devices…</li>')
        elif variant == "error":
            rows = ('<li class="setting-row"><div class="alert alert--danger" role="alert" style="flex: 1;">' + icon("alert-circle") +
                    '<div class="alert__body"><p class="alert__title">Couldn’t load your devices.</p><p>The rest of your account is fine.</p>'
                    f'<div class="cluster" style="margin-top: var(--space-2);"><button class="btn btn--secondary" type="button" data-mock-href="{P("account", "devices-loading")}">{icon("refresh")}Try again</button></div></div></div></li>')
        else:
            others = [] if variant == "only" else others
            rows = dev("Chrome on Mac", "Ottawa", "Active now", False, True) + "".join(dev(*o) for o in others)
            if others:
                act = f'<button class="settings__action" type="button" data-mock-href="{D("account-sign-out-others", DIALOG_FOR[len(others)])}">Sign out of other devices</button>'
        return f'''<section class="settings" aria-labelledby="acc-devices">
            <div class="settings__head"><h2 class="settings__title" id="acc-devices" tabindex="-1">Signed in on</h2>{act}</div>
            <ul class="settings__list">{rows}</ul>
          </section>'''

    def signout(state="ready"):
        if state == "busy":
            btn = f'<button class="btn btn--secondary btn--lg" type="button" aria-busy="true" aria-disabled="true">{icon("loader", "icon spin")}<span class="account__dots" aria-hidden="true">…</span>Signing out…</button><p class="visually-hidden" role="status">Signing out</p>'
        else:
            btn = f'<button class="btn btn--secondary btn--lg" type="button" data-mock-href="{P("welcome", "signed-out")}">{icon("log-out")}Sign out</button>'
        if state == "failed":
            btn = (f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}'
                   '<div class="alert__body"><p>Couldn’t sign you out. Please try again.</p></div></div>\n            ' + btn)
        return f'''<section class="account__signout" aria-labelledby="acc-signout">
            <h2 class="settings__title" id="acc-signout">Sign out</h2>
            <p class="settings__text">Your household stays saved. Sign back in with Google any time.</p>
            {btn}
          </section>'''

    ASK = "Everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file."
    PENDING = f"On its way to {EMAIL}. Requested at 9:42 AM; it can take up to an hour."

    def data(variant="default"):
        """Your data (L2-210). variant: default | requesting | pending | failed (L2-211, L2-215)."""
        if variant == "requesting":
            act = f'<button class="btn btn--ghost" type="button" aria-busy="true" aria-disabled="true">{icon("loader", "icon spin")}Requesting…</button><p class="visually-hidden" role="status">Requesting your file</p>'
        elif variant == "pending":
            act = (f'<button class="btn btn--ghost" type="button" aria-disabled="true" aria-describedby="acc-data-status">{icon("download")}Download my data</button>'
                   f'<p class="settings__note" id="acc-data-status" role="status">{icon("clock")}{PENDING}</p>')
        elif variant == "failed":
            act = ('<div class="alert alert--danger" role="alert" style="margin-top: var(--space-4);">' + icon("alert-circle") +
                   '<div class="alert__body"><p class="alert__title">We couldn’t send your file.</p>'
                   f'<p>Nothing is lost. Try again, and we’ll send it to {EMAIL}.</p>'
                   f'<div class="cluster" style="margin-top: var(--space-2);"><button class="btn btn--secondary" type="button" data-mock-href="{N("account-toast", "download")}">{icon("refresh")}Try again</button></div></div></div>')
        else:
            act = f'<button class="btn btn--ghost" type="button" data-mock-href="{N("account-toast", "download")}">{icon("download")}Download my data</button>'
        return f'''<section class="account__panel" aria-labelledby="acc-data">
            <h2 class="settings__title" id="acc-data">Your data</h2>
            <p class="settings__text">{ASK}</p>
            {act}
            <hr>
            <p>Closing your account deletes it all. Only want to start your household again? Do that from Household.</p>
            <button class="btn btn--danger-quiet" type="button" data-mock-href="{D("account-delete")}">{icon("trash")}Delete account</button>
          </section>'''

    def body(*, photo=False, loading=False, so="ready", extra="", variant="default", dev_variant="default", others=None, data_variant="default"):
        return f'''      <div class="page page--wide account">
        {header(photo, loading)}
        <div class="account__grid">
          <div class="account__sections">
          {signin(loading)}
          {morning(loading, variant)}
          {devices("loading" if loading else dev_variant, others)}
          </div>
          <div class="account__side">
          {signout(so)}
          {data(data_variant)}
          </div>
        </div>
        {extra}
      </div>'''

    NOTE = note("“Your morning pick” (L2-182 to L2-196), “Signed in on” (L2-197 to L2-209) and “Your data” (L2-210 to L2-223) are specified.", "top: 5rem; right: 1rem;")
    add("account", "default", "My Account for a signed-in family: avatar, name and email from Google, then Sign-in, the sections later areas own, Sign out and Your data. The account entry is current in the shell.",
        app("account", body()), NOTE)
    add("account", "with-photo", "The same page when Google gave a photo: the photo replaces the initial in the header and in the shell's avatar.",
        app("account", body(photo=True), photo=True))
    add("account", "loading", "After 200 ms the header and rows show placeholders. Sign out stays ready.",
        app("account", body(loading=True, extra='<p class="visually-hidden" role="status">Loading your account…</p>')))
    add("account", "error", "The account could not be loaded: one alert with Try again, and Sign out so a family is never stuck.",
        app("account", f'''      <div class="page">
        <h1 class="page-title" tabindex="-1">My account</h1>
        {page_error("Couldn’t load your account.", "Nothing has changed. Try again, or sign out if that’s what you came to do.",
                    f'<button class="btn btn--primary" type="button" data-mock-href="{P("account", "loading")}">{icon("refresh")}Try again</button>'
                    f'<button class="btn btn--secondary" type="button" data-mock-href="{P("welcome", "signed-out")}">{icon("log-out")}Sign out</button>')}
      </div>'''))
    add("account", "signing-out", "The focused button shows a spinner and “Signing out…” and ignores repeated activation.",
        app("account", body(so="busy")))
    add("account", "sign-out-failed", "Sign out did not finish: the page stays, the button is ready and a message says so.",
        app("account", body(so="failed")))

    # ---- Your morning pick (L2-182 to L2-196) -------------------------------------------------------------------
    add("account", "email-off", "The morning email is off: the hint says what happens instead and the time select goes away.",
        app("account", body(variant="email-off")))
    add("account", "push-asking", "Notifications on this device was just turned on and the browser is asking: the switch is busy and disabled until the visitor answers. The browser’s own prompt is not part of the page.",
        app("account", body(variant="push-asking")),
        note("The browser draws its own permission prompt. Oggio asks only when the switch is activated, never on load (L2-185).", "top: 5rem; right: 1rem;"))
    add("account", "push-on", "The browser allowed notifications and this device is subscribed.",
        app("account", body(variant="push-on")))
    add("account", "push-blocked", "The browser blocks notifications for Oggio: the switch is off and disabled and the hint says where to allow them.",
        app("account", body(variant="push-blocked")))
    add("account", "push-unsupported", "This browser cannot show notifications: the switch is off and disabled and the hint says so.",
        app("account", body(variant="push-unsupported")))
    add("account", "saving", "A change is being saved: the row keeps its new value, its switch is busy and disabled, the other rows stay usable.",
        app("account", body(variant="saving")))

    screen("account-toast", "notification", "My Account message", ["info", "success", "warning", "danger", "download", "download-pending", "download-failed"], opens_from="account",
           reqs="L2-185 L2-187 L2-195 L2-203 L2-211 L2-088 L2-029")
    add("account-toast", "success", "After any change that saved: “Saved.” with OK, closing by itself after 4.5 s. The design draws this message.",
        app("account", body()) + toast_region(toast("success", "Saved.", "OK", P("account"))),
        note("Shown only once the server has answered. Announced politely; sits 96 px above the bottom on phones (L2-187).", "bottom: 10rem; right: 1rem;"))
    add("account-toast", "warning", "The visitor tried to turn on notifications and the browser blocks them.",
        app("account", body(variant="push-blocked")) + toast_region(toast("warning", "Notifications are blocked for Oggio in this browser.")),
        note("Shown once, when the switch is tried. Oggio never asks the browser again (L2-185).", "bottom: 10rem; right: 1rem;"))
    add("account-toast", "danger", "A change could not be saved: the row is back the way it was.",
        app("account", body()) + toast_region(toast("danger", "Couldn’t save that. It’s back the way it was."), alert=True),
        note("Announced once through role=alert; it stays until dismissed (L2-187).", "bottom: 10rem; right: 1rem;"))

    # ---- Signed in on (L2-197 to L2-209) -------------------------------------------------------------------------
    add("account", "devices-only-this", "After the other devices were signed out, or for a family that only signs in on one: one row, “This device”, and no “Sign out of other devices”.",
        app("account", body(dev_variant="only")))
    add("account", "devices-loading", "The list of devices is loading: the heading, one skeleton row and a hidden status line; the action is not drawn.",
        app("account", body(dev_variant="loading")))
    add("account", "devices-error", "The list of devices could not be loaded: an alert in the section with Try again; the rest of the page stays usable.",
        app("account", body(dev_variant="error")))
    add("account", "devices-many", "Six devices (the most recent first, this one on top): a laptop or a phone icon, a city and how long ago. The design draws three.",
        app("account", body(dev_variant="default", others=MANY)),
        note("Derived: the design draws three devices. Ten is the most an account keeps (L2-200).", "top: 5rem; right: 1rem;"))

    # ---- The confirmation dialog (L2-202, L2-203) ------------------------------------------------------------------
    screen("account-sign-out-others", "dialog", "Sign out of your other devices", ["default", "one", "many", "busy", "failed"], opens_from="account",
           reqs="L2-202 L2-203 L2-208 " + g["R_DIALOG"], na={"invalid": "A confirmation with no inputs."})
    CLOSE = P("account")
    TAIL = "will need to sign in with Google again. You stay signed in here."
    CASES = {"default": ("Safari on iPhone and Chrome on Android", body(), "Two other devices: the names are joined with “and”. Cancel is focused."),
             "one": ("Safari on iPhone", body(others=ONE), "One other device: its name alone."),
             "many": ("Safari on iPad, Safari on iPhone and 3 more", body(others=MANY), "From four names on, the first two are named and the rest counted.")}

    def foot(busy=False):
        if busy:
            return ('<button class="btn" type="button" disabled>Cancel</button>'
                    f'<button class="btn btn--primary" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Signing out…</button>'
                    '<p class="visually-hidden" role="status">Signing out</p>')
        return (f'<button class="btn" type="button" autofocus data-mock-href="{CLOSE}">Cancel</button>'
                f'<button class="btn btn--primary" type="button" data-mock-href="{P("account", "devices-only-this")}">Sign them out</button>')

    for state, (names, under_body, desc) in CASES.items():
        add("account-sign-out-others", state, desc, dialog("Sign out of your other devices?", "", foot(), under=app("account", under_body),
            close_href=CLOSE, desc=f"{names} {TAIL}", sm=True, alert=True))
    add("account-sign-out-others", "busy", "Signing out…: Cancel and the close button are disabled, Escape and outside clicks do nothing.",
        dialog("Sign out of your other devices?", "", foot(True), under=app("account", body()), close_href=CLOSE,
               desc=f"Safari on iPhone and Chrome on Android {TAIL}", sm=True, alert=True, busy=True),
        note("On success the dialog closes, the list shows only this device and the message “Signed out of your other devices.” appears (notifications/account-toast/info).", "top: 4.5rem; right: 1rem;"))
    add("account-sign-out-others", "failed", "Signing out failed: the dialog stays, says so, and “Sign them out” is ready to try again.",
        dialog("Sign out of your other devices?", "", foot().replace("autofocus ", "").replace('type="button" data-mock-href="' + P("account", "devices-only-this") + '"', 'type="button" autofocus'),
               under=app("account", body()), close_href=CLOSE, desc=f"Safari on iPhone and Chrome on Android {TAIL}", sm=True, alert=True,
               top=failed("Couldn’t sign them out. Please try again.", "They may still be signed in.")))

    add("account-toast", "info", "The other devices were signed out: “Signed out of your other devices.” with OK, closing by itself after 4.5 s. The design draws this message in the neutral ink tone.",
        app("account", body(dev_variant="only")) + toast_region(toast("info", "Signed out of your other devices.", "OK", P("account", "devices-only-this"))),
        note("Shown after the server answered. Announced politely; sits 96 px above the bottom on phones (L2-203).", "bottom: 10rem; right: 1rem;"))

    # ---- Your data: the download request and the export states (L2-210 to L2-215) ---------------------------------
    add("account", "export-requesting", "Download my data was activated: the button is busy and keeps focus (aria-disabled) while the request is sent.",
        app("account", body(data_variant="requesting")))
    add("account", "export-pending", "Derived: a file was asked for within the last hour. The button stays but does nothing, and a status line says where the file is going. The design does not draw this.",
        app("account", body(data_variant="pending")),
        note("Derived: the design draws only the button and the message. The line is read as the button’s description (L2-215).", "top: 5rem; right: 1rem;"))
    add("account", "export-failed", "Derived: the job could not send the file after three tries. An alert in the section replaces the button and offers Try again.",
        app("account", body(data_variant="failed")))

    add("account-toast", "download", "Download my data was accepted: “Getting your file ready. We’ll email it to you within an hour.” with OK, closing by itself after 4.5 s. The design draws this message in the neutral ink tone.",
        app("account", body(data_variant="pending")) + toast_region(toast("info", "Getting your file ready. We’ll email it to you within an hour.", "OK", P("account", "export-pending"))),
        note("Shown after the server answered 202. Announced politely; sits 96 px above the bottom on phones (L2-211).", "bottom: 10rem; right: 1rem;"))
    add("account-toast", "download-pending", "Derived: a file is already being made, so nothing new is queued. Same tone and timing as the first message.",
        app("account", body(data_variant="pending")) + toast_region(toast("info", "We’re already getting your file ready. Check your email within the hour.", "OK", P("account", "export-pending"))),
        note("Derived: the design draws one message. Shown when the server answers alreadyPending (L2-211 criterion 3).", "bottom: 10rem; right: 1rem;"))
    add("account-toast", "download-failed", "Derived: the request did not reach the server or failed. The button is ready again; the message stays until dismissed.",
        app("account", body()) + toast_region(toast("danger", "Couldn’t start your download. Please try again."), alert=True),
        note("Announced once through role=alert (L2-211 criterion 4).", "bottom: 10rem; right: 1rem;"))

    # ---- Delete your Oggio account (L2-216, L2-217) ------------------------------------------------------------------
    screen("account-delete", "dialog", "Delete your Oggio account", ["default", "busy", "failed"], opens_from="account",
           reqs="L2-216 L2-217 L2-218 L2-219 L2-221 " + g["R_DIALOG"], na={"invalid": "A confirmation with no inputs; the red, named button is the friction."})
    DEL = ("Your household, weekly plans and every pick go with it, and you’re signed out everywhere. Your Google account isn’t touched. You can’t undo this.")
    DCLOSE = P("account")

    def dfoot(busy=False, retry=False):
        if busy:
            return (f'<button class="btn" type="button" disabled>Keep my account</button>'
                    f'<button class="btn btn--danger" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Deleting…</button>'
                    '<p class="visually-hidden" role="status">Deleting your account</p>')
        return (f'<button class="btn" type="button"{"" if retry else " autofocus"} data-mock-href="{DCLOSE}">Keep my account</button>'
                f'<button class="btn btn--danger" type="button"{" autofocus" if retry else ""} data-mock-href="{D("account-delete", "busy")}">Delete account</button>')

    add("account-delete", "default", "Confirm closing the account; Keep my account is focused, the red button names the action.",
        dialog("Delete your Oggio account?", "", dfoot(), under=app("account", body()), close_href=DCLOSE, desc=DEL, sm=True, alert=True))
    add("account-delete", "busy", "Deleting…: both buttons and the close button are disabled; Escape and outside clicks do nothing.",
        dialog("Delete your Oggio account?", "", dfoot(True), under=app("account", body()), close_href=DCLOSE, desc=DEL, sm=True, alert=True, busy=True),
        note("On success the browser clears the account and drafts and Welcome shows the deleted state (pages/welcome/deleted). The design waits about 800 ms (L2-217).", "top: 4.5rem; right: 1rem;"))
    add("account-delete", "failed", "Derived: deleting failed, so nothing was deleted; the dialog stays and Delete account is ready to try again. The design does not draw this.",
        dialog("Delete your Oggio account?", "", dfoot(retry=True), under=app("account", body()), close_href=DCLOSE, desc=DEL, sm=True, alert=True,
               top=failed("Couldn’t delete your account. Please try again.", "Nothing was deleted.")))

    # ---- Derived previews: not drawn in Magic Patterns (L2-189 to L2-192) ---------------------------------------
    NA_PREVIEW = {k: "A message the family receives; it has no outcome of its own." for k in ("info", "success", "warning", "danger")}
    DERIVED = "Derived from Today and Ahead copy; the Magic Patterns design does not draw it. Open to change."

    def stage(inner, caption):
        return f'''<main id="main" class="preview-stage">
  <h1 class="visually-hidden">{caption}</h1>
  {inner}
  <p class="preview-stage__caption">{DERIVED}</p>
</main>'''

    def meta(subject, when):
        return (f'<dl class="email__meta"><div><dt>From</dt><dd>Oggio &lt;picks@oggio.ca&gt;</dd></div><div><dt>To</dt><dd>{EMAIL}</dd></div>'
                f'<div><dt>Date</dt><dd>{when}</dd></div><div><dt>Subject</dt><dd><strong>{subject}</strong></dd></div></dl>')

    def pick_block(pk, level):
        return (f'<section class="email__pick" aria-label="{pk["title"]}"><h3 class="email__pick-title">{pk["title"]}{confidence(level)}</h3>'
                f'<p class="email__facts">{pk["when"]} · {pk["travel"]} · {pk["price"]}<br>{pk["where"]}</p>'
                f'<p class="why">{mark()}<span>{pk["why"]}</span></p>'
                f'<div class="email__actions"><a class="btn btn--secondary" href="https://www.biblioottawalibrary.ca/" target="_blank" rel="noopener noreferrer">See the details<span class="visually-hidden"> (opens in a new tab)</span></a></div></section>')

    def foot(kind):
        return (f'<p class="email__foot">You get this because you turned on Oggio’s {kind}. <a href="{P("unsubscribe")}">Unsubscribe</a> · '
                f'<a href="{P("account")}">Change in My Account</a></p>')

    screen("morning-email", "notification", "Morning email", ["default"], opens_from="account", reqs="L2-183 L2-184 L2-189 L2-192 L2-193 L2-194", na=NA_PREVIEW)
    add("morning-email", "default", "Derived: the email sent at the chosen time on a day with picks. Subject, heading, up to two picks with their reason, then Open Oggio and an unsubscribe link.",
        stage(f'''<article class="email" aria-label="Morning email">
    {meta("Today: Animal tales storytime", "Saturday 13 June, 7:00 AM")}
    <div class="email__body">
      {wordmark()}
      <div><h2 class="email__title">Two good things today, Maya.</h2><p class="email__lead">Saturday 13 June · Ottawa</p></div>
      {pick_block(PICK, "verified")}
      {pick_block(DINO, "verified")}
      <p class="email__lead">Plans can change. Open Oggio for the latest.</p>
      <div class="email__actions"><a class="btn btn--primary btn--lg" href="{P("today")}">Open Oggio</a></div>
    </div>
    {foot("morning email")}
  </article>''', "Morning email"))

    WEEK2 = [("Monday", "Mon 15", None, None), ("Tuesday", "Tue 16", "Lego builders, St-Laurent branch", "likely"),
             ("Wednesday", "Wed 17", "Pyjama storytime, Rockcliffe Park branch", "likely"), ("Thursday", "Thu 18", None, None),
             ("Friday", "Fri 19", "Family movie night, Main branch", "early"), ("Saturday", "Sat 20", "Dinosaur dig and Lego build, Main branch", "early"),
             ("Sunday", "Sun 21", "Sunday songs and stories, Vanier branch", "early")]
    days = "".join(
        f'<li><span class="email__day">{n}<small>{d}</small></span><span class="email__pickline{"" if t else " email__pickline--none"}">'
        f'<span>{t or "A day at home"}</span>{confidence(c) if c else ""}</span></li>' for n, d, t, c in WEEK2)
    screen("sunday-email", "notification", "Sunday look-ahead email", ["default"], opens_from="account", reqs="L2-186 L2-190 L2-192 L2-193 L2-194", na=NA_PREVIEW)
    add("sunday-email", "default", "Derived: the Sunday 6:00 PM email. The seven days of Ahead with the top pick of each, no reasons, then See the week and an unsubscribe link.",
        stage(f'''<article class="email" aria-label="Sunday look-ahead email">
    {meta("Your week ahead: 5 good days", "Sunday 14 June, 6:00 PM")}
    <div class="email__body">
      {wordmark()}
      <div><h2 class="email__title">Your week ahead.</h2><p class="email__lead">The best bet for each day, Monday to Sunday. Picks firm up as the day gets closer.</p></div>
      <ol class="email__days">{days}</ol>
      <div class="email__actions"><a class="btn btn--primary btn--lg" href="{P("ahead")}">See the week</a></div>
    </div>
    {foot("Sunday look-ahead")}
  </article>''', "Sunday look-ahead email"))

    def push(title, body_, when):
        return (f'<div class="push-notification" role="group" aria-label="Notification"><span class="push-notification__icon" aria-hidden="true">{mark()}</span>'
                f'<span class="push-notification__text"><span class="push-notification__source"><span>Oggio</span><span>{when}</span></span>'
                f'<span class="push-notification__title">{title}</span><span class="push-notification__body">{body_}</span></span></div>')

    screen("push-notification", "notification", "Push notification", ["default", "changed"], opens_from="account", reqs="L2-185 L2-191 L2-193", na=NA_PREVIEW)
    add("push-notification", "default", "Derived: the device notification when today’s pick is ready. Title and the pick’s name and start; nothing about the family.",
        stage(push("Today’s pick is ready", "Animal tales storytime · 11:00 AM", "7:02 AM"), "Push notification"))
    add("push-notification", "changed", "Derived: sent at most once more if the lead pick changes; it replaces the first notification (same tag).",
        stage(push("Today’s pick changed", "Dinosaur dig and Lego build · 2:00 PM", "9:15 AM"), "Push notification, pick changed"))

    screen("unsubscribe", "page", "Unsubscribe", ["default", "sunday", "done", "error", "share", "share-all", "share-done", "share-all-done", "collection", "collection-done"], route="/unsubscribe", opens_from="morning-email", reqs="L2-192 L2-290 L2-338 L2-193 L2-194 L2-078 L2-085",
           na={"loading": "The page has nothing to load: the token is checked when the button is activated.", "empty": "No collection."})
    keep = f'<a class="btn btn--ghost btn--block" href="{P("today")}">Keep them</a>'
    add("unsubscribe", "default", "Derived: the page the email’s Unsubscribe link opens. Opening it changes nothing; the button does.",
        welcome('<h1 class="welcome__title">Stop the morning email?</h1>'
                f'<p class="welcome__lead">We’ll stop sending today’s pick to <strong>{EMAIL}</strong>. You can turn it back on any time in My Account.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("unsubscribe", "done")}">Stop emails</a>{keep}', sample=False))
    add("unsubscribe", "sunday", "Derived: the same page for the Sunday look-ahead.",
        welcome('<h1 class="welcome__title">Stop the Sunday look-ahead?</h1>'
                f'<p class="welcome__lead">We’ll stop sending the week’s best bets to <strong>{EMAIL}</strong>. You can turn it back on any time in My Account.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("unsubscribe", "done")}">Stop emails</a>{keep}', sample=False))
    add("unsubscribe", "done", "Derived: the email is off; the way back is My Account.",
        welcome('<h1 class="welcome__title">You’re unsubscribed</h1>'
                f'<p class="welcome__lead">No more morning emails to <strong>{EMAIL}</strong>. You can turn them back on any time in My Account.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("account")}">Open My Account</a>', sample=False))
    add("unsubscribe", "error", "Derived: the link is invalid or expired; it says nothing about whether an account exists.",
        welcome('<h1 class="welcome__title">This link has expired</h1><p class="welcome__lead">Sign in to change your emails in My Account.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("sign-in")}">Sign in</a>', sample=False))

    # ---- The export email and its download page: derived (L2-214) ----------------------------------------------------
    screen("export-email", "notification", "Export email", ["default"], opens_from="account", reqs="L2-213 L2-214 L2-193", na=NA_PREVIEW)
    add("export-email", "default", "Derived: the email that carries the link to the file, sent to the Google email within the hour. It holds no data, no unsubscribe link and no tracking.",
        stage(f'''<article class="email" aria-label="Export email">
    {meta("Your Oggio data is ready", "Saturday 13 June, 9:51 AM").replace("picks@oggio.ca", "account@oggio.ca")}
    <div class="email__body">
      {wordmark()}
      <div><h2 class="email__title">Your file is ready, Maya.</h2><p class="email__lead">It has everything you’ve told us, the plans you’ve added and the picks we’ve made, in one file.</p></div>
      <div class="email__actions"><a class="btn btn--primary btn--lg" href="{P("export-download")}">Get my file</a></div>
      <p class="email__lead">The link works once, for 7 days, and only when you’re signed in to Oggio as {EMAIL}. Didn’t ask for this? Ignore this email. Nothing was shared.</p>
    </div>
    <p class="email__foot">You get this because you asked for your data in My Account. <a href="{P("account")}">Open My Account</a></p>
  </article>''', "Export email"))

    screen("export-download", "page", "Download your data", ["default", "signed-out", "downloading", "done", "error"], route="/account/export", opens_from="export-email",
           reqs="L2-214 L2-221 L2-078 L2-085", na={"loading": "The page has nothing to load: the link is checked when the button is activated.", "empty": "No collection."})
    FILE = "One file, 14 KB. The link works once."
    add("export-download", "default", "Derived: the page the email’s button opens, for a visitor signed in as the account. Opening it uses nothing up; the button does.",
        welcome('<h1 class="welcome__title">Your data is ready</h1>'
                f'<p class="welcome__lead">{FILE} You’re signed in as <strong>{EMAIL}</strong>.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("export-download", "downloading")}">{icon("download")}Download my data</a>'
                f'<a class="btn btn--ghost btn--block" href="{P("account")}">Open My Account</a>', sample=False))
    add("export-download", "signed-out", "Derived: the link was opened while signed out. The page says nothing about whether the link is valid; it asks for Google first.",
        welcome('<h1 class="welcome__title">Sign in to download</h1>'
                '<p class="welcome__lead">For your safety, your file only downloads when you’re signed in to Oggio as the account it belongs to.</p>',
                f'<a class="btn btn--google btn--lg btn--block" href="{P("export-download")}">{G}Continue with Google</a>', sample=False))
    add("export-download", "downloading", "Derived: the button was pressed and the server is checking the link and sending the file.",
        welcome('<h1 class="welcome__title">Your data is ready</h1>'
                f'<p class="welcome__lead">{FILE} You’re signed in as <strong>{EMAIL}</strong>.</p>',
                f'<button class="btn btn--primary btn--lg btn--block" type="button" aria-busy="true" disabled>{icon("loader", "icon spin")}Preparing your file…</button>'
                '<p class="visually-hidden" role="status">Preparing your file</p>', sample=False))
    add("export-download", "done", "Derived: the file is downloading and the link is now used.",
        welcome('<h1 class="welcome__title">Your file is downloading</h1>'
                '<p class="welcome__lead">The link has now been used. To get another file, ask again in My Account.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("account")}">Open My Account</a>', sample=False))
    add("export-download", "error", "Derived: the link is expired, used, unknown or belongs to another account. One message for all four, so it cannot be used to probe links.",
        welcome('<h1 class="welcome__title">This link has expired</h1>'
                '<p class="welcome__lead">Links to your data work once, for 7 days. Open My Account to ask for a new file.</p>',
                f'<a class="btn btn--primary btn--lg btn--block" href="{P("account")}">Open My Account</a>', sample=False))

    # The signed-in shell on the four tabs (L2-173, L2-174). Built from each page's default so the two never drift.
    TOP = re.compile(r'(<span class="app__top-end">)(.*?)(</span>\s*</div>\s*</header>)', re.S)
    for sid, kind in (("today", "Today"), ("ahead", "Ahead"), ("plans", "Plans"), ("household", "Household")):
        desc, doc = RENDER[(sid, "default")]
        doc, n2 = TOP.subn(lambda m: f'{m.group(1)}{m.group(2)}{account_link(sid)}{m.group(3)}', doc, count=1)
        assert n2 == 1, (sid, n2)
        if sid == "household":
            old = "There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them."
            assert old in doc
            doc = doc.replace(old, "Your household is saved to your Oggio account, so it opens wherever you sign in. Closing your account is on My Account.")
            doc = doc.replace("Delete everything", "Delete everything")
        SCREENS[sid]["states"].insert(1, "signed-in")
        # document() puts the state name and links in the mock bar, so render again from the default body.
        body_html = doc[doc.index('<div class="app">'):doc.index('<nav class="mock-bar"')]
        body_html = body_html[:body_html.rindex("</div>") + 6]
        add(sid, "signed-in", f"The signed-in shell: the same four tabs and an avatar entry to My Account at the end of the top navigation. Without an account there is no avatar (default).", body_html)
