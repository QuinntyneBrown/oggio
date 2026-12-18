"""Components extracted from the event page (L1-034, L2-293 to L2-304): the photo gallery, the fact list, the status banner,
the phone action bar, the side panels and the share sheet.

Every specimen is lifted from a built mock with mockparts.part(), so these pages show the mocks' own markup.
"""
import re

from mockparts import part

DEF = ("Default", "")
HOVER = ("Hover", 'data-state="hover"')
FOCUS = ("Focus", 'data-state="focus"')
DISABLED = ("Disabled", "disabled")
RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."
TAB = ("<kbd>Tab</kbd> / <kbd>Shift</kbd>+<kbd>Tab</kbd>", "Moves focus in DOM order.")
LINK_KEYS = [TAB, ("<kbd>Enter</kbd>", "Follows the link.")]
TEXT = ("Text on page", "--color-fg-default", "--color-bg-canvas", 4.5)
MUTED = ("Muted text on page", "--color-fg-muted", "--color-bg-canvas", 4.5)
ON_SURFACE = ("Text on surface", "--color-fg-default", "--color-bg-surface", 4.5)
MUTED_SURFACE = ("Muted text on surface", "--color-fg-muted", "--color-bg-surface", 4.5)
RING_PAGE = ("Focus ring on page", "--color-focus-ring", "--color-bg-canvas", 3)
PAGE = "pages/event/default"


def block(markup, width=""):
    return f'<div class="ds-block ds-force"{f" style=\"max-width: {width}\"" if width else ""}>{markup}</div>'


def a11y(role, labelling, contrast, keys=(), focus="Nothing here takes focus; controls placed inside keep their own focus ring.",
         motion="No motion of its own.", touch="Not a target of its own; controls placed inside keep their own target size."):
    return {"role": role, "keys": list(keys), "focus": focus, "labelling": labelling, "contrast": contrast, "motion": motion, "touch": touch}


# ---------------------------------------------------------- photo gallery ----
GALLERY = part(PAGE, "photo-gallery")
GALLERY_ONE = part("pages/event/one-photo", "photo-gallery")
GALLERY_MUTED = part("pages/event/past", "photo-gallery")
GALLERY_LOADING = part("pages/event/loading", "photo-gallery")
GALLERY_MADE = part("pages/event/illustration", "photo-gallery")
THUMB = part(PAGE, "photo-gallery__thumb", 1).replace('<button class="photo-gallery__thumb"', '<button class="photo-gallery__thumb" {s}', 1)
THUMB_ON = part(PAGE, "photo-gallery__thumb", 0).replace('<button class="photo-gallery__thumb"', '<button class="photo-gallery__thumb" {s}', 1)
GALLERY_CODE = """<div class="photo-gallery">
  <div class="photo-gallery__frame">
    <img class="photo-gallery__main" src="…" alt="A low table set with an open picture book, paintbrushes and two small stools">
    <!-- a generated photo: <span class="illustration-label photo-gallery__label"><span class="visually-hidden">, </span>Illustration</span> -->
  </div>
  <ul class="photo-gallery__thumbs" aria-label="Photos">
    <li><button class="photo-gallery__thumb" type="button" aria-pressed="true" aria-label="Photo 1: A low table set with…"><img src="…" alt=""></button></li>
    <li><button class="photo-gallery__thumb" type="button" aria-pressed="false" aria-label="Photo 2: A soft play corner…"><img src="…" alt=""></button></li>
  </ul>
</div>"""

photo_gallery = {
    "slug": "photo-gallery",
    "name": "Photo gallery",
    "group": "Oggio",
    "lead": "An event’s photos on its page: the cover at 16:10 and, with more than one, a row of thumbnails that choose which shows.",
    "native": "<code>&lt;img&gt;</code> and <code>&lt;button aria-pressed&gt;</code>",
    "overview": "<p>Use once, at the top of an event page (L2-294). It shows only photos that Oggio hosts and that have alt text. One photo has no "
                "thumbnails. With no photo the gallery is left out and the <a href=\"fact-list.html\">facts</a> take the full width: there is no "
                "placeholder. A photo that was generated carries the <a href=\"illustration-label.html\">illustration label</a> at its top left (L2-367). "
                "For a photo on a card, use the <a href=\"event-card.html\">event card</a>.</p>",
    "anatomy": {
        "figure": block(GALLERY, "32rem"),
        "callouts": [(50, 40), (9, 92), (28, 92)],
        "parts": [("Cover", "The chosen photo at 16:10 with 28px corners. Its <code>alt</code> is the photo’s own alt text."),
                  ("Chosen thumbnail", "96 by 64px, ringed in the brand accent, <code>aria-pressed=\"true\"</code>."),
                  ("Other thumbnails", "The same size at 70% opacity until hovered or chosen.")],
    },
    "variants": [
        {"html": block(GALLERY, "32rem"), "caption": "More than one photo: thumbnails below the cover.", "code": GALLERY_CODE},
        {"title": "One photo", "html": block(GALLERY_ONE, "32rem"), "caption": "No thumbnails."},
        {"title": "A generated photo", "html": block(GALLERY_MADE, "32rem"),
         "caption": "The cover was generated, so it carries “Illustration”. The label follows the photo that shows, not the gallery."},
        {"title": "Muted", "html": block(GALLERY_MUTED, "32rem"), "caption": "A finished or cancelled event: the photos lose their colour (L2-298)."},
        {"title": "Loading", "html": block(GALLERY_LOADING, "32rem"), "caption": "A placeholder with the cover’s ratio, so nothing moves when it arrives."},
    ],
    "sizes": {"na": "One size. The cover fills its column: seven of twelve from LG, the full width below. Thumbnails are always 96 by 64px."},
    "states": {"note": "Forced with <code>data-state</code>. A thumbnail has no disabled state: a photo that cannot show is not listed.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Thumbnail", THUMB), ("Chosen thumbnail", THUMB_ON)]},
    "responsive": ["The cover keeps 16:10 at every width.", "The row of thumbnails scrolls sideways when it is wider than the cover; the page never does.",
                   "From LG the gallery sits beside the facts. Below LG it comes first, above the title."],
    "theming": "The ring is <code>--color-brand-accent</code> over a 2px gap of <code>--color-bg-canvas</code>, so it reads on any photo in both themes.",
    "a11y": a11y("An image, and a list of toggle buttons that choose it. Not a carousel: nothing moves on its own.",
                 "The cover carries the photo’s alt text. Each thumbnail is named “Photo {n}: {alt}” and its own image is decorative (<code>alt=\"\"</code>), "
                 "so the text is heard once. <code>aria-pressed</code> says which shows. The list is named “Photos”. "
                 "On a generated photo the label is read once, straight after the alt text.",
                 [("Ring on page", "--color-brand-accent", "--color-bg-canvas", 3), RING_PAGE],
                 keys=[TAB, ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Shows that photo as the cover.")], focus=RING,
                 motion="Thumbnail opacity changes over <code>--duration-fast</code>. The cover swaps without a fade. Reduced motion removes the transition (L2-302).",
                 touch="Each thumbnail is 96 by 64px with 12px between them."),
    "content": ["Only photos Oggio hosts, each with alt text written in Oggio Admin (L2-116). A picture from another host never shows.",
                "The first photo is the cover an admin chose. It is also the picture in a link preview (L2-299).",
                "Alt text describes the picture, not the event: “A low table set with an open picture book…”."],
    "dos": [
        (block(GALLERY_ONE, "20rem"), "With one photo, show the photo alone.",
         block(GALLERY_ONE[:GALLERY_ONE.rindex("</div>")] + '<ul class="photo-gallery__thumbs"><li><span class="photo-gallery__thumb" aria-hidden="true" style="background: var(--color-bg-subtle)"></span></li></ul></div>', "20rem"),
         "A lone or empty thumbnail is a control that does nothing."),
        (block(GALLERY_MUTED, "20rem"), "Mute the photo and say why in the status banner above.",
         block(GALLERY, "20rem"), "A finished event in full colour looks like one you can still go to."),
    ],
    "code": GALLERY_CODE,
    "classes": [(".photo-gallery", "The block: cover, then thumbnails."), (".photo-gallery__frame", "The cover’s own box, which a label is placed in."),
                (".photo-gallery__main", "The cover, 16:10."), (".photo-gallery__label", "Puts the illustration label 12px from the top left of the cover."),
                (".photo-gallery__thumbs", "The list of thumbnails; scrolls sideways."), (".photo-gallery__thumb", "One thumbnail button. <code>aria-pressed=\"true\"</code> rings it."),
                (".photo-gallery--muted", "Greyscale at 70% for a finished or cancelled event."), (".skeleton--art", "Placeholder for the cover.")],
    "sources": ["pages/event/default", "pages/event/one-photo", "pages/event/past", "pages/event/loading", "pages/event/illustration"],
    "drift": "the design rounds the cover with Tailwind’s rounded-3xl (24px); the mocks use <code>--radius-2xl</code> (28px), the nearest token.",
}

