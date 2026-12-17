"""Components of Personalisation (L2-305 to L2-316): the level picker and its cards, and the Not interested control.

Specimens are lifted from built mocks with mockparts.part(). Source: Magic Patterns project "Personalisation".
"""
from kit import icon
from mockparts import part
from specs.c_oggio import (BUTTON_KEYS, DEF, FOCUS, HOVER, MUTED_SURFACE, ON_SURFACE, RING, RING_PAGE, a11y, block)

PAGE = "pages/personalisation/default"
ONLY = "pages/personalisation/films-only"
SHEET = "dialogs/not-interested/default"


def box(markup, width="36rem"):
    return f'<div class="ds-block ds-force" style="max-width: {width}">{markup}</div>'


def levels(name="Films", chosen="like", state=""):
    opts = "".join(f'<button class="level-picker__option level-picker__option--{v}" type="button" role="radio" '
                   f'aria-checked="{"true" if v == chosen else "false"}" {state if v == "love" else ""}>{v.title()}</button>'
                   for v in ("love", "like", "never"))
    return f'<div class="level-picker" role="radiogroup" aria-label="{name}: how much">{opts}</div>'


def card(name="Films", hint="In cinemas", chosen="like", state=""):
    mod = {"love": " activity-card--love", "never": " activity-card--never"}.get(chosen, "")
    return (f'<div class="activity-card{mod}"><p class="activity-card__name">{name}</p>'
            f'<p class="activity-card__hint">{hint}</p>{levels(name, chosen, state)}</div>')


def toggle(name="Films", hint="In cinemas", pressed=True, state=""):
    return (f'<button class="activity-toggle" type="button" aria-pressed="{"true" if pressed else "false"}" {state}>'
            f'<span class="activity-toggle__box">{icon("check") if pressed else ""}</span>'
            f'<span><span class="activity-card__name">{name}</span><span class="activity-card__hint">{hint}</span></span></button>')


def ni(label=True, state=""):
    if label:
        return (f'<button class="btn btn--ghost btn--sm" type="button" {state}>{icon("eye-off")}Not interested'
                f'<span class="visually-hidden">: Farm feeding time</span></button>')
    return f'<button class="ni-button" type="button" aria-label="Not interested: Farm feeding time" {state}>{icon("more")}</button>'


def reason(label, effect, on=False):
    return (f'<label class="reason-option{" reason-option--on" if on else ""}"><input type="radio" name="why-ds"{" checked" if on else ""}>'
            f'<span><span class="reason-option__label">{label}</span><span class="reason-option__effect">{effect}</span></span></label>')


REASONS = ('<fieldset class="reason-list"><legend>Tell us why, and we’ll get it right next time</legend>'
           + reason("Just not this one", "Hides this only", True)
           + reason("Not into animals", "Stops suggesting animals")
           + reason("Not Riverdale Farm", "Mutes everything from Riverdale Farm") + '</fieldset>')

