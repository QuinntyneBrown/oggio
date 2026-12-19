"""Components extracted from the Tags mocks: the tag, the tag field and the tag filter (L2-391 to L2-395).

Every specimen is lifted from a built mock with mockparts.part(). Tags are for staff only, so all three are Oggio Admin components.
"""
import sys
from pathlib import Path

from mockparts import part

sys.path.insert(0, str(Path(__file__).resolve().parent))
from c_imports import BUTTON_KEYS, MUTED_SURFACE, ON_SURFACE, RING, a11y  # noqa: E402

PAGE = "pages/admin-tags/"
SUBTLE = ("Tag text on its chip", "--color-fg-default", "--color-bg-subtle", 4.5)
MARKED = ("Searched-for tag on its chip", "--color-fg-accent", "--color-accent-subtle", 4.5)
LEFT_OUT = ("Left-out tag on its chip", "--color-danger-fg", "--color-danger-bg", 4.5)
COLOURS = ("sand", "sun", "leaf", "sky", "rose", "ink")
TINTS = [(f"{c.title()} tag text on its chip", f"--color-tag-{c}-fg", f"--color-tag-{c}-bg", 4.5) for c in COLOURS]


def adm(markup, width="100%"):
    return f'<div class="adm ds-block ds-force" style="display: block; width: {width}; max-width: 100%">{markup}</div>'


def changed(markup, old, new):
    """Change a specimen for a do/don't, and fail loudly if the mock no longer holds what is being changed."""
    if old not in markup:
        raise SystemExit(f"c_tags: {old!r} is not in the specimen")
    return markup.replace(old, new)


# -------------------------------------------------------------------- tag ----
ROW_TAGS = part(PAGE + "default", "adm-tags", 0)
PLAIN = part(PAGE + "default", "adm-tag", 2)          # a tag in "Popular"
REMOVABLE = part(PAGE + "default", "adm-tag", 0)      # a chosen tag with its remove button
NOT = part(PAGE + "leave-out", "adm-tag--not", 0)
SEARCHED = part(PAGE + "default", "adm-tag--marked", 0)
LIST_3 = part("pages/admin-events/tags", "adm-tags", 0)
COLOURED = " ".join(f'<span class="adm-tag{"" if c == "sand" else " adm-tag--" + c}"><span>{c.title()}</span></span>' for c in COLOURS)
TAG_CODE = """<span class="adm-tags" role="list" aria-label="Tags">
  <span role="listitem"><span class="adm-tag adm-tag--marked"><span>Date Night</span></span></span>
  <span role="listitem"><span class="adm-tag"><span>18+</span></span></span>
  <span class="adm-tags__more" title="Expensive">+1</span>
</span>

<span class="adm-tag"><span>Date Night</span>
  <button type="button" class="adm-tag__remove" aria-label="Remove Date Night">…x…</button>
</span>"""