# ------------------------------------------------------ illustration label ----
def changed(markup, old, new):
    """Change a specimen for a do/don't, and fail loudly if the mock no longer holds what is being changed."""
    if old not in markup:
        raise SystemExit(f"c_events: {old!r} is not in the specimen")
    return markup.replace(old, new, 1)


LABEL_ON_HERO = re.sub(r'href="#[^"]+"', 'href="#"', part("pages/collection/illustration", "collection-hero"))
LABEL = changed(part("pages/event/illustration", "illustration-label"), " photo-gallery__label", "")
LABEL_CODE = """<div class="photo-gallery__frame">
  <img class="photo-gallery__main" src="…" alt="A low table set with an open picture book, paintbrushes and two small stools">
  <span class="illustration-label photo-gallery__label"><span class="visually-hidden">, </span>Illustration</span>
</div>

<div class="collection-hero">
  <img class="collection-hero__img" src="…" alt="…" data-focus="bottom">
  <div class="collection-hero__label"><span class="illustration-label"><span class="visually-hidden">, </span>Illustration</span></div>
  <div class="collection-hero__band">…</div>
</div>"""

illustration_label = {
    "slug": "illustration-label",
    "name": "Illustration label",
    "group": "Oggio",
    "lead": "The word “Illustration” on a small solid chip, on a picture that was generated and not photographed.",
    "native": "<code>&lt;span&gt;</code> of text placed over an <code>&lt;img&gt;</code>",
    "overview": "<p>Use on a picture a model made, so a family is never left to take it for a photograph of the event (L2-367). It goes on the main photo "
                "of an event page, in the <a href=\"photo-gallery.html\">photo gallery</a>, and on the hero of a collection page, in the "
                "<a href=\"collection-hero.html\">collection hero</a>. A picture that was uploaded or came from a listing has none. The label is text "
                "over the picture, never drawn into it, so it stays sharp, takes the theme and can be read aloud. In Oggio Admin the same pictures "
                "are marked “Generated” in the <a href=\"image-gallery.html\">image gallery</a>.</p>",
    "anatomy": {
        "figure": block(GALLERY_MADE, "32rem"),
        "callouts": [(34, 14)],
        "parts": [("Chip", "A pill in the surface colour with a light shadow, 12px from the top and left of the picture."),
                  ("Word", "“Illustration”, caption size, semibold, in the default text colour."),
                  ("Hidden comma", "A visually hidden “, ” before the word, so a screen reader pauses between the alt text and the label.")],
    },
    "variants": [
        {"title": "On an event’s photo", "html": block(GALLERY_MADE, "32rem"), "code": LABEL_CODE,
         "caption": "Top left of the cover. The thumbnails are under the photo, so nothing else is in this corner."},
        {"title": "On a collection’s hero", "html": block(LABEL_ON_HERO),
         "caption": "Top left, in line with the page’s content and clear of the band that holds the name and tagline."},
        {"title": "Alone", "html": LABEL, "caption": "The chip itself. Whatever holds the picture places it."},
    ],
    "sizes": {"na": "One size: caption text with 4px above and below and 12px at each side."},
    "states": {"na": "Static. It takes no focus and lets the pointer through, so a tap or a click reaches the picture under it."},
    "responsive": ["On an event’s photo it stays 12px from the top left at every width.",
                   "On a collection’s hero it sits 16px from the top and lines up with the page’s content: the page margin on a phone, the content column on a wide screen.",
                   "It never wraps, and it never moves to make room: the band on a hero grows downward, away from it."],
    "theming": "The chip is <code>--color-bg-surface</code> with <code>--color-fg-default</code> text: a light pill in the light theme and a dark one in the dark theme. "
               "It is solid, not see-through, so the picture behind it never changes its contrast.",
    "themes": block(GALLERY_MADE, "24rem"),
    "a11y": a11y("Plain text that follows the picture in the document. It is not an image, not part of the picture and not hidden from assistive technology.",
                 "A screen reader reads the picture’s alt text, then “Illustration”, once. The label is not repeated in the alt text, in a "
                 "<code>title</code> or on the thumbnails.",
                 [("Label on any picture", "--color-fg-default", "--color-bg-surface", 4.5)],
                 touch="Not a target. It ignores the pointer, and it is kept clear of every control: thumbnails, Share and the band’s text."),
    "content": ["Always the one word “Illustration”. Do not name the model, the prompt or who made the picture: none of that is public.",
                "Only on the event page’s main photo and the collection page’s hero. Cards, carousels and emails carry no label.",
                "It follows the picture, not the page: when a visitor chooses another photo that was uploaded, the label goes."],
    "dos": [
        (block(LABEL_ON_HERO), "Keep it at the top left, clear of the name and tagline.",
         block(changed(LABEL_ON_HERO, 'class="collection-hero__label"', 'class="collection-hero__label" style="align-self: end"')),
         "At the bottom it lies over the count and the name."),
        (block(GALLERY_MADE, "20rem"), "Keep the chip solid.",
         block(changed(GALLERY_MADE, 'class="illustration-label photo-gallery__label"',
                       'class="illustration-label photo-gallery__label" style="background: none; box-shadow: none"'), "20rem"),
         "Text straight on a picture can fall below 4.5:1 wherever the picture is close to the text’s colour."),
    ],
    "code": LABEL_CODE,
    "classes": [(".illustration-label", "The chip and its word."), (".photo-gallery__label", "Places it on an event’s photo."),
                (".collection-hero__label", "Places it on a collection’s hero, in line with the page."),
                (".visually-hidden", "Hides the comma that separates the label from the alt text.")],
    "sources": ["pages/event/illustration", "pages/collection/illustration"],
    "drift": "none. The design drew a white pill with ink text; the surface colour keeps that in the light theme and gives a dark pill in the dark theme.",
}

