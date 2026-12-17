"""The twelve foundation pages. Token tables are appended by build.py."""
import html
import json
import re
from pathlib import Path

from kit import ICONS, art, confidence, icon, mark, wordmark

_root = Path(__file__).resolve().parents[2]
_tokens = (_root / "tokens" / "tokens.css").read_text(encoding="utf-8")
_pairs = json.loads((_root / "tokens" / "contrast-pairs.json").read_text(encoding="utf-8"))["pairs"]
_names = list(dict.fromkeys(re.findall(r"^\s*(--[\w-]+)\s*:", _tokens, re.M)))


def named(prefix):
    return [n for n in _names if n.startswith(prefix)]


def table(head, rows):
    h = "".join(f'<th scope="col">{c}</th>' for c in head)
    b = "".join("<tr>" + "".join(f"<td>{c}</td>" for c in r) + "</tr>" for r in rows)
    return f'<div class="ds-table-wrap"><table class="ds-table"><thead><tr>{h}</tr></thead><tbody>{b}</tbody></table></div>'


def ul(*items):
    return "<ul>" + "".join(f"<li>{i}</li>" for i in items) + "</ul>"


def swatches(tokens):
    return '<div class="ds-swatches">' + "".join(
        f'<div class="ds-swatch"><div class="ds-swatch__chip" data-token="{t}" data-swatch></div><div class="ds-swatch__body">'
        f'<span class="ds-swatch__name">{t}</span><span class="ds-swatch__value" data-token="{t}"></span></div></div>' for t in tokens) + "</div>"


def ramp(label, tokens):
    spans = "".join(f'<span data-token="{t}" data-swatch data-step="{t.split("-")[-1]}"></span>' for t in tokens)
    return f"<h3>{label}</h3><div class=\"ds-ramp\">{spans}</div>"


def pairs(theme):
    return f'<div data-theme="{theme}" class="ds-example"><div class="ds-example__canvas ds-example__canvas--stack ds-example__canvas--canvas">' + "".join(
        f'<div class="ds-pair"><span>{html.escape(p.get("note", ""))} <code>{p["fg"]}</code> on <code>{p["bg"]}</code></span>'
        f'<span class="ds-pair__ratio" data-contrast="{p["fg"]}|{p["bg"]}" data-min="{p["min"]}"></span></div>'
        for p in _pairs if theme in p.get("themes", ["light", "dark"])) + "</div></div>"


def specimens(rows):
    return "".join(
        f'<div class="ds-specimen"><span class="ds-specimen__meta">{t}<br><span data-token="{t}"></span></span>'
        f'<span style="font: var({t});">{sample}</span></div>' for t, sample in rows)


def scale(tokens, cls="ds-scale__bar"):
    return '<div class="ds-scale">' + "".join(
        f'<div class="ds-scale__row"><code>{t}</code><span data-token="{t}"></span><span class="{cls}" style="--size: var({t});"></span></div>'
        for t in tokens) + "</div>"


palette = named("--palette-")
day = [t for t in palette if not re.search(r"night|illo|-light\b", t)]
night = [t for t in palette if re.search(r"night|-light\b", t) and "illo" not in t]
illo = [t for t in palette if "illo" in t]

_light, _dark = _tokens.split("/* ---------- Dark theme", 1)
_values = re.compile(r"(--[\w-]+):\s*([^;]+);")
_day = dict(_values.findall(_light))
_night = {**_day, **dict(_values.findall(_dark.split("@media", 1)[0]))}


def hexes(token):
    """A colour token's value in light and in dark, as code."""
    def value(values):
        found = values[token]
        while found.startswith("var("):
            found = values[found[4:-1]]
        return f"<code>{found.upper()}</code>"
    return [value(_day), value(_night)]


F = []


def page(slug, name, lead, overview, *sections):
    F.append({"slug": slug, "name": name, "lead": lead, "overview": overview, "sections": list(sections)})


