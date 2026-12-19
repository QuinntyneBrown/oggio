#!/usr/bin/env python3
"""Build the Oggio HTML mocks.

The mocks are static HTML and are reviewed as files; this script only keeps
the shared chrome (app shell, onboarding frame, mock bar) identical across
every file and writes manifest.json from the same registry. Edit content here,
run it, then run check_mocks.py --write to refresh the gallery and coverage.

    python3 docs/mocks/src/build.py
"""
from __future__ import annotations

import html
import json
from pathlib import Path

import events
import score as S
import share

ROOT = Path(__file__).resolve().parent.parent
FOLDER = {"page": "pages", "dialog": "dialogs", "notification": "notifications"}

# --------------------------------------------------------------------------
# Registry: every screen, its states and what cannot happen.
# --------------------------------------------------------------------------
SCREENS: dict[str, dict] = {}
RENDER: dict[tuple[str, str], tuple[str, str]] = {}


def screen(sid, kind, title, states, *, route=None, opens_from=None, na=None, reqs=""):
    SCREENS[sid] = {"id": sid, "kind": kind, "title": title, "states": states,
                    **({"route": route} if route else {}),
                    **({"opens_from": opens_from} if opens_from else {}),
                    "requirements": reqs.split(),
                    "not_applicable": na or {}}


def esc(text: str) -> str:
    return html.escape(text, quote=True)


def href(kind: str, sid: str, state: str = "default") -> str:
    return f"../../{FOLDER[kind]}/{sid}/{state}.html"


def P(sid, state="default"):
    return href("page", sid, state)


def D(sid, state="default"):
    return href("dialog", sid, state)


def N(sid, state):
    return href("notification", sid, state)


# --------------------------------------------------------------------------
# Icons (24-unit grid, 2px stroke, currentColor) and brand marks.
# --------------------------------------------------------------------------
ICONS = {
    "home": '<path d="M3 10.5 12 3l9 7.5"/><path d="M5 9.5V21h14V9.5"/><path d="M10 21v-6h4v6"/>',
    "calendar": '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18M7 14h4M13 18H7"/>',
    "repeat": '<path d="m17 2 4 4-4 4"/><path d="M3 11v-1a4 4 0 0 1 4-4h14"/><path d="m7 22-4-4 4-4"/><path d="M21 13v1a4 4 0 0 1-4 4H3"/>',
    "users": '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"/>',
    "arrow-left": '<path d="m12 19-7-7 7-7M19 12H5"/>',
    "arrow-up-right": '<path d="M7 7h10v10M7 17 17 7"/>',
    "check": '<path d="M20 6 9 17l-5-5"/>',
    "copy": '<rect width="14" height="14" x="8" y="8" rx="2"/><path d="M4 16a2 2 0 0 1-2-2V4a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2"/>',
    "play": '<path d="M6 3.5v17L20 12z"/>',
    "x": '<path d="M18 6 6 18M6 6l12 12"/>',
    "clock": '<circle cx="12" cy="12" r="10"/><path d="M12 6v6l4 2"/>',
    "car": '<path d="M19 17h2a1 1 0 0 0 1-1v-3a2 2 0 0 0-1.5-1.9L16 10l-2.2-2.3A2.5 2.5 0 0 0 12 7H5a1.5 1.5 0 0 0-1.4.9L2.2 10.8A3.7 3.7 0 0 0 2 12v4a1 1 0 0 0 1 1h2"/><circle cx="7" cy="17" r="2"/><path d="M9 17h6"/><circle cx="17" cy="17" r="2"/>',
    "walk": '<circle cx="13" cy="4" r="2"/><path d="m9 20 3-6 3 3v4M7 12l3-4 4 1 3 4M10 8l-1 5"/>',
    "ticket": '<path d="M2 9a3 3 0 0 1 0 6v2a2 2 0 0 0 2 2h16a2 2 0 0 0 2-2v-2a3 3 0 0 1 0-6V7a2 2 0 0 0-2-2H4a2 2 0 0 0-2 2Z"/><path d="M13 5v2M13 17v2M13 11v2"/>',
    "badge-check": '<path d="M3.85 8.62a4 4 0 0 1 4.78-4.77 4 4 0 0 1 6.74 0 4 4 0 0 1 4.78 4.78 4 4 0 0 1 0 6.74 4 4 0 0 1-4.77 4.78 4 4 0 0 1-6.75 0 4 4 0 0 1-4.78-4.77 4 4 0 0 1 0-6.76Z"/><path d="m9 12 2 2 4-4"/>',
    "chevron-right": '<path d="m9 18 6-6-6-6"/>',
    "chevron-left": '<path d="m15 18-6-6 6-6"/>',
    "chevron-down": '<path d="m6 9 6 6 6-6"/>',
    "search": '<circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/>',
    "plus": '<path d="M12 5v14M5 12h14"/>',
    "pencil": '<path d="M17 3a2.85 2.83 0 1 1 4 4L7.5 20.5 2 22l1.5-5.5Z"/><path d="m15 5 4 4"/>',
    "trash": '<path d="M3 6h18M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6M8 6V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"/>',
    "info": '<circle cx="12" cy="12" r="10"/><path d="M12 16v-4M12 8h.01"/>',
    "merge": '<circle cx="18" cy="18" r="3"/><circle cx="6" cy="6" r="3"/><path d="M6 21V9a9 9 0 0 0 9 9"/>',
    "arrow-right": '<path d="M5 12h14M12 5l7 7-7 7"/>',
    "locate": '<path d="M2 12h3M19 12h3M12 2v3M12 19v3"/><circle cx="12" cy="12" r="7"/><circle cx="12" cy="12" r="3"/>',
    "globe": '<circle cx="12" cy="12" r="10"/><path d="M12 2a14.5 14.5 0 0 0 0 20 14.5 14.5 0 0 0 0-20M2 12h20"/>',
    "map-pin": '<path d="M20 10c0 6-8 12-8 12s-8-6-8-12a8 8 0 0 1 16 0Z"/><circle cx="12" cy="10" r="3"/>',
    "check-circle": '<circle cx="12" cy="12" r="10"/><path d="m9 12 2 2 4-4"/>',
    "link": '<path d="M10 13a5 5 0 0 0 7.5.5l3-3a5 5 0 0 0-7-7l-1.7 1.7"/><path d="M14 11a5 5 0 0 0-7.5-.5l-3 3a5 5 0 0 0 7 7l1.7-1.7"/>',
    "cloud-upload": '<path d="M12 13v8M4 14.9A7 7 0 1 1 15.7 8h1.8a4.5 4.5 0 0 1 2.5 8.2M8 17l4-4 4 4"/>',
    "file-json": '<path d="M15 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V7ZM14 2v4a2 2 0 0 0 2 2h4"/><path d="M10 12a1 1 0 0 0-1 1v1a1 1 0 0 1-1 1 1 1 0 0 1 1 1v1a1 1 0 0 0 1 1M14 18a1 1 0 0 0 1-1v-1a1 1 0 0 1 1-1 1 1 0 0 1-1-1v-1a1 1 0 0 0-1-1"/>',
    "clapperboard": '<path d="M20.2 6 3 11l-.9-2.4c-.3-1.1.3-2.2 1.3-2.5l13.5-4c1.1-.3 2.2.3 2.5 1.3Z"/><path d="m6.2 5.3 3.1 3.9M12.4 3.4l3.1 4M3 11h18v8a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2Z"/>',
    "lock": '<rect x="5" y="11" width="14" height="10" rx="2"/><path d="M8 11V7a4 4 0 0 1 8 0v4"/>',
    "shield": '<path d="M12 2 4 5v6c0 5 3.5 9.5 8 11 4.5-1.5 8-6 8-11V5Z"/><path d="m9 12 2 2 4-4"/>',
    "refresh": '<path d="M3 12a9 9 0 0 1 15-6.7L21 8"/><path d="M21 3v5h-5"/><path d="M21 12a9 9 0 0 1-15 6.7L3 16"/><path d="M8 16H3v5"/>',
    "wifi-off": '<path d="M12 20h.01M8.5 16.4a5 5 0 0 1 7 0M2 8.8a15 15 0 0 1 4.2-2.6M10.7 5c4-.4 8.1.9 11.3 3.8M16.9 11.3a10 10 0 0 1 2.2 1.7M5 13a10 10 0 0 1 5.2-2.8M2 2l20 20"/>',
    "alert-triangle": '<path d="m21.7 18-8-14a2 2 0 0 0-3.5 0l-8 14A2 2 0 0 0 4 21h16a2 2 0 0 0 1.7-3"/><path d="M12 9v4M12 17h.01"/>',
    "alert-circle": '<circle cx="12" cy="12" r="10"/><path d="M12 8v4M12 16h.01"/>',
    "sparkles": '<path d="M9.9 15.5a2 2 0 0 0-1.4-1.4l-6.1-1.6a.5.5 0 0 1 0-1l6.1-1.6a2 2 0 0 0 1.4-1.4l1.6-6.1a.5.5 0 0 1 1 0l1.6 6.1a2 2 0 0 0 1.4 1.4l6.1 1.6a.5.5 0 0 1 0 1l-6.1 1.6a2 2 0 0 0-1.4 1.4l-1.6 6.1a.5.5 0 0 1-1 0Z"/>',
    "loader": '<path d="M21 12a9 9 0 1 1-6.2-8.6"/>',
    "external-link": '<path d="M15 3h6v6"/><path d="M10 14 21 3"/><path d="M18 13v6a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h6"/>',
    "log-out": '<path d="M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4"/><path d="m16 17 5-5-5-5"/><path d="M21 12H9"/>',
    "download": '<path d="M21 15v4a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2v-4"/><path d="m7 10 5 5 5-5"/><path d="M12 15V3"/>',
    "smartphone": '<rect width="14" height="20" x="5" y="2" rx="2"/><path d="M12 18h.01"/>',
    "laptop": '<path d="M20 16V7a2 2 0 0 0-2-2H6a2 2 0 0 0-2 2v9m16 0H4m16 0 1.28 2.55a1 1 0 0 1-.9 1.45H3.62a1 1 0 0 1-.9-1.45L4 16"/>',
    "user-x": '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="m17 8 5 5M22 8l-5 5"/>',
    "user-check": '<circle cx="9" cy="7" r="4"/><path d="M2 21v-2a4 4 0 0 1 4-4h6a4 4 0 0 1 4 4v2m0-10 2 2 4-4"/>',
    "sun": '<circle cx="12" cy="12" r="4"/><path d="M12 2v2M12 20v2M4.9 4.9l1.4 1.4M17.7 17.7l1.4 1.4M2 12h2M20 12h2M6.3 17.7l-1.4 1.4M19.1 4.9l-1.4 1.4"/>',
    "moon": '<path d="M12 3a6 6 0 0 0 9 9 9 9 0 1 1-9-9Z"/>',
    "monitor": '<rect x="2" y="3" width="20" height="14" rx="2"/><path d="M8 21h8M12 17v4"/>',
    "bell": '<path d="M6 8a6 6 0 0 1 12 0c0 7 3 9 3 9H3s3-2 3-9"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/>',
    "bell-off": '<path d="M8.7 3A6 6 0 0 1 18 8a21.3 21.3 0 0 0 .6 5"/><path d="M17 17H3s3-2 3-9a4.67 4.67 0 0 1 .3-1.7"/><path d="M10.3 21a1.94 1.94 0 0 0 3.4 0"/><path d="m2 2 20 20"/>',
    "user": '<path d="M19 21v-2a4 4 0 0 0-4-4H9a4 4 0 0 0-4 4v2"/><circle cx="12" cy="7" r="4"/>',
    "baby": '<path d="M9 12h.01"/><path d="M15 12h.01"/><path d="M10 16c.5.3 1.2.5 2 .5s1.5-.2 2-.5"/><path d="M19 6.3a9 9 0 0 1 1.8 3.9 2 2 0 0 1 0 3.6 9 9 0 0 1-17.6 0 2 2 0 0 1 0-3.6A9 9 0 0 1 12 3c2 0 3.5 1.1 3.5 2.5s-.9 2.5-2 2.5c-.8 0-1.5-.4-1.5-1"/>',
    "bike": '<circle cx="18.5" cy="17.5" r="3.5"/><circle cx="5.5" cy="17.5" r="3.5"/><circle cx="15" cy="5" r="1"/><path d="M12 17.5V14l-3-3 4-3 2 3h2"/>',
    "car-front": '<path d="m21 8-2 2-1.5-3.7A2 2 0 0 0 15.646 5H8.4a2 2 0 0 0-1.903 1.257L5 10 3 8"/><path d="M7 14h.01"/><path d="M17 14h.01"/><rect width="18" height="8" x="3" y="10" rx="2"/><path d="M5 18v2"/><path d="M19 18v2"/>',
    "minus": '<path d="M5 12h14"/>',
    "calendar-plus": '<path d="M8 2v4M16 2v4"/><path d="M21 13V6a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h8"/><path d="M3 10h18M16 19h6M19 16v6"/>',
    "calendar-clock": '<path d="M21 7.5V6a2 2 0 0 0-2-2H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h3.5"/><path d="M16 2v4M8 2v4M3 10h5"/><circle cx="16" cy="16" r="6"/><path d="M16 14v2l1 1"/>',
    "more": '<circle cx="5" cy="12" r="1"/><circle cx="12" cy="12" r="1"/><circle cx="19" cy="12" r="1"/>',
    "eye-off": '<path d="M10.7 5.1A10.4 10.4 0 0 1 12 5c6.5 0 10 7 10 7a17.6 17.6 0 0 1-2.2 3.2"/><path d="M6.6 6.6C3.9 8.4 2 12 2 12s3.5 7 10 7a9.7 9.7 0 0 0 5.4-1.6"/><path d="M9.9 9.9a3 3 0 0 0 4.2 4.2"/><path d="m2 2 20 20"/>',
    "rotate-ccw": '<path d="M3 12a9 9 0 1 0 3-6.7L3 8"/><path d="M3 3v5h5"/>',
    "share": '<circle cx="18" cy="5" r="3"/><circle cx="6" cy="12" r="3"/><circle cx="18" cy="19" r="3"/><path d="m8.6 13.5 6.8 4M15.4 6.5l-6.8 4"/>',
    "send": '<path d="m22 2-7 20-4-9-9-4Z"/><path d="M22 2 11 13"/>',
    "mail": '<rect width="20" height="16" x="2" y="4" rx="2"/><path d="m22 7-8.97 5.7a1.94 1.94 0 0 1-2.06 0L2 7"/>',
    "ban": '<circle cx="12" cy="12" r="10"/><path d="m4.9 4.9 14.2 14.2"/>',
    "bus": '<path d="M8 6v6M16 6v6M2 12h20M18 18h2a1 1 0 0 0 1-1V7a3 3 0 0 0-3-3H6a3 3 0 0 0-3 3v10a1 1 0 0 0 1 1h2M10 18h4"/><circle cx="8" cy="18" r="2"/><circle cx="16" cy="18" r="2"/>',
    "message-circle": '<path d="M7.9 20A9 9 0 1 0 4 16.1L2 22Z"/>',
    "heart": '<path d="M19 14c1.5-1.5 3-3.2 3-5.5A5.5 5.5 0 0 0 16.5 3c-1.8 0-3 .5-4.5 2-1.5-1.5-2.7-2-4.5-2A5.5 5.5 0 0 0 2 8.5c0 2.3 1.5 4 3 5.5l7 7Z"/>',
    "bookmark": '<path d="m19 21-7-4-7 4V5a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v16z"/>',
    "calendar-days": '<rect x="3" y="4" width="18" height="18" rx="2"/><path d="M16 2v4M8 2v4M3 10h18M8 14h.01M12 14h.01M16 14h.01M8 18h.01M12 18h.01M16 18h.01"/>',
    "more-horizontal": '<circle cx="5" cy="12" r="1"/><circle cx="12" cy="12" r="1"/><circle cx="19" cy="12" r="1"/>',
}


def icon(name: str, cls: str = "icon") -> str:
    return f'<svg class="{cls}" aria-hidden="true" viewBox="0 0 24 24">{ICONS[name]}</svg>'


MARK_SVG = '<svg class="mark{extra}" aria-hidden="true" viewBox="0 0 100 100"><circle class="mark__ring" cx="50" cy="50" r="41.5"/><circle class="mark__dot" cx="50" cy="50" r="15"/></svg>'


def mark(extra: str = "") -> str:
    return MARK_SVG.format(extra=f" {extra}" if extra else "")


def app_icon() -> str:
    """The icon on a phone: the mark on violet, with the numbers of the design's Logo Sheet."""
    return ('<svg class="app-icon" aria-hidden="true" viewBox="0 0 100 100"><rect class="app-icon__tile" width="100" height="100" rx="23"/>'
            '<circle class="app-icon__ring" cx="50" cy="50" r="25"/><circle class="app-icon__dot" cx="50" cy="50" r="9"/></svg>')


def wordmark(size: str = "", link: str | None = None) -> str:
    cls = "wordmark" + (f" wordmark--{size}" if size else "")
    inner = ('<span aria-hidden="true">oggi</span><svg aria-hidden="true" viewBox="0 0 100 100">'
             '<circle class="mark__ring" cx="50" cy="50" r="41.5"/><circle class="mark__dot" cx="50" cy="50" r="15"/></svg>')
    if link:
        return f'<a class="{cls}" href="{link}" aria-label="Oggio, Today">{inner}</a>'
    return f'<span class="{cls}" role="img" aria-label="Oggio">{inner}</span>'


def email(label: str, subject: str, body: str, foot: tuple[str, ...], *, to: str, sender: str = "Oggio", address: str = "picks@oggio.ca",
          preheader: str = "", logo: str = "", card: str = "", light: bool = False) -> str:
    """An email as a mail app shows it: the lines of the inbox, the card that opens with the logo, and the small print (L2-189, L2-289)."""
    logo = logo or f'<a class="email__logo" href="https://oggio.ca" aria-label="Oggio">{wordmark("lg")}</a>'
    pre = f"<p>{preheader}</p>" if preheader else ""
    return f'''<main id="main" class="preview-stage preview-stage--email"{' data-theme="light"' if light else ""}>
  <h1 class="visually-hidden">{label}</h1>
  <article class="email" aria-label="{label}">
    <div class="email__inbox"><p><strong>{sender}</strong> &lt;{address}&gt;</p><p>To {to}</p><p class="email__subject">{subject}</p>{pre}</div>
    <div class="email__card{f" {card}" if card else ""}">
      {logo}
      {body}
    </div>
    <div class="email__foot">{"".join(f"<p>{line}</p>" for line in foot)}</div>
  </article>
</main>'''


def landscape() -> str:
    """The Angular app's landscape illustration, recoloured through tokens."""
    rays = "".join(
        f'<path transform="rotate({a} 160 99)" d="M160 42v-{14 if i % 2 == 0 else 9}"/>'
        for i, a in enumerate(range(-94, 94, 17)))
    return f'''<svg aria-hidden="true" viewBox="0 0 320 178"><g stroke="var(--color-illo-orange)" stroke-width="5" stroke-linecap="round">{rays}</g><circle cx="160" cy="99" r="46" fill="var(--color-illo-sun)"/><g fill="var(--color-illo-bark)"><ellipse cx="143" cy="86" rx="3.5" ry="5"/><ellipse cx="177" cy="86" rx="3.5" ry="5"/></g><g fill="var(--color-illo-blush)"><ellipse cx="133" cy="97" rx="8" ry="4.5"/><ellipse cx="187" cy="97" rx="8" ry="4.5"/></g><path d="M151 94q9 14 18 0" fill="none" stroke="var(--color-illo-bark)" stroke-linecap="round" stroke-width="3.5"/><path fill="var(--color-illo-cloud)" d="M17 81q-5-14 12-13c0-23 32-27 37-4q19-4 21 17zm202-26q0-9 11-10 4-23 24-12 7 3 8 13 12-4 16 9z"/><g stroke="var(--color-illo-ink)" stroke-width="2.5" fill="none" stroke-linecap="round"><path d="M73 36q8 0 11 6 2-8 9-10M265 82q6 0 8 4 1-6 7-8M242 74q6-1 9 4 1-6 6-8"/></g><path fill="var(--color-illo-lime)" d="M24 133Q99 86 183 122L293 133q-114 59-269 0"/><path fill="var(--color-illo-meadow)" d="M89 152q100-70 209-25-37 35-209 25"/><path fill="var(--color-illo-pine)" d="M19 134q109-12 205 19-137 19-205-19"/><path fill="var(--color-illo-trail)" d="M143 125c61 0 76 5 42 12-39 8-29 11 2 20l-49 1c-36-20 52-21 51-27-2-4-32-5-46-6"/><path fill="var(--color-illo-pine)" d="M55 118c-30 0-5-61 5-40 8 14 16 40-5 40zM249 115c-33 0-3-69 7-43 8 18 16 43-7 43z"/><path d="M55 101v33m-6-26 6 7m195-17v36m0-20 6-8" stroke="var(--color-illo-bark)" stroke-width="3" stroke-linecap="round"/><g fill="var(--color-illo-trail)"><circle cx="90" cy="142" r="3"/><circle cx="100" cy="137" r="2"/><circle cx="75" cy="138" r="2"/><circle cx="218" cy="130" r="2"/></g><g fill="var(--color-illo-blush)"><circle cx="235" cy="137" r="3"/><circle cx="225" cy="143" r="2"/><circle cx="78" cy="119" r="3"/></g></svg>'''