# -------------------------------------------------------------- fact list ----
FACTS = part(PAGE, "fact-list")
FACTS_BARE = part("pages/event/bare", "fact-list")
FACTS_LONG = part("pages/event/edge", "fact-list")
FACTS_CODE = """<dl class="fact-list">
  <div class="fact-list__row">
    <dt><svg class="icon" aria-hidden="true">…clock…</svg><span class="visually-hidden">When</span></dt>
    <dd>Sat 13 June · 11:00 AM – 11:45 AM</dd>
  </div>
  <div class="fact-list__row">
    <dt><svg class="icon" aria-hidden="true">…map-pin…</svg><span class="visually-hidden">Where</span></dt>
    <dd>Rockcliffe Park branch<span class="fact-list__note">380 Springfield Road, Ottawa</span></dd>
  </div>
</dl>"""

fact_list = {
    "slug": "fact-list",
    "name": "Fact list",
    "group": "Oggio",
    "lead": "What a family needs to decide, at a glance: when, where, ages and price, each led by an icon, with a smaller second line where there is one.",
    "native": "<code>&lt;dl&gt;</code>",
    "overview": "<p>Use on the event page, under the title and summary (L2-294). When, Where and Price always show. Ages, the address and the price note show "
                "only when Oggio holds them: a missing fact leaves no row and no gap. For label-and-value pairs in a settings page, use the "
                "<a href=\"description-list.html\">description list</a>; for the one-line facts on a card, the card’s own meta line.</p>",
    "anatomy": {
        "figure": block(FACTS, "24rem"),
        "callouts": [(4, 10), (40, 10), (40, 44)],
        "parts": [("Icon and term", "A 20px icon in the muted colour. The term (“When”, “Where”, “Ages”, “Price”) is in the <code>&lt;dt&gt;</code>, hidden from sight and read aloud."),
                  ("Value", "Medium weight, in the default colour. Wraps."), ("Second line", "The address or the price note, smaller and muted.")],
    },
    "variants": [
        {"html": block(FACTS, "24rem"), "caption": "Everything Oggio can hold: the address, the age text and a price note.", "code": FACTS_CODE},
        {"title": "Nothing added", "html": block(FACTS_BARE, "24rem"), "caption": "When, Where and Price only. Nothing looks missing."},
        {"title": "Long values", "html": block(FACTS_LONG, "24rem"), "caption": "A long venue, address and note wrap under their own icon."},
    ],
    "sizes": {"na": "One size: 16px values, 14px second lines, 12px between rows."},
    "states": {"na": "Static. The facts are text; the actions under them are buttons with their own states."},
    "responsive": ["One column at every width.", "Values wrap, and break inside a long word, so nothing scrolls sideways at 320px (L2-302)."],
    "theming": "Icons and second lines use <code>--color-fg-muted</code>; values use <code>--color-fg-default</code>. No surface of its own.",
    "a11y": a11y("A description list. Each row is a <code>&lt;div&gt;</code> holding one term and one description.",
                 "The term is real text, hidden with <code>.visually-hidden</code>, so a screen reader hears “When, Sat 13 June…”. The icon is "
                 "<code>aria-hidden</code>. Never put the term in <code>aria-label</code> on the icon alone.",
                 [TEXT, MUTED, ("Icon on page", "--color-fg-muted", "--color-bg-canvas", 3)]),
    "content": ["When: <code>Sat 13 June · 11:00 AM – 11:45 AM</code>, in the event’s own time zone, or <code>· end unlisted</code>.",
                "Price: <code>Free</code>, <code>From $6</code> or <code>Check price</code>.",
                "Ages: the admin’s text, or <code>Ages 3–8</code> from the stored range when it is narrower than 0 to 99.",
                "Order: When, Where, Ages, Price. Never add a row for a fact Oggio does not hold."],
    "dos": [
        (block(FACTS_BARE, "20rem"), "Leave out what Oggio does not hold.",
         block(FACTS_BARE.replace("</dl>", '<div class="fact-list__row"><dd>Ages: not listed</dd></div></dl>'), "20rem"), "“Not listed” reads as a problem with the event."),
        (block(FACTS, "20rem"), "Put the address under the venue, smaller.",
         block(FACTS.replace('<span class="fact-list__note">380 Springfield Road, Ottawa</span>', ", 380 Springfield Road, Ottawa"), "20rem"),
         "Run together, the venue’s name is hard to find."),
    ],
    "code": FACTS_CODE,
    "classes": [(".fact-list", "The list."), (".fact-list__row", "One fact: an icon and term, then the value."), (".fact-list__note", "The smaller second line inside a value.")],
    "sources": ["pages/event/default", "pages/event/bare", "pages/event/edge"],
    "drift": "none.",
}

# ---------------------------------------------------------- status banner ----
SOLD = part("pages/event/sold-out", "status-banner")
CANCELLED = part("pages/event/cancelled", "status-banner")
PAST = part("pages/event/past", "status-banner")
OFF = part("pages/event/sold-out", "event-off")
BANNER_CODE = """<p class="status-banner status-banner--sold" role="status">
  <svg class="icon" aria-hidden="true">…alert-triangle…</svg>
  <span><strong>Sold out for this date.</strong> Next date with places: Sat 27 June · 11:00 AM.</span>
</p>

<!-- and, in place of the main action -->
<span class="event-off">Sold out</span>"""

