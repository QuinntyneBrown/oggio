"""Components extracted from the event image mocks. Specimens are lifted from the built mocks."""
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


def details(markup):
    """The panel is a sheet on phones, so it is held inside a box."""
    return adm(f'<div class="ds-contain ds-force" style="height: 46rem">{markup}</div>')


# ---------------------------------------------------------- image gallery ----
DEFAULT, SELECTED = gallery("default"), gallery("selected")
TILE = re.search(r'<button type="button" class="adm-photo".*?</button>', part(PAGE + "default", "adm-gallery"), re.S).group(0)
TILE_BOX = adm(f'<div style="width: var(--layout-popover-max)">{TILE.replace("<button ", "<button {s} ", 1)}</div>')
GALLERY_CODE = """<section>
  <div class="adm-pair"><h2>3 images</h2><small>The cover shows on the home page</small></div>
  <ul>
    <li class="adm-wide"><button type="button" class="adm-photo" aria-pressed="false" aria-label="Cover Image 1, …">
      <img src="…" alt="…"><span><span class="adm-flag adm-white">Cover</span></span></button></li>
    <li><button type="button" class="adm-more">Add more</button></li>
  </ul>
</section>"""

image_gallery = {
    "slug": "image-gallery",
    "name": "Image gallery",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "An event's photos: the cover first and larger, problems flagged on the picture, and a tile to add more.",
    "native": "<code>&lt;ul&gt;</code> of toggle buttons",
    "overview": '<p>Use on an event\'s Images tab. Picking a photo opens its <a href="image-details.html">details</a>.</p>',
    "anatomy": {"figure": DEFAULT, "parts": [("Count", "How many images."), ("Cover", "First and wide, flagged."), ("Photo", "A button; pressed when picked."),
                                             ("Flag", "“No alt” in red."), ("Add more", "A dashed tile that opens the upload dialog.")]},
    "variants": [{"html": DEFAULT, "caption": "Three images.", "code": GALLERY_CODE}, {"title": "One picked", "html": SELECTED,
                  "caption": "The picked photo has an accent ring and a tick."}],
    "sizes": {"na": "Tiles follow the grid: two columns on phones, three from 768px."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS], "rows": [("Photo", TILE_BOX)]},
    "responsive": ["Two columns below 768px, three above; the cover spans two.", "From 992px the details panel sits beside the grid."],
    "theming": "Flags on photos use the surface colour so they read on any picture.",
    "themes": DEFAULT,
    "a11y": a11y("Toggle buttons in a list, with <code>aria-pressed</code>.", "Each name gives the number and the alt text; problems lead the name: “No alt Image 3”.",
                 [TEXT, MUTED, RING_PAGE, ("Flag on photo", "--color-fg-default", "--color-bg-surface", 4.5)], keys=BUTTON_KEYS, focus=RING),
    "content": ["Count line: “3 images”.", "“The cover shows on the home page”."],
    "dos": [
        (DEFAULT, "Flag a missing description on the photo.", DEFAULT.replace("No alt</span>", "</span>"), "A red pill with no words explains nothing."),
        (DEFAULT, "Keep the cover first and large.", DEFAULT.replace('class="adm-wide"', 'class=""'), "Nothing shows which photo families see first."),
    ],
    "code": GALLERY_CODE,
    "classes": [(".adm-gallery", "Grid and details column."), (".adm-photo", "A photo button."), (".adm-wide", "The cover's cell."),
                (".adm-more", "Add more."), (".adm-tick", "Picked mark.")],
    "sources": [PAGE + s for s in ("default", "selected", "cover", "missing", "empty")],
}

# ---------------------------------------------------------- image details ----
PANEL = part(PAGE + "selected", "adm-details")
EDITING = part(PAGE + "editing", "adm-details")
DETAILS_CODE = """<aside class="adm-details" aria-labelledby="details-title">
  <div class="adm-pair"><h2 id="details-title">Image details</h2><button class="btn btn--ghost btn--icon" aria-label="Close details">…</button></div>
  <div class="adm-crops"><figure>…<figcaption>Wide screens</figcaption></figure><figure>…<figcaption>Phone</figcaption></figure></div>
  <div class="field"><label class="section-label" for="alt">Alt text</label><textarea id="alt" class="textarea" maxlength="140"></textarea></div>
  <button class="btn btn--primary btn--block">Save alt text</button>
  <dl>…</dl>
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
                                                    ("Actions", "Make cover, then Delete image in red.")]},
    "variants": [{"html": details(PANEL), "caption": "Nothing changed yet, so Save is disabled.", "code": DETAILS_CODE},
                 {"title": "Editing", "html": details(EDITING)}],
    "sizes": {"na": "Follows the viewport."},
    "states": {"na": "The panel is a container; its fields and buttons have their own states."},
    "responsive": ["Below 768px: bottom sheet over a backdrop.", "From 768px: centred.", "From 992px: beside the gallery, no backdrop."],
    "theming": "Surface with a hairline; the backdrop uses <code>--color-bg-backdrop</code>.",
    "themes": details(PANEL),
    "a11y": a11y("A complementary region named “Image details”. While it covers the page, the rest is inert.",
                 "Close is named “Close details”. The alt field is described by its count.",
                 [ON_SURFACE, MUTED_SURFACE, ("Delete text", "--color-danger-fg", "--color-bg-surface", 4.5)],
                 keys=BUTTON_KEYS + [("<kbd>Esc</kbd>", "Closes the panel.")], focus=RING),
    "content": ["“45 / 140 · read aloud by screen readers”.", "“Make cover”, “Delete image”."],
    "dos": [
        (details(PANEL), "Show both crops before a photo goes live.", details(re.sub(r'<div><p class="section-label">How it crops</p>.*?</figure>\s*</div></div>', "", PANEL, flags=re.S)),
         "Without crops, heads get cut off unseen."),
        (details(PANEL), "Keep Delete last and quiet.", details(PANEL.replace("btn--ghost btn--block adm-remove", "btn--primary btn--block")),
         "A primary Delete invites the wrong press."),
    ],
    "code": DETAILS_CODE,
    "classes": [(".adm-details", "The panel."), (".adm-crops", "Two crop previews."), (".adm-remove", "Delete, in the danger colour.")],
    "sources": [PAGE + s for s in ("selected", "editing", "invalid", "busy", "failed")],
}

COMPONENTS = [image_gallery, image_details]