tag = {
    "slug": "tag",
    "name": "Tag",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "A label in staff’s own words on an event, a restaurant or a film. Families never see one.",
    "native": "<code>&lt;span&gt;</code>, in a <code>role=\"list\"</code> when a row shows several",
    "overview": "<p>Use a tag to show what staff have labelled an item with, on a row, in the Tags field and in the Tags filter. "
                "A tag has its text and one of six colours that staff choose on the Manage tags tab (L2-400), and no icon. A row shows its first three and counts the rest. "
                "For a choice a family makes, use a <a href=\"chip.html\">chip</a>; for a state Oggio works out, use a <a href=\"status-flag.html\">status flag</a>.</p>",
    "anatomy": {"figure": adm(REMOVABLE + " " + ROW_TAGS), "parts": [("Text", "The tag as first typed, on one line, cut with an ellipsis when it does not fit."),
                                                                         ("Remove", "A 24px cross, only where the tag can be taken off."),
                                                                         ("More", "“+2” after a row’s first tags. Its title names the rest.")]},
    "variants": [
        {"title": "On a row", "html": adm(LIST_3), "caption": "Up to three, then how many more.", "code": TAG_CODE},
        {"title": "Colours", "html": adm(COLOURED), "caption": "Sand, the plain chip, is a tag with no colour chosen. Sun, Leaf, Sky, Rose and Ink each pair a "
         "<code>--color-tag-{colour}-bg</code> with its <code>-fg</code> and drop the border.", "code": '<span class="adm-tag adm-tag--rose" title="Good for parents on a night off."><span>Date Night</span></span>'},
        {"title": "Removable", "html": adm(REMOVABLE), "caption": "In the Tags field and among chosen filters."},
        {"title": "Searched for", "html": adm(SEARCHED), "caption": "A tag the filter asked for has a 2px accent ring, and comes first."},
        {"title": "Left out", "html": adm(NOT), "caption": "A tag the filter excludes is struck through, in the danger colour, after the word “not”."},
    ],
    "sizes": {"na": "One size: 24px tall with 12px text. A tag never grows past its container."},
    "states": {"na": "A tag has no state of its own. Its remove button has hover and focus; searched for and left out are shown above."},
    "responsive": ["Tags wrap onto more lines and never scroll sideways.", "A long tag is cut with an ellipsis inside its chip; the full text is in the Tags field."],
    "theming": "A Sand chip is <code>--color-bg-subtle</code> with a hairline border, so it shows on the page and on a subtle panel in both themes. "
               "Each other colour has its own pair of tokens in the light and the dark theme. A searched-for or left-out tag shows its state over its colour.",
    "themes": adm(COLOURED + " " + NOT),
    "a11y": a11y("A row’s tags are a list named “Tags”. A lone tag is plain text.",
                 "The remove button is named “Remove {tag}”. “Left out” is also said by the word “not” before it, never by colour alone. "
                 "A colour adds nothing a screen reader needs; what the tag means is its title.",
                 [SUBTLE, MARKED, LEFT_OUT, *TINTS], keys=BUTTON_KEYS, focus=RING, touch="The remove button is 24px, with the row’s own spacing around it."),
    "content": ["Show a tag exactly as it was first typed: “Date Night”, not “date night”.", "Never show a tag to a family, in a public page, feed or email."],
    "dos": [
        (adm(LIST_3), "Show the first three and count the rest.",
         adm(changed(LIST_3, 'class="adm-tags"', 'class="adm-tags" style="flex-wrap: nowrap; overflow: hidden"')), "A row that keeps every tag on one line cuts them off with no way to see how many there are."),
        (adm(NOT), "Say “left out” with strike-through and the word “not”.",
         adm(changed(NOT, "adm-tag adm-tag--not", "adm-tag")), "A left-out tag that looks like any other reads as a tag the item must have."),
    ],
    "code": TAG_CODE,
    "classes": [(".adm-tag", "One tag."), (".adm-tag--{colour}", "Its colour: sun, leaf, sky, rose or ink."), (".adm-tag--marked", "A tag that was searched for."), (".adm-tag--not", "A tag that is left out."),
                (".adm-tag__remove", "The cross."), (".adm-tags", "A row’s tags."), (".adm-tags__more", "How many more.")],
    "sources": [PAGE + "default", PAGE + "leave-out", PAGE + "manage", "pages/admin-events/tags", "pages/admin-restaurants/tags"],
    "drift": "The design's sun, leaf, sky, rose, sand and ink are Oggio's own palette here: Sun is the violet accent and Sky is the illustration cloud blue.",
}