def art(cls: str = "art--pick", tone: str = "") -> str:
    return f'<div class="art {cls}{" art--" + tone if tone else ""}" aria-hidden="true">{landscape()}</div>'


# --------------------------------------------------------------------------
# Document frame and mock bar.
# --------------------------------------------------------------------------
def document(sid: str, state: str, desc: str, body: str, notes: str = "") -> str:
    s = SCREENS[sid]
    kind = s["kind"]
    admin_css = ('<link rel="stylesheet" href="../../../design-system/assets/admin.css">\n'
                 if sid.startswith("admin-") else "")
    cur = ' aria-current="page"'
    states = "".join(
        f'<li><a href="{st}.html"{cur if st == state else ""}>{st}</a></li>'
        for st in s["states"])
    return f'''<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{esc(s["title"])} · {state} — Oggio mocks</title>
<meta name="mock:kind" content="{kind}">
<meta name="mock:screen" content="{sid}">
<meta name="mock:state" content="{state}">
<meta name="mock:requirements" content="{" ".join(s["requirements"])}">
<meta name="description" content="{esc(desc)}">
<link rel="stylesheet" href="../../../design-system/tokens/tokens.css">
<link rel="stylesheet" href="../../../design-system/assets/components.css">
{admin_css}<link rel="stylesheet" href="../../assets/mock.css">
</head>
<body>
<a class="skip-link" href="#main">Skip to content</a>
{body}
{notes}
<nav class="mock-bar" aria-label="Mock navigation">
  <a class="mock-bar__home" href="../../index.html" aria-label="All mocks">⌂</a>
  <span class="mock-bar__screen">{esc(s["title"])}</span>
  <ul class="mock-bar__states">{states}</ul>
  <button type="button" data-theme-toggle aria-pressed="false">☾ Dark</button>
  <button type="button" data-chrome-toggle aria-label="Hide mock chrome">×</button>
</nav>
<script src="../../assets/mock.js"></script>
</body>
</html>
'''


def note(text: str, pos: str = "top: 5rem; right: 1rem;") -> str:
    return f'<p class="mock-note" style="{pos}">{text}</p>'


def add(sid: str, state: str, desc: str, body: str, notes: str = ""):
    RENDER[(sid, state)] = (desc, document(sid, state, desc, body, notes))


# --------------------------------------------------------------------------
# Cast and catalog (also written at the top of README.md).
# Today is Saturday 13 June 2026, about 8:40 in the morning, Ottawa time.
# Copy in quotes in docs/specs/L2.md is used verbatim.
# --------------------------------------------------------------------------
YOU = "Maya"
HOUSEHOLD_LINE = "Maya’s household&nbsp;· Ottawa"
INTERESTS = ["Animals", "Nature walks", "Painting", "Dancing", "Live music", "Swimming", "Dinosaurs", "Lego",
             "Football", "Cooking", "Cycling", "Theatre", "Science", "Books", "Markets", "Films"]
LUCA = ["Live music", "Cooking", "Cycling"]
LEO = ["Dinosaurs", "Lego", "Swimming"]
ADA = ["Animals", "Painting", "Dancing"]
LICENCE = ('<small class="attribution">Contains information licensed under the '
           '<a href="https://ottawa.ca/en/city-hall/open-transparent-and-accountable-government/open-data/open-data-licence-version-20" target="_blank" rel="noopener noreferrer">Open Government Licence – City of Ottawa</a>. '
           'Branch locations © <a href="https://www.openstreetmap.org/copyright" target="_blank" rel="noopener noreferrer">OpenStreetMap contributors</a>.</small>')
OPL = "https://booking.biblioottawalibrary.ca/en/rss-events"

PLANS = [
    {"title": "Swimming", "who": "Leo", "day": "Tue", "dayname": "Tuesday", "from": "16:00", "until": "17:00", "place": "Plant Recreation Centre"},
    {"title": "Ballet", "who": "Ada", "day": "Sat", "dayname": "Saturday", "from": "09:00", "until": "10:00", "place": "Studio Mouvement, New Edinburgh"},
    {"title": "Mass", "who": "Everyone", "day": "Sun", "dayname": "Sunday", "from": "10:00", "until": "11:15", "place": "St Brigid’s, Lowertown"},
]
MORE_PLANS = [
    ("Football practice", "Leo", "Mon", "18:00", "19:15", "Optimist Park"), ("Art club", "Ada", "Wed", "15:45", "16:45", "Rideau branch"),
    ("Choir rehearsal", "Luca", "Thu", "19:30", "21:00", "St Brigid’s, Lowertown"), ("Dinner at Nonna’s", "Everyone", "Fri", "17:30", "20:00", ""),
    ("Family swim", "Everyone", "Sat", "15:00", "16:00", "Plant Recreation Centre"), ("Gymnastics", "Ada", "Sun", "13:30", "14:30", "Ottawa Gymnastics Centre"),
    ("Cycling club", "Luca", "Sun", "07:00", "09:00", "Rideau Canal pathway"), ("Lego league", "Leo", "Wed", "18:00", "19:00", "Main branch"),
    ("Yoga", "Maya", "Mon", "06:30", "07:30", "Beechwood studio"), ("Piano lesson", "Leo", "Thu", "16:30", "17:00", "Ms Tremblay’s"),
    ("Book club", "Maya", "Tue", "19:30", "21:00", "Rockcliffe Park branch"), ("Market run", "Everyone", "Sat", "11:30", "12:30", "ByWard Market"),
    ("Speech therapy", "Ada", "Mon", "15:30", "16:15", "CHEO clinic"), ("Scouts", "Leo", "Fri", "18:30", "20:00", "St Brigid’s hall"),
    ("Cooking class", "Luca", "Wed", "19:00", "21:00", "Algonquin campus"), ("Grandparents’ call", "Everyone", "Sun", "17:00", "17:30", ""),
    ("Swim team", "Leo", "Sat", "07:00", "08:30", "Plant Recreation Centre"), ("Drama club", "Ada", "Thu", "15:45", "16:45", "School gym"),
    ("Running group", "Maya", "Sat", "06:30", "07:30", "Rockcliffe Park"), ("Tutoring", "Leo", "Mon", "16:30", "17:30", "Main branch"),
    ("Dance class", "Ada", "Wed", "17:00", "18:00", "Studio Mouvement"), ("Band practice", "Luca", "Fri", "20:00", "22:00", "Garage"),
    ("Pottery", "Maya", "Thu", "19:00", "21:00", "Ottawa School of Art"), ("Volunteer shift", "Maya", "Sun", "14:00", "16:00", "Food bank"),
    ("Chess club", "Leo", "Tue", "18:00", "19:00", "St-Laurent branch"), ("Playgroup", "Ada", "Fri", "09:30", "11:00", "Community centre"),
    ("Rowing", "Luca", "Tue", "06:00", "07:30", "Rideau Canoe Club"),
]
DAY_ORDER = ["Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun"]
DAY_NAME = dict(zip(DAY_ORDER, ["Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday", "Sunday"]))


def more_plans(n):
    return [{"title": t, "who": w, "day": d, "dayname": DAY_NAME[d], "from": a, "until": b, "place": pl} for t, w, d, a, b, pl in MORE_PLANS[:n]]


PICK_STORY = {"title": "Animal tales storytime", "when": "11:00 AM – 11:45 AM", "where": "Rockcliffe Park branch, Ottawa Public Library",
              "travel": "6 min drive", "price": "Free", "why": "Ada loves animals, a 6-minute drive away. It starts after Ada's Ballet.",
              "check": "Verified today", "ages": "Ages 3–8"}
PICK_DINO = {"title": "Dinosaur dig and Lego build", "when": "2:00 PM – 3:30 PM", "where": "Main branch, Ottawa Public Library",
             "travel": "14 min drive", "price": "Free", "why": "Leo loves dinosaurs, a 14-minute drive away.", "check": "Verified today", "ages": "Ages 5+"}
TOMORROW = {"title": "Sunday songs and stories", "why": "Luca loves live music, a 9-minute drive away. It starts after Mass."}
DATE_XS = "Saturday 13 June"

WEEK = [
    ("Today", "Sat 13", "Animal tales storytime, Rockcliffe Park branch", "verified", "After Ballet"),
    ("Tomorrow", "Sun 14", "Sunday songs and stories, Vanier branch", "likely", "After Mass"),
    ("Monday", "Mon 15", None, None, None),
    ("Tuesday", "Tue 16", "Lego builders, St-Laurent branch", "likely", "After Swimming"),
    ("Wednesday", "Wed 17", "Pyjama storytime, Rockcliffe Park branch", "likely", None),
    ("Thursday", "Thu 18", None, None, None),
    ("Friday", "Fri 19", "Family movie night, Main branch", "early", None),
]
# The line under each pick, its score (None is New) and how many outings that day has in all (L2-041).
WEEK_MORE = [
    ("Plus Dinosaur dig and Lego build at 2:00 PM", 91, 42),
    ("Ada loves music, a 9-minute drive away.", 84, 41),
    ("Nothing fits yet", None, 0),
    ("Leo loves building, a 12-minute drive away.", 72, 27),
    ("Ada loves stories, a 6-minute drive away.", None, 22),
    ("More nearby options", None, 31),
    ("An 8-minute drive that fits your schedule.", 66, 33),
]
CONF_LABEL = {"verified": "Verified", "likely": "Likely", "early": "Early look"}


def confidence(level: str) -> str:
    return (f'<span class="confidence confidence--{level}"><span class="confidence__bars" aria-hidden="true">'
            f'<i></i><i></i><i></i></span>{CONF_LABEL[level]}</span>')


APPEARANCE = [("light", "Light", "sun"), ("dark", "Dark", "moon"), ("system", "Auto", "monitor")]


def appearance(compact: bool = False) -> str:
    """The Appearance switch (L2-109). Icon-only when compact; mock.js drives the theme from it."""
    name = "appearance-rail" if compact else "appearance-page"
    options = []
    for value, label, ic in APPEARANCE:
        checked = " checked" if value == "system" else ""
        aria = f' aria-label="{label}"' if compact else ""
        tip = f' title="{"Match this device" if value == "system" else label}"' if compact else ""
        text = "" if compact else f"<span>{label}</span>"
        options.append(f'<label class="appearance__option"{tip}><input type="radio" name="{name}" value="{value}"{checked}{aria}>{icon(ic)}{text}</label>')
    cls = "appearance appearance--compact" if compact else "appearance"
    return f'<div class="{cls}" role="radiogroup" aria-label="Appearance">{"".join(options)}</div>'


# Requirement IDs shared by every screen of a kind (docs/specs/L2.md).
R_SETUP = "L2-006 L2-008 L2-009 L2-010 L2-224 L2-225 L2-226 L2-231 L2-078 L2-082 L2-083 L2-084 L2-085 L2-087 L2-088 L2-089 L2-109"
R_APP = "L2-075 L2-076 L2-238 L2-239 L2-078 L2-079 L2-080 L2-082 L2-083 L2-085 L2-086 L2-089 L2-109 L2-173 L2-174"
R_DIALOG = "L2-081 L2-087 L2-088 L2-089"
R_MSG = "L2-081 L2-088"

# --------------------------------------------------------------------------
# App shell: sidebar from MD, bottom tabs below (L2-075, L2-082, L2-083).
# --------------------------------------------------------------------------
NAV = [("today", "Today", "home"), ("ahead", "Ahead", "calendar"), ("plans", "Plans", "repeat"), ("household", "Household", "users")]


# The signed-in family (Google's name, email and photo) for the avatar entry (L2-173, L2-181).
ACCOUNT = {"name": "Maya Rossi", "email": "maya.rossi@gmail.com", "initial": "M", "since": "June 2"}
PHOTO = ("data:image/svg+xml;utf8,%3Csvg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 72 72'%3E%3Crect width='72' height='72' fill='%23c9d8e6'/%3E"
         "%3Ccircle cx='36' cy='28' r='13' fill='%23f1c9a5'/%3E%3Cpath d='M12 72c2-16 12-24 24-24s22 8 24 24z' fill='%23365a7a'/%3E%3Cpath d='M22 26c0-10 7-16 15-16s13 6 13 14c-4-4-10-6-16-6s-9 3-12 8z' fill='%234a3328'/%3E%3C/svg%3E")


def account_avatar(size: str = "", photo: bool = False, skeleton: bool = False) -> str:
    """The round avatar: Google's photo, or the first letter of the name (L2-181). Decorative: the name is beside it."""
    cls = "account-avatar" + (f" account-avatar--{size}" if size else "") + (" account-avatar--skeleton skeleton" if skeleton else "")
    if skeleton:
        return f'<span class="{cls}" aria-hidden="true"></span>'
    dims = {"": 34, "rail": 36, "profile": 72}[size]
    img = f'<img src="{PHOTO}" alt="" width="{dims}" height="{dims}" referrerpolicy="no-referrer" decoding="async">' if photo else ""
    return f'<span class="{cls}" aria-hidden="true">{ACCOUNT["initial"]}{img}</span>'


def account_link(active: str, photo: bool = False) -> str:
    """Phone top bar: the avatar as a link named My account."""
    cur = ' aria-current="page"' if active == "account" else ""
    return f'<a class="account-link" href="{P("account")}" aria-label="My account"{cur}>{account_avatar(photo=photo)}</a>'


def account_entry(active: str, household: str, photo: bool = False) -> str:
    """Sidebar foot: avatar, name and household line as one link."""
    cur = ' aria-current="page"' if active == "account" else ""
    return (f'<a class="account-entry" href="{P("account")}"{cur}><span class="visually-hidden">My account: </span>{account_avatar("rail", photo)}'
            f'<span class="account-entry__text"><span class="account-entry__name">{ACCOUNT["name"]}</span>'
            f'<span class="account-entry__line">{household}</span></span></a>')


def app(active: str, main: str, *, top_right: str = "", household: str = HOUSEHOLD_LINE, signed_in: bool = False, photo: bool = False) -> str:
    """The app shell: a top navigation from MD, a bottom bar below (L2-238, L2-239). A household with no account sees no avatar (L2-174)."""
    signed_in = signed_in or active == "account"
    links = []
    for sid, label, ic in NAV:
        cur = ' aria-current="page"' if sid == active else ""
        links.append(f'<a href="{P(sid)}"{cur}>{icon(ic)}{label}</a>')
    pills = "".join(f"<li>{a}</li>" for a in links)
    right = f'{top_right}{account_link(active, photo)}' if signed_in else top_right
    return f'''<div class="app">
  <header class="app__top">
    <div class="app__top-inner">
      {wordmark("lg", P("today"))}
      <nav class="top-nav" aria-label="Primary"><ul>{pills}</ul></nav>
      <span class="app__top-end">{right}</span>
    </div>
  </header>
  <main id="main" class="app__main">
{main}
  </main>
  <footer class="app__foot"><p>{household}</p>{appearance(compact=True)}</footer>
  <nav class="bottom-nav" aria-label="Primary"><ul>{pills}</ul></nav>
</div>'''


def inert(page_html: str) -> str:
    return f'<!-- The page underneath stays visible for context but is inert while the overlay is open. -->\n<div inert aria-hidden="true">\n{page_html}\n</div>'


def toast_region(*toasts: str, alert: bool = False) -> str:
    role = 'role="alert" aria-live="assertive"' if alert else 'role="status" aria-live="polite"'
    return f'<div class="toast-region" {role}>{"".join(toasts)}</div>'


def toast(tone: str, text: str, action: str = "", action_href: str = "", ic: str | None = None) -> str:
    ic = ic or {"success": "check-circle", "info": "info", "warning": "alert-triangle", "danger": "alert-circle"}[tone]
    go = f' data-mock-href="{action_href}"' if action_href else ""
    act = f'<button class="toast__action" type="button"{go}>{action}</button>' if action else ""
    return (f'<div class="toast toast--{tone}">{icon(ic)}<div class="toast__body"><p class="toast__text">{text}</p></div>{act}'
            f'<button class="close" type="button" aria-label="Dismiss">{icon("x", "icon icon--sm")}</button></div>')


def page_error(title: str, text: str, actions: str) -> str:
    return f'''<div class="page-error" role="alert">
        <span class="page-error__icon">{icon("alert-circle", "icon icon--lg")}</span>
        <h2 class="page-error__title">{title}</h2>
        <p>{text}</p>
        <div class="cluster">{actions}</div>
      </div>'''


def status(text: str, live: bool = True) -> str:
    role = ' role="status"' if live else ""
    return f'<p class="hint"{role} style="margin-top: var(--space-4);">{icon("loader", "icon spin")}{text}</p>'


# --------------------------------------------------------------------------
# Onboarding: seven grouped screens (L2-005), progress and Back (L2-009), footer (L2-225).
# --------------------------------------------------------------------------
GROUP_KEYS = ["about", "partner", "children", "faith", "location", "driving", "commitments"]
SECTIONS = {"about": "About you", "partner": "Your partner", "children": "Children", "faith": "Faith",
            "location": "Where you live", "driving": "Getting about", "commitments": "Weekly plans"}
# The groups that apply when "Who's at home?" is answered otherwise (L2-005).
ONLY_PARTNER = [k for k in GROUP_KEYS if k != "children"]
ONLY_KIDS = [k for k in GROUP_KEYS if k != "partner"]
SOLO = [k for k in GROUP_KEYS if k not in ("partner", "children")]


def onboard(key: str, back: str, title: str, lead: str, body: str, *, primary: str = "Continue", disabled: bool = False,
            next_href: str = "", secondary: str = "", top: str = "", busy: bool = False, groups: list[str] | None = None,
            live: str = "") -> str:
    keys = groups or GROUP_KEYS
    step, total = keys.index(key), len(keys)
    items = []
    for i, k in enumerate(keys):
        name = SECTIONS[k]
        if i < step:
            items.append(f'<li data-done><span class="onboard__num">{icon("check")}</span>{name}<span class="visually-hidden"> (done)</span></li>')
        elif i == step:
            items.append(f'<li aria-current="step"><span class="onboard__num">{i + 1}</span>{name}</li>')
        else:
            items.append(f'<li><span class="onboard__num">{i + 1}</span>{name}</li>')
    go = f' data-mock-href="{next_href}"' if next_href and not busy and not disabled else ""
    state = ' aria-busy="true" disabled' if busy else (" disabled" if disabled else "")
    back_link = 'role="link" aria-disabled="true"' if busy else f'href="{back}"'
    pct = f"{max(6, (step + 1) * 100 / (total + 1)):g}"
    live_html = f'<p class="onboard__live" role="status" aria-live="polite" aria-atomic="true">{live}</p>'
    return f'''<div class="onboard">
  <aside class="onboard__aside" aria-label="Setup steps">
    <div class="onboard__brand">{wordmark("xl")}{appearance(compact=True)}</div>
    <p class="onboard__aside-title">Setting up your household</p>
    <ol class="onboard__steps">{"".join(items)}</ol>
    <div class="onboard__foot">
      <p class="onboard__note">Your answers save as you go. Close the tab and you'll come back to this question.</p>
      <p class="onboard__of">{step + 1} <span>of {total}</span></p>
    </div>
  </aside>
  <div class="onboard__col">
    <header class="onboard__top">
      <a class="onboard__back" {back_link} aria-label="Back to the previous question">{icon("arrow-left")}<span class="onboard__word" aria-hidden="true">Back</span></a>
      <div class="onboard__progress" role="progressbar" aria-label="Question {step + 1} of {total}" aria-valuenow="{pct}" aria-valuemin="0" aria-valuemax="100" style="--value: {pct}%"><span></span></div>
      <span class="onboard__count" aria-hidden="true">{step + 1}/{total}</span>
      <button class="onboard__privacy" type="button" aria-label="Privacy" data-mock-href="{D("privacy")}">{icon("shield")}<span class="onboard__word">Privacy</span></button>
    </header>
    <main id="main" class="onboard__content">
      {top}
      <h1 class="question" tabindex="-1">{title}</h1>
      <p class="lead question-lead">{lead}</p>
      <form id="step" class="question-body" novalidate>
{body}
      </form>
    </main>
    <footer class="onboard__footer">
      <div class="onboard__bar">
        {live_html}
        {secondary}<button class="btn btn--primary btn--lg" type="submit" form="step"{go}{state}>{primary}</button>
      </div>
    </footer>
  </div>
</div>'''


def chip_input(name: str, label: str, checked: bool = False, kind: str = "radio", extra: str = "", disabled: bool = False) -> str:
    return (f'<label class="chip{extra}"><input type="{kind}" name="{name}" value="{esc(label)}"'
            f'{" checked" if checked else ""}{" disabled" if disabled else ""}>'
            f'{icon("check", "icon chip__check")}{label}</label>')


