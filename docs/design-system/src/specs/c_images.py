"""Components extracted from the event image mocks, and the panel that generates an image (L2-363).

Specimens are lifted from the built mocks."""
import re
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, DEF, FOCUS, HOVER, MUTED, MUTED_SURFACE, ON_SURFACE, RING, RING_PAGE, TEXT, a11y  # noqa: E402

PAGE = "pages/admin-event-images/"


def adm(markup):
    return f'<div class="adm ds-block ds-force" style="display: block; width: 100%">{markup}</div>'


def gallery(state, items=None):
    section = part(PAGE + state, "adm-gallery")
    inner = re.search(r"<section>.*?</section>", section, re.S).group(0)
    return adm(f'<div class="adm-gallery" style="grid-template-columns: minmax(0, 1fr); margin-top: 0">{inner}</div>')


def details(markup, height="46rem"):
    """The panel is a sheet on phones, so it is held inside a box."""
    return adm(f'<div class="ds-contain ds-force" style="height: {height}">{markup}</div>')


# ---------------------------------------------------------- image gallery ----
DEFAULT, SELECTED, GENERATED = gallery("default"), gallery("selected"), gallery("generated")
SPLIT = re.search(r'<div class="adm-more adm-more--split">.*?</div>', part(PAGE + "default", "adm-gallery"), re.S).group(0)
SPLIT_BOX = adm(f'<div style="width: var(--layout-popover-max)">{SPLIT.replace("<button ", "<button {s} ", 1)}</div>')
TILE = re.search(r'<button type="button" class="adm-photo".*?</button>', part(PAGE + "default", "adm-gallery"), re.S).group(0)
TILE_BOX = adm(f'<div style="width: var(--layout-popover-max)">{TILE.replace("<button ", "<button {s} ", 1)}</div>')
GALLERY_CODE = """<section>
  <div class="adm-pair"><h2>3 images</h2><small>The cover shows on the home page</small></div>
  <ul>
    <li class="adm-wide"><button type="button" class="adm-photo" aria-pressed="false" aria-label="Cover Image 1, …">
      <img src="…" alt="…"><span><span class="adm-flag adm-white">Cover</span></span></button></li>
    <li><button type="button" class="adm-photo" aria-pressed="false" aria-label="Image 4, … — Generated">
      <img src="…" alt="…"><span><span class="adm-flag adm-made">Generated</span></span></button></li>
    <li><div class="adm-more adm-more--split"><button type="button">Upload</button><button type="button">Generate</button></div></li>
    <!-- without image generation: <li><button type="button" class="adm-more">Add more</button></li> -->
  </ul>
</section>"""

