"""Components extracted from the grouped onboarding screens (L2-005, L2-012 to L2-016, L2-022, L2-023, L2-227 to L2-229).

Every specimen is lifted from a built mock with mockparts.part(), so it cannot drift from it. Source: the Magic Patterns design "Landing",
screens About You, Partner, Children, Driving and Edit Answer, and the shared answers and PersonFields.
"""
from mockparts import part

RING = "A 2px <code>--color-focus-ring</code> outline with a 2px offset."


def box(markup, width="38rem"):
    return f'<div class="ds-block ds-force" style="max-width: {width}">{markup}</div>'


# ------------------------------------------------------------------ choice card ----
C_HOME = part("pages/setup-about/default", "choice-grid", 0)
C_CARS = part("pages/setup-driving/default", "choice-grid", 0)
C_CARS_WALK = part("pages/setup-driving/walk", "choice-grid", 0)
CHOICE_CODE = """<div class="choice-grid" role="radiogroup" aria-labelledby="home-legend">
  <label class="choice-card"><input type="radio" name="home" value="partner">
    <span class="choice-card__icon"><svg class="icon" aria-hidden="true">…users…</svg></span>
    <span class="choice-card__text"><span class="choice-card__label">Me and a partner</span></span>
    <span class="choice-card__tick"><svg class="icon" aria-hidden="true">…check…</svg></span></label>
  …
</div>"""
C_LESS = part("pages/household-edit/removes", "choice-grid", 0)
LEAVING = part("pages/household-edit/removes", "alert--warning", 0)
choice_card = {
    "slug": "choice-card", "name": "Choice card", "group": "Oggio",
    "lead": "One answer from a few, drawn as a card with an icon, a label and a tick.",
    "native": "A native <code>&lt;input type=\"radio\"&gt;</code> covering a <code>&lt;label&gt;</code>",
    "overview": "<p>Use it where the choice is a handful of kinds of household, not a setting: “Who’s at home?” and the cars in the household. It is a radio group, so exactly one is chosen and the arrow keys move between them. "
                "On phones each card is a 56px row; from SM it is a taller card with an icon and a tick. The chosen card has a 2px ink edge, and its icon turns violet. The <b>solid</b> variant fills the chosen card with ink and carries a description. Compare the plainer <a href=\"option-card.html\">option card</a>, which has no icon.</p>",
    "anatomy": {"figure": box(C_HOME, "34rem"), "callouts": [(14, 28), (22, 70), (46, 24)],
                "parts": [("Icon", "A 40px disc, shown from SM; violet when chosen."), ("Label", "The answer, on one line."), ("Tick", "A circle that fills with a check when chosen.")]},
    "variants": [
        {"title": "Icon and tick", "html": box(C_HOME, "34rem"), "caption": "“Who’s at home?”, with “Me, a partner and kids” chosen.", "code": CHOICE_CODE},
        {"title": "Solid, with description", "html": box(C_CARS, "40rem"), "caption": "The cars in the household: the chosen card fills with ink. The description shows from SM.",
         "code": CHOICE_CODE.replace('class="choice-card"', 'class="choice-card choice-card--solid"')},
        {"title": "Another choice", "html": box(C_CARS_WALK, "40rem"), "caption": "“None” chosen."},
        {"title": "Fewer people than saved", "html": box(C_LESS + LEAVING, "34rem"), "caption": "A choice that removes saved answers says so under the cards, before anything is saved. The notice is polite and goes when the people come back."},
    ],
    "sizes": {"na": "56px tall rows below SM. From SM, cards with 20px of padding, or 16px in the solid variant."},
    "states": {"na": "Default, hover, focus and disabled follow the <a href=\"radio-group.html\">radio group</a>; the chosen card shows the tick or the ink fill."},
    "responsive": ["Below SM the cards are full-width 56px rows, one column. The description is hidden, and so is the icon, except in the solid variant.",
                   "From SM “Who’s at home?” is two columns and the cars are three, each card with an icon."],
    "theming": "The chosen border and the ink fill use <code>--color-fg-default</code> and <code>--color-bg-inverse</code>, which swap in dark. The chosen icon is <code>--color-fg-accent</code> on <code>--color-accent-subtle</code>.",
    "a11y": {"role": "A <code>radiogroup</code> named by its legend. Each card is a native radio under a label.",
             "keys": [("Tab", "Moves into the group, onto the chosen card."), ("Arrow keys", "Move and choose."), ("Space", "Chooses the focused card.")],
             "focus": RING, "labelling": "Icons and ticks are <code>aria-hidden</code>; the label is the name. The choice never relies on colour alone: the tick or the ink fill and the checked state say it.",
             "contrast": [("Label on card", "--color-fg-default", "--color-bg-surface", 4.5), ("Description on card", "--color-fg-muted", "--color-bg-surface", 4.5), ("Chosen icon", "--color-fg-accent", "--color-accent-subtle", 3)],
             "motion": "Border and fill change over <code>--duration-fast</code>.", "touch": "Rows are 56px tall; cards are larger."},
    "content": ["Name the answer the way the family would say it: “Me and a partner”, not “Two adults”.", "A description is one short phrase: “Walk, bike or bus”.", "“Saving removes the saved answers for your partner and children. We’ll keep their weekly plans under Everyone.” In setup it starts with “Continuing”."],
    "dos": [(box(C_HOME, "34rem"), "Offer four plain answers in one group.", box(C_HOME.replace('type="radio"', 'type="checkbox"'), "34rem"), "Checkboxes would let a household be two things at once."),
            (box(C_CARS, "40rem"), "Describe what each choice means for travel.", box(C_CARS.replace("Walk, bike or bus", ""), "40rem"), "A bare “None” does not say the household can still get about.")],
    "code": CHOICE_CODE,
    "classes": [(".choice-grid / --3", "Rows, then two or three columns from SM."), (".choice-card / --solid", "The card; the ink fill."), (".choice-card__icon / __text / __label / __desc / __tick", "Its parts.")],
    "sources": ["pages/setup-about/default", "pages/setup-driving/default", "pages/setup-driving/walk", "pages/household-edit/removes"],
    "drift": "none. The cards are drawn as designed; the tick of the solid variant is the fill itself.",
}