status_banner = {
    "slug": "status-banner",
    "name": "Status banner",
    "group": "Oggio",
    "lead": "One line above an event page that says the event is sold out, cancelled or finished, and what comes next.",
    "native": "<code>&lt;p role=\"status\"&gt;</code>",
    "overview": "<p>Use above the photo and facts of an event page when its status is not “running as listed” (L2-298). It comes with two other changes: "
                "the main action becomes words that are not a link, and a finished or cancelled event mutes its <a href=\"photo-gallery.html\">photos</a>. "
                "For a problem with something the visitor did, use an <a href=\"alert.html\">alert</a>.</p>",
    "anatomy": {
        "figure": block(SOLD),
        "callouts": [(2, 50), (18, 50), (55, 50)],
        "parts": [("Icon", "Alert triangle, ban or clock. Decorative: the words carry the meaning."), ("Status", "A short sentence in semibold."),
                  ("What next", "The next date with places, when it runs again, or “No new date yet.”")],
    },
    "variants": [
        {"title": "Sold out", "html": block(SOLD), "caption": "The accent wash. Also used when registration has closed.", "code": BANNER_CODE},
        {"title": "Cancelled", "html": block(CANCELLED), "caption": "The danger colours. The title below is struck through."},
        {"title": "Finished", "html": block(PAST), "caption": "Quiet: the paper surface. The page stays for 30 days after the event ends."},
        {"title": "In place of the main action", "html": block(OFF, "24rem"), "caption": "“Sold out” or “No longer running”: a pill of words, not a link and not a disabled button."},
    ],
    "sizes": {"na": "One size: 15px text, 12px and 16px of padding, 16px corners."},
    "states": {"na": "Static. It has no close button: the status holds for as long as the page shows."},
    "responsive": ["Full width of the page at every size.", "The sentence wraps under itself; the icon stays on the first line."],
    "theming": "Sold out uses <code>--color-accent-subtle</code>, cancelled the danger background and text, finished <code>--color-bg-subtle</code>. All three pass in both themes.",
    "themes": block(SOLD + '<div style="height: var(--space-2)"></div>' + CANCELLED + '<div style="height: var(--space-2)"></div>' + PAST),
    "a11y": a11y("<code>role=\"status\"</code>: announced politely when the page opens.",
                 "The icon is <code>aria-hidden</code>. The status is said in words and never by colour alone. The words that replace the main action are plain "
                 "text, so nothing in the tab order pretends to be a link.",
                 [("Text on the accent wash", "--color-fg-default", "--color-accent-subtle", 4.5), ("Text on the danger wash", "--color-danger-fg", "--color-danger-bg", 4.5),
                  ("Text on paper", "--color-fg-default", "--color-bg-subtle", 4.5), ("Replacement words on paper", "--color-fg-muted", "--color-bg-subtle", 4.5)]),
    "content": ["Sold out: “Sold out for this date.” then “Next date with places: {date}.” when there is one.",
                "Cancelled: “Cancelled by the organiser.” then “It runs again {date}.” or “No new date yet.”",
                "Finished: “This one has finished.” with the same second sentence.",
                "Dates read <code>Sat 27 June · 11:00 AM</code>. One banner at a time: cancelled wins over sold out, finished wins over both."],
    "dos": [
        (block(SOLD), "Say what the family can do next.", block(SOLD.replace(" Next date with places: Sat 27 June · 11:00 AM.", "")), "A dead end, when another date is listed lower on the page."),
        (block(OFF, "20rem"), "Replace the main action with words.",
         block('<button class="btn btn--accent btn--lg btn--block" type="button" disabled>Book on the organiser’s site</button>', "20rem"),
         "A greyed-out Book button does not say why it is off."),
    ],
    "code": BANNER_CODE,
    "classes": [(".status-banner", "The banner; finished by default."), (".status-banner--sold", "Sold out: the accent wash."),
                (".status-banner--cancelled", "Cancelled: the danger colours."), (".event-off", "The words that replace the main action."),
                (".event-title--off", "Strikes the title through when cancelled.")],
    "sources": ["pages/event/sold-out", "pages/event/cancelled", "pages/event/past"],
    "drift": "none.",
}

# ------------------------------------------------------------- action bar ----
BAR = part("pages/event/phone", "action-bar")
BAR_OFF = part("pages/event/sold-out", "action-bar")
BAR_SHARE = part("pages/event/phone", "action-bar__share").replace('<button class="action-bar__share"', '<button class="action-bar__share" {s}', 1)
BAR_CODE = """<div class="action-bar">
  <button class="action-bar__share" type="button" aria-label="Share this event"><svg class="icon" aria-hidden="true">…share…</svg></button>
  <a class="btn btn--accent btn--lg btn--block" href="https://…" target="_blank" rel="noopener noreferrer">
    See it on the organiser’s site<svg class="icon" aria-hidden="true">…</svg><span class="visually-hidden"> (opens in a new tab)</span>
  </a>
</div>"""


def bar(markup):
    """The bar is fixed to the viewport in the product. A specimen holds it in place."""
    held = markup.replace('<div class="action-bar"', '<div class="action-bar" style="position: static; display: flex"', 1)
    return f'<div class="ds-block ds-force" style="max-width: 24rem">{held}</div>'


