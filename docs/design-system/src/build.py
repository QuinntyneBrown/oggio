"""Generate the Oggio design-system documentation from tokens.css, components.css and specs/.

    python docs/design-system/src/build.py

Writes index.html, README.md, foundations/, components/ and patterns/. Token
tables are derived from tokens.css and from the variables each component's
section of components.css reads, so they cannot drift from the code.
"""
from __future__ import annotations

import ast
import html
import importlib.util
import os
import re
import sys
from pathlib import Path

sys.dont_write_bytecode = True
SRC = Path(__file__).resolve().parent
ROOT = SRC.parent
MOCKS = ROOT.parent / "mocks"
sys.path.insert(0, str(SRC))

from kit import ICONS, icon, mark, wordmark, art, confidence  # noqa: E402,F401

TOKENS = (ROOT / "tokens" / "tokens.css").read_text(encoding="utf-8")
CSS = (ROOT / "assets" / "components.css").read_text(encoding="utf-8")
ADMIN_CSS = (ROOT / "assets" / "admin.css").read_text(encoding="utf-8")  # Oggio Admin components live here
PRODUCT = "Oggio"
ONLY = os.environ.get("SPEC_ONLY")  # check_spec.py loads one spec file at a time
GROUPS = ["Actions", "Inputs", "Navigation", "Containers", "Data display", "Feedback", "Oggio", "Oggio Admin"]


def load(name: str, attr: str) -> list:
    """Load the list `attr` from src/specs/<name>.py."""
    path = SRC / "specs" / f"{name}.py"
    if not path.exists() or (ONLY and name != ONLY):
        return []
    spec = importlib.util.spec_from_file_location(f"specs_{name}", path)
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return getattr(module, attr)


COMPONENTS = []
for _path in sorted((SRC / "specs").glob("c_*.py")):
    COMPONENTS += load(_path.stem, "COMPONENTS")
COMPONENTS.sort(key=lambda c: (GROUPS.index(c["group"]), c["name"]))
PATTERNS = load("patterns", "PATTERNS")
FOUNDATIONS = load("foundations", "FOUNDATIONS")

# ---------------------------------------------------------------- tokens ----
_root = TOKENS[TOKENS.index(':root, [data-theme="light"] {'):]
_root = _root[: _root.index("\n}\n")]
_clean = re.sub(r"/\*.*?\*/", "", _root, flags=re.S)
TOKEN_NAMES: list[str] = list(dict.fromkeys(re.findall(r"(--[\w-]+)\s*:", _clean)))


def category(token: str) -> str:
    for prefix, page in (
        ("--palette-", "color"), ("--color-", "color"), ("--font-", "typography"), ("--line-height-", "typography"),
        ("--letter-spacing-", "typography"), ("--text-", "typography"), ("--space-", "spacing"), ("--layout-", "layout"),
        ("--shadow-", "elevation"), ("--z-", "elevation"), ("--radius-", "shape"), ("--border-width-", "shape"),
        ("--size-", "shape"), ("--art-", "shape"), ("--thumb-", "shape"), ("--carousel-", "shape"), ("--duration-", "motion"), ("--ease-", "motion"),
        ("--press-", "motion"), ("--icon-size-", "iconography"), ("--target-", "accessibility"),
        ("--focus-ring-", "accessibility"), ("--control-height-", "accessibility"),
    ):
        if token.startswith(prefix):
            return page
    raise SystemExit(f"uncategorised token {token}")


def section_css(slug: str) -> str:
    for css in (CSS, ADMIN_CSS):
        parts = re.split(r"/\* == (component: [\w-]+|[\w]+)[^\n]*?\*/", css)
        for i in range(1, len(parts), 2):
            if parts[i] == f"component: {slug}":
                return parts[i + 1]
    return ""


def component_tokens(c: dict) -> list[str]:
    used = set(re.findall(r"var\((--[\w-]+)", section_css(c["slug"]))) | set(c.get("tokens", []))
    return [t for t in TOKEN_NAMES if t in used and not t.startswith("--palette-")]


def token_cell(token: str, theme: str) -> str:
    swatch = f'<i data-token="{token}" data-swatch></i>' if token.startswith(("--color-", "--palette-")) else ""
    return f'<span class="ds-swatch-cell" data-theme="{theme}">{swatch}<span data-token="{token}"></span></span>'