level_picker = {
    "slug": "level-picker",
    "name": "Level picker",
    "group": "Oggio",
    "lead": "Love, Like or Never for one activity, on a card in the Personalisation grid.",
    "native": "<code>role=\"radiogroup\"</code> of buttons with <code>role=\"radio\"</code>",
    "overview": "<p>Use on Personalisation, one card per activity. Love raises an activity, Like raises it a little, Never leaves it out. "
                "Pressing the chosen level again returns the activity to neutral, which is how a family stops having an opinion. "
                "In \"Only these\" mode the cards become activity toggles, and the mode cards above choose between the two.</p>",
    "anatomy": {
        "figure": box(card(chosen="love"), "18rem"),
        "callouts": [(20, 22), (20, 44), (50, 78)],
        "parts": [("Activity name", "<code>--text-label</code>, semibold; struck through at Never."),
                  ("Hint", "What the activity covers, <code>--text-caption</code>, muted."),
                  ("Levels", "Three radios in a pill track; the chosen one fills, Love in the accent colour.")],
    },
    "variants": [
        {"html": box(card(chosen="like"), "18rem"), "caption": "Mix: Like chosen.", "code": '<div class="activity-card">…<div class="level-picker" role="radiogroup">…</div></div>'},
        {"html": box(card(chosen="never"), "18rem"), "caption": "Mix: Never, the card dims.", "code": '<div class="activity-card activity-card--never">…</div>'},
        {"html": box(toggle(), "18rem"), "caption": "Only these: an activity toggle.", "code": '<button class="activity-toggle" aria-pressed="true">…</button>'},
        {"html": box('<div class="mode-cards mode-cards--2">'
                     '<button class="mode-card" type="button" role="radio" aria-checked="true"><span class="mode-card__label">A mix</span>'
                     '<span class="mode-card__note">Tell us what you love, like or never want</span></button>'
                     '<button class="mode-card" type="button" role="radio" aria-checked="false"><span class="mode-card__label">Only these</span>'
                     '<span class="mode-card__note">Suggest only the activities you pick</span></button></div>'),
         "caption": "Mode cards choose Mix or Only these; Discovery uses three.", "code": '<div class="mode-cards mode-cards--2" role="radiogroup">…</div>'},
    ],
    "sizes": {"na": "One size; the grid sets the card width: one column on phones, two from SM, three from XL (four toggles)."},
    "states": {"note": "Forced with <code>data-state</code> on the Love option.", "columns": [DEF, HOVER, FOCUS],
               "rows": [("Level", levels("Films", "like", "{s}"))]},
    "responsive": ["The grid is one column below 36rem, two from 36rem and three from 75rem.", "The levels stay one row of three equal parts."],
    "theming": "Like fills with <code>--color-fg-default</code>, Love with <code>--color-brand-accent</code> and Never with <code>--color-fg-muted</code>. All flip in dark theme.",
    "a11y": a11y("One <code>radiogroup</code> per activity; each option is a <code>radio</code> with <code>aria-checked</code>.",
                 "The group's name is \"{activity}: how much\" through <code>aria-label</code>, so a screen reader hears "
                 "\"Films: how much, Like, radio button, checked\".",
                 [ON_SURFACE, MUTED_SURFACE, RING_PAGE],
                 keys=[("<kbd>Tab</kbd>", "Moves to the chosen level of the next activity."),
                       ("<kbd>←</kbd> <kbd>→</kbd>", "Chooses the previous or next level."),
                       ("<kbd>Space</kbd>", "Chooses the level, or clears it when it is already chosen.")],
                 focus=RING, touch="Each option is at least <code>--target-comfortable</code> (44px) tall."),
    "content": ["Love, Like, Never: one word each, the same for every activity.", "Hints say what the activity covers, not why to pick it."],
    "dos": [
        (box(card(chosen="never"), "18rem"), "Let Never dim the card so the grid shows at a glance what is left out.",
         box(card(chosen="never").replace(" activity-card--never", ""), "18rem"), "Don't leave a never card looking the same as the others."),
        (box(card("Animals", "Farms, zoos, feeding time", "love"), "18rem"), "Let the hint say what the activity covers.",
         box(card("Animals", "Great fun for the whole family!", "love"), "18rem"),
         "Don't pitch the activity; a family can't choose a level without knowing what it covers."),
    ],
    "code": '<div class="activity-card"><p class="activity-card__name">Films</p><p class="activity-card__hint">…</p>\n'
            '  <div class="level-picker" role="radiogroup" aria-label="Films: how much">\n'
            '    <button class="level-picker__option level-picker__option--love" role="radio" aria-checked="false">Love</button>…\n  </div>\n</div>',
    "classes": [(".level-picker", "Pill track of three options."), (".level-picker__option", "One level; <code>--love</code> fills with the accent."),
                (".activity-grid", "<code>--mix</code> or <code>--only</code> grid of cards."), (".activity-card", "<code>--love</code>, <code>--never</code>."),
                (".activity-toggle", "Only these: a pressed toggle with <code>__box</code>."), (".mode-cards", "<code>--2</code> or <code>--3</code> columns of <code>.mode-card</code>.")],
    "sources": [PAGE, ONLY],
    "drift": "none. The shipped page draws the same levels with Angular buttons in personalisation.ts.",
}