page("color", "Color", "Navy ink on pale lilac, a violet accent and one hot pink dot, in light and dark.",
     "<p>Colour is used in three tiers: <code>--palette-*</code> primitives, <code>--color-*</code> roles that change with the theme, and component tokens in <code>components.css</code>. "
     "Ink is for primary actions and selected choices: navy in light and pale lilac in dark. Violet is for the main action, progress, the current step and focus; text uses the deeper <code>--color-fg-accent</code>. "
     "Hot pink is for the dot in the logo and the score marks, and for illustrations. The values are the design's; <a href=\"../../design-parity.md\">design parity</a> lists where they differ.</p>",
     ("primitives", "Primitives", ramp("Paper, ink, sun, leaf, amber, danger", day) + ramp("Night", night) + ramp("Illustration", illo) + "<p>Primitives are never used by a component.</p>"),
     ("depth", "Depth", "<p>In dark, each surface is lighter than the one behind it, so a card needs no shadow to stand out.</p>" + table(
         ["Surface", "Token", "Light", "Dark", "Used for"], [
             ["Page", "<code>--color-bg-canvas</code>", *hexes("--color-bg-canvas"), "The page. Sheets and dialogs share its colour through <code>--color-bg-surface-raised</code>."],
             ["Panel", "<code>--color-bg-subtle</code>", *hexes("--color-bg-subtle"), "Quiet panels, tracks and hover."],
             ["Card", "<code>--color-bg-surface</code>", *hexes("--color-bg-surface"), "Cards, fields, menus and the chosen segment of a switch."],
             ["Wash", "<code>--color-accent-subtle</code>", *hexes("--color-accent-subtle"), "Avatars, the current tab and highlighted panels."]])),
     ("roles", "Semantic roles", "<h3>Surfaces</h3>" + swatches(named("--color-bg-")) + "<h3>Text</h3>" + swatches(named("--color-fg-"))
      + "<h3>Borders and accent</h3>" + swatches(named("--color-border-") + named("--color-accent") + named("--color-brand-") + named("--color-focus-"))),
     ("status", "Status", swatches([t for s in ("info", "success", "warning", "danger", "toast") for t in named(f"--color-{s}-")])
      + "<p>Status is never carried by colour alone: pair it with an icon or a word.</p>"),
     ("themes", "Both themes", '<div class="ds-themes">' + "".join(
         f'<div data-theme="{t}"><div class="ds-example__canvas"><button class="btn btn--primary" type="button">Continue</button><button class="btn" type="button">Change</button>{confidence("verified")}{wordmark()}</div></div>'
         for t in ("light", "dark")) + "</div>"),
     ("usage", "Usage", ul("Use roles, never primitives or literals.", "One ink primary per view.", "<code>--color-brand-dot</code> is decoration, never text or the only sign of a state.",
                           "A new brand theme is one more <code>[data-theme=\"name\"]</code> block that overrides roles only.")),
     ("accessibility", "Accessibility: contrast pairs", "<p>Every pairing the components rely on, with live ratios. 4.5:1 for text, 3:1 for edges and indicators. "
      "<code>check_contrast.py</code> enforces the same list.</p><h3>Light</h3>" + pairs("light") + "<h3>Dark</h3>" + pairs("dark")))