image_gallery = {
    "slug": "image-gallery",
    "name": "Image gallery",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "An event's photos: the cover first and larger, problems and generated pictures flagged on the picture, and a tile to add more.",
    "native": "<code>&lt;ul&gt;</code> of toggle buttons",
    "overview": '<p>Use on an event\'s Images tab. Picking a photo opens its <a href="image-details.html">details</a>. With image generation '
                'set up, the last tile offers “Upload” over “Generate”, the heading has “Generate” before “Upload images”, and the Upload images '
                'dialog links “No photo? Generate one”. Each opens the <a href="generate-image-panel.html">generate image panel</a> (L2-364). '
                'Without it, the last tile is one “Add more” button.</p>',
    "anatomy": {"figure": DEFAULT, "parts": [("Count", "How many images."), ("Cover", "First and wide, flagged."), ("Photo", "A button; pressed when picked."),
                                             ("Flag", "“No alt” in red. “Generated” in the accent colour on a picture a model made."),
                                             ("Upload and Generate", "A dashed tile of two buttons: one opens the upload dialog, the other the generate dialog.")]},
    "variants": [{"html": DEFAULT, "caption": "Three images.", "code": GALLERY_CODE}, {"title": "One picked", "html": SELECTED,
                  "caption": "The picked photo has an accent ring and a tick."},
                 {"title": "A generated picture", "html": GENERATED,
                  "caption": "The fourth picture was generated, so it carries “Generated”. The chip stays whoever made it: an admin here, or the command line."}],
    "sizes": {"na": "Tiles follow the grid: two columns on phones, three from 768px."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS], "rows": [("Photo", TILE_BOX), ("Upload, in the split tile", SPLIT_BOX)]},
    "responsive": ["Two columns below 768px, three above; the cover spans two.", "From 992px the details panel sits beside the grid.",
                   "The split tile keeps the photo’s 4:3 shape at every width; each half is at least 44px tall.",
                   "Below 576px “Generate” and “Upload images” share the width under the heading; from 576px they sit beside it."],
    "theming": "Flags on photos use the surface colour so they read on any picture.",
    "themes": DEFAULT,
    "a11y": a11y("Toggle buttons in a list, with <code>aria-pressed</code>.", "Each name gives the number and the alt text; problems lead the name: “No alt Image 3”.",
                 [TEXT, MUTED, RING_PAGE, ("Flag on photo", "--color-fg-default", "--color-bg-surface", 4.5),
                  ("“Generated” on photo", "--color-fg-accent", "--color-bg-surface", 4.5)], keys=BUTTON_KEYS, focus=RING),
    "content": ["Count line: “3 images”.", "“The cover shows on the home page”.",
                "“Generated” marks a picture a model made. Its name ends “— Generated”, so the chip is heard as well as seen.",
                "The split tile reads “Upload” and “Generate”. An event with no images offers “Upload images” and “Generate one”."],
    "dos": [
        (DEFAULT, "Flag a missing description on the photo.", DEFAULT.replace("No alt</span>", "</span>"), "A red pill with no words explains nothing."),
        (DEFAULT, "Keep the cover first and large.", DEFAULT.replace('class="adm-wide"', 'class=""'), "Nothing shows which photo families see first."),
    ],
    "code": GALLERY_CODE,
    "classes": [(".adm-gallery", "Grid and details column."), (".adm-photo", "A photo button."), (".adm-wide", "The cover's cell."),
                (".adm-more", "Add more."), (".adm-more--split", "Two buttons in the tile: Upload over Generate."),
                (".adm-flag.adm-made", "The “Generated” chip, also used in the hero library."), (".adm-tick", "Picked mark.")],
    "sources": [PAGE + s for s in ("default", "selected", "cover", "missing", "empty", "generated")],
}

# ---------------------------------------------------------- image details ----
PANEL = part(PAGE + "selected", "adm-details")
EDITING = part(PAGE + "editing", "adm-details")
MADE = part(PAGE + "generated", "adm-details")
DETAILS_CODE = """<aside class="adm-details" aria-labelledby="details-title">
  <div class="adm-pair"><h2 id="details-title">Image details</h2><button class="btn btn--ghost btn--icon" aria-label="Close details">…</button></div>
  <div class="adm-crops"><figure>…<figcaption>Wide screens</figcaption></figure><figure>…<figcaption>Phone</figcaption></figure></div>
  <div class="field"><label class="section-label" for="alt">Alt text</label><textarea id="alt" class="textarea" maxlength="140"></textarea></div>
  <button class="btn btn--primary btn--block">Save alt text</button>
  <dl><dt>Size</dt><dd>…</dd><dt>Uploaded</dt><dd>…</dd></dl>   <!-- “Generated” replaces “Uploaded” for a generated picture -->
  <div class="adm-madewith"><b>…Made with Nano Banana</b>      <!-- only for a generated picture -->
    <p>Families see it labelled “Illustration”.</p><p class="text-muted">Prompt: …</p></div>
  <button class="btn btn--block">Make cover</button><button class="btn btn--ghost btn--block adm-remove">Delete image</button>
</aside>"""