def toggle_chip(label: str, pressed: bool, disabled: bool = False) -> str:
    return (f'<button class="chip" type="button" aria-pressed="{"true" if pressed else "false"}"{" disabled" if disabled else ""}>'
            f'{icon("check", "icon chip__check")}{label}</button>')


def field(fid: str, label: str, value: str = "", *, typ: str = "text", help_text: str = "", error: str = "",
          placeholder: str = "", extra: str = "", attrs: str = "", readonly: bool = False, disabled: bool = False) -> str:
    described = [x for x, on in ((f"{fid}-error", error), (f"{fid}-help", help_text)) if on]
    db = f' aria-describedby="{" ".join(described)}"' if described else ""
    inv = ' aria-invalid="true"' if error else ""
    ph = f' placeholder="{esc(placeholder)}"' if placeholder else ""
    val = f' value="{esc(value)}"' if value else ""
    help_html = f'<span class="field__help" id="{fid}-help">{help_text}</span>' if help_text else ""
    err_html = f'<span class="field__error" id="{fid}-error" role="alert">{icon("alert-circle")}{error}</span>' if error else ""
    return (f'<div class="field{extra}"><label class="field__label" for="{fid}">{label}</label>'
            f'<input class="input" id="{fid}" name="{fid}" type="{typ}"{val}{ph}{db}{inv}{" readonly" if readonly else ""}{" disabled" if disabled else ""}{attrs}>{err_html}{help_html}</div>')


def save_failed(msg: str = "Couldn’t save. Please try again.", *, note="Your answer is still here.", focus=False) -> str:
    target = ' tabindex="-1" autofocus' if focus else ""
    return (f'<div class="alert alert--danger form-summary" role="alert"{target}>{icon("alert-circle")}<div class="alert__body">'
            f'<p class="alert__title">{msg}</p><p>{note}</p></div></div>')


def server_error(msg: str) -> str:
    return (f'<div class="alert alert--danger form-summary" role="alert" tabindex="-1" autofocus>{icon("alert-circle")}<div class="alert__body">'
            f'<p class="alert__title">{msg}</p></div></div>')


def loading_body(rows=2):
    sk = "\n".join('<span class="skeleton skeleton--row"></span>' for _ in range(rows))
    return f'<div class="stack" aria-hidden="true">{sk}</div>\n{status("Opening your household…")}'


def setup_states(sid, key, back, title, lead, render, *, next_href, extra=None, invalid=None, primary="Continue",
                 secondary=None, empty=None, live=""):
    """The common states for one question. `render(disabled)` returns the form body."""
    sec = secondary or (lambda disabled=False: "")
    add(sid, "default", f"{title} — answered and ready to continue.",
        onboard(key, back, title, lead, render(), next_href=next_href, primary=primary, secondary=sec(), live=live))
    add(sid, "loading", "The question frame while the household loads.",
        onboard(key, back, f'<span class="skeleton skeleton--title" aria-hidden="true"></span><span class="visually-hidden">Loading the question</span>',
                '<span class="skeleton skeleton--text" aria-hidden="true"></span>', loading_body(), disabled=True, primary=primary))
    problem = save_failed(focus=True)
    beside_field = key in ("about", "location", "faith")
    error_body = "        " + problem + "\n" + render() if beside_field else render()
    error_page = onboard(key, back, title, lead, error_body, next_href=next_href,
                         top="" if beside_field else problem, primary=primary, secondary=sec(), live=live)
    add(sid, "finish-error" if key == "commitments" else "error", "The connection failed. The message receives focus and the answers stay available to retry (L2-010).",
        "\n".join(line.rstrip() for line in error_page.splitlines()))
    label = "Finishing…" if key == "commitments" else "Saving…"
    add(sid, "submitting", "The group is read-only and a second press sends nothing (L2-010).",
        onboard(key, back, title, lead, render(True), busy=True, primary=label, secondary=sec(True), live=live))
    if invalid:
        desc, body, top = invalid
        add(sid, "invalid", desc, onboard(key, back, title, lead, body, top=top, primary=primary, secondary=sec()),
            note("Focus moves to the message; the answer stays as typed.", "top: 7rem; right: 1rem;"))
    if empty:
        desc, body = empty
        add(sid, "empty", desc, onboard(key, back, title, lead, body, disabled=True, primary=primary, secondary=sec()))
    for state, (desc, html, notes) in (extra or {}).items():
        add(sid, state, desc, html, notes)


NO_COLLECTION = "A single question; there is no collection to be empty."

# ==========================================================================
# PAGES
# ==========================================================================

# ---- Welcome (L2-001 – L2-004) -------------------------------------------
screen("welcome", "page", "Welcome", ["default", "resume", "reviewed", "deleted", "signed-out", "loading", "error"], route="/",
       reqs="L2-001 L2-002 L2-003 L2-004 L2-159 L2-071 L2-217 L2-078 L2-079 L2-083 L2-084",
       na={"empty": "The welcome page has no collection."})

FEATURED = {
    "dow": "SAT",
    "day": "19",
    "title": "Charlie Brown Christmas",
    "when": "2:00 PM – 3:30 PM",
    "where": "Hugh’s Room Live, Toronto",
    "price": "From $16.37",
    "image": "../../assets/charlie-brown-christmas.jpg",
    "alt": "A jazz trio performing A Charlie Brown Christmas for a multicultural Toronto family audience at Hugh’s Room Live",
}


def welcome(copy: str, actions: str, top: str = "", sample: bool = True) -> str:
    """The shell of the pages an email opens: downloads and stopping emails."""
    card = f'''
    <div class="sample-card">
      <span class="verified">{icon("badge-check")}Verified today</span>
      <span class="sample-card__title">{PICK_STORY["title"]}</span>
      <span class="pick-mini__meta">11:00 AM · 6 min drive · Free</span>
      <span class="why">{mark()}<span>Ada loves animals, a 6-minute drive away.</span></span>
    </div>''' if sample else ""
    return f'''<div class="welcome-layout">
<main id="main" class="welcome">
  {wordmark("xl")}
  <div class="welcome__art">{art("art--pick")}</div>
  <div class="welcome__copy">{top}{copy}</div>
  <div class="welcome__actions">{actions}</div>
</main>
<div class="welcome-side" aria-hidden="true">
  <div class="welcome-side__inner">
    {art("art--pick")}{card}
  </div>
</div>
</div>'''


def landing(*, resuming: bool = False, deleted: bool = False, loading: bool = False, top: str = "", signed_out: bool = False,
            reviewed: str = "") -> str:
    """Landing / Welcome screen per Magic Patterns (Landing design, Welcome screen)."""
    if loading:
        return f'''<main id="main" class="landing" aria-busy="true">
  <h1 class="visually-hidden">Opening Oggio</h1>
  <header class="landing__header">
    {wordmark("lg")}
    <div class="landing__head-actions" aria-hidden="true" style="height: var(--control-height-lg);"></div>
  </header>
</main>'''
    else:
        if resuming:
            head_actions = (f'<button class="btn btn--ghost btn--lg" type="button" data-mock-href="{P("setup-about", "empty")}">Start over</button>'
                            f'<button class="btn btn--accent btn--lg" type="button" data-mock-href="{P("setup-faith")}">Carry on</button>')
            copy = (f'    <h1 class="landing__title">Welcome back, {YOU}.</h1>\n'
                    '    <p class="landing__lead">You stopped at “Does your family follow a faith?”</p>')
            primary_md = f'<button class="btn btn--primary btn--lg" type="button" data-mock-href="{P("setup-faith")}">Carry on</button>'
            foot = (f'<button class="btn btn--primary btn--lg btn--block" type="button" data-mock-href="{P("setup-faith")}">Carry on</button>'
                    f'<button class="btn btn--ghost btn--block" type="button" data-mock-href="{P("setup-about", "empty")}">Start over</button>')
        else:
            head_actions = (f'<button class="btn btn--ghost btn--lg" type="button" data-mock-href="{P("sign-in")}">Sign in</button>'
                            f'<button class="btn btn--accent btn--lg" type="button" data-mock-href="{P("setup-about", "empty")}">Find events</button>')
            copy = '    <h1 class="visually-hidden">Oggio — today’s pick</h1>'
            primary_md = f'<button class="btn btn--accent btn--lg" type="button" data-mock-href="{P("setup-about", "empty")}">Find events</button>'
            foot = (f'<button class="btn btn--accent btn--lg btn--block" type="button" data-mock-href="{P("setup-about", "empty")}">Find events</button>'
                    f'<button class="btn btn--ghost btn--block landing__account" type="button" data-mock-href="{P("sign-in")}">I have an account · Sign in</button>')

        ev_cls = "landing__event landing__event--after-copy" if (resuming or top) else "landing__event"
        rated = S.SCORES["original"]
        badge = S.badge(88, "favourite", word=True) if reviewed else S.badge(S.shown(rated), S.tier(rated), word=True)
        why = (f'\n            <div class="landing__reviewed"><span class="score-reviewed">{icon("user-check")}Reviewed by Oggio</span>'
               f'<p>“{reviewed}”</p></div>') if reviewed else ""
        event_html = f'''    <article class="{ev_cls}">
      <div class="landing__media">
        <img src="{FEATURED["image"]}" alt="{esc(FEATURED["alt"])}">
        <div class="landing__pills">
          <span class="landing__badge">Today’s pick</span>
          <button class="score-pill" type="button" aria-haspopup="dialog" data-mock-href="{P("score-concept")}">{badge}</button>
        </div>
      </div>
      <div class="landing__details">
        <div class="landing__info">
          <div class="landing__date" aria-hidden="true">
            <span class="landing__dow">{FEATURED["dow"]}</span>
            <span class="landing__day">{FEATURED["day"]}</span>
          </div>
          <div class="landing__meta-col">
            <h2 class="landing__event-title">{esc(FEATURED["title"])}</h2>
            <ul class="landing__meta">
              <li>{icon("clock")}{esc(FEATURED["when"])}</li>
              <li>{icon("map-pin")}{esc(FEATURED["where"])}</li>
              <li>{icon("ticket")}{esc(FEATURED["price"])}</li>
            </ul>{why}
          </div>
        </div>
        <div class="landing__action-md">{primary_md}</div>
      </div>
    </article>
    <p class="landing__links"><a class="link" href="{P("explore")}">Browse public events</a></p>'''
        toast_html = ("\n" + toast_region(toast("info", "Everything’s deleted. Your household is gone from Oggio."))) if deleted else ""
        if signed_out:
            toast_html = "\n" + toast_region(toast("info", "You’re signed out. Your household is saved for next time."))

    top_html = f"\n    {top}" if top else ""
    return f'''<main id="main" class="landing">
  <header class="landing__header">
    {wordmark("lg")}
    <div class="landing__head-actions">{head_actions}</div>
  </header>
  <div class="landing__scroll">
    <div class="landing__inner">
{copy}{top_html}
{event_html}
    </div>
  </div>
  <div class="landing__foot">{foot}</div>
</main>{toast_html}'''


add("welcome", "default", "First visit: featured local pick directly under the top bar with a Find events button.", landing())
add("welcome", "reviewed", "The Oggio team set the pick’s score, so its reason stands under the facts (L2-125).",
    landing(reviewed="The 2023 reviews were about the old venue. We visited the new one in May."))
add("welcome", "resume", "Setup unfinished: Welcome back heading and stopped-at question above the featured pick, with Carry on and Start over.",
    landing(resuming=True),
    note("Start over deletes the unfinished household, clears drafts, creates a new one and opens an empty name question (L2-003).", "bottom: 6rem; right: 1rem;"))
add("welcome", "deleted", "Straight after Delete everything or Delete account: confirmation toast over the first-visit landing screen; gone on reload. The design uses this one state for both.",
    landing(deleted=True))
add("welcome", "signed-out", "Straight after signing out: the first-visit landing screen with a confirmation toast; gone on reload.",
    landing(signed_out=True),
    note("Sign out itself is in the account menu, specified with My Account. A signed-out browser keeps its household cookie (L2-160).", "top: 5rem; right: 1rem;"))
add("welcome", "loading", "Opening the household from the cookie before deciding where to go: the wordmark alone, where Welcome puts it (L2-075).",
    landing(loading=True),
    note("A finished household goes straight to Today (L2-002).", "bottom: 6rem; right: 1rem;"))
add("welcome", "error", "Start over failed: the visitor stays on Welcome with the saved answers.",
    landing(resuming=True, top=(f'<div class="alert alert--danger landing__alert" role="alert">{icon("alert-circle")}'
                                '<div class="alert__body"><p>Couldn’t delete. Please try again.</p></div></div>')))

# ---- about, partner, children and driving are in onboarding.py (L2-005, L2-012 to L2-016, L2-022, L2-023) -----

# ---- faith (L2-017, L2-018) ---------------------------------------------------------
screen("setup-faith", "page", "Setup · Faith", ["default", "empty", "loading", "error", "submitting"], route="/setup/faith",
       reqs="L2-005 L2-017 L2-018 L2-225 " + R_SETUP, na={"invalid": "Choices are fixed and the question is optional; Skip is always offered."})
FAITHS = ["Christian", "Catholic", "Jewish", "Muslim", "Hindu", "Sikh", "Buddhist", "Something else", "No faith"]
FAITH_T = "Does your family follow a faith?"
FAITH_L = "It helps us suggest festivals and community events, and steer clear of clashes with services. Entirely optional."


def faith_body(picked="Catholic", disabled=False):
    tiles = "".join(chip_input("faith", f, f == picked, extra=" chip--tile", disabled=disabled) for f in FAITHS)
    return f'''        <fieldset role="radiogroup"><legend class="visually-hidden">Faith</legend><div class="chip-tiles">{tiles}</div></fieldset>
        <p class="answer-note">We never share this, and you can change or remove it any time from Household.</p>'''


def skip(disabled=False):
    return (f'<button class="btn btn--ghost btn--lg" type="button"{" disabled" if disabled else ""}'
            f'{"" if disabled else " data-mock-href=" + chr(34) + P("setup-location") + chr(34)}>Skip this question</button>')


setup_states("setup-faith", "faith", P("setup-children"), FAITH_T, FAITH_L, lambda d=False: faith_body(disabled=d),
             next_href=P("setup-location"), secondary=skip,
             empty=("Nothing chosen: Continue is disabled and Skip moves on. Pressing the chosen tile again clears it.", faith_body(None)))

# ---- location (L2-019 – L2-021) -------------------------------------------------------
screen("setup-location", "page", "Setup · Where you live",
       ["default", "empty", "loading", "error", "invalid", "submitting", "locating", "located", "denied", "unsupported", "saved"],
       route="/setup/location", reqs="L2-005 L2-019 L2-020 L2-021 " + R_SETUP)
LOC_T, LOC_L = "Where do you live?", "We only need a rough area to find what’s near. A city or the start of your postal code is plenty."


def loc_body(value="Ottawa", *, error="", geo="idle", disabled=False, placeholder="e.g. Ottawa or K1M"):
    f = field("place", "City or postal code", value, error=error, placeholder=placeholder, attrs=' autocomplete="postal-code"',
              disabled=disabled)
    if geo == "located":
        g = f'<p class="status-pill" tabindex="-1">{icon("check-circle")}Found you near Ottawa</p>'
    elif geo == "locating":
        g = f'<button class="btn btn--tile" type="button" disabled>{icon("loader", "icon spin")}Finding you…</button>'
    else:
        go = "" if disabled else f' data-mock-href="{P("setup-location", "locating")}"'
        g = f'<button class="btn btn--tile" type="button"{" disabled" if disabled else ""}{go}>{icon("locate")}Use my location</button>'
    denied = (f'<p class="answer-note" role="alert">{icon("map-pin")}Your browser didn’t share a location. Type your city instead — it works just as well.</p>'
              if geo == "denied" else "")
    if geo == "unsupported":
        return f'''        <div class="place-pick">{f}</div>'''
    return f'''        <div class="place-pick">
          {f}
          <div class="or or--split">or</div>
          {g}
        </div>
        {denied}'''


setup_states("setup-location", "location", P("setup-faith"), LOC_T, LOC_L, lambda d=False: loc_body(disabled=d), next_href=P("setup-driving"),
             invalid=("“Springfield” isn’t a supported place: the API’s message under the field.",
                      loc_body("Springfield", error="Try a supported city, postal code or device location."), ""),
             empty=("Field empty: Continue is disabled.", loc_body("")),
             extra={
                 "locating": ("Waiting for the browser: the button spins and Continue waits. Typing ends the wait.",
                              onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="locating"), disabled=True),
                              note("Gives up after 10 s. A reply that arrives after leaving the question is ignored (L2-007).", "bottom: 8rem; right: 1rem;")),
                 "located": ("Device location rounded to 2 decimals and matched to the nearest catalog place. The result stands where the button was and has focus.",
                             onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="located"), next_href=P("setup-driving")), ""),
                 "denied": ("Permission refused or no reply in 10 s: typing still works, and the field has focus.",
                            onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="denied"), disabled=True), ""),
                 "unsupported": ("No geolocation in this browser: only the field shows.",
                                 onboard("location", P("setup-faith"), LOC_T, LOC_L, loc_body("", geo="unsupported"), disabled=True), ""),
                 "saved": ("Revisited after setup: the typed place was discarded, so the field says “Saved location”.",
                           onboard("location", P("household"), LOC_T, LOC_L, loc_body("", placeholder="Saved location"), next_href=P("household")),
                           note("Continue keeps the saved point and returns to Household (L2-065).", "bottom: 8rem; right: 1rem;")),
             })

# ---- commitments during setup (L2-030, L2-233) ------------------------------------------------
screen("setup-plans", "page", "Setup · Weekly plans", ["default", "empty", "loading", "error", "finish-error", "submitting", "adding", "editing", "invalid", "saving"],
       route="/setup/commitments", reqs="L2-005 L2-025 L2-028 L2-030 L2-225 L2-233 L2-235 " + R_SETUP)

PEOPLE = ["Maya", "Luca", "Leo", "Ada", "Everyone"]


def plan_fields(pre, title="", who="Maya", day="Saturday", start="10:00", end="11:00", place="", *, disabled=False, autofocus=False, invalid=False):
    """The fields of one plan, in the design's order: Activity, Who goes, Where, then Every, From and Until on one row (L2-025)."""
    who_chips = "".join(chip_input(f"{pre}-who", p, p == who, disabled=disabled) for p in PEOPLE)
    day_opts = "".join(f'<option value="{full}"{" selected" if full == day else ""}>{full}</option>' for full in DAY_NAME.values())
    af = " autofocus" if autofocus else ""
    inv = ' aria-invalid="true" aria-describedby="plan-error"' if invalid else ""
    return f'''<div class="plan-fields">
      {field(f"{pre}-title", "Activity", title, placeholder="Swimming lesson, church, soccer…", attrs=' autocomplete="off" maxlength="60"' + af, readonly=disabled)}
      <fieldset role="radiogroup"><legend>Who goes</legend><div class="chip-group">{who_chips}</div></fieldset>
      {field(f"{pre}-place", "Where", place, placeholder="So we can allow for travel", attrs=' maxlength="80"', readonly=disabled)}
      <div class="plan-fields__when">
        <div class="field"><label class="field__label" for="{pre}-day">Every</label><select class="select" id="{pre}-day" name="day"{" disabled" if disabled else ""}>{day_opts}</select></div>
        {field(f"{pre}-start", "From", start, typ="time", readonly=disabled, attrs=inv)}{field(f"{pre}-end", "Until", end, typ="time", readonly=disabled, attrs=inv)}
      </div>
    </div>'''


def plan_pane(mode="add", draft=None, *, disabled=False, top=""):
    """The inline add or change form beside the saved plans, from XL. Not a <form>: it sits inside the step's form."""
    editing = mode == "edit"
    d = draft or {}
    title = f'Change {d["title"]}' if editing else "Add a plan"
    fields = plan_fields("pane", d.get("title", ""), d.get("who", "Maya"), d.get("dayname", "Saturday"), d.get("from", "10:00"), d.get("until", "11:00"),
                         d.get("place", ""), disabled=disabled, invalid=bool(top and "Enter an activity" in top))
    ready = bool(d.get("title", "").strip())
    if disabled and ready:
        main = '<button class="btn" type="button" aria-busy="true" disabled>Adding plan…</button>'
    elif editing:
        main = '<button class="btn" type="button">Save changes</button>'
    else:
        main = f'<button class="btn" type="button"{"" if ready else " disabled"}>{icon("plus")}Add plan</button>'
    extra = ""
    if editing:
        extra = (f'<button class="btn btn--ghost" type="button" data-mock-href="{P("setup-plans")}">Cancel</button>'
                 f'<button class="btn btn--ghost btn--icon plan-pane__remove" type="button" aria-label="Remove {esc(d["title"])}" data-mock-href="{P("setup-plans", "empty")}">{icon("trash")}</button>')
    return f'''<section class="plan-pane" aria-labelledby="plan-pane-title">
          <h2 class="plan-pane__title" id="plan-pane-title">{title}</h2>
          {top}
          <div class="plan-pane__fields" role="group" aria-labelledby="plan-pane-title">{fields}</div>
          <div class="plan-pane__actions">{main}{extra}</div>
        </section>'''