action_bar = {
    "slug": "action-bar",
    "name": "Action bar",
    "group": "Oggio",
    "lead": "On a phone, the event page’s main action and Share, fixed to the bottom of the screen.",
    "native": "<code>&lt;div&gt;</code> holding a <code>&lt;button&gt;</code> and an <code>&lt;a&gt;</code>",
    "overview": "<p>Use below MD on the event page only (L2-295). It keeps the way to the organiser in reach while the family reads. From MD the bar is gone: "
                "the main action sits under the <a href=\"fact-list.html\">facts</a> with Share, Calendar and Directions in a row below it. "
                "An event with no listing has no main action, so it has no bar, and Share stays in the row under the facts.</p>",
    "anatomy": {
        "figure": bar(BAR),
        "callouts": [(9, 50), (58, 50)],
        "parts": [("Share", "A 48px round button named “Share this event”. Opens the <a href=\"share-sheet.html\">share sheet</a>."),
                  ("Main action", "The accent <a href=\"button.html\">button</a>, filling the rest: “See it on the organiser’s site” or “Book on the organiser’s site”.")],
    },
    "variants": [
        {"html": bar(BAR), "caption": "A free event, or one whose price is unknown.", "code": BAR_CODE},
        {"title": "Nothing to book", "html": bar(BAR_OFF), "caption": "Sold out, cancelled or finished: the words replace the link. Share still works."},
    ],
    "sizes": {"na": "One size: 48px controls with 12px of padding above and below, plus the device’s safe area."},
    "states": {"note": "Forced with <code>data-state</code>. The main action is a <a href=\"button.html\">button</a> with its own states.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Share", BAR_SHARE)]},
    "responsive": ["Shown below 768px. Hidden from MD.",
                   "With the family shell it sits directly above the bottom navigation; for a visitor it sits at the bottom of the screen, above the safe area.",
                   "The page’s last content clears the bar, and a control that takes focus is never left under it (L2-302).",
                   "At 320px the label wraps to two lines inside the button."],
    "theming": "The bar is <code>--color-bg-canvas</code> with a hairline above. The Share button is a surface with the control border.",
    "a11y": a11y("A group of two controls at the end of the page’s content. It is not a toolbar and not a landmark.",
                 "The round button has no visible text, so it is named “Share this event” with <code>aria-label</code>. The link says “(opens in a new tab)” in hidden text.",
                 [("Share icon on its surface", "--color-fg-default", "--color-bg-surface", 3), ("Main action", "--color-fg-on-brand-accent", "--color-brand-accent", 4.5), RING_PAGE],
                 keys=[TAB, ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Opens the share sheet from Share."), ("<kbd>Enter</kbd>", "Follows the main action.")],
                 focus=RING + " The bar comes last in the tab order, after the page’s content.",
                 touch="Both controls are 48px tall and 12px apart."),
    "content": ["“Book on the organiser’s site” when the event has a price; “See it on the organiser’s site” when it is free or the price is unknown.",
                "“Sold out” or “No longer running” when there is nothing to book.", "Never more than these two controls. Calendar and Directions stay under the facts."],
    "dos": [
        (bar(BAR), "Keep Share an icon, so the main action has room.",
         bar(BAR.replace('aria-label="Share this event"', "").replace("</svg></button>", "</svg>Share</button>", 1).replace('class="action-bar__share"', 'class="btn"', 1)), "Two labelled controls squeeze the main action onto three lines."),
        (bar(BAR_OFF), "Say why there is nothing to book.", bar(BAR_OFF.replace("Sold out", "")), "An empty pill looks broken."),
    ],
    "code": BAR_CODE,
    "classes": [(".action-bar", "The fixed bar. Hidden from MD."), (".action-bar__share", "The round Share button."),
                (".event-page--bar", "On the page: leaves room so the last content clears the bar.")],
    "sources": ["pages/event/phone", "pages/event/sold-out", "pages/event/member"],
    "drift": "none.",
}

# ------------------------------------------------------------ event panel ----
INVITE = part(PAGE, "event-panel--invite")
FIT = part("pages/event/member", "event-panel--fit")
SCORE = part(PAGE, "event-panel", 1)
ORGANISER = part(PAGE, "event-panel", 2)
PANEL_CODE = """<section class="event-panel" aria-labelledby="organiser">
  <h2 id="organiser">Organiser</h2>
  <p class="event-panel__name">Ottawa Public Library</p>
  <a class="event-section__link" href="https://…" target="_blank" rel="noopener noreferrer">biblioottawalibrary.ca…</a>
</section>

<section class="event-panel event-panel--fit" aria-labelledby="fit">…Why it fits your family…</section>
<section class="event-panel event-panel--invite" aria-labelledby="invite">…Get your picks — free…</section>"""

event_panel = {
    "slug": "event-panel",
    "name": "Event panel",
    "group": "Oggio",
    "lead": "The boxes beside an event’s detail: why it fits a household or the invitation to get picks, the Oggio score, and the organiser.",
    "native": "<code>&lt;section&gt;</code> named by its <code>&lt;h2&gt;</code>",
    "overview": "<p>Use in the side column of the event page (L2-294, L2-296). A household sees “Why it fits your family”; a visitor sees the invitation in its "
                "place, never both. The score panel shows only with a live <a href=\"oggio-score.html\">Oggio score</a>, and the organiser panel only when "
                "Oggio holds a name or a listing. For a plain grey box elsewhere, use a <a href=\"panel.html\">panel</a>.</p>",
    "anatomy": {
        "figure": block(ORGANISER, "22rem"),
        "callouts": [(12, 22), (30, 52), (30, 80)],
        "parts": [("Heading", "An <code>&lt;h2&gt;</code> set small and muted, like a label."), ("Body", "A name, a score or a sentence."),
                  ("Link", "Optional: the listing’s host, opening in a new tab.")],
    },
    "variants": [
        {"title": "Organiser", "html": block(ORGANISER, "22rem"), "caption": "The name and the listing’s host. With no listing, the name alone.", "code": PANEL_CODE},
        {"title": "The Oggio score", "html": block(SCORE, "22rem"), "caption": "The mark, the number, the verdict and where it came from."},
        {"title": "Why it fits", "html": block(FIT, "22rem"), "caption": "A household only: the reason Today would give, and the travel time by its own way of travelling."},
        {"title": "Invitation", "html": block(INVITE, "22rem"), "caption": "A visitor only: the inverse surface, the wordmark and one accent button."},
    ],
    "sizes": {"na": "One size: 24px of padding and 24px corners. A panel fills the side column."},
    "states": {"na": "Static. The link and the button inside keep their own states."},
    "responsive": ["From LG the panels stack in the five-column side region, beside the detail sections.", "Below LG they follow the detail sections at full width, in the same order.",
                   "When the event has no detail sections, the panels sit side by side across the page."],
    "theming": "Plain panels are <code>--color-bg-surface</code> with a hairline. “Why it fits” is <code>--color-accent-subtle</code>. The invitation is "
               "<code>--color-bg-inverse</code> with <code>--color-fg-inverse</code> text, so it turns light on dark in the dark theme.",
    "themes": f'<div class="cluster" style="align-items: flex-start">{block(FIT, "18rem")}{block(INVITE, "18rem")}</div>',
    "a11y": a11y("A region named by its heading with <code>aria-labelledby</code>. The side column is an <code>&lt;aside&gt;</code>.",
                 "Headings are real <code>&lt;h2&gt;</code>s, however small they look. The score is read as a number and a verdict; its mark is decorative.",
                 [ON_SURFACE, MUTED_SURFACE, ("Text on “Why it fits”", "--color-fg-default", "--color-accent-subtle", 4.5),
                  ("Heading on “Why it fits”", "--color-fg-accent", "--color-accent-subtle", 4.5), ("Text on the invitation", "--color-fg-inverse", "--color-bg-inverse", 4.5)],
                 focus="On the invitation the focus ring is <code>--color-fg-inverse</code>, so it shows on the dark surface."),
    "content": ["Invitation, verbatim: “One good thing to do today, picked for your family.” “Tell us who’s coming and what you’ve got on. Each morning we pick from "
                "what’s on nearby.” “Get your picks — free”.",
                "Score: “From {n} reviews and listings: what families say, how well it’s made for children, value, and whether it runs as listed.”",
                "Why it fits: the reason in Today’s words (L2-048). It is never part of the public page and never cached for anyone else.",
                "If the fit cannot be read, or the event does not fit, leave the panel out. Do not show the invitation to a household."],
    "dos": [
        (block(ORGANISER, "18rem"), "Show the host, so a family knows where the link goes.",
         block(ORGANISER.replace("biblioottawalibrary.ca", "Visit website"), "18rem"), "“Visit website” hides the destination."),
        (block(FIT, "18rem"), "Give one reason and one travel time.",
         block(FIT.replace("It starts after Ada’s Ballet.", "It starts after Ada’s Ballet. Leo likes libraries too. Luca is free. It is cheap. It is near the park."), "18rem"),
         "A list of reasons reads as a sales pitch."),
    ],
    "code": PANEL_CODE,
    "classes": [(".event-panel", "A panel on the surface colour."), (".event-panel--fit", "“Why it fits your family”, on the accent wash."),
                (".event-panel--invite", "The visitor’s invitation, on the inverse surface."), (".event-panel__name", "The organiser’s name."),
                (".event-panel__score", "The mark with the number and verdict."), (".event-section__link", "A small link with an arrow, shared with “Open in Maps”.")],
    "sources": ["pages/event/default", "pages/event/member", "pages/event/bare"],
    "drift": "the design’s “sun” wash and ink panel map to Oggio’s accent-subtle and inverse tokens.",
}