image_details = {
    "slug": "image-details",
    "name": "Image details",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "One photo's crops, alt text, facts and actions.",
    "native": "<code>&lt;aside&gt;</code>",
    "overview": "<p>A bottom sheet on phones, a centred panel on tablets and a sticky column from 992px.</p>",
    "anatomy": {"figure": details(PANEL), "parts": [("Heading and Close", "“Image details”."), ("Crops", "Wide and phone."),
                                                    ("Alt text", "140 characters, with a count."), ("Facts", "Size and uploader."),
                                                    ("Made with", "Only on a generated picture: the model, what families are told, and the prompt."),
                                                    ("Actions", "Make cover, then Delete image in red.")]},
    "variants": [{"html": details(PANEL), "caption": "Nothing changed yet, so Save is disabled.", "code": DETAILS_CODE},
                 {"title": "Editing", "html": details(EDITING)},
                 {"title": "A generated picture", "html": details(MADE, "56rem"),
                  "caption": "“Generated” replaces “Uploaded”, and a box says which model made it, what families see and the prompt the admin wrote."}],
    "sizes": {"na": "Follows the viewport."},
    "states": {"na": "The panel is a container; its fields and buttons have their own states."},
    "responsive": ["Below 768px: bottom sheet over a backdrop.", "From 768px: centred.", "From 992px: beside the gallery, no backdrop."],
    "theming": "Surface with a hairline; the backdrop uses <code>--color-bg-backdrop</code>. The “Made with” box is <code>--color-bg-subtle</code> with its heading in the accent colour.",
    "themes": details(PANEL),
    "a11y": a11y("A complementary region named “Image details”. While it covers the page, the rest is inert.",
                 "Close is named “Close details”. The alt field is described by its count.",
                 [ON_SURFACE, MUTED_SURFACE, ("Delete text", "--color-danger-fg", "--color-bg-surface", 4.5),
                  ("“Made with” heading", "--color-fg-accent", "--color-bg-subtle", 4.5), ("Prompt", "--color-fg-muted", "--color-bg-subtle", 4.5)],
                 keys=BUTTON_KEYS + [("<kbd>Esc</kbd>", "Closes the panel.")], focus=RING),
    "content": ["“45 / 140 · read aloud by screen readers”.", "“Make cover”, “Delete image”.",
                "A generated picture reads “Generated”, then who added it and when. Its box reads “Made with Nano Banana”, "
                "“Families see it labelled “Illustration”.” and “Prompt: …” with the admin’s own words.",
                "A generated picture arrives with the model’s sentence as alt text. The admin checks it like any other."],
    "dos": [
        (details(PANEL), "Show both crops before a photo goes live.", details(re.sub(r'<div><p class="section-label">How it crops</p>.*?</figure>\s*</div></div>', "", PANEL, flags=re.S)),
         "Without crops, heads get cut off unseen."),
        (details(PANEL), "Keep Delete last and quiet.", details(PANEL.replace("btn--ghost btn--block adm-remove", "btn--primary btn--block")),
         "A primary Delete invites the wrong press."),
    ],
    "code": DETAILS_CODE,
    "classes": [(".adm-details", "The panel."), (".adm-crops", "Two crop previews."), (".adm-madewith", "How a generated picture was made."),
                (".adm-remove", "Delete, in the danger colour.")],
    "sources": [PAGE + s for s in ("selected", "editing", "invalid", "busy", "failed", "generated")],
}

# ---------------------------------------------------- generate image panel ----
GEN, HERO_GEN = "dialogs/admin-generate-image/", "dialogs/admin-collection-hero/"


def lifted(source):
    """The panel of one mock. A documentation page must not take focus when it opens."""
    return part(source, "adm-generate").replace(" autofocus", "")


def sheet(markup, width="30rem"):
    """The panel lives in a dialog, so a specimen stands on the dialog's surface."""
    return adm(f'<div style="width: min(100%, {width}); padding: var(--space-5); border-radius: var(--radius-xl); '
               f'background: var(--color-bg-surface-raised)">{markup}</div>')


def swap(markup, old, new):
    """Change a specimen for a do/don't, and fail loudly if the mock no longer holds what is being changed."""
    if old not in markup:
        raise SystemExit(f"c_images: {old!r} is not in the specimen")
    return markup.replace(old, new, 1)


