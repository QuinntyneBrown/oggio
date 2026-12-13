"""Assemble a portable local slide deck with keyboard and touch navigation."""

from html import escape
from series import PARTS, write


def diagram(slide):
    rows = []
    for idx, (a, b, action, branch, _) in enumerate(slide.diagram(), 1):
        pair = a if a == b else f"{a} → {b}"
        branch = f"<em>{escape(branch)}</em>" if branch else ""
        rows.append(
            f'<li class="step"><b>{idx:02}</b><div><small>{escape(pair)}{branch}</small>{escape(action)}</div></li>'
        )
    return "<ol>" + "".join(rows) + "</ol>"


def build_deck(ep, durations):
    sections = []
    for i, s in enumerate(ep.slides):
        part = i // 2
        title = escape(s.title)
        detail = escape(s.detail)
        cue = "" if not i else ' data-cue="' + escape(ep.cues[i]) + '"'
        ref = escape(s.label)
        if s.kind == "flow":
            art = diagram(s)
        else:
            suffix = "-3d" if not i or s.kind == "wide" else ""
            art = f'<img class="capture" src="../assets/{s.name}{suffix}.png" alt="{ref}">'
        if not i:
            art += '<img class="sticker" alt="" src="../assets/calendar.png">'
        if i == 11 and s.kind in ("phone", "dark"):
            art += '<img class="sticker" alt="" src="../assets/mark.png">'
        label = f"Journey {ep.number:02} / 29" if not i else PARTS[part]
        if s.kind == "component":
            ref = "Component · " + ref
        if s.kind == "flow":
            ref = "Sequence · " + ref
        step = "".join('<i class="done"></i>' if j <= i else "<i></i>" for j in range(12))
        style = "intro" if not i else "outro" if i == 11 and s.kind in ("phone", "dark") else ""
        sections.append(f"""<section class="{s.kind} {style}" data-part="{part}" data-seconds="{durations[i]:.3f}"{cue}>
  <div class="orb"></div>
  <header><span class="wordmark" aria-label="Oggio">oggi<svg viewBox="0 0 100 100" aria-hidden="true"><circle cx="50" cy="50" r="41.5" stroke="currentColor" stroke-width="17" fill="none"/><circle cx="50" cy="50" r="15" fill="#f0603a"/></svg></span>
    <span class="series">{'Implementation series' if not i else f'{ep.number:02} · '+escape(ep.title)}</span></header>
  <div class="copy"><div class="label">{label}</div>
    <h1>{title}</h1><p>{detail}</p>
  </div>
  <figure>{art}</figure>
  <footer><div class="progress">{step}</div><span>{i+1:02} / 12</span>
  <span class="note">{'Oggio for families' if not i else ref}</span></footer>
</section>""")
    write(
        ep.folder / "slides.html",
        f"""<!doctype html>
<html lang="en" data-theme="light">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{ep.number:02} · {escape(ep.title)} — Oggio</title>
<link rel="stylesheet" href="../../design-system/tokens/tokens.css">
<link rel="stylesheet" href="../assets/slides.css">
</head>
<body data-video-number="{ep.number:02}" data-video-title="{escape(ep.title)}" data-parts="{'|'.join(PARTS)}">
<main>
{chr(10).join(sections)}
</main>
<script src="../assets/slides.js"></script>
</body>
</html>""",
    )