# ------------------------------------------------------------ share sheet ----
SHEET = "dialogs/event-share/default"
PREVIEW = part(SHEET, "share-sheet__preview")
LINK = re.search(r'<div class="field">.*?</p>\s*</div>', part(SHEET, "dialog__body"), re.S).group(0)
LINK_COPIED = re.search(r'<div class="field">.*?</p>\s*</div>', part("dialogs/event-share/copied", "dialog__body"), re.S).group(0)
COLLECTION_PREVIEW = part("dialogs/collection-share/default", "share-sheet__preview")
LINK_BLOCKED = re.search(r'<div class="field">.*?</p>\s*</div>', part("dialogs/event-share/blocked", "dialog__body"), re.S).group(0).replace(" autofocus", "")
WAYS = part(SHEET, "share-sheet__ways")
WAY = part(SHEET, "share-sheet__way", 2).replace('<button class="share-sheet__way"', '<button class="share-sheet__way" {s}', 1)
WHOLE = f'<div class="dialog__panel share-sheet" style="animation: none; box-shadow: var(--shadow-2); border-radius: var(--radius-xl)"><div class="dialog__body" style="padding-top: var(--space-5)">{PREVIEW}{LINK}{WAYS}</div></div>'
SHEET_CODE = """<div class="dialog" role="dialog" aria-modal="true" aria-labelledby="dlg-title">
  <div class="dialog__panel share-sheet">
    <div class="dialog__header"><h2 class="dialog__title" id="dlg-title">Share this event</h2>…Close…</div>
    <div class="dialog__body">
      <div class="share-sheet__preview">
        <img src="…" alt="">
        <p class="share-sheet__site">oggio.ca</p>
        <p class="share-sheet__title">Animal tales storytime</p>
        <p class="share-sheet__line">Sat 13 June · Rockcliffe Park branch · Free</p>
      </div>
      <div class="field">
        <label class="field__label" for="event-link">Link</label>
        <div class="share-sheet__link">
          <input class="input" id="event-link" type="text" readonly value="oggio.ca/e/…" aria-describedby="link-help">
          <button class="btn btn--primary btn--sm share-sheet__copy" type="button">Copy</button>
        </div>
        <p class="field__help" id="link-help">Anyone with the link can see this page. They don’t need an account.</p>
      </div>
      <ul class="share-sheet__ways">
        <li><a class="share-sheet__way" href="https://wa.me/?text=…" target="_blank" rel="noopener noreferrer">…WhatsApp</a></li>
        <li><a class="share-sheet__way" href="mailto:?subject=…">…Email</a></li>
        <li><button class="share-sheet__way" type="button">…More</button></li>
      </ul>
    </div>
  </div>
</div>"""