def plan_row(p: dict, edit_href: str = "", disabled=False, selected=False) -> str:
    go = f' data-mock-href="{edit_href}"' if edit_href and not disabled else ""
    place = f'<span>{icon("map-pin")}{p["place"]}</span>' if p["place"] else ""
    cur = ' aria-current="true"' if selected else ""
    return f'''<li class="plan-row"{cur}>
          <span class="plan-row__when" aria-hidden="true"><span class="plan-row__day">{p["day"]}</span><span class="plan-row__time">{p["from"]}</span></span>
          <div class="plan-row__body">
            <p class="plan-row__title truncate">{p["title"]}</p>
            <p class="plan-row__meta"><span>{p["who"]}</span><span>{icon("clock")}<span class="visually-hidden">{p["dayname"]}, </span>{p["from"]} – {p["until"]}</span>{place}</p>
          </div>
          <button class="btn btn--ghost btn--icon" type="button" aria-label="Change {esc(p["title"])}"{go}{" disabled" if disabled else ""}>{icon("pencil")}</button>
        </li>'''


def sorted_plans(plans):
    return sorted(plans, key=lambda p: (DAY_ORDER.index(p["day"]), p["from"]))


def plans_list(plans, disabled=False, style="", edit_href=None, selected=""):
    eh = edit_href or D("plan-editor", "edit")
    return f'<ul class="rows"{style}>{"".join(plan_row(p, eh, disabled, p["title"] == selected) for p in sorted_plans(plans))}</ul>'


SP_T, SP_L = "Anything you do every week?", "Lessons, clubs, church. We'll plan around them, with time to get there and back."
SP_EDIT = P("setup-plans", "editing")


def sp_body(plans, disabled=False, pane=None, selected=""):
    lst = (plans_list(plans, disabled, ' style="margin-top: 0;"', SP_EDIT, selected) if plans else
           f'<div class="inline-empty">{icon("calendar")}<p>Nothing yet. Add one, or finish if your weeks are free.</p></div>')
    go = "" if disabled else f' data-mock-href="{D("plan-editor")}"'
    pane = pane if pane is not None else plan_pane("add", disabled=disabled)
    return f'''        <div class="plan-panes">
          <section aria-labelledby="saved-title" class="plan-panes__saved">
            <h2 class="plan-panes__saved-title" id="saved-title">Saved so far</h2>
            {lst}
            <button class="add-dashed plan-add" type="button"{" disabled" if disabled else ""}{go}>{icon("plus")}Add a plan</button>
          </section>
          {pane}
        </div>'''


setup_states("setup-plans", "commitments", P("setup-driving"), SP_T, SP_L, lambda d=False: sp_body(PLANS, d), primary="Finish",
             next_href=N("today-toast", "success"), live="3 plans saved",
             empty=None)
add("setup-plans", "empty", "No plans: the main button says so and finishes setup.",
    onboard("commitments", P("setup-driving"), SP_T, SP_L, sp_body([]), primary="No regular plans — finish", next_href=N("today-toast", "success")))
_BALLET = dict(PLANS[1], title="Ballet")
_BALLET_BAD = dict(_BALLET, **{"from": "10:00", "until": "09:00"})
_COMMON = dict(primary="Finish", next_href=N("today-toast", "success"), live="3 plans saved")
_PANE_NOTE = note("From XL the form sits beside the list; below XL this page shows only the list and Add a plan opens dialogs/plan-editor (L2-233).", "top: 5rem; right: 1rem;")
add("setup-plans", "adding", "XL: a new plan typed into the form beside the list; Add plan is enabled and Finish stays the only primary button.",
    onboard("commitments", P("setup-driving"), SP_T, SP_L, sp_body(PLANS, pane=plan_pane("add", _BALLET)), **_COMMON), _PANE_NOTE)
add("setup-plans", "editing", "XL: Swimming is chosen, so its row is outlined and the form reads “Change Swimming” with Save changes, Cancel and Remove.",
    onboard("commitments", P("setup-driving"), SP_T, SP_L, sp_body(PLANS, pane=plan_pane("edit", PLANS[0]), selected="Swimming"), **_COMMON),
    note("Remove in the form removes the plan at once, with no confirm and no Undo (L2-028.4). Cancel puts the form back to a blank Add a plan.", "top: 5rem; right: 1rem;"))
add("setup-plans", "invalid", "XL: Until is before From; the message sits above the fields, the times are marked and nothing typed is lost.",
    onboard("commitments", P("setup-driving"), SP_T, SP_L, sp_body(PLANS, pane=plan_pane("add", _BALLET_BAD, top=(
        f'<div class="alert alert--danger" role="alert" id="plan-error" tabindex="-1">{icon("alert-circle")}<div class="alert__body">'
        '<p>Enter an activity, weekday and an end time after the start.</p></div></div>'))), **_COMMON),
    note("Focus moves to the message (L2-025.3). Below XL the same message shows in dialogs/plan-editor/invalid.", "top: 5rem; right: 1rem;"))
add("setup-plans", "saving", "XL: the plan is being added; the form is read-only and the button is busy. Finish waits.",
    onboard("commitments", P("setup-driving"), SP_T, SP_L, sp_body(PLANS, disabled=True, pane=plan_pane("add", _BALLET, disabled=True)), primary="Finish", disabled=True, live="3 plans saved"))
# A failed plan change and a failed Finish use different requests and recovery messages.
add("setup-plans", "error", "A change to a weekly plan fails. Previously saved plans stay in the list.",
    onboard("commitments", P("setup-driving"), SP_T, SP_L, sp_body(PLANS),
            top=save_failed("Couldn't update your plans. Please try again.", note="Plans already added are saved.", focus=True), **_COMMON))

# ---- Today (L2-032 – L2-039, L2-048, L2-052, L2-061, L2-062, L2-073, L2-074) ----------------------
screen("today", "page", "Today", ["default", "menu", "vibe", "no-match", "second", "one", "picks-only", "adding", "added", "clash", "add-failed", "carousels-loading",
                                  "carousels-error", "empty", "loading", "error", "sample", "rephrasing", "rephrased", "edge", "no-saved", "no-weekend",
                                  "saving", "saved", "save-failed", "films", "personalised", "live", "mixed"],
       route="/today", reqs="L2-412 L2-413 L2-414 L2-368 L2-278 L2-279 L2-244 L2-245 L2-246 L2-247 L2-011 L2-032 L2-033 L2-034 L2-035 L2-036 L2-236 L2-237 L2-240 L2-241 L2-243 L2-037 L2-039 L2-048 L2-052 L2-061 L2-062 L2-073 L2-074 L2-084 "
                            "L2-125 L2-135 L2-136 L2-137 L2-139 L2-309 L2-311 L2-415 L2-416 " + R_APP)


def meta(p):
    return (f'<p class="meta"><span>{icon("clock")}<span class="visually-hidden">When: </span>{p["when"]}</span>'
            f'<span>{icon("car")}<span class="visually-hidden">Travel: </span>{p["travel"]}</span>'
            f'<span>{icon("ticket")}<span class="visually-hidden">Price: </span>{p["price"]}</span></p>')


def why(text, extra=""):
    return f'<p class="why">{mark()}<span><span class="visually-hidden">Why it fits: </span>{text}{extra}</span></p>'


def rephrase_btn(state="idle"):
    if state == "busy":
        return f'<button class="btn btn--ghost btn--sm" type="button" aria-busy="true" disabled>{icon("sparkles")}Rephrase on this device</button>'
    return f'<button class="btn btn--ghost btn--sm" type="button" data-mock-href="{P("today", "rephrasing")}">{icon("sparkles")}Rephrase on this device</button>'


def listing(title, primary=True):
    cls = "btn btn--primary btn--lg" if primary else "btn btn--sm"
    return (f'<a class="{cls}" href="{OPL}" target="_blank" rel="noopener noreferrer">See the listing{icon("arrow-up-right")}'
            f'<span class="visually-hidden"> for {title} (opens in a new tab)</span></a>')


def add_plan(p, state="idle", clash=None):
    """The "Add to today’s plans" button and what sits around it (L2-240). The design draws the idle button only."""
    ttl = f'<span class="visually-hidden">: {p["title"]}</span>'
    if state == "adding":
        return f'<button class="btn btn--primary add-plan" type="button" aria-busy="true" disabled>{icon("plus")}Adding…{ttl}</button>'
    if state == "added":
        return (f'<button class="btn add-plan add-plan--added" type="button" aria-pressed="true" data-mock-href="{P("today")}">{icon("check")}In today’s plans'
                f'<span class="visually-hidden">: {p["title"]}. Select to remove it.</span></button>')
    if state == "clash":
        return (f'<button class="btn btn--primary add-plan" type="button" disabled aria-describedby="clash-note">{icon("plus")}Clashes with your plans</button>'
                f'<p class="add-plan__note" id="clash-note">{icon("alert-triangle")}<span>It overlaps {clash[0]}, {clash[1]}.</span></p>')
    if state == "failed":
        return (f'<div class="alert alert--danger add-plan__alert" role="alert">{icon("alert-circle")}<div class="alert__body">'
                f'<p>Couldn’t add it to today’s plans. Please try again.</p></div></div>'
                f'<button class="btn btn--primary add-plan" type="button" data-mock-href="{P("today", "adding")}">{icon("refresh")}Try again{ttl}</button>')
    return f'<button class="btn btn--primary add-plan" type="button" data-mock-href="{P("today", "adding")}">{icon("plus")}Add to today’s plans{ttl}</button>'


def save_event(p, status):
    label = {"idle": "Save event", "saving": "Saving…", "saved": "Event saved", "failed": "Retry save"}[status]
    attrs = ' aria-disabled="true"' if status in ("saving", "saved") else f' data-mock-href="{P("today", "saving")}"'
    error = '<span class="field__error" role="alert">Couldn’t save this event.</span>' if status == "failed" else ""
    return (f'{error}<button class="btn btn--ghost btn--sm" type="button"{attrs}>'
            f'{label}<span class="visually-hidden"> for {esc(p["title"])}</span></button>')


def not_interested(p):
    """Opens the Not interested sheet (L2-311)."""
    return (f'<button class="btn btn--ghost btn--sm" type="button" data-mock-href="{D("not-interested")}">{icon("eye-off")}Not interested'
            f'<span class="visually-hidden">: {esc(p["title"])}</span></button>')


def strip_facts(p):
    return (f'<p class="pick-strip__facts"><span>{icon("clock")}<span class="visually-hidden">When: </span>{p["when"]}</span>'
            f'<span>{icon("ticket")}<span class="visually-hidden">Price: </span>{p["price"]}</span>'
            f'<span>{icon("car")}<span class="visually-hidden">Travel: </span>{p["travel"]}</span></p>')


def strip_add(p, state="idle", clash=None):
    """The compact "Add to today’s plans" pill (L2-240): 32 px inside a 44 px target, with every state of the full card."""
    ttl = f'<span class="visually-hidden">: {p["title"]}</span>'
    if state == "adding":
        return f'<button class="pill-button" type="button" aria-busy="true" disabled>{icon("loader")}Adding…{ttl}</button>'
    if state == "added":
        return (f'<button class="pill-button" type="button" aria-pressed="true" data-mock-href="{P("today")}">{icon("check")}In today’s plans'
                f'<span class="visually-hidden">: {p["title"]}. Select to remove it.</span></button>')
    if state == "clash":
        return f'<button class="pill-button" type="button" disabled aria-describedby="clash-note">{icon("plus")}Clashes with your plans</button>'
    if state == "failed":
        return f'<button class="pill-button" type="button" data-mock-href="{P("today", "adding")}">{icon("refresh")}Try again{ttl}</button>'
    return f'<button class="pill-button" type="button" data-mock-href="{P("today", "adding")}">{icon("plus")}Add to today’s plans{ttl}</button>'


def strip_note(state, clash):
    if state == "clash":
        return f'<p class="pick-strip__note" id="clash-note">It overlaps {clash[0]}, {clash[1]}.</p>'
    if state == "failed":
        return ('<div class="alert alert--danger add-plan__alert" role="alert">' + icon("alert-circle") +
                '<div class="alert__body"><p>Couldn’t add it to today’s plans. Please try again.</p></div></div>')
    return ""


def pick_menu(p, n, *, rephrase="idle", why_text=None, why_extra="", sample=False, save="idle"):
    """What waits behind ⋯ (L2-237): why it fits, the check, then the listing, Share, Save event and Not interested."""
    check = (f'<p class="pick-menu__check">{icon("info")}Sample only</p>' if sample else
             f'<p class="pick-menu__check">{icon("badge-check")}{p["check"]}</p>')
    reph = "" if rephrase == "hidden" or sample else rephrase_btn(rephrase)
    saved = {"idle": "Save event", "saving": "Saving…", "saved": "Saved", "failed": "Retry save"}[save]
    error = '<p class="pick-menu__why" role="alert">Couldn’t save this event.</p>' if save == "failed" else ""
    items = "" if sample else (
        f'<li><a class="pick-menu__item" role="menuitem" href="{OPL}" target="_blank" rel="noopener noreferrer">{icon("arrow-up-right")}See the listing'
        f'<span class="visually-hidden"> for {p["title"]} (opens in a new tab)</span></a></li>'
        f'<li><a class="pick-menu__item" role="menuitem" href="{P("share")}">{icon("share")}Share</a></li>'
        f'<li><button class="pick-menu__item" role="menuitem" type="button"{"" if save in ("saving", "saved") else " data-mock-href=" + chr(34) + P("today", "saving") + chr(34)}>'
        f'{icon("bookmark")}{saved}</button></li>'
        f'<li><button class="pick-menu__item" role="menuitem" type="button" data-mock-href="{D("not-interested")}">{icon("eye-off")}Not interested</button></li>')
    return (f'<div class="pick-menu" role="menu" aria-label="More for {esc(p["title"])}" id="pick-menu-{n}">'
            f'<p class="pick-menu__why"><span class="visually-hidden">Why it fits: </span>{why_text or p["why"]}{why_extra}</p>{reph}'
            f'{check}{error}<ul class="pick-menu__items" role="none">{items.replace("<li>", chr(60) + "li role=" + chr(34) + "none" + chr(34) + ">")}</ul></div>')


def pick_card(p, n, *, state="idle", rephrase="idle", why_text=None, why_extra="", sample=False, clash=None, save="idle", menu=False):
    """One of today's picks as a slim strip (L2-033, L2-034). Everything else waits in ⋯ (L2-237)."""
    open_menu = menu or save != "idle" or rephrase == "busy" or why_extra
    title = p["title"] if sample else events.title_link(globals(), p["title"])
    more = (f'<button class="round-button" type="button" aria-label="More for {esc(p["title"])}" aria-haspopup="menu" '
            f'aria-expanded="{"true" if open_menu else "false"}" aria-controls="pick-menu-{n}" data-mock-href="{P("today", "default" if open_menu else "menu")}">{icon("more-horizontal")}</button>')
    return f'''<article class="pick-strip" aria-labelledby="pick-{n}" title="{esc(why_text or p["why"])}">
          <a class="pick-strip__art" href="{P("event")}" aria-label="Open {esc(p["title"])}">{art("art--pick", "leaf" if n == 2 else "")}</a>
          <div class="pick-strip__body">
            {strip_facts(p)}
            <h2 class="pick-strip__title" id="pick-{n}">{title}</h2>
            <p class="pick-strip__where">{p["where"]}</p>
            {strip_note(state, clash)}
            <div class="pick-strip__foot">
              {strip_add(p, state, clash)}
              {more}
              {pick_menu(p, n, rephrase=rephrase, why_text=why_text, why_extra=why_extra, sample=sample, save=save) if open_menu else ""}
            </div>
          </div>
        </article>'''


PICKED_FOR = "Picked for Maya, Luca, Leo and Ada · Within 25 min of Ottawa · one car"


def picked_line():
    """Who the picks are for, then Personalisation and the week ahead (L2-236 criterion 3)."""
    return (f'<p class="today-line"><span>{PICKED_FOR}</span><a href="{P("personalisation")}">Personalisation</a>'
            f'<a href="{P("ahead")}">The week ahead{icon("arrow-right")}</a></p>')


def pick_strip(*cards, scroll_to=None, sample=False):
    one = " today-picks--one" if len(cards) == 1 else ""
    return (f'<section class="today-picks{one}" aria-label="Today’s picks">\n        {"".join(cards)}\n      </section>'
            f'{"" if sample else LICENCE}{picked_line()}')


def coming_up():
    days = [("Sun 14", "Sunday songs and stories", "likely"), ("Mon 15", None, None),
            ("Tue 16", "Lego builders", "likely"), ("Wed 17", "Pyjama storytime", "likely")]
    rows = "".join(
        f'<li><span class="coming-up__date">{d}</span><span class="coming-up__pick{"" if t else " coming-up__pick--none"}">{t or "A day at home"}</span>'
        f'{confidence(c) if c else ""}</li>' for d, t, c in days)
    return f'''<section class="coming-up" aria-labelledby="coming-up">
        <h2 class="section-label" id="coming-up">Coming up</h2>
        <ul class="coming-up__list">{rows}</ul>
        <a class="coming-up__more" href="{P("ahead")}">Whole week →</a>
      </section>'''


