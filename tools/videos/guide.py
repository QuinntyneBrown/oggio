"""Generate the local video gallery and the episode guides from the same sources."""

from functools import lru_cache
from html import escape
import math
import os
import re
import subprocess

from series import DESIGNS, DOCS, PARTS, VIDEOS, Episode, journeys, owners, read, spec, write

TRACK = ("Beautiful Boom Bap", "Music_Unlimited", "https://pixabay.com/music/beats-beautiful-boom-bap-113776/")
L2_ANCHORS = dict(re.findall(r"\[\x60L2-(\d+)\x60\]\(\.\./specs/L2\.md#([^)]+)\)", read(DESIGNS / "README.md")))
BUILD = "../../tools/videos/README.md"
MISSING_VOICE = (
    "Read the script alongside the preview. The final build narrates with the af_heart "
    "voice of Kokoro-82M from Hugging Face, spoken on this machine without a token. "
    "Preview timings assume 150 words per minute plus a short "
    "pause between scenes. Final timings follow the recorded voice."
)


def clock(seconds, precise=False):
    """Round cumulative times, carrying the seconds rollover into minutes."""
    scale = 1000 if precise else 1
    minutes, rest = divmod(round(seconds * scale), 60 * scale)
    secs, fraction = divmod(rest, scale)
    value = f"{minutes:02}:{secs:02}"
    return f"{value}.{fraction:03}" if precise else value


@lru_cache(maxsize=128)
def _probe(path, size, modified):
    # File metadata in the cache key allows a completed encode to replace an earlier cut.
    try:
        value = subprocess.check_output(
            [
                os.environ.get("FFPROBE_PATH", "ffprobe"),
                "-v",
                "error",
                "-show_entries",
                "format=duration",
                "-of",
                "default=noprint_wrappers=1:nokey=1",
                str(path),
            ],
            text=True,
            stderr=subprocess.DEVNULL,
            timeout=10,
        )
        duration = float(value.strip())
    except (ValueError, subprocess.SubprocessError):
        return None  # An in-progress MP4 may exist before its container is readable.
    return duration if math.isfinite(duration) and duration > 0 else None


def duration(path):
    if path.is_file():
        info = path.stat()
        if info.st_size:
            return _probe(path, info.st_size, info.st_mtime_ns)
    return None


def music(ep):
    title, artist, url = TRACK
    return f"[{title}]({url}) by {artist} on Pixabay"


def resources(ep):
    return [
        ("Slides", "slides.html"),
        ("Script", "script.md"),
        ("Guide", "README.md"),
        ("Narration", ep.slug + ".mp3"),
    ]


def md_links(ep, local=False):
    prefix = "" if local else ep.slug + "/"
    items = resources(ep)
    if local:
        items = [pair for pair in items if pair[0] != "Guide"] + [("Storyboard", "storyboard.tsv")]
    return " · ".join(f"[{label}]({prefix}{file})" for label, file in items if (ep.folder / file).is_file())


def visual_source(slide):
    source = "../../" + slide.source.relative_to(DOCS).as_posix()
    if slide.kind == "flow":
        name = slide.slug.replace("-", " ").capitalize()
        return f"[{name}]({source[:-5]}.png) · [UML]({source})"
    if slide.kind == "component":
        return f"[{slide.label}]({source}) · Component"
    state = slide.slug.partition(".")[2] or "default"
    mode = {"wide": "Desktop", "phone": "Phone", "dark": "Dark phone", "tablet": "Tablet", "focus": "Detail"}[
        slide.kind
    ]
    return f"[{slide.label}]({source}) · {mode}, {state}"