def token_table(tokens: list[str]) -> str:
    rows = "".join(
        f'<tr><td><code>{t}</code></td><td>{token_cell(t, "light")}</td><td>{token_cell(t, "dark")}</td></tr>' for t in tokens)
    return ('<div class="ds-table-wrap"><table class="ds-table"><thead><tr><th scope="col">Token</th>'
            f'<th scope="col">Light</th><th scope="col">Dark</th></tr></thead><tbody>{rows}</tbody></table></div>')


# ----------------------------------------------------------------- shell ----
def nav(prefix: str) -> str:
    def items(folder, pages):
        return "".join(f'<li><a href="{prefix}{folder}/{p["slug"]}.html">{p["name"]}</a></li>' for p in pages)

    groups = [f'<details open><summary>Foundations</summary><ul>{items("foundations", FOUNDATIONS)}</ul></details>']
    for g in GROUPS:
        pages = [c for c in COMPONENTS if c["group"] == g]
        if pages:
            groups.append(f'<details open><summary>{g}</summary><ul>{items("components", pages)}</ul></details>')
    groups.append(f'<details open><summary>Patterns</summary><ul>{items("patterns", PATTERNS)}</ul></details>')
    return "".join(groups)


def shell(title: str, desc: str, kicker: str, h1: str, lead: str, meta: str, toc: list[tuple[str, str]], body: str, depth: int = 1) -> str:
    up = "../" * depth
    toc_html = "".join(f'<li><a href="#{i}">{t}</a></li>' for i, t in toc)
    return f"""<!doctype html>
<html lang="en">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>{html.escape(title)} — {PRODUCT} design system</title>
<meta name="description" content="{html.escape(desc, quote=True)}">
<link rel="stylesheet" href="{up}tokens/tokens.css">
<link rel="stylesheet" href="{up}assets/components.css">
<link rel="stylesheet" href="{up}assets/ds.css">
</head>
<body id="top">
<a class="skip-link" href="#main">Skip to content</a>
<div class="ds-shell">
<nav class="ds-nav" aria-label="Design system">
<div class="ds-nav__brand"><a href="{up}index.html">{PRODUCT} DS</a><button class="ds-theme-toggle" type="button" aria-pressed="false">☾ Dark</button></div>
{nav(up)}
</nav>
<main id="main" class="ds-main">
<header class="ds-header">
<p class="ds-kicker">{kicker}</p>
<h1>{h1}</h1>
<p class="ds-lead">{lead}</p>
{meta}
<ul class="ds-toc">{toc_html}</ul>
</header>
{body}
<footer class="ds-footer"><span>{PRODUCT} design system · extracted from <a href="{up}../mocks/index.html">docs/mocks</a></span><a href="#top">Back to top</a></footer>
</main>
</div>
<script src="{up}assets/ds.js"></script>
</body>
</html>
"""


def section(sid: str, title: str, body: str, na: str | None = None) -> str:
    if na:
        return (f'<section class="ds-section" id="{sid}" data-na="{html.escape(na, quote=True)}"><h2><a href="#{sid}">{title}</a></h2>'
                f'<p class="ds-na">{na}</p></section>')
    return f'<section class="ds-section" id="{sid}"><h2><a href="#{sid}">{title}</a></h2>\n{body}\n</section>'


def bullets(items: list[str]) -> str:
    return "<ul>" + "".join(f"<li>{i}</li>" for i in items) + "</ul>"


_counter = 0


def instance(template: str, state: str = "") -> str:
    """Fill a specimen template: {s} takes state attributes; ids and radio names are made unique."""
    global _counter
    _counter += 1
    out = template.replace("{s}", state).replace("{n}", str(_counter))
    out = re.sub(r"<(/?)h1(?=[\s>])", r"<\1h2", out)  # a documentation page has one h1: its own
    return re.sub(r'(?<![\w-])name="([\w-]+)"', lambda m: f'name="{m.group(1)}-{_counter}"', out)


def example(markup: str, caption: str = "", code: str | None = None) -> str:
    cap = f'<div class="ds-example__caption"><span>{caption}</span></div>' if caption else ""
    snippet = (f'<details class="ds-example__code"><summary>HTML</summary><pre><code>{html.escape(code)}</code></pre></details>'
               if code else "")
    return f'<div class="ds-example"><div class="ds-example__canvas ds-example__canvas--canvas">{instance(markup)}</div>{cap}{snippet}</div>'