# ---- Carousels: "Everything else on today" (L2-135 – L2-139) ---------------------------------
# One pool of events that pass today's checks for Maya's household, so every count on the page is real.
# id: (title, venue, start, minutes by car, price, photo, Oggio score or None for "New")
POOL = {
    "picnic": ("Storytelling picnic", "Rideau Hall grounds", "12:00 PM", 4, "Free", "outdoors", 92),
    "icecream": ("Ice cream social", "Beechwood Village", "3:00 PM", 5, "Free", "food", 75),
    "bake": ("Cookie decorating", "Beechwood Village", "12:30 PM", 5, "$6", "food", 74),
    "drum": ("Drum circle in the park", "Strathcona Park", "5:00 PM", 6, "Free", "music", 72),
    "movie": ("Family matinee", "ByTowne Cinema", "2:15 PM", 6, "$9", "music", 78),
    "kite": ("Kite making and flying", "Major’s Hill Park", "1:00 PM", 7, "Free", "outdoors", 87),
    "swim3": ("Learn-to-swim taster", "Champagne Bath", "12:15 PM", 7, "$8", "swim", 81),
    "hockey": ("Ball hockey drop-in", "Sandy Hill Arena", "4:00 PM", 7, "Free", "hockey", 73),
    "birdhouse": ("Paint a birdhouse", "Ottawa School of Art", "2:30 PM", 8, "$12", "crafts", None),
    "concert": ("Family jazz hour", "National Arts Centre", "4:00 PM", 8, "$15", "music", 89),
    "puppet": ("Puppet show: The Three Bears", "Ottawa Little Theatre", "3:00 PM", 8, "$12", "music", 83),
    "faith3": ("Children’s liturgy workshop", "St Joseph’s Parish", "3:00 PM", 8, "Free", "faith", None),
    "swim1": ("Family swim", "Plant Recreation Centre", "1:00 PM", 9, "$6", "swim", 88),
    "choir": ("Children’s choir open rehearsal", "Dominion-Chalmers", "1:00 PM", 9, "Free", "music", 80),
    "faith1": ("Family rosary and picnic", "Notre-Dame Cathedral Basilica", "12:15 PM", 9, "Free", "faith", 78),
    "cook": ("Kids in the kitchen: pizza", "C’est Bon Cooking", "4:30 PM", 9, "$20", "food", 86),
    "chalk": ("Sidewalk chalk festival", "ByWard Market", "12:00 PM", 9, "Free", "crafts", 79),
    "gym": ("Open gym for kids", "Jack Purcell Community Centre", "3:00 PM", 10, "Free", "basketball", 74),
    "busk": ("Buskers on Sparks Street", "Sparks Street", "12:00 PM", 10, "Free", "music", 76),
    "dance": ("Dance party for under-10s", "Ottawa Dance Directive", "11:30 AM", 10, "$8", "toddler", 80),
    "market": ("Farmers’ market kids’ table", "Lansdowne Park", "12:30 PM", 11, "Free", "food", 86),
    "faith2": ("Parish summer fair", "St Patrick’s Basilica", "1:00 PM", 11, "Free", "faith", 85),
    "skate": ("Roller skate afternoon", "Lansdowne skating court", "2:00 PM", 11, "$5", "hockey", 70),
    "dinos": ("Dinosaur gallery tour", "Canadian Museum of Nature", "1:30 PM", 12, "$17", "museum", 93),
    "lego": ("Lego free build", "Sunnyside branch, Ottawa Public Library", "3:30 PM", 12, "Free", "crafts", 82),
    "aviation": ("Paper plane challenge", "Canada Aviation and Space Museum", "1:00 PM", 12, "$10", "museum", 88),
    "swim2": ("Splash pad opening day", "Brewer Park", "11:30 AM", 13, "Free", "swim", 84),
    "clay": ("Clay animals workshop", "Gladstone Clayworks", "2:00 PM", 13, "$14", "crafts", 84),
    "bike": ("Canal-side family bike ride", "Dow’s Lake Pavilion", "2:00 PM", 14, "Free", "outdoors", 79),
    "boat": ("Pedal boats on the canal", "Dow’s Lake Pavilion", "3:00 PM", 14, "$18", "outdoors", 81),
    "farm": ("Meet the lambs", "Canada Agriculture and Food Museum", "12:00 PM", 15, "$13", "outdoors", 91),
    "garden": ("Seed planting for kids", "Central Experimental Farm", "1:30 PM", 15, "Free", "outdoors", 85),
    "hoops": ("Junior hoops clinic", "Carleton University Ravens’ Nest", "12:30 PM", 15, "Check price", "basketball", None),
    "swim5": ("Junior lifeguard try-it", "Dovercourt Recreation Centre", "4:00 PM", 16, "$10", "swim", None),
    "turtle": ("Turtle talk at the pond", "Fletcher Wildlife Garden", "3:00 PM", 16, "Free", "outdoors", None),
    "science": ("Planetarium pop-up", "Canada Science and Technology Museum", "2:00 PM", 17, "$12", "museum", 90),
    "swim4": ("Wave pool family hour", "Splash Wave Pool", "3:30 PM", 19, "$7", "swim", 77),
    "birds": ("Bird walk for beginners", "Mud Lake", "10:45 AM", 21, "Free", "outdoors", 83),
    "scavenger": ("Nature scavenger hunt", "Hog’s Back Park", "10:30 AM", 9, "Free", "outdoors", 82),
    "gardenstory": ("Storytime in the garden", "Rockcliffe Park pavilion", "11:00 AM", 6, "Free", "outdoors", 84),
    "wildflower": ("Wildflower walk", "Stony Swamp trails", "2:30 PM", 18, "Free", "outdoors", 80),
    "paddle": ("Paddle a canoe: first try", "Mooney’s Bay Beach", "3:30 PM", 12, "$10", "outdoors", 76),
}
# Evening events for adults (age range 16 and up), shown only in "Just the two of you" (L2-245). Same tuple as POOL.
ADULTS = {
    "candle": ("Candlelight concert", "St Brigid’s, Lowertown", "8:00 PM", 8, "$30", "faith", 88),
    "gallery": ("Late night at the gallery", "Ottawa Art Gallery", "6:00 PM", 6, "$10", "museum", 86),
    "pottery": ("Pottery date night", "Gladstone Clayworks", "7:00 PM", 13, "$45", "crafts", 85),
    "couples": ("Couples cooking class", "C’est Bon Cooking", "6:30 PM", 9, "$75", "food", 84),
    "film": ("Late film: a Hitchcock double bill", "ByTowne Cinema", "8:30 PM", 6, "$12", "music", 82),
    "jazz": ("Late jazz set", "Brookstreet Hotel", "9:00 PM", 22, "$15", "music", 81),
    "salsa": ("Salsa social with a beginners’ lesson", "Ottawa Dance Directive", "8:30 PM", 10, "$12", "music", 80),
    "wine": ("Wine and cheese tasting", "ByWard Market cellar", "7:00 PM", 10, "$35", "food", 79),
    "canal": ("Sunset canal walk with a guide", "Dow’s Lake Pavilion", "7:30 PM", 14, "Free", "outdoors", 78),
    "improv": ("Improv comedy night", "Ottawa Little Theatre", "8:00 PM", 8, "$18", "music", 77),
    "tapas": ("Tapas and live guitar", "Elgin Street patio", "7:00 PM", 7, "Free", "food", 74),
}
# Events on the coming weekend (L2-246): the start leads with the weekday. Same tuple as POOL.
WEEKEND = {
    "farmday": ("Open farm day", "Canada Agriculture and Food Museum", "Sun 12:30 PM", 15, "$13", "outdoors", 91),
    "bugs": ("Museum after hours: bugs and bones", "Canadian Museum of Nature", "Sun 6:00 PM", 12, "$17", "museum", 90),
    "swimsun": ("Splash and slide family swim", "Plant Recreation Centre", "Sun 12:00 PM", 9, "$6", "swim", 88),
    "songs": ("Sunday songs and stories", "Vanier branch, Ottawa Public Library", "Sun 12:00 PM", 9, "Free", "music", 84),
    "fiddle": ("Family brunch with the fiddlers", "Lansdowne Park", "Sun 12:15 PM", 11, "$12", "food", 83),
    "lantern": ("Lantern walk", "Rockcliffe Park", "Sun 7:00 PM", 4, "Free", "outdoors", 82),
    "regatta": ("Paper boat regatta", "Dow’s Lake Pavilion", "Sun 12:30 PM", 14, "Free", "outdoors", 80),
    "yoga": ("Kids’ yoga in the park", "Strathcona Park", "Sun 12:15 PM", 6, "$8", "toddler", 79),
    "supper": ("Sunday supper club for kids", "C’est Bon Cooking", "Sun 6:00 PM", 9, "$22", "food", 78),
    "moviepark": ("Movie night in the park", "Major’s Hill Park", "Sun 6:30 PM", 7, "Free", "music", 85),
    "pizzagym": ("Open gym and pizza night", "Jack Purcell Community Centre", "Sun 6:30 PM", 10, "$8", "basketball", 76),
    "berries": ("Pick-your-own strawberries", "Orléans farm stand", "Sat 10:30 AM", 24, "$14", "food", 87),
    "kitefest": ("Kite festival day", "Major’s Hill Park", "Sat 11:00 AM", 7, "Free", "outdoors", 89),
    "splashsat": ("Splash pad party", "Brewer Park", "Sat 1:00 PM", 13, "Free", "swim", 84),
    "puppetsat": ("Puppet show: Jack and the Beanstalk", "Ottawa Little Theatre", "Sat 2:30 PM", 8, "$12", "music", 83),
    "bikeparade": ("Canal-side bike parade", "Dow’s Lake Pavilion", "Sat 2:00 PM", 14, "Free", "outdoors", 81),
    "openair": ("Open-air film: Moana", "Strathcona Park", "Sat 8:30 PM", 6, "Free", "music", 80),
    "softplay": ("Toddler Saturday: soft play", "Jack Purcell Community Centre", "Sat 10:30 AM", 10, "$5", "toddler", 77),
}
EVERY = {**POOL, **ADULTS, **WEEKEND}
CAROUSEL_SHOWN, CAROUSEL_MIN = 10, 3


def _clock(key):
    hour, rest = POOL[key][2].split(":")
    return (int(hour) % 12 + (12 if rest.endswith("PM") else 0)) * 60 + int(rest[:2])


def _by(order, keys):
    return sorted(keys, key=order)


AFTERNOON = _by(_clock, [k for k in POOL if 12 * 60 <= _clock(k) < 17 * 60])
# slug: (title, note, wide, events in the carousel's order). The kind never reaches the family site (L2-140).
CAROUSELS = {
    "this-afternoon": ("This afternoon", "Starts between noon and 5", True, AFTERNOON),
    "leo-swimming": ("Because Leo loves swimming", "", False, ["swim2", "swim3", "swim1", "swim4", "swim5"]),
    "together": ("For Leo and Ada together", "Things Leo (8) and Ada (5) can both do", False,
                 ["picnic", "farm", "kite", "dance", "lego", "aviation", "clay", "chalk", "movie", "icecream", "market", "garden",
                  "puppet", "bake", "science", "swim1", "swim2", "boat", "cook", "skate", "dinos", "bike"]),
    "ada-animals": ("Because Ada loves animals", "", False, ["farm", "birds", "turtle", "clay"]),
    "free": ("Free today", "", False, _by(lambda k: POOL[k][3], [k for k in POOL if POOL[k][4] == "Free"])),
    "sunshine": ("Out in the sunshine", "", False, ["bike", "boat", "garden", "kite", "birds", "picnic"]),
    "faith": ("Because you’re Catholic", "", False, ["faith2", "faith1", "faith3"]),
    "new": ("New on Oggio", "Added in the last 24 hours", False, ["birdhouse", "turtle", "swim5", "hoops", "faith3", "bake", "skate"]),
    "luca-music": ("Because Luca loves live music", "", False, ["concert", "busk", "choir", "drum"]),
    # L2-244: the household's most recent saved event, and today's events that share an interest tag with it, best first.
    "saved": ("Because you saved Meet the lambs", "", False,
              _by(lambda k: -(POOL[k][6] or 0), [k for k in POOL if POOL[k][5] == "outdoors" and k != "farm"])),
    # L2-245: evening events for adults, because a sitter was booked in the last 14 days.
    "two-of-you": ("Just the two of you", "Because you booked a sitter last Friday", False, _by(lambda k: -ADULTS[k][6], ADULTS)),
    "close": ("Close to home", "15 minutes or less", False, _by(lambda k: POOL[k][3], [k for k in POOL if POOL[k][3] <= 15])),
    "favourites": ("Family favourites", "Oggio score of 85 or more", False,
                   _by(lambda k: -POOL[k][6], [k for k in POOL if (POOL[k][6] or 0) >= 85])),
    # L2-246: today is Saturday, so only Sunday is left in the weekend; Monday to Friday it holds both days (see WEEKEND_BOTH).
    "weekend": ("Coming up this weekend", "", True, _by(lambda k: -WEEKEND[k][6], [k for k in WEEKEND if WEEKEND[k][2].startswith("Sun")])),
}
WEEKEND_BOTH = _by(lambda k: -WEEKEND[k][6], WEEKEND)
SEE_ALL = {slug: "default" if slug == "this-afternoon" else slug for slug, c in CAROUSELS.items() if len(c[3]) > CAROUSEL_SHOWN}


def event_card(key):
    title, venue, start, minutes, price, photo, value = EVERY[key]
    free = price == "Free"
    tier = S.tier_of(value or 0, S.MIN_SOURCES if value else 0)
    line = f"{start} · {minutes} min" + ("" if free else f" · {price}")
    heard = "Oggio score: New" if value is None else f"Oggio score {value}, {S.TIERS[tier][0]}"
    spoken = start.replace("Sat ", "Saturday ", 1).replace("Sun ", "Sunday ", 1)
    name = esc(f"{title}, {spoken}, {minutes}-minute drive, {price}, {venue}, {heard}")
    out = (f'<a class="event-card__share" href="{OPL}" target="_blank" rel="noopener noreferrer" '
           f'aria-label="{esc(title)} on the organiser’s site (opens in a new tab)">{icon("arrow-up-right")}</a>')
    send = (f'<span class="event-card__tools">{out}<a class="event-card__share" href="{P("share")}" aria-label="Share {esc(title)}">{icon("share")}</a></span>')
    return (f'<a class="event-card" href="{P("event")}" aria-label="{name}">'
            f'<span class="event-card__art"><img src="../../assets/carousels/{photo}.jpg" alt="" loading="lazy">'
            + ('<span class="event-card__free">Free</span>' if free else "")
            + f'<span class="event-card__score">{S.badge(value, tier, small=True)}</span></span>'
            f'<span class="event-card__meta">{line}</span>'
            f'<span class="event-card__title">{title}</span><span class="event-card__where">{venue}</span></a>{send}')


# Vibes (L2-415 criterion 3), from each event's activities, price and ages. The pool's photo stands in for its activities.
_VIBE_OF = {"outdoors": ["outdoors"], "swim": ["active"], "hockey": ["active"], "basketball": ["active"], "music": ["music"],
            "crafts": ["creative"], "food": ["creative"], "museum": ["culture"], "faith": ["culture"], "toddler": ["little"]}
_ANIMALS = {"farm", "turtle", "birds", "farmday", "bugs"}
VIBES = [("all", "All"), ("outdoors", "Outdoors"), ("animals", "Animals"), ("creative", "Creative"), ("culture", "Culture"),
         ("music", "Music"), ("active", "Active"), ("free", "Free"), ("little", "Little ones")]
WHENS = [("today", "Today"), ("weekend", "This weekend"), ("week", "This week")]


def vibes(key):
    found = list(_VIBE_OF.get(EVERY[key][5], []))
    if key in _ANIMALS:
        found = ["animals", "outdoors"]
    if EVERY[key][4] == "Free":
        found.append("free")
    if key in ("dance", "softplay", "yoga", "gardenstory", "picnic"):
        found.append("little")
    return found


def poster_day(start):
    if start.startswith("Sun "):
        return "Sun 14 Jun · " + start[4:]
    if start.startswith("Sat "):
        return "Today · " + start[4:]
    return "Today · " + start


def poster_card(key, rank=None, saved=False):
    """A tall 2:3 poster (L2-137): the image, the title, the day and start, the venue and price. Heart and ⋯ sit outside the link."""
    title, venue, start, minutes, price, photo, value = EVERY[key]
    tier = S.tier_of(value or 0, S.MIN_SOURCES if value else 0)
    heard = "Oggio score: New" if value is None else f"Oggio score {value}, {S.TIERS[tier][0]}"
    when = poster_day(start)
    spoken = when.replace("Sun 14 Jun · ", "Sunday 14 June ").replace("Today · ", "Today ")
    name = esc(f"{f'{rank}. ' if rank else ''}{title}, {spoken}, {minutes}-minute drive, {price}, {venue}, {heard}")
    new = '<span class="poster__new">New</span>' if value is None else ""
    numeral = f'<span class="poster__rank" aria-hidden="true">{rank}</span>' if rank else ""
    heart = (f'<button class="poster__save" type="button" aria-pressed="{"true" if saved else "false"}" '
             f'aria-label="{"Saved" if saved else "Save"} {esc(title)}">{icon("heart")}</button>')
    more = (f'<button class="round-button poster__more" type="button" data-mock-href="{D("not-interested")}" '
            f'aria-label="Not interested in {esc(title)}">{icon("more-horizontal")}</button>')
    return (f'<div class="poster"><a class="poster__link" href="{P("event")}" aria-label="{name}">'
            f'<span class="poster__art"><span class="poster__img"><img src="../../assets/carousels/{photo}.jpg" alt="" loading="lazy"></span>{new}{numeral}</span>'
            f'<span class="poster__text"><span class="poster__title">{title}</span><span class="poster__when">{when}</span>'
            f'<span class="poster__where">{venue} · <b>{price}</b></span></span></a>'
            f'<span class="poster__tools">{heart}{more}</span></div>')


def poster_row(slug, title, note, cards, *, count=None, link="#", heading=None, see=None, extra=""):
    see = see or f'See all<span class="visually-hidden"> {count} in {title}</span>'
    every = f'<a class="carousel__see" href="{link}">{see}</a>' if count else ""
    return f'''<section class="carousel carousel--poster{extra}" aria-labelledby="c-{slug}">
          <div class="carousel__head">
            <div><h2 class="carousel__title" id="c-{slug}">{heading or title}</h2>{f'<p class="carousel__note">{note}</p>' if note else ""}</div>
            {every}
          </div>
          <div class="carousel__body">
            <ul class="carousel__track">{cards}</ul>
            <button class="carousel__edge" type="button" data-carousel-scroll="back" aria-label="Back through {title}" hidden>{icon("chevron-left")}</button>
            <button class="carousel__edge" type="button" data-carousel-scroll="forward" aria-label="More in {title}">{icon("chevron-right")}</button>
          </div>
        </section>'''


def carousel(slug, *, preview=False, collection=False, keys=None):
    title, sub, wide, own = CAROUSELS[slug]
    keys = own if keys is None else keys
    count = len(own)
    more = count > CAROUSEL_SHOWN
    link = "#" if preview else P("today-carousel", "live" if collection else SEE_ALL.get(slug, "default"))
    heading = f'<a href="{P("collection")}">{title}</a>' if collection else title
    cards = "".join(f"<li>{poster_card(k, saved=(k == 'kite'))}</li>" for k in keys[:CAROUSEL_SHOWN])
    return poster_row(slug, title, sub, cards, count=count if more else None, link=link, heading=heading)


# Top 10 for you this week (L2-416): today's and the weekend's best, today's picks left out, best first.
TOP = sorted([k for k in POOL if POOL[k][6]] + [k for k in WEEKEND if WEEKEND[k][2].startswith("Sun")],
             key=lambda k: -EVERY[k][6])[:10]


def top_row(vibe="all"):
    ranked = [(i + 1, k) for i, k in enumerate(TOP) if vibe == "all" or vibe in vibes(k)]
    cards = "".join(f"<li>{poster_card(k, rank=n)}</li>" for n, k in ranked)
    return poster_row("top", "Top 10 for you this week", "Ranked for your household", cards, count=10, link=P("ahead"),
                      see='See all<span class="visually-hidden"> of the week ahead</span>', extra=" carousel--top")


def chip_row(label, options, chosen, dated=False):
    lead = f'<span class="chip-row__label">{icon("calendar-days")}When</span>' if dated else ""
    chips = "".join(f'<button class="chip" type="button" aria-pressed="{"true" if key == chosen else "false"}"'
                    f' data-mock-href="{P("today", "vibe" if key == "outdoors" else "default")}">{text}</button>' for key, text in options)
    return f'<div class="chip-row{" chip-row--when" if dated else ""}" role="group" aria-label="{label}">{lead}{chips}</div>'


def vibe_row(vibe="all"):
    return f'<div class="vibe"><h2 class="vibe__title">Pick your vibe</h2>{chip_row("Vibe", VIBES, vibe)}</div>'


def carousel_skeleton(wide=False, n=7):
    cards = ('<li><span class="skeleton skeleton--card"></span><span class="skeleton skeleton--text" style="width: 60%;"></span>'
             '<span class="skeleton skeleton--text" style="width: 80%;"></span></li>') * n
    return (f'<div class="carousel carousel--today{" carousel--wide" if wide else ""}"><span class="skeleton skeleton--title"></span>'
            f'<ul class="carousel__track">{cards}</ul></div>')


def poster_skeletons():
    return '<div class="poster-skeletons" aria-hidden="true">' + '<span class="skeleton"></span>' * 5 + '</div>'


BROWSE_T = '<h2 class="visually-hidden" id="browse-title">Everything else on today</h2>'


def browse(state="default", omit=(), vibe="all"):
    """The rows under the chips (L2-135 to L2-139): no visible heading, count or end line."""
    if state == "loading":
        return f'''<section class="browse browse--today" aria-labelledby="browse-title">
        {BROWSE_T}
        <div aria-label="Finding more for today" aria-busy="true" role="group">
          {poster_skeletons()}{poster_skeletons()}
          {status("Finding more for today…", live=False)}
        </div>
      </section>'''
    if state == "error":
        return f'''<section class="browse browse--today" aria-labelledby="browse-title">
        {BROWSE_T}
        <div class="empty empty--compact" role="alert" style="margin-top: var(--space-10);">
          <span class="empty__icon">{icon("wifi-off")}</span>
          <p class="empty__title">We couldn’t load the rest of today.</p>
          <p class="text-muted">Your picks above are fine.</p>
          <button class="btn" type="button" data-mock-href="{P("today", "carousels-loading")}">{icon("refresh")}Try again</button>
        </div>
      </section>'''
    rows = []
    for slug in CAROUSELS:
        if slug in omit:
            continue
        keys = [k for k in CAROUSELS[slug][3] if vibe == "all" or vibe in vibes(k)]
        if keys:
            rows.append(carousel(slug, keys=keys))
    body = "\n        ".join(rows) if state != "no-match" else (
        f'<p class="today-nomatch">Nothing in our collections matches that yet. '
        f'<button type="button" data-mock-href="{P("today")}">Clear filters</button></p>')
    return f'''<section class="browse browse--today" aria-labelledby="browse-title">
        {BROWSE_T}
        <div class="browse__rows">
        {body}
        </div>
        {LICENCE}
      </section>
      <a class="today-all" href="{P("collections-page")}">All collections{icon("arrow-right")}</a>'''


def browsing(carousels="default", omit=(), vibe="all", when=None):
    """Vibe chips, the Top 10, the When chips, then the rows (L2-236 criterion 10)."""
    top = top_row(vibe) if any(vibe == "all" or vibe in vibes(k) for k in TOP) else ""
    rows = browse(carousels, omit, vibe) if carousels else ""
    return vibe_row(vibe) + top + chip_row("When", WHENS, when, dated=True) + rows


def coming():
    """The way to the films still to open (L2-317). It follows the picks, or the quiet day."""
    return f'<a class="today-coming" href="{P("films")}">See what’s coming to theatres</a>'


def today_page(title, inner, more=""):
    return app("today", f'''      <div class="page page--wide page--today">
        {title}
        {inner}
{("        " + more) if more else ""}
      </div>''', top_right=f'<span class="app__date">{DATE_XS}</span>')