# -------------------------------------------------------------- tag field ----
FIELD = part("pages/admin-event-details/default", "adm-tagfield", 0)
OPEN = part(PAGE + "editing", "adm-tagfield", 0)
CREATE = part(PAGE + "creating", "adm-tagfield", 0)
INVALID = part(PAGE + "tag-invalid", "adm-tagfield", 0)
FAILED = part(PAGE + "save-failed", "adm-tagfield", 0)
READ = part("pages/admin-event-details/default", "adm-tagfield", 0).replace("adm-tagfield__box", "adm-tagfield__read")
FIELD_CODE = """<div class="adm-tagfield">
  <label class="section-label" for="tags">Tags <span class="adm-tagfield__lock">Admin only</span></label>
  <div class="adm-tagfield__box">
    <span class="adm-tag"><span>Toddler-friendly</span><button type="button" class="adm-tag__remove" aria-label="Remove Toddler-friendly">…x…</button></span>
    <input class="adm-tagfield__input" id="tags" type="text" role="combobox" aria-autocomplete="list" aria-expanded="true"
           aria-controls="tags-options" aria-describedby="tags-hint" placeholder="Add another">
    <ul class="adm-tagfield__options" role="listbox" id="tags-options" aria-label="Tags in use">
      <li role="option" aria-selected="true"><span class="adm-tag"><span>Rainy day</span></span><small>4 tagged</small></li>
      <li role="option" aria-selected="false">Create tag <b>“Sitter needed”</b></li>
    </ul>
  </div>
  <div class="adm-tagfield__foot"><small id="tags-hint" class="text-caption">Only admins see tags. Use them to find and group things.</small></div>
</div>"""


def tall(markup):
    return adm(f'<div style="padding-bottom: 15rem">{markup}</div>', "28rem")


# A row of the Events list with its field open (L2-405).
ROW_OPEN = part("pages/admin-events/row-tags", "adm-rowtags", 4)


tag_field = {
    "slug": "tag-field",
    "name": "Tag field",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Add and remove the tags of one event, restaurant or film, picking from tags already in use.",
    "native": "<code>&lt;input role=\"combobox\"&gt;</code> with a <code>role=\"listbox\"</code>",
    "overview": "<p>Use wherever staff edit one item: an event’s details, the restaurant form, a film on Film feed, a result on Tags and a row of the Events list, where “Add tags” or “Edit tags” opens it under the row and “Done” closes it. "
                "It suggests tags already in use, most used first, so one idea is not spelled several ways, and offers to create a tag when nothing matches. "
                "Each change saves by itself; there is no Save button. A viewer sees the tags and no box.</p>",
    "anatomy": {"figure": tall(OPEN), "parts": [("Label", "“Tags”, with “Admin only” beside it."), ("Tags", "One removable <a href=\"tag.html\">tag</a> each."), ("Box", "Where a tag is typed."),
                                                ("Suggestions", "Up to six tags in use the item does not carry, each with how many items carry it."),
                                                ("Hint", "Who sees tags. An error or a failed save replaces it."), ("Count", "“12/60” while typing.")]},
    "variants": [
        {"title": "With tags", "html": adm(FIELD, "28rem"), "caption": "At rest.", "code": FIELD_CODE},
        {"title": "Suggestions", "html": tall(OPEN), "caption": "Focus opens the tags in use."},
        {"title": "Create", "html": tall(CREATE), "caption": "Text that matches no tag offers to create it."},
        {"title": "Invalid", "html": adm(INVALID, "28rem"), "caption": "Over 60 characters: the message replaces the hint and the tag is not added."},
        {"title": "Save failed", "html": adm(FAILED, "28rem"), "caption": "The tags return to what is stored."},
        {"title": "In a row", "html": adm(ROW_OPEN), "caption": "On the Events list, under the event, with “Done”. One row at a time."},
    ],
    "sizes": {"na": "One size. The box is at least 44px tall and grows as tags wrap."},
    "states": {"na": "Rest, open, invalid and failed are shown above. Focus puts the focus ring on the whole box."},
    "responsive": ["The field takes the width it is given. Tags wrap, and the text box moves to its own line when less than 8rem is left.",
                   "The suggestions are as wide as the box at every width."],
    "theming": "The box is a surface with the control border. Suggestions sit on the raised surface with <code>--shadow-3</code>.",
    "themes": adm(FIELD, "28rem"),
    "a11y": a11y("A combobox that controls a listbox named “Tags in use”. Each tag’s cross is a button.",
                 "The label is “Tags”. “Tags saved” is announced politely, and an error or a failed save as an alert tied to the box by <code>aria-describedby</code>.",
                 [ON_SURFACE, MUTED_SURFACE, SUBTLE],
                 keys=[("<kbd>↓</kbd> / <kbd>↑</kbd>", "Move through the suggestions."), ("<kbd>Enter</kbd> or <kbd>,</kbd>", "Add the suggestion, or the typed text."),
                       ("<kbd>Backspace</kbd>", "In an empty box, remove the last tag."), ("<kbd>Esc</kbd>", "Close the suggestions.")],
                 focus=RING + " It rings the whole box.", touch="The box is 44px tall; each cross is 24px."),
    "content": ["Hint: “Only admins see tags. Use them to find and group things.”", "Errors: “Enter a tag.”, “Keep a tag to 60 characters.”, “A tag can’t contain a comma or a line break.”",
                "A suggestion says how many items carry it: “4 tagged”. Creating says the text: “Create tag “Sitter needed””."],
    "dos": [
        (tall(OPEN), "Offer the tags already in use first.", adm(changed(FIELD, 'placeholder="Add another"', 'placeholder="Type any tag"'), "28rem"),
         "A box with no suggestions invites “date night”, “Date-Night” and “Datenight”."),
        (adm(INVALID, "28rem"), "Say what is wrong and keep what was typed.", adm(FIELD, "28rem"),
         "Silently dropping a tag that is too long leaves the editor wondering where it went."),
    ],
    "code": FIELD_CODE,
    "classes": [(".adm-tagfield", "The field."), (".adm-tagfield__box / --invalid", "The box that holds the tags and the input."), (".adm-tagfield__input", "The text box."),
                (".adm-tagfield__options", "The suggestions."), (".adm-tagfield__read", "The tags of a viewer."), (".adm-tagedit", "The panel that holds the field under a row."), (".adm-rowtags / __edit", "A row’s tags and its “Add tags” or “Edit tags” button, under the event on the Events list.")],
    "sources": ["pages/admin-event-details/default", PAGE + "editing", PAGE + "creating", PAGE + "tag-invalid", PAGE + "save-failed", "pages/admin-add-restaurant/edit", "pages/admin-film-feed/tags", "pages/admin-events/row-tags", "pages/admin-events/row-tags-failed"],
    "drift": "none.",
}