page("typography", "Typography", "Fredoka for the brand and headings, DM Sans for everything read.",
     "<p>Two families. The fonts are named but not shipped with the mocks, so the rounded and sans system stacks stand in where they are not installed. Body text is 16px; only bottom tab labels go to 11px.</p>",
     ("headings", "Headings", specimens([("--text-display", "One good thing to do today."), ("--text-question", "What should we call you?"), ("--text-h1", "Your household"),
                                         ("--text-h2", "Animal tales storytime"), ("--text-h3", "Add a regular plan"), ("--text-h4", "Junior science club")])),
     ("body", "Text", specimens([("--text-body-lg", "Ada loves animals, a 6-minute drive away."), ("--text-body", "Change an answer and tomorrow’s picks follow."),
                                 ("--text-body-compact", "So we can allow for travel."), ("--text-body-sm", "Rockcliffe Park branch, Ottawa Public Library"),
                                 ("--text-label", "Who goes"), ("--text-button", "Add plan"), ("--text-caption", "Contains information licensed under the Open Government Licence."),
                                 ("--text-overline", "SAT"), ("--text-code", "--color-accent")])),
     ("usage", "Usage", ul("Every heading uses the brand family, including small section labels such as “Coming up”. Page headings add <code>--letter-spacing-tight</code>. Other text uses the sans family.",
                           "Keep paragraphs within <code>--layout-measure</code>.", "Setup questions grow from 28px to 32px at 576px, 40px at 768px and 44px at 1200px.",
                           "The wordmark has its own sizes and <code>--letter-spacing-brand</code>.")),
     ("accessibility", "Accessibility", ul("Sizes are in rem, so browser text settings apply.", "Text reflows at 320px and survives WCAG 1.4.12 text spacing; truncation is used only on one-line row metadata.")))

page("spacing", "Spacing", "A 4px scale with half steps for tight pairs.",
     "<p>All padding, margins and gaps come from <code>--space-*</code>. The half steps 2px and 6px exist for stacked label and icon pairs.</p>",
     ("scale", "Scale", scale(named("--space-"))),
     ("usage", "Usage", table(["Where", "Step"], [["Icon to label", "<code>--space-1-5</code> to <code>--space-2</code>"], ["Label to control", "<code>--space-1-5</code>"],
                                               ["Between chips", "<code>--space-2</code>"], ["Inside buttons and fields", "<code>--space-4</code> to <code>--space-6</code>"],
                                               ["Between fields", "<code>--space-6</code>"], ["Between page sections", "<code>--space-10</code> to <code>--space-14</code>"]])))