def dodont(pairs: list[tuple]) -> str:
    out = []
    for do, do_cap, dont, dont_cap in pairs:
        out.append(f'<figure class="ds-do"><div class="ds-example__canvas">{instance(do)}</div><figcaption>{do_cap}</figcaption></figure>')
        out.append(f'<figure class="ds-dont"><div class="ds-example__canvas">{instance(dont)}</div><figcaption>{dont_cap}</figcaption></figure>')
    return f'<div class="ds-dodont">{"".join(out)}</div>'


def source_list(sources: list[str], note: str = "") -> str:
    if note:
        return f"<p>{note}</p>"
    items = "".join(f'<li><a href="../../mocks/{s}.html">{s}</a></li>' for s in sources)
    if not sources:
        return "<p>No mock uses it yet; it is part of the core set, styled from the mocks' starter kit.</p>"
    return f"<p>Mocks it was extracted from:</p><ul>{items}</ul>"


# ------------------------------------------------------------ components ----
def state_matrix(st: dict) -> str:
    head = "".join(f'<th scope="col">{c[0]}</th>' for c in st["columns"])
    rows = ""
    for label, template in st["rows"]:
        cells = "".join(f"<td>{instance(template, attrs)}</td>" for _, attrs in st["columns"])
        rows += f'<tr><th scope="row">{label}</th>{cells}</tr>'
    return f'<div class="ds-matrix"><table><thead><tr><th scope="col">Variant</th>{head}</tr></thead><tbody>{rows}</tbody></table></div>'


def component_page(c: dict) -> str:
    anat = c["anatomy"]
    callouts = "".join(
        f'<span class="ds-callout" style="left: {x}%; top: {y}%;" aria-hidden="true">{i}</span>'
        for i, (x, y) in enumerate(anat.get("callouts", []), 1))
    parts = "".join(f"<li><div><b>{n}</b><small>{d}</small></div></li>" for n, d in anat["parts"])
    anatomy = (f'<div class="ds-anatomy"><figure class="ds-anatomy__figure">{instance(anat["figure"])}{callouts}</figure>'
               f'<ol class="ds-anatomy__list">{parts}</ol></div>')

    variants = ""
    for v in c["variants"]:
        if v.get("title"):
            variants += f'<h3>{v["title"]}</h3>'
        if v.get("note"):
            variants += f'<p>{v["note"]}</p>'
        variants += example(v["html"], v.get("caption", ""), v.get("code"))

    sizes = c["sizes"]
    sizes_html = "" if "na" in sizes else f'<p>{sizes["note"]}</p>' + example(sizes["html"])

    st = c["states"]
    states, states_na = "", st.get("na")
    if not states_na:
        states = f'<p>{st["note"]}</p>' + state_matrix(st) + st.get("extra", "")
    theming = f'<p>{c["theming"]}</p>'
    specimen = c.get("themes") or c["variants"][0]["html"]
    theming += ('<div class="ds-themes">' + "".join(
        f'<div data-theme="{t}"><div class="ds-example__canvas">{instance(specimen)}</div></div>' for t in ("light", "dark")) + "</div>")

    a = c["a11y"]
    keys = "".join(f"<tr><td>{k}</td><td>{v}</td></tr>" for k, v in a["keys"])
    keys_html = (f'<div class="ds-table-wrap"><table class="ds-table ds-keys"><thead><tr><th scope="col">Key</th><th scope="col">Action</th></tr></thead><tbody>{keys}</tbody></table></div>'
                 if keys else "<p>Not focusable and not interactive: there is no keyboard behaviour of its own.</p>")
    pairs = "".join(
        f'<div class="ds-pair"><span>{label}</span><span class="ds-pair__ratio" data-contrast="{fg}|{bg}" data-min="{m}"></span></div>'
        for label, fg, bg, m in a["contrast"])
    access = (f'<h3>Role and pattern</h3><p>{a["role"]}</p><h3>Keyboard</h3>{keys_html}'
              f'<h3>Focus</h3><p>{a["focus"]}</p><h3>Labelling</h3><p>{a["labelling"]}</p>'
              f'<h3>Contrast</h3><div class="ds-example__canvas ds-example__canvas--stack">{pairs}</div>'
              f'<h3>Motion</h3><p>{a["motion"]}</p><h3>Touch</h3><p>{a["touch"]}</p>')

    classes = "".join(f"<tr><td><code>{html.escape(k)}</code></td><td>{v}</td></tr>" for k, v in c["classes"])
    code = (f'<pre><code>{html.escape(c["code"])}</code></pre><div class="ds-table-wrap"><table class="ds-table"><thead><tr><th scope="col">Class / attribute</th>'
            f'<th scope="col">Effect</th></tr></thead><tbody>{classes}</tbody></table></div>')
    sources = source_list(c["sources"], c.get("sources_note", "")) + f'<p>Drift fixed during extraction: {c.get("drift", "none.")}</p>'
    tokens = component_tokens(c)
    na = c.get("na", {})

    blocks = [
        ("overview", "Overview", c["overview"], None),
        ("anatomy", "Anatomy", anatomy, None),
        ("variants", "Variants", variants, None),
        ("sizes", "Sizes", sizes_html, sizes.get("na")),
        ("states", "States", states, states_na),
        ("responsive", "Responsive behaviour", bullets(c["responsive"]), None),
        ("theming", "Theming", theming, None),
        ("accessibility", "Accessibility", access, None),
        ("content", "Content", bullets(c["content"]), None),
        ("do-dont", "Do and don't", dodont(c["dos"]), None),
        ("tokens", "Tokens", token_table(tokens), None if tokens else "It reads no tokens of its own; it composes other components."),
        ("code", "Code", code, None),
        ("sources", "Sources", sources, None),
    ]
    body = "\n".join(section(i, t, b, na.get(i, n)) for i, t, b, n in blocks)
    meta = (f'<div class="ds-meta"><span class="ds-pill ds-pill--ok">WCAG 2.2 AA</span><span class="ds-pill">Status: stable</span>'
            f'<span class="ds-pill">{c["native"]}</span></div>')
    page = shell(c["name"], c["lead"], f'Component · {c["group"]}', c["name"], c["lead"], meta,
                 [(i, t) for i, t, _, _ in blocks], body)
    if c.get("admin"):  # admin.css loads after components.css and before the documentation chrome
        page = page.replace('<link rel="stylesheet" href="../assets/ds.css">',
                            '<link rel="stylesheet" href="../assets/admin.css">\n<link rel="stylesheet" href="../assets/ds.css">')
    return page