# ------------------------------------------------------------- tag filter ----
FILTER = part("pages/admin-restaurants/tags", "adm-tagfilter", 0)
FILTER_ONE = part("pages/admin-events/tags", "adm-tagfilter", 0)
FILTER_NONE = part("pages/admin-events/filters", "adm-tagfilter", 0)
MATCH = part(PAGE + "any", "adm-tagmatch", 0)
FILTER_CODE = """<div class="pick-group adm-tagfilter">
  <p class="pick-name">Tags <button type="button" class="adm-text">Clear</button></p>
  <div class="adm-tagmatch" role="radiogroup" aria-label="Match">
    <button type="button" role="radio" aria-checked="true">All of them</button>
    <button type="button" role="radio" aria-checked="false">Any of them</button>
  </div>
  <div class="adm-tagpicked">… chosen tags joined by “and”, “or” and “not” …</div>
  <input class="input" type="search" aria-label="Find a tag" placeholder="Find a tag">
  <ul><li>
    <span class="adm-tagfilter__name"><span class="adm-tag"><span>Hidden gem</span></span><small>1</small></span>
    <button type="button" class="adm-tagfilter__act" aria-label="Must have Hidden gem">+</button>
    <button type="button" class="adm-tagfilter__act adm-tagfilter__act--not" aria-label="Leave out Hidden gem">−</button>
  </li></ul>
</div>"""