DRAFTED, WORKING, OPTIONS, CHANGING = (lifted(GEN + s) for s in ("default", "busy", "results", "changing"))
ONE, DECLINED, LIMIT = (lifted(GEN + s) for s in ("single", "invalid", "error"))
HERO_DRAFTED, HERO_OPTIONS = lifted(HERO_GEN + "generate"), lifted(HERO_GEN + "generate-results")
OPTION = swap(part(GEN + "results", "adm-generate__option", 1), ' aria-pressed="false"', " {s}")
OPTION_BOX = adm(f'<div style="width: 10rem; padding: var(--space-2)">{OPTION}</div>')
PICKED = ("Picked", 'aria-pressed="true"')
OFF = ("Disabled", "disabled")
PANEL_STATES = [
    ("Drafted", DRAFTED, "The prompt is drafted from the event and can be changed. “Generate” is disabled while it is empty."),
    ("Working", WORKING, "The prompt is read-only, two tiles pulse in the shape asked for and the seconds count up. No percentage."),
    ("Options", OPTIONS, "Two options, the first picked and ticked. The change field, the main button and “New options” appear."),
    ("Changing", CHANGING, "Only the picked option is made again; its tile pulses and the other stays. Every control waits."),
    ("One option", ONE, "The model made one picture, so one tile shows and the status says so."),
    ("Declined", DECLINED, "The model would not make it. The alert says what to change, and focus returns to the prompt."),
    ("Error", LIMIT, "Any other failure says why and what to do. Options already shown stay, and nothing is added."),
]


def state_examples():
    """Every state of the panel, one under the other. Ids are numbered here because this markup is not a template."""
    out = '<h3>The panel</h3><p>One state at a time, each lifted from its mock.</p>'
    for n, (title, markup, caption) in enumerate(PANEL_STATES):
        out += (f'<h4>{title}</h4><div class="ds-example"><div class="ds-example__canvas ds-example__canvas--canvas">'
                f'{sheet(markup).replace("{n}", f"state{n}")}</div>'
                f'<div class="ds-example__caption"><span>{caption}</span></div></div>')
    return out


PANEL_CODE = """<div class="adm-generate">
  <div class="field">
    <div class="label-row"><label class="field__label" for="prompt">Describe the image</label><span class="field__counter">4:3</span></div>
    <textarea class="textarea" id="prompt" rows="3" maxlength="1000" aria-describedby="prompt-help">…</textarea>
    <p class="field__help" id="prompt-help">Drafted from the event. Say who’s in it, where, the light and the mood. No logos or real people.</p>
  </div>
  <!-- before any option: <button class="btn btn--accent btn--sm adm-generate__start">…Generate</button> -->
  <!-- declined or failed: <div class="alert alert--danger" role="alert">…</div> -->
  <ul class="adm-generate__options" aria-label="Options">      <!-- add .adm-generate__options--wide for a hero, 21:9 -->
    <li><button type="button" class="adm-generate__option" aria-pressed="true" aria-label="Option 1">
      <img src="…" alt=""><span class="adm-generate__tick">…</span></button></li>
    <li><button type="button" class="adm-generate__option" aria-pressed="false" aria-label="Option 2"><img src="…" alt=""></button></li>
    <!-- while the model works: <button class="adm-generate__option" aria-pressed="false" disabled><span class="adm-generate__pulse"></span></button> -->
  </ul>
  <p class="adm-generate__status"><span role="status">Generating two options…</span><span aria-hidden="true"> 4s</span></p>
  <div class="adm-generate__change">
    <div class="search">…<input class="input input--sm" type="text" aria-label="Change something" placeholder="Change something, e.g. warmer light" maxlength="200"></div>
    <button type="button" class="btn btn--sm">Apply</button>
  </div>
  <div class="adm-generate__actions">
    <button type="button" class="btn btn--primary btn--sm">Add to event</button>
    <button type="button" class="btn btn--ghost btn--sm">…New options</button>
  </div>
  <p class="adm-generate__note">Made by Nano Banana (Gemini 2.5 Flash Image) through Oggio’s server. …</p>
</div>"""