TWO_T = f'<h1 class="page-title page-title--today page-title--compact">Two good things today, {YOU}.</h1>'
ONE_T = f'<h1 class="page-title page-title--today page-title--compact">One good thing today, {YOU}.</h1>'
CLASH = ("Pottery drop-in", "1:00 PM – 2:15 PM")


def today_two(carousels="default", *, s1="idle", s2="idle", scroll_to=None, omit=(), vibe="all", when=None, **kw):
    return today_page(TWO_T, pick_strip(pick_card(PICK_STORY, 1, state=s1, **kw), pick_card(PICK_DINO, 2, state=s2, clash=CLASH),
                                        scroll_to=scroll_to) + coming(), browsing(carousels, omit, vibe, when))


def today_one(p, carousels="", **kw):
    return today_page(ONE_T, pick_strip(pick_card(p, 1, **kw)) + coming(), browsing(carousels))


TODAY_DEFAULT = today_two()
add("today", "default", "Two verified picks in a swipeable strip under the top navigation, then “Everything else on today”: fourteen carousels, among them “Because you saved Meet the lambs”, “Just the two of you” and, last, “Coming up this weekend”.",
    TODAY_DEFAULT,
    note("Swipe to bring the second pick into view. Save event is separate from adding a plan. Record a sitter date on Plans (L2-247). Today is Saturday, so “this weekend” holds Sunday only.", "bottom: 6rem; right: 1rem;"))
add("today", "menu", "⋯ on the first pick is open: why it fits, the check, then See the listing, Share, Save event and Not interested.",
    today_two(menu=True), note("Escape, a press outside or an item closes it and focus returns to ⋯ (L2-237).", "bottom: 6rem; right: 1rem;"))
add("today", "vibe", "“Outdoors” is chosen: the Top 10 keeps its ranks for the outdoor events and every row shows only outdoor events; rows with none are hidden.",
    today_two(vibe="outdoors"), note("The choice lives on this page only. “All” brings everything back (L2-415).", "bottom: 6rem; right: 1rem;"))
add("today", "no-match", "The chips leave no row: the panel says so and offers Clear filters.",
    today_two("no-match", vibe="little", when="today"))
add("today", "saving", "Saving the first pick. A second press has no effect.", today_two("", save="saving"))
add("today", "saved", "Receipt for this pick only. No saved list is returned.", today_two("", save="saved"))
add("today", "save-failed", "Retry on the same pick without changing plans.", today_two("", save="failed"))
add("today", "second", "The second pick swiped into view: its leading edge sits at the page margin and the first card peeks at the left. Phones only; from SM both picks always show.",
    today_two(scroll_to=2), note("Scroll snap lands on a card’s leading edge. There are no dots or arrows and nothing moves by itself (L2-236).", "bottom: 6rem; right: 1rem;"))
ADD_NOTE = "The design draws only the idle button. The states, copy and toasts are assumptions (L2-240)."
add("today", "adding", "Add to today’s plans was pressed on the first pick: the button is busy and disabled; the second pick stays usable.",
    today_two(s1="adding"), note(ADD_NOTE, "bottom: 6rem; right: 1rem;"))
add("today", "added", "The first pick is in today’s plans: its button reads “In today’s plans” and a toast offers Undo. The second pick stays idle.",
    today_two(s1="added") + toast_region(toast("success", "Added “Animal tales storytime” to today’s plans.", "Undo", P("today", "default"))),
    note("Pressing “In today’s plans” again removes it (L2-240.4). The heading and the count do not change while the page is open (L2-243).", "bottom: 10rem; right: 1rem;"))
add("today", "clash", "A plan added from another device clashes with the second pick: its button is disabled and says what it overlaps.",
    today_two(s1="added", s2="clash", scroll_to=2), note("A clashing pick stays until the next load removes it (L2-241.4).", "bottom: 6rem; right: 1rem;"))
add("today", "add-failed", "The add failed: nothing was added; an alert sits above a Try again button on the pick.",
    today_two(s1="failed"), note("Nothing typed or shown is lost; Try again repeats the request (L2-240.6).", "bottom: 6rem; right: 1rem;"))
add("today", "no-saved", "A household that has saved nothing and booked no sitter: the saved and sitter carousels are left out with no message or placeholder; the others are unchanged.",
    today_two(omit=("saved", "two-of-you")),
    note("This is every household today, until a way to save an event or record a sitter exists (L2-247.7). “Coming up this weekend” does not depend on either.", "bottom: 6rem; right: 1rem;"))
add("today", "no-weekend", "Fewer than 3 events qualify on the weekend (or it is Sunday): “Coming up this weekend” is left out with no message.",
    today_two(omit=("weekend",)), note("Left out when fewer than 3 events qualify, and on Sundays (L2-246.2, L2-246.5).", "bottom: 6rem; right: 1rem;"))
add("today", "one", "One pick passed today’s checks: one full-width card, no strip to scroll; the carousels follow it.", today_one(PICK_STORY, "default"))
add("today", "picks-only", "No carousel has three events that qualify: the picks stand alone and the section is absent.", today_two(""))
add("today", "carousels-loading", "The picks are in and usable while the carousels are still on their way.", today_two("loading"),
    note("The carousels are requested after the picks and never hold them up (L2-139, L2-151).", "top: 5rem; right: 1rem;"))
add("today", "carousels-error", "The carousels failed to load: the picks stay, and Try again retries only the carousels.", today_two("error"))
add("today", "empty", "Nothing qualifies: the real number checked, an honest quiet day and tomorrow’s pick.", today_page(
    "", f'''<div>
      <section class="quiet-day" style="margin-top: var(--space-10);">
        {mark("mark--muted")}
        <h1 class="page-title page-title--today">Nothing worth going out for today.</h1>
        <p>We checked 14 listings within a 25-minute drive. None suited Leo and Ada around Ada’s Ballet. A slow day at home is a fine plan, {YOU}.</p>
        <div style="display:flex;align-items:center;gap:var(--space-2)">
        <a class="next-card" style="flex:1;min-width:0" href="{P("ahead")}">
          {art("art--thumb art--sm", "leaf")}
          <span class="next-card__text"><span class="next-card__kicker">Tomorrow looks good</span><span class="next-card__title">{TOMORROW["title"]}</span><span class="next-card__why">{TOMORROW["why"]}</span></span>
          {icon("chevron-right")}
        </a>
        <button type="button" data-mock-href="{D("not-interested")}" aria-label="Not interested: {TOMORROW["title"]}" style="margin-top:var(--space-10);display:inline-flex;flex:none;align-items:center;justify-content:center;width:var(--target-comfortable);height:var(--target-comfortable);background:transparent;border:0;color:var(--color-fg-muted)">{icon("more")}</button>
        </div>
        <a style="display:inline-flex;align-items:center;min-height:var(--target-comfortable);color:var(--color-accent);font-weight:var(--font-weight-semibold);text-decoration:underline;text-underline-offset:.2em" href="{P("personalisation")}">Change personalisation</a>
      </section>
      {coming()}
      </div>'''))

# L2-309: personalisation left out everything that would have been picked.
add("today", "personalised", "Personalisation left out every listing that would have suited; a link leads to it.", today_page(
    "", f'''<div>
      <section class="quiet-day" style="margin-top: var(--space-10);">
        {mark("mark--muted")}
        <h1 class="page-title page-title--today">Nothing fits your personalisation today.</h1>
        <p>We checked 14 listings within a 25-minute drive. Your personalisation leaves them all out. A slow day at home is a fine plan, {YOU}.</p>
        <a class="btn btn--link" href="{P("personalisation")}">Change personalisation</a>
      </section>
      {coming()}
      </div>'''))
add("today", "loading", "Placeholders shaped like the pick strips, the vibe chips and five posters while today is checked.", today_page(
    '<h1 class="visually-hidden">Today</h1>',
    f'''<section aria-label="Finding today's picks" aria-busy="true">
      <span class="skeleton skeleton--title" style="width: 60%; height: 2.25rem;" aria-hidden="true"></span>
      <div class="today-picks-loading" aria-hidden="true"><span class="skeleton"></span><span class="skeleton"></span></div>
      {status("Checking this morning's listings…")}
      </section>
      {vibe_row()}
      {poster_skeletons()}'''))
add("today", "error", "The request failed: the message and Try again, which retries without a reload.", today_page(
    '<h1 class="page-title page-title--today">Today</h1>',
    page_error("We couldn’t check today’s plans.", "Your household is safe. Usually this is a connection blip.",
               f'<button class="btn btn--primary" type="button" data-mock-href="{P("today", "loading")}">{icon("refresh")}Try again</button>'
               f'<a class="btn" href="{P("ahead")}">See the week ahead</a>')))
SAMPLE = {"title": "Family splash", "when": "10:00 AM – 11:00 AM", "where": "Community pool", "travel": "4 min drive", "price": "Free",
          "why": "Leo loves swimming, a 4-minute drive away.", "check": ""}
add("today", "sample", "Development only: a sample pick labelled “Sample only”, with no listing page.",
    today_page(ONE_T, pick_strip(pick_card(SAMPLE, 1, sample=True), sample=True)),
    note("Only with Samples=true in Development, for Toronto. Never served elsewhere (L2-052).", "top: 5rem; right: 1rem;"))
add("today", "rephrasing", "Rephrasing on the device: the button is busy; the original reason stays until a reply passes the checks.",
    today_two(rephrase="busy"),
    note("Shown only when the on-device model reports “available”. No reply in 6 s keeps the original and announces “Local wording is unavailable.”", "top: 5rem; right: 1rem;"))
add("today", "rephrased", "The reason reworded on the device, marked as such.", today_two(
    why_text="Ada gets an animal storytime right after her Ballet, a 6-minute drive away.",
    why_extra='<span class="why__note">Reworded on this device</span>'))
EDGE = {"title": "Saturday drop-in: build, paint and tell stories with the Ottawa Children’s Festival team",
        "when": "10:30 AM · end unlisted", "where": "St-Laurent branch, Ottawa Public Library — Community Room B, lower level",
        "travel": "24 min drive", "price": "Check price", "why": "A 24-minute drive that fits your schedule.", "check": "Verified today"}
add("today", "edge", "A long title and venue, an unlisted end time, an unknown price and a reason with no interest match.",
    today_one(EDGE), note("An unlisted end blocks the rest of the day for planning (L2-062).", "top: 5rem; right: 1rem;"))

# ---- See all of a carousel (L2-138) -------------------------------------------------------------
screen("today-carousel", "page", "Today · See all", [*SEE_ALL.values(), "live", "mixed", "weekend-both", "loading", "empty", "error"],
       route="/today/carousels/:slug", opens_from="today", reqs="L2-412 L2-413 L2-414 L2-368 L2-244 L2-245 L2-246 L2-247 L2-011 L2-061 L2-125 L2-137 L2-138 L2-140 " + R_APP)
BACK_TODAY = f'<a class="back-link" href="{P("today")}">{icon("arrow-left")}Today</a>'


def see_all(slug, inner=None, count=True, keys=None):
    title, sub, _, own = CAROUSELS[slug]
    keys = keys or own
    unit = "this weekend" if slug == "weekend" else "today"
    grid = inner or f'<ul class="event-grid">{"".join(f"<li>{event_card(k)}</li>" for k in keys)}</ul>\n        {LICENCE}'
    return app("today", f'''      <div class="page page--wide">
        {BACK_TODAY}
        <h1 class="page-title">{title}</h1>
        <p class="page-sub">{sub + " · " if sub and count else ""}{f"{len(keys)} events {unit}" if count else sub}</p>
        {grid}
      </div>''')


# L2-368. Use a separate row so the filtered examples keep their own counts.
live_keys = WEEKEND_BOTH + CAROUSELS["this-afternoon"][3][:10]
CAROUSELS["live"] = ("Summer by the Water", "", False, live_keys)
def dated(markup):
    return markup.replace("Sun ", "Sun Jun 14 ").replace("Sunday ", "Sunday June 14 ").replace("Sat ", "Sat Jun 13 ")
live_row = dated(carousel("live", collection=True))
empty_row = '<section class="carousel" aria-labelledby="rain"><h3 class="carousel__title" id="rain">Rainy days</h3><p class="carousel__note">No events yet.</p></section>'
add("today", "live", "Rules off. No picks, a collection heading link and a live row without events.", today_page(
    '<h1 class="page-title">Today</h1>', coming(), f'<section class="browse"><h2 class="browse__title">Browse events</h2>'
    f'<p class="browse__sub">{len(live_keys)} events</p><div class="browse__rows">{live_row}{empty_row}</div></section>'))
add("today-carousel", "live", "The full source list across dates. The heading opens the collection.",
    dated(see_all("live")).replace("events today", "events").replace(">Summer by the Water</h1>", f'><a href="{P("collection")}">Summer by the Water</a></h1>'))
del CAROUSELS["live"]

for _slug, _state in SEE_ALL.items():
    add("today-carousel", _state, f"Every event in “{CAROUSELS[_slug][0]}” that passes today’s checks, in the carousel’s order.", see_all(_slug))
add("today-carousel", "weekend-both", "Monday to Friday the same page holds both days: Saturday and Sunday events together, each card leading with its weekday.",
    see_all("weekend", keys=WEEKEND_BOTH))
add("today-carousel", "loading", "Placeholder cards in the same grid while the events load.", see_all(
    "this-afternoon", f'''<section aria-label="Finding events" aria-busy="true">
          <ul class="event-grid" aria-hidden="true">{('<li><span class="skeleton skeleton--card"></span><span class="skeleton skeleton--text" style="width: 60%;"></span><span class="skeleton skeleton--text"></span></li>') * 10}</ul>
          {status("Finding events…")}
        </section>''', count=False))
add("today-carousel", "empty", "The carousel was paused or ran out of events since Today was opened: an honest dead end with a way back.", app(
    "today", f'''      <div class="page page--wide">
        {BACK_TODAY}
        <div class="empty">
          {mark("mark--muted")}
          <h1 class="empty__title">Nothing left here today.</h1>
          <p class="text-muted">These events have finished or are no longer on. Today has the rest.</p>
          <a class="btn btn--primary" href="{P("today")}">Back to Today</a>
        </div>
      </div>'''))
add("today-carousel", "error", "The request failed: the message and Try again, which retries without a reload.", see_all(
    "this-afternoon", page_error("We couldn’t load these events.", "Usually this is a connection blip.",
                                 f'<button class="btn btn--primary" type="button" data-mock-href="{P("today-carousel", "loading")}">{icon("refresh")}Try again</button>'
                                 f'<a class="btn" href="{P("today")}">Back to Today</a>'), count=False))

# ---- A carousel of events, films and restaurants in turn (L2-412 to L2-414) ----------------------
# "Date night" is filled from tags or a query; families never learn which. Film and restaurant cards have no Share and no Not interested.
import carousel_sources as CS  # noqa: E402
import films as _films  # noqa: E402
MIXED = CS.mixed_items(["candle", "gallery", "pottery", "couples", "jazz", "canal"])


def mixed_card(kind, key, poster=False):
    if kind == "film":
        return CS.film_card(key, href=P("film"))
    if kind == "restaurant":
        return CS.place_card(key, href=P("restaurant"), landscape=landscape())
    return poster_card(key) if poster else event_card(key)


def mixed_carousel(title="Date night", slug="date-night"):
    count, link = len(MIXED), P("today-carousel", "mixed")
    cards = "".join(f"<li>{mixed_card(*item, poster=True)}</li>" for item in MIXED[:CAROUSEL_SHOWN])
    return poster_row(slug, title, "", cards, count=count, link=link)


add("today", "mixed", "“Date night” holds an event, a film and a restaurant in turn. Each card is the event card’s size; the film and restaurant cards open their own pages.",
    today_two().replace('<div class="browse__rows">', '<div class="browse__rows">\n        ' + mixed_carousel(), 1),
    note("A film card shows “Film”, when it opens or “In theatres”, its title, rating and runtime. A restaurant card shows “Place to eat”, "
         "open or closed now, its name, cuisine and price. Neither has Share or Not interested (L2-414).", "bottom: 6rem; right: 1rem;"))
add("today-carousel", "mixed", "Every card of “Date night” in the carousel’s order, counted as things to browse rather than events.",
    app("today", f'''      <div class="page page--wide">
        {BACK_TODAY}
        <h1 class="page-title">Date night</h1>
        <p class="page-sub">{len(MIXED)} to browse</p>
        <ul class="event-grid">{"".join(f"<li>{mixed_card(*item)}</li>" for item in MIXED)}</ul>
        {LICENCE}
        {_films.credit}
      </div>'''))


# ---- Ahead (L2-041 – L2-043, L2-050, L2-053) -------------------------------------------------
screen("ahead", "page", "Ahead", ["default", "month", "outings", "outings-scrolled", "loading", "error", "empty"], route="/ahead",
       reqs="L2-011 L2-040 L2-041 L2-042 L2-043 L2-050 L2-053 L2-110 L2-111 L2-112 " + R_APP)


def range_bar(current: str, searching: bool = False) -> str:
    """The title, the range switch and "How sure?" (L2-041). From LG the side panel says it, so the button goes."""
    def tab(label, state, key):
        cur = ' aria-current="page"' if key == current else ""
        return f'<a class="seg__item" href="{P("ahead", state)}"{cur}>{label}</a>'
    end = (f'<a class="btn btn--ghost btn--sm" href="{P("ahead")}">{icon("arrow-left")}Back to forecast</a>' if searching else
           f'<button class="btn btn--ghost btn--sm range-bar__sure" type="button" data-mock-href="{D("how-sure")}">{icon("info")}How sure?</button>')
    return f'''<div class="heading-bar">
          <h1 class="page-title page-title--tab">Coming up</h1>
          <div class="range-bar">
            <nav class="seg" aria-label="Range">{tab("Next 7 days", "default", "week")}{tab("Next 30 days", "month", "month")}</nav>
            {end}
          </div>
        </div>'''


EXPLAIN = [("verified", "The organiser’s listing was checked again today and it fits everyone’s plans."),
           ("likely", "Listed recently and a good fit, but not yet checked again for that day."),
           ("early", "An early look from listings further out. Expect it to change.")]
EXPLAIN_LEAD = "Picks firm up as the day gets closer. Today’s are always checked that morning."


def explain() -> str:
    return '<ul class="explain">' + "".join(f"<li>{confidence(c)}<span>{t}</span></li>" for c, t in EXPLAIN) + "</ul>"


def sure_panel() -> str:
    """What each level means, in view from MD (L2-043). Phones have the dialog."""
    return f'''<section class="sure" aria-labelledby="sure-title">
            <h2 class="sure__title" id="sure-title">How sure?</h2>
            <p class="sure__lead">{EXPLAIN_LEAD}</p>
            {explain()}
          </section>'''


def browse_all(count: int) -> str:
    return f'<a class="btn" href="{P("ahead", "outings")}">{icon("search")}Browse {count} outings</a>'


def ahead(inner, current="week", side=None, *, searching=False, signed_in=False):
    """The days take eight of the twelve columns from LG, and the side region the rest (L2-041)."""
    if side is not None:
        month = " page-grid--month" if current == "month" else ""
        inner = f'''<div class="page-grid{month}">
        <div class="page-grid__main">{inner}</div>
        <div class="page-grid__side">{side}</div>
      </div>'''
    return app("ahead", f'''      <div class="page page--wide">
        {range_bar(current, searching)}
        {inner}
      </div>''', signed_in=signed_in)


def hide_button(title: str, cls: str = "") -> str:
    return (f'<button class="ni-button{cls}" type="button" aria-label="Not interested: {esc(title)}" title="Not interested" '
            f'data-mock-href="{D("not-interested")}">{icon("more")}</button>')


def day_score(value) -> str:
    """The mark and the number only, or New (L2-125)."""
    return S.badge(value, S.tier_of(value or 0, S.MIN_SOURCES if value else 0))


def week_list(quiet: bool = False):
    items = []
    for i, ((name, date, pick, conf, after), (line, score, outings)) in enumerate(zip(WEEK, WEEK_MORE)):
        if quiet:
            pick, conf, after, line, outings = None, None, None, "Nothing fits yet", 0
        title = (f'<span class="day__pick">{pick}</span>{hide_button(pick, " day__hide")}' if pick else
                 f'<span class="day__pick day__pick--none">{"No top pick" if outings else "A day at home"}</span>')
        tags = (confidence(conf) if conf else "") + (f'<span class="tag">{icon("repeat")}{after}</span>' if after else "")
        more = (day_score(score) if pick else "") + (
            f'<a href="{P("ahead", "outings")}">View {outings} outings<span class="sr-only"> for {name}, {date}</span>{icon("chevron-right")}</a>' if outings else "")
        foot = (f'<span class="day__tags">{tags}</span>' if tags else "") + (f'<span class="day__more">{more}</span>' if more else "")
        cls = "day day--today" if i == 0 else "day" if pick or outings else "day day--none"
        items.append(f'''<li class="{cls}"{' aria-current="date"' if i == 0 else ""}>
          <div><span class="day__name">{name}</span><span class="day__date">{date}</span></div>
          <div class="day__body">{title}<span class="day__note">{line}</span>{f'<div class="day__foot">{foot}</div>' if foot else ""}</div></li>''')
    return f'<ol class="days">{"".join(items)}</ol>'