# ---------------------------------------------------- patterns, foundations ----
def pattern_page(p: dict) -> str:
    blocks = [
        ("overview", "Overview", p["overview"]),
        ("when", "When to use", p["when"]),
        ("structure", "Structure", instance(p["structure"])),
        ("states", "States", instance(p["states"])),
        ("responsive", "Responsive behaviour", bullets(p["responsive"])),
        ("accessibility", "Accessibility", p["accessibility"]),
        ("content", "Content", bullets(p["content"])),
        ("do-dont", "Do and don't", dodont(p["dos"])),
        ("sources", "Sources", source_list(p["sources"])),
    ]
    body = "\n".join(section(i, t, b) for i, t, b in blocks)
    return shell(p["name"], p["lead"], "Pattern", p["name"], p["lead"], "", [(i, t) for i, t, _ in blocks], body)


def foundation_page(f: dict) -> str:
    tokens = [t for t in TOKEN_NAMES if category(t) == f["slug"]]
    blocks = [("overview", "Overview", f["overview"])] + [(i, t, instance(b)) for i, t, b in f["sections"]]
    body = "\n".join(section(i, t, b) for i, t, b in blocks)
    toc = [(i, t) for i, t, _ in blocks]
    if tokens:
        body += "\n" + section("tokens", "Tokens", token_table(tokens))
        toc.append(("tokens", "Tokens"))
    return shell(f["name"], f["lead"], "Foundation", f["name"], f["lead"], "", toc, body)


def cards(folder: str, pages: list[dict]) -> str:
    return '<div class="ds-cards">' + "".join(
        f'<a class="ds-card" href="{folder}/{p["slug"]}.html"><b>{p["name"]}</b><span>{p["lead"]}</span></a>' for p in pages) + "</div>"


