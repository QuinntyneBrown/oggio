"""Family sign up and sign in (L2-152 to L2-168).

Source: Magic Patterns project Oggio, design "Landing", screen "Sign In" (frame cwHSBDSdD9U7P1wPaS2fpt),
with modes signup and signin and the states default, signing-in, cancelled and no-account. The loading, error and
unconfigured states are the ones the manifest and the specs need that the design does not draw.
"""

REQS = "L2-152 L2-153 L2-155 L2-156 L2-158 L2-161 L2-162 L2-163 L2-164 L2-165 L2-166 L2-167 L2-168"
EMAIL = "maya.rossi@gmail.com"
GOOGLE = '<svg class="google-g" aria-hidden="true" viewBox="0 0 48 48"><path fill="#FFC107" d="M43.6 20.5H42V20H24v8h11.3C33.7 32.7 29.2 36 24 36c-6.6 0-12-5.4-12-12s5.4-12 12-12c3.1 0 5.8 1.2 7.9 3.1l5.7-5.7C34 6.1 29.3 4 24 4 12.9 4 4 12.9 4 24s8.9 20 20 20 20-8.9 20-20c0-1.3-.1-2.4-.4-3.5z"/><path fill="#FF3D00" d="M6.3 14.7l6.6 4.8C14.7 15.1 19 12 24 12c3.1 0 5.8 1.2 7.9 3.1l5.7-5.7C34 6.1 29.3 4 24 4 16.3 4 9.7 8.3 6.3 14.7z"/><path fill="#4CAF50" d="M24 44c5.2 0 9.9-2 13.4-5.2l-6.2-5.2C29.2 35.1 26.7 36 24 36c-5.2 0-9.6-3.3-11.3-8l-6.5 5C9.5 39.6 16.2 44 24 44z"/><path fill="#1976D2" d="M43.6 20.5H42V20H24v8h11.3c-.8 2.2-2.2 4.2-4.1 5.6l6.2 5.2C37 39.2 44 34 44 24c0-1.3-.1-2.4-.4-3.5z"/></svg>'