AHEAD_SIDE = sure_panel() + browse_all(sum(n for _, _, n in WEEK_MORE))
AHEAD_DEFAULT = ahead(week_list(), side=AHEAD_SIDE)
add("ahead", "default", "The next seven days: a pick or “A day at home”, why it was picked, how sure we are and the plan it follows. What the levels mean sits below from MD and beside the days from LG.", AHEAD_DEFAULT)

# One pick for each day of the week from Friday, for the days far enough ahead to repeat.
MONTH_PICKS = ["Family movie night", "Saturday farmers’ market", "Paper boat regatta", "Story time in the park", "Family ceilidh", "Science busking", "Pyjama storytime"]


def month_view():
    levels = []
    for i in range(30):
        if i == 0:
            c = "verified"
        elif i < 4:
            c = None if i == 2 else "likely"
        elif i < 7:
            c = "likely" if i == 4 else ("early" if i == 6 else None)
        else:
            c = None if i % 3 == 0 else "early"
        levels.append(c)
    titles = [(WEEK[i][2].split(", ")[0] if i < 7 and WEEK[i][2] else MONTH_PICKS[(i + 1) % 7]) if c else "" for i, c in enumerate(levels)]
    cells = [f'<span class="cal__dow" aria-hidden="true">{d[0]}<span>{d[1:]}</span></span>' for d in ("Mon", "Tue", "Wed", "Thu", "Fri", "Sat", "Sun")]
    cells += ['<span aria-hidden="true"></span>'] * 5
    selected = 6
    names = ["Saturday", "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday"]
    for i, (c, title) in enumerate(zip(levels, titles)):
        day = 13 + i
        month, n = ("June", day) if day <= 30 else ("July", day - 30)
        label = f'{names[i % 7]} {n} {month}: {CONF_LABEL[c] if c else "No picks"}' + (f", {title}" if title else "")
        # The number is the button's visible label, so the title is drawn over the cell, outside the button.
        shown = f'<span class="cal__pick" aria-hidden="true">{title}</span>' if title else ""
        dot = f'<span class="cal__dot{f" cal__dot--{c}" if c else ""}" aria-hidden="true"></span>'
        cells.append(f'<div class="cal__cell"><button class="cal__day" type="button" aria-pressed="{"true" if i == selected else "false"}" aria-label="{label}">{n}{dot}</button>{shown}</div>')
    grid = f'''<p class="month-intro">An early look. Most of these will change as organisers publish and confirm.</p>
          <div class="cal" role="group" aria-label="13 June to 12 July">{"".join(cells)}</div>
          <div class="legend"><span><span class="cal__dot cal__dot--verified" aria-hidden="true"></span>Verified</span><span><span class="cal__dot cal__dot--likely" aria-hidden="true"></span>Likely</span><span><span class="cal__dot cal__dot--early" aria-hidden="true"></span>Early look</span></div>'''
    title = "Family movie night"
    chosen = f'''<section class="day-panel" aria-live="polite" aria-labelledby="day-panel-date">
            <h2 class="day-panel__date" id="day-panel-date">Friday 19 June</h2>
            <h3 class="day-panel__pick">{title}</h3>
            <p class="day-panel__facts">{confidence("early")}{day_score(66)}</p>
            <p class="day-panel__line">Main branch · 6:30 PM – 8:15 PM</p>
            <p class="day-panel__line">8 min drive · Free</p>
            <p class="day-panel__line">An 8-minute drive that fits your schedule.</p>
            <div class="day-panel__foot"><span class="verified verified--ask">{icon("info")}Check source</span><span class="cluster">{listing(title, primary=False)}{share.button(globals(), title, small=True)}</span></div>
            <button class="btn btn--ghost btn--sm" type="button" data-mock-href="{D("not-interested")}">{icon("eye-off")}Not interested<span class="sr-only">: {title}</span></button>
            <a class="btn btn--sm btn--block" href="{P("ahead", "outings")}">Browse 33 outings on this day</a>
          </section>'''
    return grid, chosen


MONTH_GRID, MONTH_DAY = month_view()
add("ahead", "month", "Thirty days on a Monday-first grid with a mark per day, a key, and the chosen day beside it. From XL each day names its pick.",
    ahead(MONTH_GRID, "month", MONTH_DAY + f'<div class="page-grid__stack">{sure_panel()}{browse_all(702)}</div>'),
    note("A day with no pick shows “Nothing yet — we’ll keep looking.” in the panel.", "bottom: 1rem; right: 1rem;"))
OUTINGS = [
    ("Sat, Jun 13", "Free", "Family splash", "10:00 am – 11:00 am", "Plant Recreation Centre · 4 min drive", "All ages"),
    ("Sat, Jun 13", "$12", "Dinosaur dig workshop", "1:30 pm – 3:00 pm", "Canadian Museum of Nature · 14 min drive", "Ages 6–10"),
    ("Sat, Jun 13", "Check price", "Saturday drop-in: build, paint and tell stories", "10:30 am · end unlisted", "St-Laurent branch, Ottawa Public Library · 24 min drive", "Ages 4–12"),
    ("Sun, Jun 14", "Free", "Animal tales storytime", "11:00 am – 11:45 am", "Rideau branch · 6 min drive", "Ages 3–6"),
    ("Sun, Jun 14", "Free", "Leisure skate", "1:00 pm – 2:30 pm", "Minto Skating Centre · 12 min drive", "All ages"),
    ("Sun, Jun 14", "$8", "Junior painting studio", "2:00 pm – 3:30 pm", "Arts Court · 9 min drive", "Ages 5–9"),
    ("Mon, Jun 15", "Free", "Lego club", "4:00 pm – 5:00 pm", "Main branch · 8 min drive", "Ages 6–12"),
    ("Mon, Jun 15", "Free", "Walking/running track", "6:30 pm – 7:30 pm", "Jim Durrell Complex · 17 min drive", "Ages 13+"),
    ("Tue, Jun 16", "$5", "Family dance party", "6:00 pm – 7:00 pm", "Routhier Community Centre · 7 min drive", "All ages"),
]


def outing_card(o, n, total):
    day, price, title, when, where, ages = o
    free = ' class="event__free"' if price == "Free" else ""
    return f'''<li aria-posinset="{n}" aria-setsize="{total}"><article class="event" aria-label="{title}">
            <p class="event__when"><time>{day}</time><span{free}>{price}</span></p>
            <h3 class="event__title">{events.title_link(globals(), title)}</h3>
            <p class="meta"><span>{icon("clock")}{when}</span></p>
            <p class="meta"><span>{icon("map-pin")}{where}</span></p>
            <p class="text-caption">{ages}</p>
            <div class="event__foot"><p class="verified">{icon("badge-check")}Verified today</p><span class="cluster">{listing(title, primary=False)}{share.button(globals(), title, small=True)}</span></div>
            {LICENCE}
          </article></li>'''


def outings_view(first: int, above: int, below: int) -> str:
    """Find outings with 196 matches: only rows near the screen hold cards (L2-112)."""
    total = 196
    cards = "".join(outing_card(OUTINGS[i % len(OUTINGS)], first + i, total) for i in range(9 if first == 1 else 6))
    top = (f'<li class="outings__reserved" aria-hidden="true" style="height: {above}px;">Rows 1–{(first - 1) // 3} reserved · not in the page</li>' if above else "")
    bottom = f'<li class="outings__reserved" aria-hidden="true" style="height: {below}px;">Rows {(first + (8 if first == 1 else 5)) // 3 + 1}–66 reserved · not in the page</li>'
    return f'''<h2 style="margin-top: var(--space-8); font: var(--text-h2);">Find outings</h2>
        <p class="text-caption">Fits your plans and a 25 min drive. Check the listing for tickets and age limits.</p>
        <search class="panel panel--sm" aria-label="Find outings" style="margin-top: var(--space-4);">
          <div class="field"><label class="field__label" for="q">Search outings</label>
            <input class="input" id="q" type="search" placeholder="Activity, venue or day" autocomplete="off"></div>
          <p class="text-caption" style="margin-top: var(--space-2);">Search stays on this device. Try “tomorrow after 3 pm”.</p>
        </search>
        <p style="margin-top: var(--space-5);"><strong>196 outings</strong></p>
        <ol class="outings" aria-label="Outing results">{top}{cards}{bottom}</ol>'''


add("ahead", "outings", "Find outings: every match in one virtually scrolled list. No Show more button; rows below the screen are reserved space.",
    ahead(outings_view(1, 0, 2400), searching=True),
    note("Virtual scroll (L2-112): cards render for the rows on screen plus one screen above and below. The dashed blocks are reserved height, shown only in the mock; in the product they are empty padding. Each item announces “n of 196”.", "top: 5rem; right: 1rem;"))
add("ahead", "outings-scrolled", "Find outings scrolled to the middle: rows above and below are reserved, the scrollbar still covers all 196 matches.",
    ahead(outings_view(97, 1800, 1400), searching=True),
    note("Scrolled to item 97 of 196. A focused card stays in the page even when scrolled away, so keyboard focus is never lost. Tab past the last rendered card scrolls the next one in.", "top: 5rem; right: 1rem;"))
BLANK_DAY = ('<li class="day{0}"><div><span class="skeleton skeleton--text" style="width: 5rem;"></span><span class="skeleton skeleton--text" style="width: 3rem;"></span></div>'
             '<div class="day__body"><span class="skeleton skeleton--title" style="width: 80%;"></span><span class="skeleton skeleton--text" style="width: 55%;"></span></div></li>')
add("ahead", "loading", "Seven blank day cards in the shape of the week, so nothing moves when the picks arrive.", ahead(
    '<ol class="days" aria-hidden="true">' + BLANK_DAY.format(" day--today") + BLANK_DAY.format("") * 6
    + "</ol>" + status("Checking the forecast…"), side=sure_panel()))
add("ahead", "error", "The forecast failed: the switch stays; retry or go back to Today.", ahead(
    page_error("We couldn’t load the forecast.", "Today’s picks still work. Try again in a moment.",
               f'<button class="btn btn--primary" type="button" data-mock-href="{P("ahead", "loading")}">{icon("refresh")}Try again</button>'
               f'<a class="btn" href="{P("today")}">Back to Today</a>')))
add("ahead", "empty", "No day has a pick or an outing: the card says why and where to look, above the seven days.", ahead(
    f'''<div class="empty-card">
            <h2 class="empty-card__title">Nothing nearby fits yet</h2>
            <p>No event near you suits your family in the next 7 days. We look for new ones every morning. You can also search everything in your area.</p>
            <div class="cluster"><a class="btn btn--primary" href="{P("explore")}">Find events</a><a class="btn" href="{P("personalisation")}">Change personalisation</a><a class="btn" href="{P("household")}">Review your household</a></div>
          </div>
          {week_list(quiet=True)}''', side=sure_panel()))

# ---- Plans (L2-027 – L2-031) -------------------------------------------------------------------
screen("plans", "page", "Plans", ["default", "today-plan", "loading", "empty", "error", "limit", "sitter-invalid",
                                  "sitter-recording", "sitter-recorded", "sitter-failed"], route="/plans",
       reqs="L2-025 L2-026 L2-027 L2-028 L2-029 L2-031 L2-232 L2-235 L2-242 L2-247 " + R_APP)


GLANCE_FROM, GLANCE_TO = 8, 20


def _pct(t: str) -> float:
    h, m = (int(x) for x in t.split(":"))
    return min(100.0, max(0.0, (h + m / 60 - GLANCE_FROM) / (GLANCE_TO - GLANCE_FROM) * 100))


def week_glance(plans) -> str:
    """The week as seven strips, 08:00 to 20:00 (L2-232). Decorative: the list is the accessible source."""
    rows = []
    pad = round(0.5 / (GLANCE_TO - GLANCE_FROM) * 100, 2)
    for d in DAY_ORDER:
        blocks = ""
        for pl in plans:
            if pl["day"] != d:
                continue
            frm = round(_pct(pl["from"]), 2)
            span = round(max(4.0, _pct(pl["until"]) - frm), 2)
            blocks += (f'<span class="week-glance__buffer" style="--from: {frm}; --span: {span}; --pad: {pad};"></span>'
                       f'<span class="week-glance__block" style="--from: {frm}; --span: {span};" title="{esc(pl["title"])} · {pl["from"]}–{pl["until"]}"><span>{pl["who"]}</span></span>')
        rows.append(f'<span class="week-glance__day">{d}</span><div class="week-glance__track">{blocks}</div>')
    return f'''<section class="week-glance" aria-labelledby="wg-title">
          <h2 class="week-glance__title" id="wg-title">Your week at a glance</h2>
          <p class="week-glance__lead">Shaded time is kept clear, with time either side for travel.</p>
          <div class="week-glance__chart" aria-hidden="true">
            <span></span><div class="week-glance__axis"><span>08:00</span><span>12:00</span><span>16:00</span><span>20:00</span></div>
            {"".join(rows)}
          </div>
        </section>'''


TODAY_PLAN = {"title": "Animal tales storytime", "start": "11:00", "end": "11:45", "where": "Rockcliffe Park branch, Ottawa Public Library"}


def today_group(plans) -> str:
    """The "Today" group above the weekly list (L2-242): one-off plans added from a pick, removed at midnight."""
    rows = "".join(
        f'''<li class="plan-row">
          <div class="plan-row__when" aria-hidden="true"><span class="plan-row__day">Today</span></div>
          <div class="plan-row__body">
            <p class="plan-row__title">{p["title"]} <span class="tag">Today only</span></p>
            <p class="plan-row__meta"><span>{icon("clock")}Today · {p["start"]} – {p["end"]}</span><span>{icon("map-pin")}{p["where"]}</span></p>
          </div>
          <button class="btn btn--ghost btn--icon" type="button" aria-label="Remove {esc(p["title"])} from today’s plans" data-mock-href="{P("plans")}">{icon("trash")}</button>
        </li>''' for p in plans)
    return (f'<section aria-labelledby="today-plans"><h2 class="section-label" id="today-plans">Today</h2>'
            f'<ul class="rows" aria-labelledby="today-plans">{rows}</ul></section>'
            '<h2 class="section-label" id="weekly-plans">Every week</h2>')


def sitter_form(state):
    date = "2026-06-05" if state in ("recording", "failed") else ""
    error = "Choose today or a date in the past 59 days." if state == "invalid" else ""
    attrs = ' autocomplete="off" required' + (' disabled' if state == "recording" else "")
    control = field("sitter-date", "Sitter date", date, typ="date", error=error, attrs=attrs,
                    help_text="Choose today or one of the previous 59 days.")
    submit = {"recording": "Recording…", "failed": "Try again"}.get(state, "Record date")
    action = ' aria-disabled="true"' if state == "recording" else f' data-mock-href="{P("plans", "sitter-recording")}"'
    feedback = {"recorded": '<p role="status">Date recorded.</p>',
                "failed": '<p role="alert">Couldn’t record this date.</p>'}.get(state, "")
    return f'''<section class="evenings" aria-labelledby="evenings">
        <h2 id="evenings">Evenings for two</h2>
        <p>Tell us when you used a sitter to get evening suggestions on Today. This is optional.</p>
        <div class="evenings__form">
          {control}
          <button class="btn" type="button"{action}>{submit}</button>
        </div>
{("        " + feedback) if feedback else ""}
      </section>'''


def plans_page(inner, *, add_disabled=False, sub_extra="", plans=None, glance=True, today=None, sitter="idle"):
    limit = ' aria-describedby="limit"' if sub_extra else ""
    btn = (f'<button class="btn btn--primary" type="button" disabled{limit}>{icon("plus")}<span>Add<span class="from-sm"> a plan</span></span></button>' if add_disabled else
           f'<button class="btn btn--primary" type="button" data-mock-href="{D("plan-editor")}">{icon("plus")}<span>Add<span class="from-sm"> a plan</span></span></button>')
    side = week_glance(sorted_plans(plans or [])) if glance else ""
    return app("plans", f'''      <div class="page page--plans">
        <div class="page-head">
          <div>
            <h1 class="page-title page-title--tab">Plans</h1>
            <p class="page-sub">What you do every week. Picks always leave room for these, travel included.</p>
          </div>
          {btn}
        </div>
{("        " + sub_extra) if sub_extra else ""}
        <div class="plans-layout">
          <div class="plans-main">
{("        " + today_group(today)) if today else ""}
        {inner}
          </div>
          {side}
{("          " + sitter_form(sitter)) if glance else ""}
        </div>
      </div>''')


PLANS_DEFAULT = plans_page(plans_list(PLANS), plans=PLANS)
for sitter_state, description in [("invalid", "Choose a recent date."), ("recording", "Wait for confirmation."),
                                  ("recorded", "Clear the input after success."), ("failed", "Keep the date for a retry.")]:
    add("plans", "sitter-" + sitter_state, description, plans_page(plans_list(PLANS), plans=PLANS, sitter=sitter_state))
add("plans", "default", "Three weekly plans, Monday to Sunday, each with a Change button, and from MD “Your week at a glance”.", PLANS_DEFAULT)
add("plans", "today-plan", "A plan for today from a pick sits above the weekly plans, marked Today only, with Remove and no Change.",
    plans_page(plans_list(PLANS), plans=PLANS, today=[TODAY_PLAN]),
    note("Added from Today’s “Add to today’s plans”. It ends at midnight and is not one of the 30 weekly plans (L2-241, L2-242).", "bottom: 6rem; right: 1rem;"))
add("plans", "loading", "Placeholder rows while plans load.", plans_page(
    '<ul class="rows" aria-hidden="true">' + "".join(
        '<li class="plan-row"><span class="skeleton skeleton--row" style="width: var(--space-12); height: var(--space-12);"></span><span style="flex: 1;"><span class="skeleton skeleton--text" style="width: 40%;"></span><span class="skeleton skeleton--text" style="width: 60%;"></span></span></li>' for _ in range(3))
    + "</ul>" + status("Loading your plans…"), glance=False, add_disabled=True))
add("plans", "empty", "No plans yet: what they’re for. “Add a plan” is level with the heading.", plans_page(
    f'''<div class="empty-card">
        <h2 class="empty-card__title">No regular plans</h2>
        <p>Add lessons, clubs or services and we’ll pick around them, travel included.</p>
      </div>'''))
add("plans", "error", "Loading failed: saved plans still shape picks; retry.", plans_page(
    page_error("We couldn’t load your plans.", "They’re safe, and picks still work around them. Try again in a moment.",
               f'<button class="btn btn--primary" type="button" data-mock-href="{P("plans", "loading")}">{icon("refresh")}Try again</button>'), glance=False, add_disabled=True))
add("plans", "limit", "Thirty plans: Add is disabled and says why.", plans_page(
    plans_list(PLANS + more_plans(27)), add_disabled=True, plans=PLANS + more_plans(27),
    sub_extra=f'<p class="hint" id="limit" style="margin-top: var(--space-4);">{icon("info")}You can keep up to 30 weekly plans.</p>'))

# ---- Household (L2-064 – L2-066) ---------------------------------------------------------------
screen("household", "page", "Household", ["default", "saved", "loading", "error", "edge"], route="/household",
       reqs="L2-018 L2-064 L2-065 L2-066 L2-072 L2-219 L2-229 " + R_APP,
       na={"empty": "A finished household always has at least you; before that the setup gate applies (L2-011)."})

# Where each row of Household opens (L2-065): the group as an edit page.
EDIT_STATE = {"You": "about", "Partner": "partner", "Children": "default", "Faith": "faith",
              "Where you live": "location", "Getting about": "driving"}


def household_page(groups, household=HOUSEHOLD_LINE, toast_html="", taste="Loves nature, animals · up to 25 min · 1 hidden"):
    """`groups` is [(title, [(label, value)])]: People, Place & travel and Faith (L2-064). `taste` sums up Personalisation (L2-305)."""
    groups = groups + [("What you see", [("Personalisation", taste)])]
    lists = ""
    for gi, (title, rows) in enumerate(groups):
        items = "".join(
            f'<li><a class="row-link" href="{P("personalisation") if label == "Personalisation" else P("household-edit", EDIT_STATE[label])}"><span class="row-link__text"><span class="row-link__label">{label}</span>'
            f'<span class="row-link__value">{value}</span></span>{icon("chevron-right")}</a></li>'
            for label, value in rows)
        lists += (f'<section class="answers-group" aria-labelledby="group-{gi}"><h2 class="answers-group__title" id="group-{gi}">{title}</h2>'
                  f'<ul class="rows">{items}</ul></section>')
    return app("household", f'''      <div class="page page--wide">
        <h1 class="page-title page-title--tab">Your household</h1>
        <p class="page-sub">Change an answer and tomorrow's picks follow.</p>
        <div class="answers-layout">
          <div class="answers-groups">{lists}</div>
          <div class="answers-side">
            <section class="appearance-section" aria-labelledby="appearance">
              <h2 id="appearance">Appearance</h2>
              <p>Auto follows this device’s setting.</p>
              {appearance()}
            </section>
            <section class="data-section" aria-labelledby="data">
              <h2 id="data">Your data</h2>
              <p>There's no account. Your answers are tied to this browser and used only to choose picks. Anyone using this browser can see them.</p>
              <button class="btn btn--danger-quiet" type="button" data-mock-href="{D("delete-household")}">{icon("trash")}Delete everything</button>
            </section>
          </div>
        </div>
      </div>''' + toast_html, household=household)