def index_page() -> str:
    start = ["foundations/color", "foundations/typography", "foundations/layout", "components/button", "components/form-field", "components/dialog"]
    start_cards = '<div class="ds-cards">' + "".join(
        f'<a class="ds-card" href="{s}.html"><b>{s.split("/")[1].replace("-", " ").capitalize()}</b><span>Start here</span></a>' for s in start) + "</div>"
    components = "".join(
        f"<h3>{g}</h3>" + cards("components", [c for c in COMPONENTS if c["group"] == g])
        for g in GROUPS if any(c["group"] == g for c in COMPONENTS))
    use = ('<p>Link the tokens, then the components, and use the class names on each component page. '
           '<code>tokens/tokens.json</code> is the same tokens in DTCG format.</p><pre><code>'
           '&lt;link rel="stylesheet" href="tokens/tokens.css"&gt;\n&lt;link rel="stylesheet" href="assets/components.css"&gt;</code></pre>')
    blocks = [
        ("start", "Start here", start_cards),
        ("foundations", "Foundations", cards("foundations", FOUNDATIONS)),
        ("components", "Components", components),
        ("patterns", "Patterns", cards("patterns", PATTERNS)),
        ("use", "How to use", use),
        ("provenance", "Provenance", '<p>Extracted on 13 December 2026 from <a href="../mocks/index.html">docs/mocks</a>. '
         'Regenerate the pages with <code>python docs/design-system/src/build.py</code>. See <a href="README.md">README.md</a> for the drift log.</p>'),
    ]
    body = "\n".join(section(i, t, b) for i, t, b in blocks)
    lead = ("The visual and interaction language of Oggio: one good thing to do today, picked for your family. "
            "Navy ink on pale lilac, a violet accent and one hot pink dot; light and dark, WCAG 2.2 AA.")
    page = shell("Home", lead, "Design system", "Oggio design system", lead, "", [(i, t) for i, t, _ in blocks], body, depth=0)
    return page.replace('href="../mocks/index.html">docs/mocks</a></span>', 'href="../mocks/index.html">docs/mocks</a></span>')


def readme() -> str:
    def plain(text):
        return re.sub(r"<[^>]+>", "", text).replace("|", "\\|")

    lines = ["# Oggio design system", "",
             "Extracted from [docs/mocks](../mocks/README.md) on 13 December 2026 and updated on 15 December 2026 for the Oggio score, the Today carousels and the Oggio Admin carousel components. Open [index.html](index.html) locally.", "",
             "## Foundations", "", "| Page | Covers |", "|---|---|"]
    lines += [f'| [{f["name"]}](foundations/{f["slug"]}.html) | {plain(f["lead"])} |' for f in FOUNDATIONS]
    lines += ["", "## Components", "", "| Component | Group | Variants | States | Source mocks |", "|---|---|---|---|---|"]
    for c in COMPONENTS:
        variants = ", ".join(r[0] for r in c["states"].get("rows", [])) or "—"
        states = ", ".join(col[0] for col in c["states"].get("columns", [])) or "—"
        src = ", ".join(c["sources"][:3]) or "core set"
        lines.append(f'| [{c["name"]}](components/{c["slug"]}.html) | {c["group"]} | {plain(variants)} | {plain(states)} | {src} |')
    lines += ["", "## Patterns", "", "| Pattern | Covers |", "|---|---|"]
    lines += [f'| [{p["name"]}](patterns/{p["slug"]}.html) | {plain(p["lead"])} |' for p in PATTERNS]
    lines += ["", (SRC / "README-tail.md").read_text(encoding="utf-8").rstrip(), ""]
    return "\n".join(lines)


def write(path: Path, text: str) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(text, encoding="utf-8", newline="\n")


def main() -> None:
    global _counter
    for folder, pages, render in (("components", COMPONENTS, component_page), ("patterns", PATTERNS, pattern_page),
                                  ("foundations", FOUNDATIONS, foundation_page)):
        for p in pages:
            _counter = 0  # each page numbers its own examples, so a new one changes no other page
            write(ROOT / folder / f'{p["slug"]}.html', render(p))
    write(ROOT / "index.html", index_page())
    write(ROOT / "README.md", readme())
    print(f"{len(FOUNDATIONS)} foundations, {len(COMPONENTS)} components, {len(PATTERNS)} patterns")


if __name__ == "__main__":
    main()