def guide(ep: Episode, seconds: list[float], draft: bool) -> None:
    """Write a run sheet. The last scene duration already includes the music tail."""
    if len(seconds) != len(ep.slides) or not all(math.isfinite(s) and s > 0 for s in seconds):
        raise ValueError(f"Expected one positive duration per scene for {ep.slug}")
    video = ep.video(draft)
    runtime = duration(video)
    label = "Music preview" if draft else "Narrated video"
    if runtime:
        state = f"[{label}]({video.name}) · {clock(runtime, True)}"
    else:
        state = f"Planned runtime {clock(sum(seconds), True)}"
    notes = [
        f"# {ep.number:02} · {ep.title}",
        "",
        ep.goal,
        "",
        f"**{state}** · {len(ep.slides)} scenes · {ep.words:,} script words",
        "",
        md_links(ep, local=True),
        "",
    ]
    if draft:
        notes += ["The full-length preview uses music only. " + MISSING_VOICE, ""]
    elif runtime:
        notes += ["Local Kokoro-82M narration from Hugging Face · af_heart · No captions", ""]
    has_deck = (ep.folder / "slides.html").is_file()
    tip = (
        "Select a number to open that slide or a title to read its section of the script."
        if has_deck
        else "Select a scene title to read its section of the script."
    )
    notes += [
        "## Run sheet",
        "",
        ("Estimated scene times" if draft else "Narration-based scene times")
        + " include three seconds of music at the end. "
        + tip,
        "",
        "| Time | Scene | What to look for | Visual source |",
        "|---|---|---|---|",
    ]
    start = 0.0
    for i, (slide, length) in enumerate(zip(ep.slides, seconds)):
        end = start + length
        anchor = PARTS[i // 2].lower().replace(" ", "-")
        number = f"[{i+1:02}](slides.html#{i+1})" if has_deck else f"{i+1:02}"
        title = f"{number} · [{slide.title}](script.md#{anchor})"
        notes.append(
            f"| {clock(start, True)}–{clock(end, True)} | {title} | "
            f"{slide.detail} | {visual_source(slide)} |"
        )
        start = end
    notes += [
        "",
        "## Requirements and detailed designs",
        "",
        f"This journey covers {ep.criteria()} acceptance criteria. "
        "The last column pairs each numbered criterion with the closest scene. "
        "Shared requirements can include cases covered in more depth in another journey.",
        "",
        "| Requirement | Detailed design | Criterion → scene |",
        "|---|---|---|",
    ]
    for key in ep.ids:
        design = owners[key]
        heading = read(DESIGNS / design / "README.md").splitlines()[0].removeprefix("# ")
        requirement = spec[key].splitlines()[0]
        refs = " · ".join(
            f"{criterion} → [{scene:02}](slides.html#{scene})"
            for criterion, scene in enumerate(ep.checks[key], 1)
        )
        notes.append(
            f"| [L2-{key} · {requirement}](../../specs/L2.md#{L2_ANCHORS[key]}) | "
            f"[{heading}](../../detailed-designs/{design}/README.md#requirements) | {refs} |"
        )
    notes += [
        "",
        f"Music · {music(ep)}",
        "",
        "[All journeys](../index.html) · [Design system](../../design-system/index.html) · "
        "[Mock gallery](../../mocks/index.html) · [Build instructions](../" + BUILD + ")",
    ]
    write(ep.folder / "README.md", "\n".join(notes))


def card(ep, video, status, timing):
    links = " ".join(
        f'<a href="{ep.slug}/{file}">{label}</a>'
        for label, file in resources(ep)
        if (ep.folder / file).is_file()
    )
    title = escape(ep.title)
    art = ""
    if (ep.folder / "poster.jpg").is_file():
        art = f'<img src="{ep.slug}/poster.jpg" loading="lazy" alt="" width="480" height="270">'
    else:
        art = f'<span class="placeholder" aria-hidden="true">{escape(ep.slides[0].detail)}</span>'
    if video:
        deck = ep.folder / "slides.html"
        times = [float(s) for s in re.findall(r'data-seconds="([\d.]+)"', read(deck))] if deck.exists() else []
        starts = ",".join(f"{sum(times[:i]):.3f}" for i in range(0, len(times), 2))
        cover = (
            f'<a class="cover" data-watch data-chapters="{starts}" aria-label="Play {status.lower()} · {title}" '
            f'href="{ep.slug}/{video.name}">{art}<span class="play"></span></a>'
        )
    else:
        cover = f'<a class="cover" href="{ep.slug}/script.md" aria-label="Read {title}">{art}</a>'
    tags = " ".join("L2-" + key for key in ep.ids)
    return f"""<article id="journey-{ep.number:02}" data-tags="{tags}">
  {cover}
  <div class="info">
    <p class="meta"><span>{ep.number:02} &nbsp;·&nbsp; {status}</span><span>{timing}</span></p>
    <h2>{title}</h2>
    <p class="summary">{escape(ep.goal)}</p>
    <div class="links">{links}</div>
  </div>
</article>"""


def index() -> None:
    """Refresh both catalogues, preferring each finished film over the preview."""
    cards, rows = [], []
    counts = {"Narrated video": 0, "Music preview": 0, "Script": 0}
    for number in range(1, len(journeys) + 1):
        ep = Episode(number)
        for draft in (False, True):
            media = ep.video(draft)
            runtime = duration(media)
            if runtime:
                status = "Music preview" if draft else "Narrated video"
                timing = clock(runtime)
                link = f"[{status}]({ep.slug}/{media.name})"
                break
        else:
            media, status, link = None, "Script", "In preparation"
            timing = "Est. " + clock(sum(ep.estimate()) + 3)
        counts[status] += 1
        cards.append(card(ep, media, status, timing))
        rows.append(f"| {number:02} | {ep.title} | {link} | {timing} | {md_links(ep)} |")
    count = len(cards)
    totals = " · ".join(
        f'{value} {name.lower()}{"s" if value != 1 else ""}' for name, value in counts.items() if value
    )
    overview = [
        "# Oggio journey films",
        "",
        f"[Open the gallery](index.html) · {totals}",
        "",
        "Follow a family through Oggio’s expected behaviour, from the first interaction to the acceptance checks. "
        "Each guide connects the scenes to the design system, mock screens, requirements and detailed designs.",
        "",
        "Open the gallery from disk in a browser. Keep the episode folders beside it. "
        "The films have no captions. Use the separate scripts for the spoken text.",
        "",
    ]
    if counts["Music preview"] or counts["Script"]:
        overview += ["Music previews run the full length without speech. " + MISSING_VOICE, ""]
    overview += [
        "## Episodes",
        "",
        "| No. | Journey | Watch | Runtime | Materials |",
        "|---|---|---|---|---|",
        *rows,
        "",
        "## Soundtrack",
        "",
    ]
    overview.append("Every episode uses [{0}]({2}) by {1} on Pixabay.".format(*TRACK))
    overview += [
        "",
        "[Journey list](../journeys.md) · [Design system](../design-system/index.html) · "
        "[Mock gallery](../mocks/index.html) · [Detailed designs](../detailed-designs/README.md) · "
        f"[Build instructions]({BUILD})",
    ]
    write(VIDEOS / "README.md", "\n".join(overview))
    credits = '<a href="{2}">{0}</a> by {1}'.format(*TRACK)
    note = (
        "Music previews play without narration. Open the script to read along."
        if counts["Music preview"]
        else ""
    )
    chapter_buttons = "".join(f'<button type="button">{escape(part)}</button>' for part in PARTS)
    page = (
        GALLERY.replace("@TOTALS@", totals)
        .replace("@COUNT@", str(count))
        .replace("@CHAPTERS@", chapter_buttons)
        .replace("@NOTE@", f"<p>{note}</p>" if note else "")
        .replace("@CREDITS@", credits)
        .replace("@CARDS@", "\n".join(cards))
    )
    write(VIDEOS / "index.html", page)


GALLERY = """<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width,initial-scale=1">
<title>Journey films · Oggio</title>
<link rel="stylesheet" href="../design-system/tokens/tokens.css">
<style>
@font-face{font-family:Fredoka;font-weight:300 700;src:url("assets/fredoka.woff2")}
@font-face{font-family:"DM Sans";font-weight:100 1000;src:url("assets/dm-sans.woff2")}
*{box-sizing:border-box}
body{margin:0;background:var(--color-bg-canvas);color:var(--color-fg-default);font:var(--text-body)}
main,header,footer{width:min(1200px,92%);margin:auto}
h1,h2,p{margin:0}
h1,h2,.logo,.placeholder{font-family:var(--font-family-brand);font-weight:600;line-height:1.1}
h1{font-size:clamp(2.5rem,5.5vw,4.6rem);letter-spacing:-.025em}
h2{font-size:1.55rem;text-wrap:balance}
header,footer,.meta,.toolbar,.bar,nav,.links{display:flex;align-items:center;justify-content:space-between;gap:.8rem;flex-wrap:wrap}
header{padding:1rem 0;border-bottom:1px solid var(--color-border-default)}
.logo{display:flex;align-items:baseline;font-size:2.15rem;letter-spacing:var(--letter-spacing-brand)}
.logo svg{width:.555em;height:.555em;margin-left:.02em}
a{color:inherit;text-underline-offset:.22em}
nav,.links{justify-content:flex-start;gap:0 1.25rem}
nav a,.links a,button{display:inline-flex;align-items:center;min-height:44px;font-weight:650;font-size:.95rem}
a:hover{color:var(--color-fg-accent)}
:focus-visible{outline:3px solid var(--color-focus-ring);outline-offset:3px}
.heading{display:flex;align-items:flex-end;justify-content:space-between;flex-wrap:wrap;gap:1.3rem;
  margin:clamp(2rem,4vw,3.5rem) 0 1.75rem}
.intro{flex:1 1 33rem}
.intro p{max-width:66ch;margin-top:.65rem;line-height:1.45;font-size:1.04rem}
.eyebrow,.meta{font-weight:700;color:var(--color-fg-accent);font-size:.88rem;font-variant-numeric:tabular-nums}
.eyebrow{margin-bottom:.65rem;text-transform:uppercase;letter-spacing:.1em}
.toolbar{flex:1 1 19rem;max-width:23rem;flex-direction:column;align-items:flex-start;gap:.4rem}
input{width:min(100%,24rem);min-height:48px;border:1px solid var(--color-border-strong);background:var(--color-bg-surface);
  padding:.65rem 1.2rem;font:inherit;color:inherit;border-radius:var(--radius-full)}
input::placeholder,.meta span+span,.summary,footer,output,.bar p{color:var(--color-fg-muted)}
#gallery{display:grid;grid-template-columns:repeat(auto-fit,minmax(min(100%,21rem),1fr));gap:1.5rem}
article{min-width:0;max-width:31rem;display:flex;flex-direction:column;background:var(--color-bg-surface);
  border-radius:var(--radius-xl);border:1px solid var(--color-border-default)}
article[hidden]{display:none}
.cover{position:relative;display:grid;place-items:center;aspect-ratio:16 / 9;border-radius:var(--radius-xl) var(--radius-xl) 0 0;
  overflow:hidden;text-decoration:none;background:var(--color-bg-surface-sunken);border-bottom:1px solid var(--color-border-default)}
.cover img{width:100%;height:auto;display:block}
.placeholder{max-width:18ch;font-size:1.65rem;text-align:center;padding:1rem}
.play{width:44px;height:44px;position:absolute;bottom:.8rem;right:.8rem;border-radius:50%;display:grid;place-items:center;
  color:var(--color-fg-on-accent);background:var(--color-accent);box-shadow:var(--shadow-2)}
.play::before{content:"";border:9px solid transparent;border-left:14px solid currentColor;border-right:none;margin-left:3px}
.cover:hover .play{background:var(--color-accent-hover)}
.info{flex:1;padding:1.2rem 1.3rem .65rem;display:flex;flex-direction:column;gap:.55rem}
.summary{line-height:1.45;margin-bottom:.4rem}
.links{border-top:1px solid var(--color-border-default);margin-top:auto;gap:0 1rem;padding-top:.2rem}
footer{margin:3rem auto 2rem;font-size:.9rem}
dialog{width:min(96vw,1120px);max-height:96dvh;padding:0;overflow:auto;border:0;background:var(--color-bg-surface);
  color:inherit;border-radius:var(--radius-xl);box-shadow:var(--shadow-4)}
dialog::backdrop{background:rgba(10,16,25,.8)}
.bar{padding:.8rem 1.2rem}
.bar h2{font-size:1.3rem}
button{border:0;border-radius:var(--radius-full);padding:.5rem 1rem;background:var(--color-accent);
  color:var(--color-fg-on-accent);cursor:pointer;font-family:inherit}
video{display:block;width:100%;aspect-ratio:16 / 9;max-height:calc(94dvh - 148px);background:#000}
.chapters{display:flex;flex-wrap:wrap;gap:.4rem;padding:.65rem 1rem}
.chapters button{background:transparent;color:inherit;border-radius:10px;padding:.5rem .82rem}
.chapters button:hover,.chapters button[aria-current]{background:var(--color-bg-surface-sunken)}
.chapters button[aria-current]{color:var(--color-fg-accent)}
#unavailable{padding:1.5rem}
@media(max-width:44rem){header{padding:.75rem 0;gap:.3rem}nav{gap:0 1rem}nav a{font-size:.89rem}
  .info{padding:1rem 1rem .5rem}input,article,.toolbar{width:100%;max-width:none}.heading{margin:1.6rem 0 1.1rem}}
</style>
</head>
<body>
<header>
  <span role="img" aria-label="Oggio" class="logo"><span aria-hidden="true">oggi</span><svg aria-hidden="true" viewBox="0 0 100 100"><circle cx="50" cy="50" r="41.5" stroke="currentColor" stroke-width="17" fill="none"/><circle cx="50" cy="50" r="15" fill="var(--color-brand-sun)"/></svg></span>
  <nav aria-label="Design references">
    <a href="../design-system/index.html">Design system</a><a href="../mocks/index.html">Mocks</a>
    <a href="../detailed-designs/README.md">Detailed designs</a>
  </nav>
</header>
<main>
  <div class="heading">
    <div class="intro">
      <div class="eyebrow">@TOTALS@</div>
      <h1>Journey films</h1>
      <p>Follow a family through Oggio, from the first tap to the acceptance checks.</p>
      @NOTE@
    </div>
    <div class="toolbar">
      <input id="search" type="search" placeholder="Find a journey or L2 requirement" aria-label="Find a journey or requirement">
      <output id="count" for="search">@COUNT@ journeys</output>
    </div>
  </div>
  <div id="gallery">
@CARDS@
  </div>
</main>
<dialog aria-labelledby="playing">
  <div class="bar">
    <div><h2 id="playing"></h2><p id="edition"></p></div>
    <form method="dialog"><button autofocus>Close</button></form>
  </div>
  <video controls playsinline preload="none"></video>
  <div class="chapters" role="group" aria-label="Jump to chapter">@CHAPTERS@</div>
  <p hidden id="unavailable">This local copy has no playable video. <a>Open the slides</a></p>
</dialog>
<footer><span>Music from Pixabay · @CREDITS@</span><a href="README.md">Series guide</a></footer>
<script>
const search = document.querySelector('#search');
const count = document.querySelector('#count');
const cards = [...document.querySelectorAll('article')];
function filter() {
  const q = search.value.trim().toLowerCase();
  let total = 0;
  for (const card of cards) {
    card.hidden = !(card.textContent + ' ' + card.dataset.tags).toLowerCase().includes(q);
    if (!card.hidden) total++;
  }
  count.textContent = total === 0 ? 'No matches. Try another search.' : total + (total === 1 ? ' journey' : ' journeys');
}
search.addEventListener('input', filter);
filter();
const viewer = document.querySelector('dialog');
const video = viewer.querySelector('video');
const unavailable = viewer.querySelector('#unavailable');
const chapters = [...viewer.querySelectorAll('.chapters button')];
let starts = [];
chapters.forEach((button,i) => button.onclick = () => {
  // Leave a complete frame on screen if the viewer is studying a paused slide.
  video.currentTime = starts[i] + (video.paused && i > 0 ? .30 : 0);
});
video.addEventListener('timeupdate', () => {
  const current = starts.findLastIndex(t => video.currentTime >= t);
  chapters.forEach((button,i) => {
    if (i === current) button.setAttribute('aria-current','step');
    else button.removeAttribute('aria-current');
  });
});
video.addEventListener('error', () => {
  if (!video.hasAttribute('src')) return;
  unavailable.hidden = false;
  chapters.forEach(button => button.disabled = true);
});
for (const cover of document.querySelectorAll('[data-watch]')) {
  cover.addEventListener('click', event => {
    if (!viewer.showModal || event.ctrlKey || event.metaKey || event.shiftKey || event.altKey) return;
    event.preventDefault();
    const card = cover.closest('article');
    unavailable.hidden = true;
    unavailable.querySelector('a').href = card.querySelector('.links a').href;
    starts = cover.dataset.chapters.split(',').filter(Boolean).map(Number);
    chapters.forEach((button,i) => button.disabled = i>=starts.length);
    document.querySelector('#playing').textContent = card.querySelector('h2').textContent;
    document.querySelector('#edition').textContent = card.querySelector('.meta span').textContent;
    video.src = cover.href;
    viewer.showModal();
    video.play().catch(() => {});
  });
}
viewer.addEventListener('close', () => {
  video.pause();
  video.removeAttribute('src');
  video.load();
});
</script>
</body>
</html>"""