def register(screen, add, icon, wordmark, P, featured, esc, note):
    def google(label, *, busy=False, href="", disabled=False, extra=""):
        go = f' data-mock-href="{href}"' if href else ""
        if busy:
            return (f'<button class="btn btn--google btn--lg" type="button" aria-busy="true" aria-disabled="true">'
                    f'{icon("loader", "icon spin")}{label}</button>')
        return f'<button class="btn btn--google btn--lg" type="button"{go}{" disabled" if disabled else ""}{extra}>{GOOGLE}{label}</button>'

    def alert(text):
        return (f'<div class="alert alert--danger auth__alert" role="alert">{icon("alert-circle")}'
                f'<div class="alert__body"><p>{text}</p></div></div>')

    def page(mode, state):
        signup = mode == "sign-up"
        other = "sign-in" if signup else "sign-up"
        busy = state in ("signing-in", "loading")
        title = "Get a pick for your family, every day" if signup else "Welcome back"
        lead = ("Sign up with Google, then tell us who’s in your family. It takes about two minutes." if signup else
                "Sign in with the Google account you signed up with. Today’s picks are waiting.")
        label = ("Waiting for Google…" if state == "signing-in" else "Signing you in…" if state == "loading" else
                 "Sign up with Google" if signup else "Sign in with Google")
        again = P("sign-up" if signup else "sign-in", "signing-in")
        if state == "no-account":
            inner = f'''<span class="auth__icon">{icon("user-x")}</span>
        <h1 class="auth__title" tabindex="-1">No Oggio account for that email yet</h1>
        <p class="auth__lead"><strong>{EMAIL}</strong> hasn’t signed up. Start a new household with it, or try the Google account you used before.</p>
        <div class="auth__actions">
          <button class="btn btn--accent btn--lg btn--block" type="button" data-mock-href="{P("setup-about", "empty")}">Sign up with {EMAIL}</button>
          {google("Use another Google account", href=again)}
        </div>'''
        else:
            if state == "unconfigured":
                control = google(label, disabled=True) + alert("Google sign-in isn’t available yet. You can keep using Oggio without an account.")
            elif state == "error":
                control = google(label, href=again) + alert("Google sign-in didn’t finish. Please try again.")
            elif state == "cancelled":
                control = google(label, href=again) + alert("The Google window closed before you finished. Try again when you’re ready.")
            elif busy:
                control = google(label, busy=True) + f'<p class="visually-hidden" role="status">{"Waiting for Google" if state == "signing-in" else "Signing you in"}</p>'
            else:
                control = google(label, href=again)
            privacy = (f'<p class="auth__note">{icon("lock")}<span>We get your name, email, Google ID and photo link from Google. We never post or read your contacts.</span></p>'
                       if signup else "")
            legal = ('<p class="auth__legal">By signing up you agree to Oggio’s <a href="../../../../TERMS.md" target="_blank" rel="noopener noreferrer">terms<span class="visually-hidden"> (opens in a new tab)</span></a> and '
                     '<a href="../../../../PRIVACY.md" target="_blank" rel="noopener noreferrer">privacy policy<span class="visually-hidden"> (opens in a new tab)</span></a>.</p>' if signup else "")
            switch = (f'<p class="auth__switch">{"Already have an account?" if signup else "New to Oggio?"} '
                      f'<a href="{P(other)}">{"Sign in" if signup else "Sign up"}</a></p>')
            inner = f'''<h1 class="auth__title" tabindex="-1">{title}</h1>
        <p class="auth__lead">{lead}</p>
        <div class="auth__actions">{control}</div>
        {privacy}
        {switch}
        {legal}'''
        return f'''<div class="auth">
  <div class="auth__col">
    <header class="auth__header">
      <a class="auth__home" href="{P("welcome")}" aria-label="Back to oggio.app">{wordmark("lg")}</a>
      <a class="btn btn--ghost btn--sm" href="{P("welcome")}">{icon("arrow-left")}Back</a>
    </header>
    <main id="main" class="auth__scroll">
      <div class="auth__content">
        {inner}
      </div>
    </main>
  </div>
  <aside class="auth__aside" aria-hidden="true">
    <div class="auth__photo">
      <img src="{featured["image"]}" alt="">
      <div class="auth__pick">
        <p class="auth__pick-label">Today’s pick near Toronto</p>
        <p class="auth__pick-title">{esc(featured["title"])}</p>
        <p class="auth__pick-meta">{esc(featured["when"])} · Hugh’s Room Live · {esc(featured["price"])}</p>
      </div>
    </div>
  </aside>
</div>'''

    DESC = {
        "default": "The Google button, what Oggio takes from Google and the link to the other mode.",
        "signing-in": "The Google window is open: the button is busy and disabled and reads Waiting for Google….",
        "loading": "Google has answered and Oggio is finishing: the same busy button reads Signing you in….",
        "cancelled": "The Google window closed first: an alert says so and the button is ready again.",
        "error": "Google could not be reached or the answer failed a check: one plain alert and a ready button.",
        "unconfigured": "Google sign-in is switched off by configuration: the button is disabled and the alert says so; Oggio still works without an account.",
        "no-account": "Google gave an email with no account: offer to sign up with it, or try another Google account.",
    }
    for sid, mode, title, route, states, na in (
        ("sign-in", "sign-in", "Sign in", "/sign-in",
         ["default", "signing-in", "loading", "cancelled", "no-account", "error", "unconfigured"], {}),
        ("sign-up", "sign-up", "Sign up", "/sign-up",
         ["default", "signing-in", "loading", "cancelled", "error", "unconfigured"],
         {"no-account": "Signing up with an email that has no account just creates one (L2-153)."}),
    ):
        screen(sid, "page", title, states, route=route, reqs=REQS + (" L2-154 L2-157" if mode == "sign-in" else " L2-153 L2-160") + " L2-159",
               opens_from="welcome", na={"empty": "Google is the only way in. There is no collection.", **na})
        for st in states:
            add(sid, st, DESC[st], page(mode, st),
                note("Closing the window or choosing Cancel at Google ends here (L2-156).", "bottom: 5rem; right: 1rem;") if st == "cancelled" else "")