page("layout", "Layout", "One readable column, three shells and four breakpoints.",
     "<p>Phones come first. The design has three shells: the app (four destinations), onboarding (seven grouped screens) and welcome.</p>",
     ("breakpoints", "Breakpoints", table(["Class", "From", "Columns", "Gutter", "Margin"], [
         ["XS", "0", "4", "16px", "20px"], ["SM", "576px (36rem)", "4", "16px", "20px"], ["MD", "768px (48rem)", "8", "24px", "40px"],
         ["LG", "992px (62rem)", "12", "32px", "56px"], ["XL", "1200px (75rem)", "12", "32px", "56px"]])
      + '<div class="ds-grid-demo" aria-hidden="true">' + "".join(f"<span>{i}</span>" for i in range(1, 13)) + "</div>"
      + "<p>Media queries cannot read custom properties, so the rem values are repeated in the CSS; the <code>--layout-breakpoint-*</code> tokens document them.</p>"),
     ("shells", "Shells", table(["Shell", "Phone", "Wider", "Page"], [
         ["App", "Top wordmark and date, bottom tabs", "Top navigation with tab pills from 768px", '<a href="../components/app-shell.html">App shell</a>'],
         ["Onboarding", "Progress bar, question, sticky actions", "Step list beside the question from 992px", '<a href="../components/onboarding-shell.html">Onboarding shell</a>'],
         ["Welcome", "Top wordmark, 4:3 featured pick photo, sticky bottom action", "Top-bar action from 576px, 16:9 / 21:9 photo and inline details + action row from 768px", '<a href="../components/welcome-screen.html">Welcome screen</a>']])),
     ("usage", "Usage", ul("App pages use <code>.page</code> (44rem); Today and Ahead use <code>.page--wide</code> (72rem) with a side column from 992px.",
                           "Sheets and dialogs come from the bottom on phones and centre from 768px.", "Nothing scrolls sideways at 360px.")),
     ("templates", "Page templates",
      "<p>Page-level layouts are classes that place components. They are not components themselves.</p>"
      + table(["Template", "Used by", "From 992px"], [
          ["<code>.page-grid</code>, <code>.page-grid__main</code>, <code>.page-grid__side</code>", "Ahead", "Eight columns for the days and four for the chosen day and the confidence key"],
          ["<code>.plans-layout</code>, <code>.plans-main</code>", "Plans", "Plan list with the editor pane"],
          ["<code>.answers-layout</code>, <code>.answers-side</code>", "Household", "Answers beside appearance and data"],
          ["<code>.account__grid</code>, <code>.account__side</code>, <code>.account__sections</code>", "My Account", "Profile beside settings"],
          ["<code>.concept__split</code>, <code>.concept__block</code>", "Score explainer", "Text beside its illustration"]])),
     ("system", "Responsive layout system",
      "<p>The target that every screen issue of epic #46 builds on (issue #23). The design is the Magic Patterns project "
      '<a href="https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt">Oggio</a>, design “Oggio App”: its responsive shells and the in-app '
      "“Edit Answer” screen. Today the mocks and the app still use the narrow centred columns described above. Each screen moves to this system in its own issue, "
      "with the mock and the app changed together.</p>"
      + table(["Class", "Columns", "Gutter", "Margin", "Reading text", "Working area"], [
          ["XS &lt; 576", "4", "16px", "20px", "Full width", "Full width"],
          ["SM ≥ 576", "4", "16px", "20px", "<code>--layout-measure</code> (36rem)", "Full width"],
          ["MD ≥ 768", "8", "24px", "40px", "<code>--layout-measure</code>", "The pane, less its margins"],
          ["LG ≥ 992", "12", "32px", "56px", "<code>--layout-measure</code>", "8 of 12 columns, or 12 with no side column"],
          ["XL ≥ 1200", "12", "32px", "56px", "<code>--layout-measure</code>", "8 of 12 columns, or 12 with no side column"]])
      + "<p>Reading text (paragraphs, reasons, help) stops at the measure. Working areas (option grids, forms, lists, calendars) take the columns they are given, so they grow with the pane rather than sitting in a fixed column.</p>"),
     ("question-shell", "Question shell",
      table(["Width", "Layout"], [
          ["390 (XS)", "One column with a 20px gutter, under one row with Back, the progress bar, the count and Privacy. Back and Privacy are icons alone and there is no wordmark. The main button is full width in the action bar (L2-082 c1), with any skip under it."],
          ["768 (MD)", "One column, balanced vertically: the question block is centred in the space above the action bar, not pinned to the top. Back and Privacy show their words. Buttons sit side by side, each at least <code>--layout-action-min</code> (220px, L2-083 c2)."],
          ["1024 and 1440 (LG, XL)", "Split view. Left panel <code>--layout-onboard-aside</code> (38%, at most 520px) with the wordmark and the appearance switch, “Setting up your household”, the step list, the save note and “4 of 7” (L2-009 c2, L2-084 c1). "
                                     "The right pane holds the question, still centred vertically. Its block starts at the margin and grows with the pane up to <code>--layout-question-max</code> (880px); options use the extra width as larger cards."]])),
     ("app-shell-grid", "App-tab shell",
      table(["Width", "Layout"], [
          ["390 (XS)", "Top wordmark, bottom tabs, one column with a 20px gutter."],
          ["768 (MD)", "Top navigation and an 8-column content grid (the sidebar remains in Oggio Admin)."],
          ["1024 (LG)", "Top navigation and a 12-column content grid: main <code>--layout-region-main</code> (8) plus side <code>--layout-region-side</code> (4), as in L2-084 c2."],
          ["1440 (XL)", "Top navigation; the same 8/4 regions."]])
      + ul("List pages (Household, Plans, Ahead) put the list in the main region and a supporting panel in the side region: your data, the plan form, the day panel.",
           "Pages with nothing for a side column span all 12 columns; they do not centre a narrow column in the pane.",
           "Empty and unavailable states centre their message in the content region, both ways.")),
     ("edit-pattern", "Editing from Household",
      "<p>Changing an answer from Household keeps the app shell (header or bottom tabs). The edit page puts the question in the main region with a back arrow and "
      "“Your household &gt; {answer}” as its heading, and lists “Your other answers” in the side region. Below LG the other answers follow the form. Cancel and "
      "“Save changes” sit in the footer under the same button rules as the question shell.</p>"),
     ("space-rules", "Space rules",
      "<p>Every screen must pass these at 390×844, 768×1024, 1024×768 and 1440×900, checked with playwright-cli screenshots.</p>"
      + table(["Size", "Rule"], [
          ["Desktop (≥ 992px)", "No blank side gutter wider than <code>--layout-gutter-max-share</code> (20%) of the viewport. The content (panel plus pane) spans at least <code>--layout-content-min-share</code> (60%) of the width and sits on the shell grid rather than floating in the middle. Unavailable is the exception: its one message is centred on purpose (L2-077)."],
          ["Tablet (768–991px)", "Content is balanced vertically and doesn't hug the top over an empty bottom half. Footer buttons sit side by side, each at least 220px wide (L2-083 c2)."],
          ["Phone (&lt; 768px)", "One column with a 20px gutter. The main button is full width in a sticky footer (L2-082 c1). Back shows only the arrow."],
          ["All sizes", "The main action and any skip link are visible without scrolling at all four sizes. No horizontal scroll at 320px (L2-085)."]])))