share_sheet = {
    "slug": "share-sheet",
    "name": "Share sheet",
    "group": "Oggio",
    "lead": "The ways to send the link to an event or a collection: a preview of how it will arrive, the link with Copy, and WhatsApp, Email and the device’s own share menu.",
    "native": "<code>role=\"dialog\"</code> on the <a href=\"dialog.html\">dialog</a>",
    "overview": "<p>Opens from Share on the event page and from the <a href=\"action-bar.html\">action bar</a> (L2-297). It is the content of a "
                "<a href=\"dialog.html\">dialog</a>, a bottom sheet below MD and centred from MD, and it has no footer: nothing is submitted. "
                "It shares a public link. To send an event by email from Oggio with a note, a signed-in family uses the Share page (L2-285), "
                "which “Email” opens for them. Share on a <a href=\"collection-page.html\">collection page</a> opens the same sheet, named "
                "“Share this collection” (L2-334).</p>",
    "anatomy": {
        "figure": block(WHOLE, "26rem"),
        "callouts": [(50, 22), (40, 62), (88, 62), (50, 90)],
        "parts": [("Link preview", "The cover at 1.91:1, “oggio.ca”, the title and “{day} · {venue} · {price}”: what a chat app will show."),
                  ("Link", "A read-only field holding the address without <code>https://</code>. It selects itself on focus."),
                  ("Copy", "Puts the full <code>https</code> address on the clipboard."), ("Other ways", "Three tiles: WhatsApp, Email and More.")],
    },
    "variants": [
        {"html": block(WHOLE, "26rem"), "caption": "As it opens.", "code": SHEET_CODE},
        {"title": "Link preview", "html": block(PREVIEW, "22rem"), "caption": "With no cover photo the picture is left out and the three lines stand alone."},
        {"title": "A collection’s preview", "html": block(COLLECTION_PREVIEW, "22rem"), "caption": "From a collection page: its hero, “oggio.ca”, the name and “{tagline} · {n} events”. "
         "There, “Email” is always a <code>mailto:</code> link (L2-334)."},
        {"title": "Copied", "html": block(LINK_COPIED, "22rem"), "caption": "The button reads “Copied” with a check. The sheet then closes and a “Link copied” toast is announced once."},
        {"title": "Clipboard blocked", "html": block(LINK_BLOCKED, "22rem"), "caption": "The sheet stays open, the link is selected and the keys to copy it show under it."},
        {"title": "Other ways", "html": block(WAYS, "22rem"), "caption": "“More” shows only on a device with its own share menu."},
    ],
    "sizes": {"na": "One size: the dialog’s default panel, 512px wide from MD and the full width below."},
    "states": {"note": "Forced with <code>data-state</code>. Copy is a <a href=\"button.html\">button</a> and the link a read-only <a href=\"text-field.html\">text field</a>, each with its own states.",
               "columns": [DEF, HOVER, FOCUS], "rows": [("Tile", WAY)]},
    "responsive": ["Below MD it is a bottom sheet with its content clear of the safe area; from MD it is centred.",
                   "The link is cut with an ellipsis in the field, never wrapped. Copy keeps its width.", "The three tiles share the row equally at every width."],
    "theming": "The preview and the tiles are <code>--color-bg-surface</code> on the dialog’s raised surface. “Copied” uses the success background, text and border.",
    "themes": block(PREVIEW + '<div style="height: var(--space-4)"></div>' + LINK_COPIED, "22rem"),
    "a11y": a11y("A modal dialog named “Share this event”, or “Share this collection” on a collection page. Focus moves into it, <kbd>Tab</kbd> stays inside, and focus returns to the button that opened it (L2-080).",
                 "The field is labelled “Link” and described by the sentence under it. The preview’s picture is decorative. WhatsApp says “(opens in a new tab)” in hidden text. "
                 "“Link copied” is announced once, by the toast. The blocked message is a <code>role=\"alert\"</code> tied to the field.",
                 [("Text on a tile", "--color-fg-default", "--color-bg-surface", 4.5), ("Muted text in the preview", "--color-fg-muted", "--color-bg-surface", 4.5),
                  ("“Copied” on its tint", "--color-success-fg", "--color-success-bg", 4.5), ("Blocked message on the sheet", "--color-danger-fg", "--color-bg-surface-raised", 4.5)],
                 keys=[TAB, ("<kbd>Enter</kbd>, <kbd>Space</kbd>", "Activates Copy, a tile or Close."), ("<kbd>Esc</kbd>", "Closes the sheet.")],
                 focus=RING, motion="The dialog’s own: it slides up below MD and scales in from MD. Reduced motion removes both (L2-081).",
                 touch="Tiles are 80px tall. Copy and Close are 44px."),
    "content": ["Title: “Share this event”. Label: “Link”. Help: “Anyone with the link can see this page. They don’t need an account.”",
                "Blocked: “Press Ctrl+C or ⌘C to copy”. Toast: “Link copied”.",
                "The message sent to WhatsApp or email is “{title} · {day}, {start}” and the address. Nothing about the sender is added.",
                "The preview line is <code>Sat 13 June · Rockcliffe Park branch · Free</code>.",
                "On a collection page the title is “Share this collection”, the preview line “{tagline} · {n} events” and the message “{name} — {tagline}” with the address."],
    "dos": [
        (block(LINK, "20rem"), "Show the address without https://, so more of the words fit.",
         block(LINK.replace('value="oggio.ca/', 'value="https://www.oggio.ca/'), "20rem"), "The scheme uses the space that names the event."),
        (block(WAYS, "20rem"), "Keep to three ways and let “More” reach the rest.",
         block(WAYS.replace("</ul>", '<li><button class="share-sheet__way" type="button">SMS</button></li><li><button class="share-sheet__way" type="button">Signal</button></li></ul>'), "20rem"),
         "A wall of apps, most of which this family does not use."),
    ],
    "code": SHEET_CODE,
    "classes": [(".share-sheet", "On the dialog panel: spacing for a sheet with no footer."), (".share-sheet__preview / __site / __title / __line", "The link preview card."),
                (".share-sheet__link", "The field and Copy on one row."), (".share-sheet__copy / --done", "Copy, and its “Copied” state."),
                (".share-sheet__ways / __way", "The row of tiles and one tile.")],
    "sources": ["dialogs/event-share/default", "dialogs/event-share/copied", "dialogs/event-share/blocked", "dialogs/event-share/member",
                "dialogs/collection-share/default", "dialogs/collection-share/copied", "dialogs/collection-share/blocked"],
    "drift": "none.",
}

# ---- You may also like (L2-318 to L2-324) -------------------------------------------------------------------------------
ROW = part(PAGE, "carousel--similar")
ROW_MEMBER = part("pages/event/member", "carousel--similar")
ROW_FEW = part("pages/event/also-like-few", "carousel--similar")
ROW_LOADING = part("pages/event/also-like-loading", "carousel--similar")
ROW_FAILED = part("pages/event/also-like-error", "carousel--similar")
ONE = '<div style="position: relative; width: var(--carousel-card-similar-sm)">{}</div>'
CARD = part(PAGE, "similar-card")
CARD_ART = part(PAGE, "similar-card", 4)
CARD_LONG = part("pages/event/also-like-long", "similar-card")
HIDE = part("pages/event/member", "similar-card__hide")
ROW_CODE = """<section class="carousel carousel--similar" aria-labelledby="also-like">
  <div class="carousel__head">
    <div><h2 class="carousel__title" id="also-like">You may also like</h2>
      <p class="carousel__note">15 events like this one</p></div>
    <div class="carousel__tools"><span class="carousel__nav">
      <button class="carousel__btn" type="button" aria-label="Scroll back" disabled>…</button>
      <button class="carousel__btn" type="button" aria-label="Scroll on">…</button>
    </span></div>
  </div>
  <ul class="carousel__track"><li><a class="similar-card" href="/e/…">…</a></li></ul>
</section>"""
CARD_CODE = """<a class="similar-card" href="/e/pyjama-storytime-…">
  <span class="similar-card__art"><img src="…" alt=""></span>
  <span class="similar-card__reason">Also at Rockcliffe Park branch</span>
  <span class="similar-card__title">Pyjama storytime</span>
  <span class="similar-card__meta">Wed 17 Jun · Ottawa</span>
  <span class="similar-card__meta">Free · ages 2–6</span>
</a>
<button class="similar-card__hide" type="button" aria-label="Not interested: Pyjama storytime">…</button>"""