HH_GROUPS = [("People", [("You", YOU), ("Partner", "Luca, 38 · Live music, Cooking, Cycling"), ("Children", "Leo, 8 · Ada, 5")]),
             ("Place &amp; travel", [("Where you live", "Ottawa"), ("Getting about", "One car · up to 25 min")]),
             ("Faith", [("Faith", "Catholic")])]
HH_DEFAULT = household_page(HH_GROUPS)
add("household", "default", "Each answer opens its group as an edit page. From LG, Appearance and Your data sit beside the answers.", HH_DEFAULT,
    note("After an edit, Continue returns here with the new value (L2-065). Where you live opens the “Saved location” state.", "top: 5rem; right: 1rem;"))
add("household", "loading", "Placeholder rows while answers load.", app("household", '''      <div class="page">
        <h1 class="page-title page-title--tab">Your household</h1>
        <p class="page-sub">Change an answer and tomorrow's picks follow.</p>
        <ul class="rows" aria-hidden="true">''' + "".join(
    '<li style="padding: var(--space-4) 0;"><span class="skeleton skeleton--text" style="width: 25%;"></span><span class="skeleton skeleton--text" style="width: 60%;"></span></li>' for _ in range(6))
    + "</ul>" + status("Loading your answers…") + "</div>"))
add("household", "error", "Answers failed to load; deleting still works.", app("household", f'''      <div class="page">
        <h1 class="page-title page-title--tab">Your household</h1>
        {page_error("Couldn’t load your answers.", "Nothing has changed. Try again, or delete everything if that’s what you came to do.",
                    f'<button class="btn btn--primary" type="button" data-mock-href="{P("household", "loading")}">{icon("refresh")}Try again</button>'
                    f'<button class="btn btn--danger-quiet" type="button" data-mock-href="{D("delete-household")}">{icon("trash")}Delete everything</button>')}
      </div>'''))
add("household", "edge", "One person on foot, faith skipped, a very long name: Partner and Children disappear.", household_page(
    [("People", [("You", "Anastasia-Marguerite")]), ("Place &amp; travel", [("Where you live", "Toronto"), ("Getting about", "No car · up to 20 min")]),
     ("Faith", [("Faith", "Not shared")])],
    household="Anastasia-Marguerite’s household&nbsp;· Toronto", taste="A bit of everything · up to 20 min"))
add("household", "saved", "Back from a saved edit: the new answer shows and a toast says tomorrow's picks will follow it (L2-064.4).",
    household_page([("People", [("You", YOU), ("Partner", "Luca, 38 · Live music, Cooking, Cycling"), ("Children", "Leo, 8 · Ada, 5 · Max, 2")]),
                    HH_GROUPS[1], HH_GROUPS[2]],
                   toast_html=toast_region(toast("success", "Saved. Tomorrow’s picks will follow your new answer.", "OK"))),
    note("The toast stays until dismissed; OK dismisses it. Today’s picks do not change until tomorrow (L2-065.5).", "top: 5rem; right: 1rem;"))

# ---- Unavailable (L2-077) ----------------------------------------------------------------------
screen("unavailable", "page", "Unavailable", ["default"], route="/unavailable", reqs="L2-076 L2-077 L2-078 L2-085",
       na={"loading": "Static page shown after opening the household failed; nothing loads.",
           "empty": "No collection.", "error": "This page is the error state for opening the app."})
add("unavailable", "default", "Opening the household failed: a kite caught in a tree, the message, and Try again as the main button, centred at every width (#45).", f'''<div class="unavailable">
<header class="unavailable__top">{wordmark("lg")}</header>
<main id="main" class="unavailable__main">
  <div class="unavailable__art">{(Path(__file__).parent / "kite.svg").read_text(encoding="utf-8").strip()}</div>
  <h1 class="unavailable__title" tabindex="-1">We couldn’t load your family’s plans.</h1>
  <p class="unavailable__lead">Check your connection and try again.</p>
  <div class="unavailable__actions">
    <a class="btn btn--primary" href="{P("welcome", "loading")}">{icon("refresh")}Try again</a>
    <a class="link" href="{P("explore")}">Browse public events</a>
  </div>
</main>
</div>''')

# ==========================================================================
# DIALOGS
# ==========================================================================


def dialog(title: str, body: str, footer: str, *, under: str, close_href: str, desc: str = "", sm: bool = False,
           alert: bool = False, top: str = "", stack: bool = False, busy: bool = False) -> str:
    role = "alertdialog" if alert else "dialog"
    d = ' aria-describedby="dlg-desc"' if desc else ""
    desc_html = f'<p class="dialog__desc" id="dlg-desc">{desc}</p>' if desc else ""
    esc_attr = "" if busy else f' data-dismiss-on-escape data-dismiss-href="{close_href}"'
    close = (f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close" disabled>{icon("x")}</button>' if busy else
             f'<button class="btn btn--ghost btn--icon" type="button" aria-label="Close" data-mock-href="{close_href}">{icon("x")}</button>')
    return f'''{inert(under)}
<div class="backdrop"></div>
<div class="dialog" role="{role}" aria-modal="true" aria-labelledby="dlg-title"{d}{esc_attr}>
  <div class="dialog__panel{" dialog__panel--sm" if sm else ""}">
    <div class="dialog__header">
      <h2 class="dialog__title" id="dlg-title">{title}</h2>
      {close}
    </div>
    <div class="dialog__body">{top}{desc_html}{body}</div>
    <div class="dialog__footer{" dialog__footer--stack" if stack else ""}">{footer}</div>
  </div>
</div>'''


def failed(msg: str, extra: str) -> str:
    return (f'<div class="alert alert--danger" role="alert">{icon("alert-circle")}<div class="alert__body">'
            f'<p class="alert__title">{msg}</p><p>{extra}</p></div></div>')


# ---- Plan editor (L2-025, L2-028, L2-029) ----------------------------------------------------
screen("plan-editor", "dialog", "Add or change a plan", ["default", "edit", "busy", "invalid", "failed"], opens_from="plans",
       reqs="L2-025 L2-026 L2-028 L2-029 L2-049 L2-234 L2-235 " + R_DIALOG)
def plan_form(title="", who="Maya", day="Saturday", start="10:00", end="11:00", place="", *, disabled=False, autofocus=False, invalid=False):
    return f'<form id="plan" novalidate>{plan_fields("plan", title, who, day, start, end, place, disabled=disabled, autofocus=autofocus, invalid=invalid)}</form>'


CLOSE_PLANS = P("plans")
add("plan-editor", "default", "Add a weekly plan: a bottom sheet on phones, a centred panel from MD; Activity is focused; Add plan waits for it. Below XL this is also how setup adds a plan.", dialog(
    "Add a regular plan", plan_form(autofocus=True),
    '<button class="btn btn--primary btn--lg" type="submit" form="plan" disabled>Add plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True),
    note("Defaults: Who goes = Maya (the first name), Every = Saturday, 10:00–11:00 (L2-025.1). Add plan enables once Activity has text.", "top: 4.5rem; right: 1rem;"))
add("plan-editor", "edit", "Change Swimming: filled in, Save changes, and Remove this plan.", dialog(
    "Change plan", plan_form("Swimming", "Leo", "Tuesday", "16:00", "17:00", "Plant Recreation Centre"),
    f'<button class="btn btn--primary btn--lg" type="submit" form="plan" data-mock-href="{N("plan-toast", "info")}">Save changes</button>'
    f'<button class="btn btn--ghost btn--lg" type="button" style="color: var(--color-danger-fg);" data-mock-href="{D("remove-plan")}">{icon("trash")}Remove this plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True),
    note("During setup, Remove this plan removes it straight away, without the confirm (L2-028.4). From XL setup edits in the form beside the list instead (setup-plans/editing).", "top: 4.5rem; right: 1rem;"))
add("plan-editor", "busy", "Adding: one request only; the form is read-only.", dialog(
    "Add a regular plan", plan_form("Ballet", "Ada", "Saturday", "09:00", "10:00", "Studio Mouvement, New Edinburgh", disabled=True),
    '<button class="btn btn--primary btn--lg" type="submit" form="plan" aria-busy="true" disabled>Adding plan…</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True, busy=True))
add("plan-editor", "invalid", "Until is before From: the API’s message at the top, the times marked, nothing lost.", dialog(
    "Add a regular plan", plan_form("Ballet", "Ada", "Saturday", "10:00", "09:00", invalid=True),
    f'<button class="btn btn--primary btn--lg" type="submit" form="plan" data-mock-href="{N("plan-toast", "success")}">Add plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True,
    top=(f'<div class="alert alert--danger" role="alert" id="plan-error" tabindex="-1" autofocus>{icon("alert-circle")}<div class="alert__body">'
         '<p>Enter an activity, weekday and an end time after the start.</p></div></div>')))
add("plan-editor", "failed", "The save didn’t reach the server: the message at the top and every field kept.", dialog(
    "Add a regular plan", plan_form("Ballet", "Ada", "Saturday", "09:00", "10:00", "Studio Mouvement, New Edinburgh"),
    '<button class="btn btn--primary btn--lg" type="submit" form="plan">Add plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, stack=True,
    top=failed("Couldn't update your plans. Please try again.", "Your plan is still here.")))

# ---- Remove plan (L2-028) ------------------------------------------------------------------------
screen("remove-plan", "dialog", "Remove plan", ["default", "busy", "failed"], opens_from="plans",
       reqs="L2-028 L2-234 " + R_DIALOG, na={"invalid": "A confirmation with no inputs."})
RM_DESC = "Leo's Tue 16:00 slot will be free for picks again."
add("remove-plan", "default", "Confirm removing Swimming; Keep it is focused.", dialog(
    "Remove Swimming?", "",
    f'<button class="btn" type="button" autofocus data-mock-href="{CLOSE_PLANS}">Keep it</button>'
    f'<button class="btn btn--danger" type="button" data-mock-href="{N("plan-toast", "with-action")}">Remove plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, desc=RM_DESC, sm=True, alert=True))
add("remove-plan", "busy", "Removing: both buttons disabled; Escape waits.", dialog(
    "Remove Swimming?", "",
    '<button class="btn" type="button" disabled>Keep it</button><button class="btn btn--danger" type="button" aria-busy="true" disabled>Remove plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, desc=RM_DESC, sm=True, alert=True, busy=True))
add("remove-plan", "failed", "Removing failed: Swimming is still saved.", dialog(
    "Remove Swimming?", "",
    f'<button class="btn" type="button" data-mock-href="{CLOSE_PLANS}">Keep it</button><button class="btn btn--danger" type="button" autofocus>Remove plan</button>',
    under=PLANS_DEFAULT, close_href=CLOSE_PLANS, desc=RM_DESC, sm=True, alert=True,
    top=failed("Couldn't update your plans. Please try again.", "Swimming is still saved.")))

# ---- Delete household (L2-070, L2-071) -------------------------------------------------------------
screen("delete-household", "dialog", "Delete household", ["default", "busy", "failed"], opens_from="household",
       reqs="L2-070 L2-071 L2-219 " + R_DIALOG, na={"invalid": "A confirmation with no inputs; the red, named button is the friction."})
DEL_DESC = ("This erases Maya, Luca, Leo and Ada, your weekly plans, your location and every pick we’ve made. "
            "You can’t undo it — you’d start again from the first question.")
CLOSE_HH = P("household")
add("delete-household", "default", "Confirm deleting everything; Cancel is focused, the red button names the action.", dialog(
    "Delete your household?", "",
    f'<button class="btn" type="button" autofocus data-mock-href="{CLOSE_HH}">Cancel</button>'
    f'<button class="btn btn--danger" type="button" data-mock-href="{D("delete-household", "busy")}">Delete everything</button>',
    under=HH_DEFAULT, close_href=CLOSE_HH, desc=DEL_DESC, sm=True, alert=True))
add("delete-household", "busy", "Deleting…: both buttons disabled; Escape and outside clicks do nothing.", dialog(
    "Delete your household?", "",
    f'<button class="btn" type="button" disabled>Cancel</button><button class="btn btn--danger" type="button" disabled data-mock-href="{P("welcome", "deleted")}">Deleting…</button>',
    under=HH_DEFAULT, close_href=CLOSE_HH, desc=DEL_DESC, sm=True, alert=True, busy=True),
    note("On success the cookie and drafts are cleared and Welcome shows the deleted state (pages/welcome/deleted).", "top: 4.5rem; right: 1rem;"))
add("delete-household", "failed", "Deleting failed: the household remains; try again.", dialog(
    "Delete your household?", "",
    f'<button class="btn" type="button" data-mock-href="{CLOSE_HH}">Cancel</button><button class="btn btn--danger" type="button" autofocus>Delete everything</button>',
    under=HH_DEFAULT, close_href=CLOSE_HH, desc=DEL_DESC, sm=True, alert=True,
    top=failed("Couldn’t delete. Please try again.", "Nothing was erased.")))

# ---- How sure (L2-043) ---------------------------------------------------------------------------
screen("how-sure", "dialog", "How sure are we?", ["default"], opens_from="ahead", reqs="L2-043 " + R_DIALOG,
       na={"busy": "Read-only explainer; it performs no action.", "invalid": "No inputs."})
add("how-sure", "default", "What Verified, Likely and Early look mean: slides up on phones, centred from MD.", dialog(
    "How sure are we?",
    explain(),
    f'<button class="btn btn--primary btn--lg" type="button" autofocus data-mock-href="{P("ahead")}">Got it</button>',
    under=AHEAD_DEFAULT, close_href=P("ahead"), desc=EXPLAIN_LEAD, stack=True))

# ==========================================================================
# NOTIFICATIONS
# ==========================================================================
screen("today-toast", "notification", "Today message", ["success", "info", "warning", "added", "removed", "clash", "add-failed"], opens_from="today",
       reqs="L2-029 L2-030 L2-038 L2-074 L2-240 L2-242 " + R_MSG,
       na={"danger": "Failing to load Today is shown in the page with Try again (pages/today/error); a failed add is the add-failed state."})
add("today-toast", "success", "Setup just finished: the welcome message with OK; it doesn’t come back on reload.",
    TODAY_DEFAULT + toast_region(toast("success", f"You're all set, {YOU}. Here's today.", "OK", P("today"))),
    note("Sits 96 px above the bottom on phones; 32 px and at most 448 px wide from MD.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "added", "A pick was added to today’s plans: the toast names it and offers Undo.",
    today_two(s1="added") + toast_region(toast("success", "Added “Animal tales storytime” to today’s plans.", "Undo", P("today"))),
    note("Undo removes the plan again for 8 seconds (L2-242.4). Announced politely.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "removed", "The plan was removed, from the button, Undo or Plans.",
    today_two() + toast_region(toast("info", "Removed from today’s plans.", "", "", "trash")),
    note("Closes after 4.5 s without interaction; announced politely.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "clash", "The add was refused: the pick overlaps a plan.",
    today_two(s1="added", s2="clash", scroll_to=2) + toast_region(toast("warning", f"That clashes with {CLASH[0]} at 1:00 PM.")),
    note("Shown with the 409 answer of L2-241.3; the button explains it too.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "add-failed", "The add failed: nothing was added.",
    today_two(s1="failed") + toast_region(toast("danger", "Couldn’t add it to today’s plans. Please try again."), alert=True),
    note("Announced at once through an alert (L2-240.6).", "bottom: 10rem; right: 1rem;"))
add("today-toast", "info", "A plan changed since Today was last shown.",
    TODAY_DEFAULT + toast_region(toast("info", "Picks updated around your plans.", "See week", P("ahead"), "repeat")),
    note("Closes after 4.5 s without interaction; announced politely.", "bottom: 10rem; right: 1rem;"))
add("today-toast", "warning", "On-device rephrasing gave up: the standard wording stays.",
    TODAY_DEFAULT + toast_region(toast("warning", "Local wording is unavailable.")),
    note("Shown when the device model is missing, slow (6 s) or its reply fails the checks (L2-074).", "bottom: 10rem; right: 1rem;"))

screen("plan-toast", "notification", "Plan message", ["success", "info", "with-action", "stacked"], opens_from="plans",
       reqs="L2-028 L2-029 L2-235 " + R_MSG,
       na={"warning": "No plan outcome is partial: a plan is saved or it isn’t.",
           "danger": "Plan failures stay inside the sheet or confirm so nothing typed is lost (dialogs/plan-editor/failed, dialogs/remove-plan/failed)."})
WITH_BALLET = plans_page(plans_list(PLANS), plans=PLANS)
add("plan-toast", "success", "Plan added, with See week.",
    WITH_BALLET + toast_region(toast("info", "Plan added. Picks now work around Ballet.", "See week", P("ahead"), "repeat")),
    note("Closes after 4.5 s without interaction; announced politely (L2-029.3).", "bottom: 10rem; right: 1rem;"))
add("plan-toast", "info", "Plan changed, with See week.",
    PLANS_DEFAULT + toast_region(toast("info", "Plan changed. Picks now work around Swimming.", "See week", P("ahead"), "repeat")))
WITHOUT_SWIM = plans_page(plans_list([PLANS[1], PLANS[2]]), plans=[PLANS[1], PLANS[2]])
add("plan-toast", "with-action", "Swimming removed, with Undo for 4.5 s.",
    WITHOUT_SWIM + toast_region(toast("info", "Swimming removed. Picks can use that time again.", "Undo", P("plans"), "repeat")),
    note("Undo recreates the plan with the same fields (L2-028.3).", "bottom: 10rem; right: 1rem;"))
add("plan-toast", "stacked", "Two quick changes: newest at the bottom; each closes on its own.",
    plans_page(plans_list(SWIM_TEAM := [PLANS[1], PLANS[2], dict(PLANS[0], title="Swim team", day="Sat", dayname="Saturday", **{"from": "07:00", "until": "08:30"})]), plans=SWIM_TEAM) + toast_region(
        toast("info", "Swimming removed. Picks can use that time again.", "Undo", P("plans"), "repeat"),
        toast("info", "Plan added. Picks now work around Swim team.", "See week", P("ahead"), "repeat")))


# ==========================================================================
# Write
# ==========================================================================
def main() -> None:
    import re
    import films
    films.register(screen, add, today_page, P, why, icon, lambda title: share.button(globals(), title, small=True, film=True))
    import admin
    admin.register(screen, add, ICONS, icon, wordmark, appearance, dialog, toast_region, toast)
    import score
    score.register(screen, add, icon, wordmark)
    import auth
    auth.register(screen, add, icon, wordmark, P, FEATURED, esc, note)
    import onboarding
    onboarding.register(globals())
    import explore
    explore.register(globals())
    import restaurants
    restaurants.register(globals())
    import account
    account.register(globals())
    share.register(globals())
    events.register(globals())
    import personalisation
    personalisation.register(globals())
    import collection
    collection.register(globals())
    for sub in FOLDER.values():
        folder = ROOT / sub
        if folder.exists():
            for f in folder.rglob("*.html"):
                f.unlink()
            for d in sorted(folder.glob("*"), reverse=True):
                if d.is_dir() and not any(d.iterdir()):
                    d.rmdir()
    missing = [f"{sid}/{st}" for sid, s in SCREENS.items() for st in s["states"] if (sid, st) not in RENDER]
    extra = [f"{k[0]}/{k[1]}" for k in RENDER if k[1] not in SCREENS[k[0]]["states"]]
    if missing or extra:
        raise SystemExit(f"missing renders: {missing}; unregistered renders: {extra}")
    for sid, s in SCREENS.items():
        for st in s["states"]:
            out = ROOT / FOLDER[s["kind"]] / sid / f"{st}.html"
            out.parent.mkdir(parents=True, exist_ok=True)
            out.write_text(RENDER[(sid, st)][1], encoding="utf-8")
    broken = []
    for f in ROOT.glob("*/*/*.html"):
        for target in re.findall(r'data-(?:mock|dismiss)-href="([^"]+)"', f.read_text(encoding="utf-8")):
            if not (f.parent / target).resolve().exists():
                broken.append(f"{f.relative_to(ROOT)} -> {target}")
    if broken:
        raise SystemExit("broken mock links:\n" + "\n".join(broken))
    manifest = {
        "project": "Oggio",
        "required_states": {"page": ["default", "loading", "empty", "error"],
                            "dialog": ["default", "busy", "invalid"],
                            "notification": ["info", "success", "warning", "danger"]},
        "screens": list(SCREENS.values()),
    }
    (ROOT / "manifest.json").write_text(json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
    print(f"{len(SCREENS)} screens, {len(RENDER)} files")


if __name__ == "__main__":
    main()