page("elevation", "Elevation", "Mostly flat paper: borders separate, shadows are for things that float.",
     "<p>Cards and rows are separated by <code>--color-border-default</code>. Controls use <code>--color-border-control</code>, which reaches 3:1 in the dark theme. Shadows mark what floats above the page: selected segments, toasts, sheets.</p>",
     ("levels", "Shadow levels", '<div class="ds-shadow-grid">' + "".join(
         f'<div style="--shadow: var(--shadow-{i});">--shadow-{i}</div>' for i in range(1, 5)) + "</div>"
      + table(["Level", "Used by"], [["1", "Selected segment, switch thumb, card"], ["2", "Tooltip, hovered interactive card"], ["3", "Toast, menu, sample pick"], ["4", "Dialog and drawer"]])),
     ("surfaces", "Surfaces and order", table(["Surface", "Light", "Dark"], [["Canvas", "Cream", "Night"], ["Surface (cards, inputs)", "Card white", "Lifted"], ["Raised (sheets)", "Cream", "Lifted again"], ["Sunken and subtle", "Paper", "Below and above canvas"]])
      + "<p>Stacking uses only the <code>--z-*</code> layers: sticky, dropdown, overlay, modal, popover, toast, tooltip.</p>"),
     ("usage", "Usage", ul("In dark theme, rank by surface lightness first; shadows alone do not read.", "Never set a raw z-index.")))

page("shape", "Shape", "Round and soft: pill controls, generous cards, soft inputs.",
     "<p>Radius grows with the size of the thing. Buttons and chips are pills.</p>",
     ("radii", "Radii", scale(named("--radius-"), "ds-scale__box")
      + table(["Token", "Used by"], [["xs", "Checkbox, meter bars"], ["sm", "Menu items"], ["md", "Inputs, calendar days, weekday chips"], ["lg", "Option cards, wells, toasts"], ["xl", "Cards, art, sheets"], ["full", "Buttons, chips, segmented control"]])),
     ("borders", "Borders and art", ul("Hairline 1px for dividers and controls; 2px for the current step; 1.5px dashed for <a href=\"../components/add-button.html\">add buttons</a>; 4px for alert edges.",
                                      f"Listing art is an illustration at <code>--art-ratio</code>: <span style=\"display:block;max-width:14rem\">{art('art--pick', 'art--leaf')}</span>")))