tag_filter = {
    "slug": "tag-filter",
    "name": "Tag filter",
    "group": "Oggio Admin",
    "admin": True,
    "lead": "Narrow a list to the rows that carry some tags, all of them or any of them, and leave others out.",
    "native": "<code>&lt;button&gt;</code>s, a search <code>&lt;input&gt;</code> and a <code>role=\"radiogroup\"</code>",
    "overview": "<p>Use as the Tags group in the filters of Events, Restaurants and Film feed. Each tag in use has two buttons: “Must have” and “Leave out”. "
                "With two or more must-haves a “Match” choice appears, and “All of them” is chosen at first, because that is what staff usually want. "
                "The <a href=\"tag.html\">tags</a> in use show above the list, joined by “and”, “or” and “not”.</p>",
    "anatomy": {"figure": adm(FILTER, "22rem"), "parts": [("Heading", "“Tags”, with “Clear” once something is chosen."), ("Match", "“All of them” or “Any of them”, from two must-haves."),
                                                          ("Chosen", "Removable tags joined by “and” or “or”; “not” before each left-out tag."), ("Find a tag", "Narrows the list below."),
                                                          ("Tags in use", "Each with how many rows carry it, a plus and a minus.")]},
    "variants": [
        {"title": "Two must-haves", "html": adm(FILTER, "22rem"), "caption": "“Match” appears and starts on “All of them”.", "code": FILTER_CODE},
        {"title": "One must-have", "html": adm(FILTER_ONE, "22rem"), "caption": "No “Match” yet."},
        {"title": "Nothing chosen", "html": adm(FILTER_NONE, "22rem"), "caption": "The first six tags in use."},
        {"title": "Any of them", "html": adm(MATCH, "22rem"), "caption": "The same choice on the Tags page, where it also says AND and OR."},
    ],
    "sizes": {"na": "One size. Each row is 36px tall and its two buttons are 28px."},
    "states": {"na": "The plus turns green and the minus red on hover. The chosen “Match” is filled with the accent colour."},
    "responsive": ["The group takes one column of the filter panel, at least 16rem, and the full width on a phone.", "A long tag is cut with an ellipsis so its count and buttons stay in view."],
    "theming": "Buttons are surfaces with the control border; hover uses the success and danger backgrounds, which both themes define.",
    "themes": adm(FILTER, "22rem"),
    "a11y": a11y("“Match” is a radio group. Every other control is a button or a search box.",
                 "Each button names its tag: “Must have Hidden gem”, “Leave out Hidden gem”. The count beside a tag is text. “and”, “or” and “not” are words, not colour.",
                 [ON_SURFACE, MUTED_SURFACE, SUBTLE, LEFT_OUT], keys=BUTTON_KEYS + [("<kbd>←</kbd> / <kbd>→</kbd>", "Move between “All of them” and “Any of them”.")],
                 focus=RING, touch="Rows are 36px apart, so the 28px buttons keep 8px between targets."),
    "content": ["The choice is “All of them” and “Any of them”. The Tags page adds “· AND” and “· OR”.", "No tag fits the search: “No tags match”.", "More than six: “Show all 14”."],
    "dos": [
        (adm(FILTER, "22rem"), "Start on “All of them”.", adm(changed(changed(FILTER, 'aria-checked="true"', 'aria-checked="x"'), 'aria-checked="false"', 'aria-checked="true"').replace('aria-checked="x"', 'aria-checked="false"'), "22rem"),
         "Starting on “Any of them” widens the list each time a tag is added, which is the opposite of narrowing."),
        (adm(FILTER, "22rem"), "Show how many rows carry each tag.", adm(changed(FILTER, "<small>2</small>", "<small></small>"), "22rem"),
         "Without the count an editor finds out a tag is empty only after choosing it."),
    ],
    "code": FILTER_CODE,
    "classes": [(".adm-tagfilter", "The group."), (".adm-tagmatch", "The All or Any choice."), (".adm-tagpicked", "The chosen tags."), (".adm-tagjoin / --not", "“and”, “or” and “not”."),
                (".adm-tagfilter__act / --not", "Must have and Leave out.")],
    "sources": ["pages/admin-restaurants/tags", "pages/admin-events/tags", "pages/admin-events/filters", "pages/admin-film-feed/tags", PAGE + "any"],
    "drift": "none.",
}

COMPONENTS = [tag, tag_field, tag_filter]