not_interested = {
    "slug": "not-interested",
    "name": "Not interested",
    "group": "Oggio",
    "lead": "Hide one event and say why, from a card's ⋯ button or a labelled button on a pick.",
    "native": "Native <code>&lt;button&gt;</code> that opens a dialog with a <code>&lt;fieldset&gt;</code> of radios",
    "overview": "<p>Use wherever a household sees a suggestion: carousel cards get the ⋯ button, picks and day panels get the labelled button. "
                "The sheet names the event, offers reasons that say what each will change, and hides it. A toast confirms and offers Undo. "
                "Hidden events are listed on Personalisation with Bring back. Never shown to someone without a household.</p>",
    "anatomy": {
        "figure": box(part(SHEET, "ni-event") + REASONS),
        "callouts": [(10, 10), (20, 40), (30, 55)],
        "parts": [("Event", "Image, title and time, so it is clear what is hidden."),
                  ("Legend", "\"Tell us why, and we’ll get it right next time\"."),
                  ("Reasons", "Radios; each effect line says what the choice changes.")],
    },
    "variants": [
        {"html": block(ni(False)), "caption": "⋯ on a carousel card, bottom right.", "code": '<button class="ni-button" aria-label="Not interested: Farm feeding time">…</button>'},
        {"html": block(ni(True)), "caption": "Labelled, beside Save event on a pick.", "code": '<button class="btn btn--ghost btn--sm">…Not interested<span class="visually-hidden">: Farm feeding time</span></button>'},
        {"html": box('<ul class="hidden-list"><li class="hidden-row"><div><p class="hidden-row__title">Farm feeding time</p>'
                     '<p class="text-caption text-muted">Not into animals · Jul 10</p></div>'
                     '<button class="btn btn--ghost btn--sm" type="button">Bring back</button></li></ul>'),
         "caption": "Hidden list on Personalisation.", "code": '<ul class="hidden-list"><li class="hidden-row">…</li></ul>'},
    ],
    "sizes": {"na": "⋯ is 36px inside the card's padding; the labelled button is the small ghost button."},
    "states": {"note": "Forced with <code>data-state</code>.", "columns": [DEF, HOVER, FOCUS],
               "rows": [("⋯", ni(False, "{s}"))]},
    "responsive": ["The sheet is a bottom sheet on phones and a small centred dialog from SM.", "Reasons stack in one column at every width."],
    "theming": "Muted icon on transparent, filling <code>--color-bg-subtle</code> on hover; the chosen reason is outlined in <code>--color-accent</code>.",
    "a11y": a11y("Native buttons; the sheet is a modal dialog titled \"Not interested?\" with a radio group.",
                 "The ⋯ button's name is \"Not interested: {title}\"; the labelled button has the same name through <code>aria-label</code>.",
                 [MUTED_SURFACE, ON_SURFACE, RING_PAGE],
                 keys=BUTTON_KEYS, focus=RING + " Focus returns to the button when the sheet closes.",
                 touch="The ⋯ button is 36px with the card's padding around it, so the target clears 24px with spacing (WCAG 2.5.8)."),
    "content": ["Reasons name the thing: \"Not into animals\", \"Too far (27 min)\", \"Not Riverdale Farm\".",
                "Effects say what changes: \"Keeps trips to 22 min or less\".",
                "Toasts confirm in past tense: \"Hidden. We won’t suggest it again.\""],
    "dos": [
        (box(reason("Too far (27 min)", "Keeps trips to 22 min or less", True)), "Say what the reason will change.",
         box(reason("Too far", "", True)), "Don't leave the family guessing what a reason does."),
        (box(reason("Not into animals", "Stops suggesting animals", True)), "Keep each reason short and in the family's words.",
         box(reason("Set Animals to Never", "Stops suggesting animals", True)),
         "Don't word a reason as a setting; the effect line already says what changes."),
    ],
    "code": '<button class="ni-button" type="button" aria-label="Not interested: Farm feeding time"><svg class="icon" aria-hidden="true">…</svg></button>',
    "classes": [(".ni-button", "36px round ⋯ button."), (".ni-event", "Event summary in the sheet."), (".reason-list", "Fieldset of reasons."),
                (".reason-option", "One reason; <code>--on</code> when chosen."), (".hidden-list", "Hidden events on Personalisation."),
                (".hidden-row", "One hidden event with Bring back.")],
    "sources": [SHEET, "dialogs/not-interested/reason", PAGE],
    "drift": "The shipped ⋯ button is an Angular component (og-not-interested) with the same size and colours; its hover is the same subtle fill.",
}

COMPONENTS = [level_picker, not_interested]