page("motion", "Motion", "Short, soft ease-out; nothing moves that does not explain something.",
     "<p>One ease-out curve for entering and state changes, a sharper one for leaving. Sheets slide up on phones and scale in from 768px.</p>",
     ("durations", "Durations and easing", "".join(
         f'<div class="ds-motion-demo" style="--demo-duration: var({d});"><button class="btn btn--sm" type="button" data-motion-run>Replay {d}</button><span class="dot" aria-hidden="true"></span></div>'
         for d in ("--duration-fast", "--duration-base", "--duration-slow", "--duration-deliberate"))),
     ("usage", "Usage", table(["Motion", "Token"], [["Hover, colour, press", "fast"], ["Toast in and out, chevrons", "base"], ["Sheets and dialogs", "slow"], ["Onboarding progress", "deliberate"], ["Spinner, skeleton, live dot", "spin, shimmer, pulse (loops)"]])),
     ("accessibility", "Accessibility: reduced motion", "<p>With <code>prefers-reduced-motion: reduce</code> nothing slides, grows or turns. Dialogs, panels, menus and toasts appear at once in their final place, hover no longer lifts a card, and spinners and skeletons hold still. The words beside them report progress.</p>"))

_sheet = '<div class="ds-swatches">' + "".join(
    f'<div class="ds-swatch"><div class="ds-example__canvas">{icon(n)}</div><div class="ds-swatch__body"><span class="ds-swatch__name">{n}</span></div></div>' for n in ICONS) + "</div>"
page("iconography", "Iconography", "Outline icons on a 24-unit grid, drawn in the text colour.",
     f"<p>{len(ICONS)} icons, 2px rounded strokes, <code>currentColor</code>, plus the Oggio mark: {mark()}</p>",
     ("set", "Icon set", _sheet),
     ("sizes", "Sizes", table(["Token", "Used for"], [["<code>--icon-size-xs</code>", "Chip ticks, plan metadata"], ["<code>--icon-size-sm</code>", "Buttons, hints"], ["<code>--icon-size-md</code>", "Default and tile buttons"], ["<code>--icon-size-nav</code>", "Bottom tabs"]])),
     ("usage", "Usage", ul("Icons are <code>aria-hidden</code>; the text beside them, or the button’s <code>aria-label</code>, names the action.", "The current tab thickens its stroke (2.4) as well as changing colour.")))

page("theming", "Theming", "One set of roles, two themes, system preference respected.",
     "<p>Light is <code>:root</code> (also <code>[data-theme=\"light\"]</code>, so a light region can sit inside a dark page). Dark is <code>[data-theme=\"dark\"]</code>, and the same block applies under <code>prefers-color-scheme: dark</code> unless the page forces light.</p>",
     ("how", "How it works", "<pre><code>&lt;html data-theme=\"dark\"&gt;   &lt;!-- force --&gt;\n&lt;html&gt;                     &lt;!-- follow the system --&gt;</code></pre>"
      "<p><code>color-scheme</code> is set with each theme so native pickers and scrollbars follow. <code>prefers-contrast: more</code> strengthens borders and muted text; <code>forced-colors</code> hands focus and borders to system colours.</p>"),
     ("tiers", "Tiers and export", table(["Tier", "Example", "Changes when"], [["Primitive", "<code>--palette-ink</code>", "the brand hue changes"], ["Semantic", "<code>--color-accent</code>", "a role or theme changes"], ["Component", "<code>--btn-bg</code>", "one component changes"]])
      + "<p><a href=\"../tokens/tokens.json\">tokens.json</a> is the DTCG export, generated by <code>tokens_to_json.py</code>.</p>"),
     ("usage", "Usage", ul("Do override roles in a new theme block.", "Don’t override primitives per theme, or write literals in components.")))