similar_events = {
    "slug": "similar-events",
    "name": "Similar events",
    "group": "Oggio",
    "lead": "You may also like: a row of up to fifteen events like the one on the page, best match first.",
    "native": "<code>&lt;section&gt;</code> with a heading and a <code>&lt;ul&gt;</code> that scrolls",
    "overview": '<p>Use once, at the end of an event page. The server picks the events and their order; the row only shows them. It is an '
                '<a href="event-carousel.html">event carousel</a> with larger <a href="similar-card.html">similar event cards</a>, and it '
                "runs to both edges of the page at every width so the next card always peeks in. With fewer than three events, leave the whole section out.</p>",
    "anatomy": {"figure": ROW.replace('class="carousel carousel--similar"', 'class="carousel carousel--similar" style="--carousel-bleed: var(--space-1)"'),
                "callouts": [(34, 8), (34, 15), (80, 4), (2, 45)],
                "parts": [("Title", "Always “You may also like”."), ("Count", "How many events, and “picked for your family” for a household."),
                          ("Scroll buttons", "From 768px. Off at either end, and left out when every card fits."),
                          ("Cards", 'One <a href="similar-card.html">similar event card</a> each.')]},
    "variants": [{"html": ROW, "caption": "A visitor’s row.", "code": ROW_CODE},
                 {"title": "A household", "html": ROW_MEMBER, "caption": "The count says who it is for, and each card can be hidden."},
                 {"title": "Every card fits", "html": ROW_FEW, "caption": "Three is the fewest. No scroll buttons."},
                 {"title": "Loading", "html": ROW_LOADING, "caption": "The heading and five placeholders. The rest of the page does not wait."},
                 {"title": "Couldn’t load", "html": ROW_FAILED, "caption": "One sentence and Try again, in place of the cards."}],
    "sizes": {"na": "One size. Cards are 240px, and 260px from 576px, with 16px between them."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS, DISABLED],
               "rows": [("Scroll button", part(PAGE, "carousel__btn", 1).replace("<button ", "<button {s} ", 1))]},
    "responsive": ["Below 768px there are no scroll buttons. The next card shows at the edge and the row is swiped.",
                   "From 768px the buttons move the row by 80% of its width.", "Only the row scrolls sideways; the page never does."],
    "theming": "The cards sit on the canvas. The message that replaces them sits on <code>--color-bg-subtle</code>.",
    "themes": ROW_FEW,
    "tokens": ["--carousel-card-similar", "--carousel-card-similar-sm", "--carousel-ratio"],
    "a11y": a11y("A <code>section</code> labelled by its title, holding a list. It has <code>aria-busy</code> while it loads, and the placeholders are hidden.",
                 "Scroll buttons are named “Scroll back” and “Scroll on”. The failure is an <code>alert</code>.", [TEXT, MUTED, RING_PAGE],
                 keys=LINK_KEYS + [("<kbd>Enter</kbd>, <kbd>Space</kbd> on a scroll button", "Moves the row by 80% of its width.")],
                 focus=RING + " A card that takes focus scrolls fully into view.",
                 motion="Scroll buttons scroll smoothly, or jump when reduced motion is asked for. Nothing moves by itself.",
                 touch="Scroll buttons are 44 by 44px."),
    "content": ["“15 events like this one”, with the real number.", "A household’s row adds “, picked for your family”. A visitor’s never does.",
                "“We couldn’t load suggestions just now.” says what failed and nothing about why."],
    "dos": [(ROW_FEW, "Show the row from three events.", block(ONE.format(CARD)), "One card is not a row. Leave the section out."),
            (ROW_FAILED, "Say what failed and offer Try again.",
             changed(ROW_FAILED, "We couldn’t load suggestions just now.", "Error 503: the suggestions service timed out."),
             "A cause the family cannot act on. Say what failed and nothing about why.")],
    "code": ROW_CODE,
    "classes": [(".carousel--similar", 'The row, on top of the <a href="event-carousel.html">event carousel</a> classes.'),
                (".carousel__failed", "The message and Try again."), (".skeleton--card", "A placeholder photo.")],
    "sources": [PAGE, "pages/event/member", "pages/event/also-like-few", "pages/event/also-like-loading", "pages/event/also-like-error"],
    "drift": "the design keeps both scroll buttons on at the ends; ours turn off, as on Today.",
}

similar_card = {
    "slug": "similar-card",
    "name": "Similar event card",
    "group": "Oggio",
    "lead": "One event like the one on the page, with a few words on why it is there.",
    "native": "<code>&lt;a&gt;</code>",
    "overview": '<p>Use only in <a href="similar-events.html">Similar events</a>. On Today use the <a href="event-card.html">event card</a>, which leads with '
                "the time and the trip instead of a reason. The whole card opens the event’s page.</p>",
    "anatomy": {"figure": block(ONE.format(CARD + HIDE)), "callouts": [(26, 30), (26, 62), (26, 69), (26, 83), (71, 15)],
                "parts": [("Photo", "4:3. Oggio’s own art when there is none."), ("Reason", "One line in the accent colour."),
                          ("Title", "Two lines at most, and always the height of two."), ("Facts", "Day and place, then price and ages."),
                          ("Not interested", "A household only. Over the photo, outside the link.")]},
    "variants": [{"html": block(ONE.format(CARD)), "caption": "With a photo.", "code": CARD_CODE},
                 {"title": "No photo", "html": block(ONE.format(CARD_ART)), "caption": "Oggio’s art, as on every card."},
                 {"title": "A household", "html": block(ONE.format(CARD + HIDE)), "caption": "“Not interested” sits beside the link, never inside it."},
                 {"title": "Long text", "html": block(ONE.format(CARD_LONG)), "caption": "The reason and facts keep to a line and the title to two."}],
    "sizes": {"na": "The row sets the width: 240px, and 260px from 576px."},
    "states": {"note": "Forced with <code>data-state</code>. The title is underlined on hover.", "columns": [DEF, HOVER, FOCUS],
               "rows": [("Card", ONE.format(CARD.replace("<a ", "<a {s} ", 1))), ("Not interested", HIDE.replace("<button ", "<button {s} ", 1).replace('class="', 'style="position: static" class="', 1))]},
    "responsive": ["The card fills its place in the row. Nothing is dropped on a small screen."],
    "theming": "No surface of its own. “Not interested” uses the surface colour over the photo in both themes.",
    "themes": block(ONE.format(CARD + HIDE)),
    "tokens": ["--carousel-ratio", "--color-fg-accent"],
    "a11y": a11y("One link. The photo is decorative.", "The name is the title, then the reason, day, place, price and ages. “Not interested: {title}” names the button.",
                 [TEXT, MUTED, ("Reason on page", "--color-fg-accent", "--color-bg-canvas", 4.5), RING_PAGE], keys=LINK_KEYS, focus=RING,
                 touch="The card is far larger than 44px. “Not interested” is a 44px target around a 36px circle."),
    "content": ["A reason is three to six words: “Also at Rockcliffe Park branch”, “More books & stories in Ottawa”, “Families love it”.",
                "It never says anything about the household.", "Leave out ages when Oggio does not hold them."],
    "dos": [(block(ONE.format(CARD)), "Say why the event is here in a few words.",
             block(ONE.format(CARD.replace("Also at Rockcliffe Park branch", "Because Ada likes stories"))), "Never name a child. Anyone may be reading."),
            (block(ONE.format(CARD)), "Give the ages only when Oggio holds them.",
             block(ONE.format(changed(CARD, " · ages 2–6", " · ages unknown"))), "A gap in Oggio’s records is not a fact about the event. Leave it out.")],
    "code": CARD_CODE,
    "classes": [(".similar-card", "The card, one link."), (".similar-card__art", "The photo."), (".similar-card__reason", "Why it is here."),
                (".similar-card__title", "The title."), (".similar-card__meta", "A line of facts."), (".similar-card__hide", "“Not interested”.")],
    "sources": [PAGE, "pages/event/member", "pages/event/also-like-long"],
    "drift": "the design leaves out events without a photo; few of Oggio’s have one, so the card draws Oggio’s art.",
}


COMPONENTS = [photo_gallery, illustration_label, fact_list, status_banner, action_bar, event_panel, share_sheet, similar_events, similar_card]