# ------------------------------------------------------------------ age stepper ----
A_DEF = part("pages/setup-partner/default", "age-stepper", 0)
A_INV = part("pages/setup-partner/invalid", "age-stepper", 0)
A_NEW = part("pages/setup-partner/empty", "age-stepper", 0)
AGE_CODE = """<div class="age-stepper">
  <label class="age-stepper__label" for="partner-age">How old is Luca?</label>
  <div class="age-stepper__control">
    <button class="age-stepper__btn" type="button" aria-label="One year younger"><svg class="icon" aria-hidden="true">…minus…</svg></button>
    <input class="age-stepper__input" id="partner-age" type="text" inputmode="numeric" pattern="[0-9]*" maxlength="3" value="38" placeholder="–">
    <button class="age-stepper__btn" type="button" aria-label="One year older"><svg class="icon" aria-hidden="true">…plus…</svg></button>
  </div>
</div>"""
age_stepper = {
    "slug": "age-stepper", "name": "Age stepper", "group": "Inputs",
    "lead": "A whole number of years, changed by one with a button or typed.",
    "native": "A text input with <code>inputmode=\"numeric\"</code> and two buttons",
    "overview": "<p>Ages are small numbers that change a year at a time, so the field has “−” and “+” as well as a keypad. It stays a text field so that “38” can be typed without the first digit being corrected; the range (18 to 120 for a partner, 0 to 17 for a child) is checked when the field loses focus or Continue is pressed. The buttons stop at the range.</p>",
    "anatomy": {"figure": box(A_DEF, "14rem"), "callouts": [(4, 6), (10, 60), (50, 60), (90, 60)],
                "parts": [("Label", "“How old is {name}?”"), ("Younger", "“−”, named “One year younger”."), ("Value", "Numeric field, up to three digits; “–” when unset."), ("Older", "“+”, named “One year older”.")]},
    "variants": [
        {"title": "Set", "html": box(A_DEF, "14rem"), "caption": "A partner of 38.", "code": AGE_CODE},
        {"title": "Unset", "html": box(A_NEW, "14rem"), "caption": "A new partner: “–”, and “−” is disabled."},
        {"title": "Invalid", "html": box(A_INV, "18rem"), "caption": "121 is outside 18 to 120: a red border and the message “Enter an age from 18 to 120.” under the control."},
    ],
    "sizes": {"na": "One size: 48px tall, buttons 44px wide, the field 48px."},
    "states": {"na": "While the number has focus, the control has the edge and ring of a <a href=\"text-field.html\">text field</a>. The buttons turn ink on hover and are disabled at the range’s ends."},
    "responsive": ["The stepper shares a row with the first name from SM and wraps under it on phones."],
    "theming": "Surface and border use <code>--color-bg-surface</code> and <code>--color-border-strong</code>, like a text field; invalid uses <code>--color-danger-solid</code>.",
    "a11y": {"role": "A labelled text field between two buttons.",
             "keys": [("Tab", "Younger, the field, older."), ("Enter, Space", "Press a button."), ("Digits", "Type an age.")],
             "focus": RING + " Around the whole control for the number, and around the button for “−” and “+”.",
             "labelling": "The label names the field; the buttons say “One year younger” and “One year older”. The error is linked with <code>aria-describedby</code> and announced.",
             "contrast": [("Value on control", "--color-fg-default", "--color-bg-surface", 4.5), ("Button icon", "--color-fg-muted", "--color-bg-surface", 3)],
             "motion": "None.", "touch": "Buttons are 44px wide and the control 48px tall."},
    "content": ["Ask by name: “How old is Luca?”. Until a name is typed: “How old is your partner?” or “How old is this child?”.", "The message gives the range: “Enter an age from 18 to 120.”"],
    "dos": [(box(A_DEF, "14rem"), "Keep the typed number until the field loses focus.", box(A_DEF.replace('value="38"', 'value="18"'), "14rem"), "Correcting each digit while typing turns “38” into “18”."),
            (box(A_INV, "18rem"), "Say the range in the message.", box(A_INV.replace("Enter an age from 18 to 120.", "Invalid age"), "18rem"), "“Invalid age” does not say what would work.")],
    "code": AGE_CODE,
    "classes": [(".age-stepper", "The label and control."), (".age-stepper__control", "The bordered row."), (".age-stepper__btn / __input", "Buttons and field."), ("[data-invalid]", "Red edge, 2px.")],
    "sources": ["pages/setup-partner/default", "pages/setup-partner/empty", "pages/setup-partner/invalid"],
    "drift": "The design clamps a typed number at once between 0 and 110. Oggio checks it on leaving the field against the real range (L2-014).",
}