page("responsive", "Responsive", "Mobile first: each breakpoint only adds.",
     "<p>Base styles are the 360px phone; <code>min-width</code> queries add the rail, side columns and wider measure.</p>",
     ("behaviour", "Component behaviour", table(["Component", "Phone", "Wider"], [
         ["Navigation", "Bottom tabs", "Left rail from 768px"], ["Onboarding", "Full-width stacked actions", "Inline actions from 768px; step list from 992px"],
         ["Dialog", "Bottom sheet, stacked full-width buttons", "Centred, buttons right from 768px"], ["Option cards", "One column", "Two from 576px"],
         ["Chip grid (four)", "Two columns", "Four from 576px"], ["Today", "One column", "Eight and four of twelve columns from 992px; Coming up from 768px"],
         ["Toast", "Above the tabs, full width", "Centred, 28rem, from 768px"], ["Month view", "Calendar, then day panel", "Side by side from 992px"]])),
     ("touch", "Touch", ul("Controls are at least 44px tall; the floor is 24px.", "Hover only decorates: nothing is reachable by hover alone.", "Bottom bars respect <code>env(safe-area-inset-bottom)</code>.")),
     ("testing", "Testing matrix", table(["Width", "Themes", "Check"], [["360px", "light, dark", "no sideways scroll, sheets, tabs"], ["768px", "light, dark", "rail, centred dialogs"], ["1280px", "light, dark", "side columns, measure"], ["320px at 400% zoom", "light", "reflow"]])))

page("accessibility", "Accessibility", "WCAG 2.2 AA is the floor, not a feature.",
     "<p>These are commitments every component keeps; each component page says how.</p>",
     ("commitments", "Commitments", '<ul class="ds-checklist">' + "".join(f"<li>{i}</li>" for i in (
         "Text 4.5:1; large text, edges and focus indicators 3:1, in both themes.", "Everything works with a keyboard, in a logical order, with no traps.",
         "Focus is visible: a 2px ring, 2px offset, never hidden under sticky bars. Draw it inside where a scrolling strip, the screen edge or a close neighbour would hide it.", "Targets at least 24px, 44px for anything primary.",
         "Every control has a programmatic name; errors are text, linked with aria-describedby.", "Status messages are announced (role=status or alert) without moving focus.",
         "Meaning is never colour alone: confidence has bars and a word; selection has a tick or a fill.", "Reflow at 320px, text spacing and 200% zoom hold.",
         "Reduced motion, more contrast and forced colours are honoured.", "No time limits on reading; answers are not asked for twice.")) + "</ul>"),
     ("testing", "Testing", ul("Keyboard only through onboarding, Today and the plan sheet.", "Screen reader pass on forms, dialogs and toasts.", "Both themes, 200% zoom, reduced motion.",
                              "<code>check_contrast.py</code> and <code>check_design_system.py</code> must exit 0.")),
     ("contract", "Component contract", ul("Native element first; ARIA only where HTML cannot say it.", "Real state and its <code>data-state</code> hook.", "Documented keyboard map and labelling.")))

page("content", "Content", "Plain, warm and specific: one good thing, and why it suits you.",
     "<p>Oggio speaks to the person, in the present tense, and only claims what it knows.</p>",
     ("voice", "Voice and casing", ul("Sentence case everywhere.", "Second person and short sentences: “Change an answer and tomorrow’s picks follow.”", "Say what is uncertain: “An early look. Most of these will change.”")),
     ("formulas", "Formulas", table(["Thing", "Formula", "Example"], [
         ["Why this pick", "{Name} loves {interest}, a {minutes}-minute {drive|walk} away.", "Ada loves animals, a 6-minute drive away."],
         ["Time", "h:mm AM – h:mm PM", "11:00 AM – 11:45 AM"], ["Price", "Free, $4 or Check price", "Free"],
         ["Confidence", "Verified, Likely, Early look", confidence("likely")],
         ["Save error", "What failed, then what to do.", "Couldn’t save. Please try again."],
         ["Loading", "What is happening, with an ellipsis.", "Checking this morning’s listings…"],
         ["Empty", "What is missing, why, one way forward.", "A quiet day is said plainly, with what comes next."]])),
     ("actions", "Button verbs", table(["Use", "Not"], [["Continue, Add plan, Delete everything, Carry on, Start over", "OK, Submit, Yes, Click here"]])),
     ("usage", "Usage", ul("Name people as the household does.", "Never invent facts about a listing; mark samples as <em>Sample only</em>.", "Attribute licensed data.")))

FOUNDATIONS = F