generate_image_panel = {
    "slug": "generate-image-panel",
    "name": "Generate image panel",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Describe a picture, get two options from the model, pick one, change it with a short instruction, then use it.",
    "native": "A <code>&lt;textarea&gt;</code>, a list of toggle buttons, a status and an alert, inside a dialog",
    "overview": "<p>Use wherever Oggio Admin takes an image upload, beside the upload: in the “Generate an image” dialog of an event’s "
                "<a href=\"image-gallery.html\">image gallery</a> and in the sheet of the <a href=\"hero-picker.html\">hero picker</a> (L2-363 to L2-365). "
                "The server makes the pictures; the panel only shows them. It is offered only when image generation is set up. "
                "A picture made here is marked “Generated” in Admin and carries the <a href=\"illustration-label.html\">illustration label</a> for families.</p>",
    "anatomy": {
        "figure": sheet(OPTIONS),
        "parts": [("Prompt", "“Describe the image”, drafted from the event or the collection, up to 1,000 characters, with the shape beside the label."),
                  ("Help", "What a good prompt says, and what it must not ask for."),
                  ("Options", "One or two toggle buttons in the shape asked for. The picked one has a ring and a tick."),
                  ("Status", "What to do next, or what the model is doing and for how many seconds."),
                  ("Change", "Up to 200 characters and “Apply”: the picked option is made again from its picture and the instruction."),
                  ("Actions", "The main button uses the picked option. “New options” makes both again from the prompt."),
                  ("Note", "Which model made it, the watermark, and the label families see.")],
    },
    "variants": [
        {"title": "Event, 4:3", "html": sheet(OPTIONS), "code": PANEL_CODE,
         "caption": "For an event’s gallery. The main button reads “Add to event” and the note names Nano Banana and the event’s page."},
        {"title": "Hero, 21:9", "html": sheet(HERO_OPTIONS),
         "caption": "For a collection’s hero. The main button reads “Use as hero” and the note names Nano Banana Pro and the collection’s page."},
        {"title": "Hero, drafted", "html": sheet(HERO_DRAFTED),
         "caption": "Before the first request there are no tiles: the prompt, “Generate” and the note."},
    ],
    "sizes": {"na": "One size. The panel fills the dialog’s width and its small buttons are 44px tall."},
    "states": {"note": "An option tile, forced with <code>data-state</code> and the real attributes. A tile is disabled while the model works.",
               "columns": [DEF, HOVER, FOCUS, PICKED, OFF], "rows": [("Option", OPTION_BOX)], "extra": state_examples()},
    "responsive": ["The panel has no breakpoints of its own. It is one column in a dialog: a bottom sheet below 768px, centred from 768px.",
                   "The two tiles share the width at every size and keep their shape: 4:3 for an event, 21:9 for a hero.",
                   "The change field shrinks beside “Apply”, and its placeholder is cut off before the button wraps.",
                   "The main button and “New options” wrap onto two lines when they do not fit."],
    "theming": "A waiting tile is <code>--color-bg-subtle</code> with a pulse of <code>--color-bg-subtle-hover</code>. The picked ring is the brand accent "
               "over a gap of the sheet’s own surface, so it reads on any picture in both themes. The refusal and the error use the danger pair.",
    "themes": sheet(OPTIONS),
    "a11y": a11y("A set of form controls inside a <a href=\"dialog.html\">dialog</a>. The options are a list named “Options” of toggle buttons "
                 "with <code>aria-pressed</code>; exactly one is pressed once options show. The status is <code>role=\"status\"</code> (polite) "
                 "and a refusal or an error is <code>role=\"alert\"</code>.",
                 "Each tile is named “Option 1” or “Option 2” and its picture is decorative (<code>alt=\"\"</code>). The change field is named "
                 "“Change something”. The prompt is described by its help. The status is announced once: the counting seconds sit beside the "
                 "live region with <code>aria-hidden=\"true\"</code>, so a screen reader hears “Generating two options…” and not every second.",
                 [("Text in the sheet", "--color-fg-default", "--color-bg-surface-raised", 4.5),
                  ("Status and note", "--color-fg-muted", "--color-bg-surface-raised", 4.5),
                  ("Picked ring", "--color-brand-accent", "--color-bg-surface-raised", 3),
                  ("Tick", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5),
                  ("Refusal and error", "--color-danger-fg", "--color-danger-bg", 4.5)],
                 keys=BUTTON_KEYS + [("<kbd>Enter</kbd> in “Change something”", "Applies the instruction to the picked option."),
                                     ("<kbd>Esc</kbd>", "Closes the dialog. Nothing is added.")],
                 focus=RING + " When options arrive, focus moves to the first option. After a change it moves to the changed option. "
                       "After a refusal, or a failure that leaves no options, it moves to the prompt.",
                 motion="Waiting tiles pulse over <code>--duration-pulse</code>. With reduced motion the tiles do not pulse or scale; "
                        "the status text still says what is happening.",
                 touch="A tile is at least 58px tall on a 320px screen. Buttons are 44px tall with 8px between them."),
    "content": ["The label is “Describe the image” with “4:3” or “21:9” beside it. The help reads “Drafted from the event. Say who’s in it, where, "
                "the light and the mood. No logos or real people.”, or the same for “the collection”.",
                "Working: “Generating two options… 4s” and “Changing option 2… 3s”. Count seconds from the request. Never show a percentage or a usual duration.",
                "Ready: “Pick one. You can change it with a short instruction before using it.” With one picture: “One option came back. …”.",
                "Declined: “Nano Banana wouldn’t make this one” and “The prompt may ask for a logo or a real person. Describe the scene instead, then try again.”",
                "Errors say why and what to do: “You can generate 3 times a minute. Try again in 42 seconds.”, “You’ve reached today’s limit of 40. "
                "Try again tomorrow.”, “These options have expired. Generate again.” or “Couldn’t generate an image. Try again.”",
                "The main button names where the picture goes: “Add to event” or “Use as hero”.",
                "The note ends “…and are marked “Illustration” on the event’s page.”, or “the collection’s page” for a hero."],
    "dos": [
        (sheet(WORKING), "Say what the model is doing and count the seconds.",
         sheet(swap(swap(WORKING, "Generating two options…", "Generating…"), '<span aria-hidden="true"> 4s</span>', '<span aria-hidden="true"> 40%</span>')),
         "The model reports no progress, so a percentage is made up."),
        (sheet(DECLINED), "Say what in the prompt to change.",
         sheet(swap(swap(DECLINED, "Nano Banana wouldn’t make this one", "Something went wrong"),
                    "<p>The prompt may ask for a logo or a real person. Describe the scene instead, then try again.</p>", "<p>Please try again.</p>")),
         "The same prompt will be declined again, and the admin cannot tell why."),
    ],
    "code": PANEL_CODE,
    "classes": [(".adm-generate", "The panel: one column with 16px between its parts."), (".adm-generate__start", "“Generate”, before any option."),
                (".adm-generate__options", "The list of tiles, two columns."), (".adm-generate__options--wide", "21:9 tiles for a hero."),
                (".adm-generate__option", "One tile. <code>aria-pressed=\"true\"</code> rings it."), (".adm-generate__pulse", "A waiting tile’s pulse."),
                (".adm-generate__tick", "The tick on the picked tile."), (".adm-generate__status", "The status line."),
                (".adm-generate__change", "The change field with “Apply”."), (".adm-generate__actions", "The main button and “New options”."),
                (".adm-generate__note", "The note under a rule.")],
    "sources": [GEN + s for s in ("default", "busy", "results", "changing", "single", "invalid", "error")]
               + [HERO_GEN + "generate", HERO_GEN + "generate-results"],
    "drift": "the design’s working line added “usually 5–10 seconds” and its refusal added that nothing was charged; "
             "both were left out by decision. Event tiles are 4:3 and hero tiles 21:9.",
}

COMPONENTS = [image_gallery, image_details, generate_image_panel]