# ------------------------------------------------------------------ person fields ----
PF = part("pages/setup-partner/default", "person-fields", 0)
person_fields = {
    "slug": "person-fields", "name": "Person fields", "group": "Oggio",
    "lead": "Name, age and interests of one person, together.",
    "native": "A <code>&lt;div&gt;</code> of a text field, an <a href=\"age-stepper.html\">age stepper</a> and a <a href=\"chip-group.html\">chip group</a>",
    "overview": "<p>The same block is used for the partner, for each child and for editing either from Household, so a person looks the same everywhere. The first name and the age share a row from SM; the 16 interests wrap across the block under a label that counts what is picked (“3 picked”, or “Pick any”). Interests are optional.</p>",
    "anatomy": {"figure": box(PF, "34rem"), "callouts": [(8, 8), (70, 8), (8, 50), (92, 50)],
                "parts": [("First name", "A <a href=\"text-field.html\">text field</a>, at least 15rem wide."), ("Age", "The stepper."), ("Interests label", "“What Luca enjoys”."), ("Count", "“3 picked” or “Pick any”, announced politely.")]},
    "variants": [{"title": "Partner", "html": box(PF, "34rem"), "caption": "Luca, 38, with three interests.",
                  "code": '<div class="person-fields">\n  <div class="person-fields__row">… text field … age stepper …</div>\n  <div class="person-fields__interests" role="group" aria-labelledby="partner-label">…16 chips…</div>\n</div>'}],
    "sizes": {"na": "One size."},
    "states": {"na": "The block has no state of its own; its parts do. While saving, every part is disabled."},
    "responsive": ["Below SM the age wraps under the name. The chips wrap across whatever width the block has."],
    "theming": "No colours of its own; the chips and fields follow their own tokens.",
    "a11y": {"role": "The interests are a <code>group</code> named by their label; each chip is a toggle with <code>aria-pressed</code>.",
             "keys": [("Tab", "Name, younger, age, older, then each chip."), ("Space, Enter", "Toggle a chip.")], "focus": RING,
             "labelling": "“What {name} enjoys” names the group; the count is a polite live region.",
             "contrast": [("Count", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Label", "--color-fg-default", "--color-bg-canvas", 4.5)],
             "motion": "None.", "touch": "Chips and the stepper are at least 44px tall."},
    "content": ["Use the name once it is typed; “they” and “your partner” before.", "Show all 16 interests; do not hide any behind “More…”."],
    "dos": [(box(PF, "34rem"), "Keep name, age and interests in one block.", box('<p class="well">Screen 1: first name. Screen 2: age. Screen 3: interests.</p>', "34rem"), "Splitting them over three screens made each answer feel like a chore."),
            (box(PF, "34rem"), "Say how many are picked.", box(PF.replace("3 picked", ""), "34rem"), "With no count a screen reader user cannot tell what is chosen.")],
    "code": '<div class="person-fields">…</div>',
    "classes": [(".person-fields", "The column."), (".person-fields__row", "Name and age."), (".person-fields__interests", "The chips and their label.")],
    "sources": ["pages/setup-partner/default", "pages/setup-children/default", "pages/household-edit/partner"],
    "drift": "none. “How old is they?” in the design, for an unnamed child, becomes “How old is this child?”.",
}

# ------------------------------------------------------------------ child card ----
CC = part("pages/setup-children/default", "child-list", 0)
CC_EMPTY = part("pages/setup-children/empty", "child-list", 0)
CC_SAVED = part("pages/household-edit/default", "child-list", 0)
child_card = {
    "slug": "child-card", "name": "Child card", "group": "Oggio",
    "lead": "One child in the list: a summary that opens into their fields.",
    "native": "A <code>&lt;li&gt;</code> with a disclosure <code>&lt;button&gt;</code>",
    "overview": "<p>Below XL each child is a card: a button with an initial, “Name, age” and the interests, which opens the child’s <a href=\"person-fields.html\">person fields</a> in place. From XL the cards form a list 15rem wide with the open child’s fields beside it. “Add another child” is a dashed <a href=\"add-button.html\">add button</a> under the list, disabled at ten.</p><p>In Household a saved child’s name has a page of its own, so the open card also links to it.</p>",
    "anatomy": {"figure": box(CC, "30rem"), "callouts": [(8, 8), (30, 8), (90, 8), (10, 58)],
                "parts": [("Initial", "The first letter of the name, or “?”, in violet."), ("Name and age", "“Leo, 8”, or “New child”. Only the name is bold."), ("Chevron", "Turns when open; hidden from XL."), ("Form", "The open card’s fields and a “Remove {name}” link. In Household, “Edit {name}’s name” starts the same row.")]},
    "variants": [{"title": "Two children", "html": box(CC, "30rem"), "caption": "Ada’s card is open.", "code": '<ul class="child-list">\n  <li class="child-card" data-open>\n    <button class="child-card__summary" type="button" aria-expanded="true" aria-controls="child2-form">…</button>\n    <div class="child-card__form" id="child2-form">…</div>\n  </li>\n</ul>'},
                 {"title": "New child", "html": box(CC_EMPTY, "30rem"), "caption": "A blank card: “New child” and “No interests yet”."},
                 {"title": "Saved child, in Household", "html": box(CC_SAVED, "30rem"), "caption": "“Edit Ada’s name” opens the page for the name alone, and “Remove Ada” ends the row. With one child only the name link is left.",
                  "code": '<div class="child-card__links">\n  <a class="child-card__rename" href="/household/edit/children/2/name"><svg class="icon" aria-hidden="true">…</svg>Edit Ada’s name</a>\n  <button class="btn btn--link-danger child-card__remove" type="button">…Remove Ada</button>\n</div>'}],
    "sizes": {"na": "One size. From XL the summary is tighter (12px by 16px) and the open card has a 2px ink edge."},
    "states": {"na": "Open and closed are shown above; the summary has the states of a button. While saving, the name link dims like the button beside it."},
    "responsive": ["Below XL the form opens inside the card. From XL the form is shown in a panel beside the list and the cards lose their chevron."],
    "theming": "Surface <code>--color-bg-surface</code>, initial in <code>--color-fg-accent</code> on <code>--color-accent-subtle</code>, remove link in <code>--color-danger-fg</code>.",
    "a11y": {"role": "A disclosure: the summary is a button with <code>aria-expanded</code> and <code>aria-controls</code>; a closed card’s form is <code>hidden</code>.",
             "keys": [("Tab", "Each summary in turn, and the open card’s fields."), ("Enter, Space", "Opens or closes the card.")], "focus": RING + " It sits inside the card’s edge.",
             "labelling": "The initial is decorative; the name, age and interests are the text.",
             "contrast": [("Initial", "--color-fg-accent", "--color-accent-subtle", 4.5), ("Interests line", "--color-fg-muted", "--color-bg-surface", 4.5), ("Remove link", "--color-danger-fg", "--color-bg-surface", 4.5), ("Name link", "--color-fg-accent", "--color-bg-surface", 4.5)],
             "motion": "The chevron turns over <code>--duration-base</code>; none under reduced motion.", "touch": "The summary is at least 64px tall, and both links are 44px."},
    "content": ["“New child” until a name is typed.", "“Remove Leo” names who goes; it removes at once and Continue saves it.", "“Edit Leo’s name” uses the saved name, also while another is being typed."],
    "dos": [(box(CC, "30rem"), "Show the age and interests in the summary so a closed card still reads.", box(CC.replace("Dinosaurs, Lego, Swimming", ""), "30rem"), "A name alone does not tell a parent which card is which."),
            (box(CC_EMPTY, "30rem"), "Open the new card and focus its name.", box(CC_EMPTY.replace("aria-expanded=\"true\"", "aria-expanded=\"false\""), "30rem"), "A closed blank card hides the one field that is needed.")],
    "code": '<ul class="child-list">…</ul>\n<button class="add-dashed child-add" type="button">…Add another child</button>',
    "classes": [(".children-layout", "Stacks, then list and panel from XL."), (".child-list / .child-card", "The list and its cards."), (".child-card__summary / __initial / __text / __chevron / __form / __remove", "Parts."), (".child-card__links / __rename", "The row of a saved child’s links, and the link to the name."), (".child-add / __limit", "The add button and why it is disabled."), (".children-pane / __empty", "The open child beside the list from XL, or a hint when none is open.")],
    "sources": ["pages/setup-children/default", "pages/setup-children/empty", "pages/setup-children/limit", "pages/household-edit/default"],
    "drift": "none.",
}

# ------------------------------------------------------------------ reach figure ----
RF = part("pages/setup-driving/default", "reach", 0)
RF_WALK = part("pages/setup-driving/walk", "reach", 0)
reach_figure = {
    "slug": "reach-figure", "name": "Reach figure", "group": "Oggio",
    "lead": "How far the travel limit reaches, drawn against one hour.",
    "native": "A <code>&lt;figure&gt;</code> with an SVG",
    "overview": "<p>Beside the travel slider from MD, a dashed circle stands for an hour and a filled one for the chosen time. The caption gives the distance in kilometres from the travel model. The helper gives a driving distance or a walking time. Screen readers announce the figure’s name and caption and skip the drawing.</p>",
    "anatomy": {"figure": box(f'<div style="display:grid;place-items:center">{RF}</div>', "14rem"), "callouts": [(50, 50), (10, 30), (50, 95)],
                "parts": [("Reach", "The filled circle: the chosen time ÷ 60."), ("An hour", "The dashed ring."), ("Caption", "“Home · ~10 km reach”.")]},
    "variants": [{"title": "One car, 25 minutes", "html": box(f'<div style="display:grid;place-items:center">{RF}</div>', "14rem"), "caption": "About 10 km.",
                  "code": '<figure class="reach" aria-label="Reach: about 10 km">\n  <svg class="reach__svg" viewBox="0 0 160 160" aria-hidden="true">…</svg>\n  <figcaption class="reach__caption">Home · <strong>~10 km</strong> reach</figcaption>\n</figure>'},
                 {"title": "No car, 20 minutes", "html": box(f'<div style="display:grid;place-items:center">{RF_WALK}</div>', "14rem"), "caption": "Walking distance: about 1 km."}],
    "sizes": {"na": "9rem from MD, 10rem from LG, 11rem from XL."},
    "states": {"na": "No states. The filled circle’s radius changes with the slider over 200 ms (<code>--duration-reach</code>)."},
    "responsive": ["Below MD only the helper appears. It shows kilometres when driving and minutes when walking."],
    "theming": "The area is <code>--color-illo-reach</code> with a <code>--color-illo-reach-edge</code> edge and dot, the same light blue and magenta in both themes. The ring is <code>--color-border-default</code>.",
    "a11y": {"role": "A <code>figure</code> named “Reach: about {km} km”; the drawing is <code>aria-hidden</code>.", "keys": [("None", "Not interactive.")], "focus": "Not focusable.",
             "labelling": "The caption repeats the name in words.", "contrast": [("Caption", "--color-fg-muted", "--color-bg-canvas", 4.5)],
             "motion": "The circle animates for 200 ms. It changes immediately under reduced motion.", "touch": "Not interactive."},
    "content": ["“Home · ~10 km reach”: a tilde, because the model is straight-line.", "Kilometres, never miles."],
    "dos": [(box(f'<div style="display:grid;place-items:center">{RF}</div>', "14rem"), "Say the distance in the caption as well as drawing it.", box(f'<div style="display:grid;place-items:center">{RF.replace("Home · ", "")}</div>', "14rem"), "A drawing alone cannot be read by a screen reader."),
            (box(f'<div style="display:grid;place-items:center">{RF_WALK}</div>', "14rem"), "Use the walking distance when there is no car.", box(f'<div style="display:grid;place-items:center">{RF}</div>', "14rem"), "A driving reach for a family on foot overpromises.")],
    "code": '<figure class="reach">…</figure>',
    "classes": [(".reach-layout", "Slider and figure side by side from MD."), (".reach / __svg / __ring / __area / __dot / __caption", "The figure.")],
    "sources": ["pages/setup-driving/default", "pages/setup-driving/walk"],
    "drift": "The design measures in miles with a rough rule; Oggio uses kilometres from the travel model of L2-024.",
}

# ------------------------------------------------------------------ edit answer ----
EA = part("pages/household-edit/about", "edit-answer__head", 0)
OTHER = part("pages/household-edit/about", "edit-other", 0)
NOTE = part("pages/household-edit/about", "edit-note", 0)
WAITING = part("pages/household-edit/loading", "edit-other", 0)
BAR = part("pages/household-edit/about", "edit-answer__bar", 0)
edit_answer = {
    "slug": "edit-answer", "name": "Edit answer", "group": "Oggio",
    "lead": "One group of answers opened from Household, with the other answers beside it and Cancel before Save changes.",
    "native": "<code>&lt;main&gt;</code> inside the app shell",
    "overview": "<p>An answer is changed in the same form as in setup, but inside the app shell with Household selected: a heading “Your household › Children”, the form, and “Your other answers” with a note that changes apply from tomorrow’s picks. The footer has “Cancel” and “Save changes” instead of “Continue”. Opening another answer discards the unsaved edit.</p>",
    "anatomy": {"figure": box(EA + OTHER, "34rem"), "callouts": [(8, 8), (50, 8), (50, 70)],
                "parts": [("Back", "A round button from MD; a link above the heading on phones."), ("Heading", "“Your household › {Section}”; “Your household” is a link."), ("Other answers", "<a href=\"row-link.html\">Compact row links</a> on a tinted panel, beside the form from LG and under it below.")]},
    "variants": [{"title": "Heading", "html": box(EA, "34rem"), "caption": "From MD.", "code": '<header class="edit-answer__head">…<h1 class="page-title" tabindex="-1"><span class="edit-answer__crumb"><a href="…">Your household</a><span aria-hidden="true">›</span></span>Children</h1></header>'},
                 {"title": "Other answers", "html": box(OTHER + NOTE, "22rem"), "caption": "Each row opens that section. The note says when a change counts."},
                 {"title": "Actions", "html": box(BAR, "34rem"), "caption": "Cancel comes first. On phones Save changes fills the rest of the row; from MD both are at least 13.75rem and end with the page’s content.",
                  "code": '<footer class="edit-answer__footer">\n  <div class="edit-answer__bar">\n    <a class="btn btn--secondary btn--lg" href="/household">Cancel</a>\n    <button class="btn btn--primary btn--lg" type="submit" form="step">Save changes</button>\n  </div>\n</footer>'},
                 {"title": "While the answers open", "html": box(WAITING, "22rem"), "caption": "The title of the panel stays and every row is blank."}],
    "sizes": {"na": "One layout: from LG the form has 8 of 12 columns and the side list 4. The heading is 32px, 36px from MD and 44px from XL; the sentence under it is 15px, 18px from MD."},
    "states": {"na": "Save changes is disabled while an answer is invalid and busy while saving, when Cancel waits too. A failed save puts an <a href=\"alert.html\">alert</a> above the first field, 20px from it, and focuses it."},
    "responsive": ["Phones: back link above a one-word heading; the side list under the form; Cancel and Save changes share a row above the bottom tabs.", "MD: round back button and the crumb heading; the sentence starts under the heading’s words.", "LG and above: the side list beside the form."],
    "theming": "The side list is on <code>--color-bg-subtle</code>.",
    "a11y": {"role": "The form is a section named “Edit {Section}”; the side list is navigation named by its title.", "keys": [("Tab", "Back, the form, the side list, then Cancel and Save changes.")], "focus": RING,
             "labelling": "The heading takes focus on arrival. “Your household” is a real link. The mark between the two parts is hidden from a screen reader, which gets a dash instead.", "contrast": [("Crumb", "--color-fg-muted", "--color-bg-canvas", 4.5), ("Row label", "--color-fg-muted", "--color-bg-subtle", 4.5)],
             "motion": "None.", "touch": "Back and the buttons are at least 44px."},
    "content": ["Use the section name, not the setup question: “Children”, not “And the children?”.", "“Changes apply from tomorrow’s picks. Today’s stay as they are.”"],
    "dos": [(box(EA, "34rem"), "Keep the heading’s first part a link back.", box(EA.replace("<a ", "<span ").replace("</a>", "</span>"), "34rem"), "A crumb that is not a link is a dead end."),
            (box(OTHER, "22rem"), "List the other answers so the family can move between them.", box(OTHER.replace("<a ", "<span ").replace("</a>", "</span>"), "22rem"), "A list that does nothing when pressed looks broken.")],
    "code": '<div class="edit-answer">…</div>',
    "classes": [(".edit-answer", "The wrapper."), (".edit-answer__head / __back / __crumb / __link / __lead", "Heading."), (".edit-answer__layout", "A <code>.page-grid</code> with the form and the side list."), (".edit-other / __blank", "The side list, and a row that still loads."), (".edit-note", "When a change counts."), (".edit-answer__blanks", "Blank answers while they open."), (".edit-answer__footer / __bar", "Cancel and Save changes, always in view.")],
    "sources": ["pages/household-edit/default", "pages/household-edit/about", "pages/household-edit/child-name", "pages/household-edit/loading"],
    "drift": "none.",
}

COMPONENTS = [choice_card, age_stepper, person_fields, child_card, reach_figure, edit_answer]
