"""Admin · Tags, the Tags field and the Tags filter (L1-040, L2-391 to L2-396).

They follow the Tags screen of the Magic Patterns project "Oggio Admin"
(https://www.magicpatterns.com/os/sVeAehcvAd9E5jdqb96DGt?file=pUpGwohfUMDzFSPV66mgPL) and the tag field and filter group it shares with
Events, Add Event, Restaurants, Add Restaurant and Film Feed. Kept different on purpose (docs/design-parity.md): a tag is only its text,
and queries use the event picker's language (tag = "Date Night"). Its Manage tab (L2-398 to L2-400) follows the design except that
there is no "New tag" button and no "unused" count: a tag exists while something carries it.
Derived here: loading, empty, error, read-only, a tag that is too long, a failed save, a rename that merges and no matching tag.
"""
from html import escape

from admin import button, path

# Which tags each sample item carries. Staff write them; families never see them.
EVENT_TAGS = {"seashore": ["Toddler-friendly", "Hidden gem"], "printmaking": ["Rainy day", "Hidden gem"], "dino": ["Birthday-worthy"],
              "bats": ["New and exciting", "Hidden gem"], "lego": ["Rainy day", "Birthday-worthy"],
              "cinema": ["Date Night", "18+", "New and exciting", "Expensive"], "lanterns": ["Date Night", "New and exciting"]}
RESTAURANT_TAGS = {"pancake": ["Toddler-friendly", "Birthday-worthy"], "pasta": ["Date Night", "18+", "Birthday-worthy"],
                   "dumpling": ["Date Night", "18+", "New and exciting"], "canal": ["Hidden gem"]}
FILM_TAGS = {"Harbour Mice": ["Rainy day", "Toddler-friendly"], "The Lighthouse Fox": ["Rainy day"], "The Kite Makers": ["Date Night", "18+"]}
# Every tag in use with how many items carry it, most used first.
IN_USE = [("Date Night", 5), ("18+", 4), ("Rainy day", 4), ("New and exciting", 4), ("Hidden gem", 4), ("Birthday-worthy", 4),
          ("Toddler-friendly", 3), ("Expensive", 1)]
# Each tag's colour, what it means, and who first added it and when (L2-400). A tag with no colour is Sand.
STYLE = {"Date Night": ("rose", "Good for parents on a night off. Sitter recommended.", "Priya Shah", "2 May"),
         "18+": ("ink", "Adults only, for parents’ nights out.", "Priya Shah", "2 May"),
         "New and exciting": ("sun", "First time running, or new to the area this season.", "Tom Okafor", "2 May"),
         "Expensive": ("sand", "Over $15 a head. Worth it, but plan for it.", "Priya Shah", "4 May"),
         "Rainy day": ("sky", "Indoors, or mostly covered.", "Ellie Marsh", "6 May"),
         "Toddler-friendly": ("leaf", "Short, gentle and stroller-friendly.", "Ellie Marsh", "6 May"),
         "Hidden gem": ("sun", "Small, local, deserves more families.", "Tom Okafor", "9 May"),
         "Birthday-worthy": ("rose", "", "Tom Okafor", "15 May")}
COLOURS = ("sand", "sun", "leaf", "sky", "rose", "ink")
HINT = "Only admins see tags. Use them to find and group things."
X = '<svg class="icon icon--sm" aria-hidden="true" viewBox="0 0 24 24"><path d="M18 6 6 18M6 6l12 12"/></svg>'


def tag(label, *, remove=False, marked=False, negated=False):
    """One tag. `marked` is a tag that was searched for; `negated` one that is left out."""
    colour, meaning = STYLE.get(label, ("sand", ""))[:2]
    cls = ("adm-tag" + (f" adm-tag--{colour}" if colour != "sand" else "") + (" adm-tag--marked" if marked else "")
           + (" adm-tag--not" if negated else ""))
    cross = f'<button type="button" class="adm-tag__remove" aria-label="Remove {escape(label)}">{X}</button>' if remove else ""
    said = f' title="{escape(meaning)}"' if meaning else ""
    return f'<span class="{cls}"{said}><span>{escape(label)}</span>{cross}</span>'


def tag_list(labels, most=3, marked=()):
    """A row's first tags, then how many more."""
    if not labels:
        return ""
    more = f'<span class="adm-tags__more" title="{escape(", ".join(labels[most:]))}">+{len(labels) - most}</span>' if len(labels) > most else ""
    return ('<span class="adm-tags" role="list" aria-label="Tags">' + "".join(f'<span role="listitem">{tag(t, marked=t in marked)}</span>' for t in labels[:most])
            + more + '</span>')


def tag_field(labels, *, fid="tags", typed="", state="default"):
    """The Tags field (L2-393). States: default, suggestions, create, invalid, read-only, failed."""
    if state == "read-only":
        chips = "".join(tag(t) for t in labels) or '<span class="text-muted">No tags</span>'
        return (f'<div class="adm-tagfield"><p class="section-label" id="{fid}-label">Tags <span class="adm-tagfield__lock">Admin only</span></p>'
                f'<div class="adm-tagfield__read" role="group" aria-labelledby="{fid}-label">{chips}</div></div>')
    bad = state == "invalid"
    if bad:
        typed = "A very long tag that tries to describe the whole evening out in full"
    options = ""
    if state in ("suggestions", "create"):
        found = [(t, n) for t, n in IN_USE if t not in labels and typed.lower() in t.lower()][:6]
        rows = "".join(f'<li role="option" id="{fid}-opt-{n}" aria-selected="{str(n == 0).lower()}">{tag(t)}<small>{count} tagged</small></li>'
                       for n, (t, count) in enumerate(found))
        if state == "create":
            rows += f'<li role="option" id="{fid}-opt-new" aria-selected="{str(not found).lower()}">Create tag <b>“{escape(typed)}”</b></li>'
        options = f'<ul class="adm-tagfield__options" role="listbox" id="{fid}-options" aria-label="Tags in use">{rows}</ul>'
    count = f'<span class="field__counter">{len(typed)}/60</span>' if typed else ""
    note = ('<small id="{0}-hint" class="adm-issue" role="alert">Keep a tag to 60 characters.</small>' if bad else
            '<small id="{0}-hint" class="adm-issue" role="alert">Tags weren’t saved. Try again.</small>' if state == "failed" else
            '<small id="{0}-hint" class="text-caption">' + HINT + '</small>').format(fid)
    expanded = "true" if options else "false"
    box = (f'<input class="adm-tagfield__input" id="{fid}" type="text" role="combobox" aria-autocomplete="list" aria-expanded="{expanded}" '
           f'aria-controls="{fid}-options" aria-describedby="{fid}-hint" value="{escape(typed)}"'
           f'{" aria-invalid=" + chr(34) + "true" + chr(34) if bad else ""} placeholder="{"Add another" if labels else "Add a tag, for example Date Night"}">')
    return (f'<div class="adm-tagfield"><label class="section-label" for="{fid}">Tags <span class="adm-tagfield__lock">Admin only</span></label>'
            f'<div class="adm-tagfield__box{" adm-tagfield__box--invalid" if bad else ""}">{"".join(tag(t, remove=True) for t in labels)}{box}{options}</div>'
            f'<div class="adm-tagfield__foot">{note}{count}</div></div>')


def tag_filter(have, sid, *, need=(), without=(), any_of=False, find="", every=False):
    """The Tags group of a list's filters (L2-394). `have` is [(tag, rows that carry it)]."""
    chosen = [*need, *without]
    rest = [(t, n) for t, n in have if t not in chosen and find.lower() in t.lower()]
    shown = rest if every or find else rest[:6]
    back = path(sid, "tags")
    head = '<p class="pick-name">Tags' + (button("Clear", path(sid), "adm-text") if chosen else "") + '</p>'
    match = ""
    if len(need) > 1:
        match = ('<div class="adm-tagmatch" role="radiogroup" aria-label="Match">'
                 f'<button type="button" role="radio" aria-checked="{str(not any_of).lower()}" data-mock-href="{back}">All of them</button>'
                 f'<button type="button" role="radio" aria-checked="{str(any_of).lower()}" data-mock-href="{back}">Any of them</button></div>')
    word = "or" if any_of else "and"
    picked = ""
    if chosen:
        parts = []
        for n, t in enumerate(need):
            parts.append((f'<span class="adm-tagjoin">{word}</span>' if n else "") + tag(t, remove=True))
        parts += [f'<span class="adm-tagjoin adm-tagjoin--not">not</span>{tag(t, remove=True, negated=True)}' for t in without]
        picked = f'<div class="adm-tagpicked">{"".join(parts)}</div>'
    rows = "".join(
        f'<li><span class="adm-tagfilter__name">{tag(t)}<small>{n}</small></span>'
        f'<button type="button" class="adm-tagfilter__act" aria-label="Must have {escape(t)}" title="Must have" data-mock-href="{back}">+</button>'
        f'<button type="button" class="adm-tagfilter__act adm-tagfilter__act--not" aria-label="Leave out {escape(t)}" title="Leave out" data-mock-href="{back}">−</button></li>'
        for t, n in shown) or '<li class="text-muted">No tags match</li>'
    more = button(f"Show all {len(rest)}", back, "adm-text") if len(rest) > len(shown) else ""
    return (f'<div class="pick-group adm-tagfilter">{head}{match}{picked}'
            f'<input class="input" type="search" aria-label="Find a tag" placeholder="Find a tag" value="{escape(find)}">'
            f'<ul>{rows}</ul>{more}</div>')


def counts():
    """How many events, restaurants and films carry each tag in use."""
    found = {}
    for n, kind in enumerate((EVENT_TAGS, RESTAURANT_TAGS, FILM_TAGS)):
        for labels in kind.values():
            for label in labels:
                found.setdefault(label, [0, 0, 0])[n] += 1
    return found


def register(group, shell, skeleton, icon, empty, retry, toast, dialog):
    def i(name):
        return icon(name, "icon icon--sm")

    # Kind, title, one line about it, its picture and its tags.
    ITEMS = [("Event", "Outdoor cinema on the lawns", "Fri 20 Jun · 19:30 · Preston Park", "admin/c1", EVENT_TAGS["cinema"], path("event-details")),
             ("Event", "Midsummer lantern parade", "Sat 28 Jun · 19:00 · Hove Lawns", "admin/l1", EVENT_TAGS["lanterns"], path("event-details")),
             ("Restaurant", "Pasta Corner", "Italian · Centretown · $$", "carousels/food", RESTAURANT_TAGS["pasta"], path("add-restaurant", "edit")),
             ("Restaurant", "Little Dumpling", "Chinese · Chinatown · $", "carousels/food", RESTAURANT_TAGS["dumpling"], path("add-restaurant", "edit")),
             ("Film", "The Kite Makers", "G · 1h 28m · In theatres Fri, Jun 26", "lighthouse-fox", FILM_TAGS["The Kite Makers"], path("film-feed", "tags")),
             ("Event", "Storytime & Lego club", "Wed 18 Jun · 16:00 · Jubilee Library", "admin/l1", EVENT_TAGS["lego"], path("event-details")),
             ("Restaurant", "Maple Pancake House", "Brunch · The Glebe · $", "carousels/food", RESTAURANT_TAGS["pancake"], path("add-restaurant", "edit"))]
    SYMBOL = {"Event": "calendar", "Restaurant": "utensils", "Film": "clapperboard"}

    def here(state="default"):
        return path("tags", state)

    def result(item, need, state, first):
        kind, title, line, picture, labels, link = item
        ordered = sorted(labels, key=lambda t: t not in need)
        edit = ""
        if state != "read-only":
            edit = button(i("pencil") + "Edit tags", here("editing"), "pick-round", f' aria-label="Edit tags of {escape(title)}"')
        editor = ""
        if first and state in ("editing", "creating", "tag-invalid", "save-failed"):
            field = {"editing": dict(typed="", state="suggestions"), "creating": dict(typed="Sitter needed", state="create"),
                     "tag-invalid": dict(state="invalid"), "save-failed": dict(state="failed")}[state]
            editor = (f'<div class="adm-tagedit" role="group" aria-label="Tags of {escape(title)}">{tag_field(labels, fid="row-tags", **field)}'
                      + button("Done", here(), "btn") + '</div>')
        return (f'<li class="adm-tagged"><a class="adm-tagged__open" href="{link}"><span class="adm-thumb"><img src="../../assets/{picture}.jpg" alt=""></span>'
                f'<span class="adm-summary"><small class="adm-tagged__kind">{i(SYMBOL[kind])}{kind}</small><b class="adm-crop" title="{escape(title)}">{escape(title)}</b>'
                f'<small class="adm-crop">{line}</small></span></a>'
                f'<div class="adm-tagged__tags">{tag_list(ordered, 6, need)}</div>{edit}{editor}</li>')

    def tabs(chosen):
        out = ""
        for name, label, target in (("find", "Find by tag", here()), ("manage", "Manage tags", here("manage"))):
            on = name == chosen
            out += (f'<button class="tab" type="button" role="tab" id="tab-{name}" aria-selected="{str(on).lower()}"'
                    + ("" if on else f' tabindex="-1" data-mock-href="{target}"') + (' aria-controls="tag-panel"' if on else "") + f'>{label}</button>')
        return f'<div class="tabs adm-tabs" role="tablist" aria-label="Tags">{out}</div>'

    MANAGED = counts()

    def manage_list(state):
        """The Manage tags tab (L2-398): every tag in use, how much it is used and who first added it."""
        find = "Snow" if state == "manage-no-match" else ""
        order = sorted(MANAGED, key=lambda label: (-sum(MANAGED[label]), label.lower()))
        if state == "manage-a-z":
            order = sorted(MANAGED, key=str.lower)
        tools = ('<div class="adm-event-tools adm-tagtools">'
                 f'<form class="search" role="search" action="{here("manage")}">{i("search")}<input class="input" type="search" aria-label="Find a tag" '
                 f'placeholder="Find a tag" value="{escape(find)}"></form>'
                 '<label class="adm-tagsort"><span class="sr-only">Sort</span><select class="select" aria-label="Sort">'
                 + "".join(f'<option{" selected" if (state == "manage-a-z") == (o == "A–Z") and o != "Newest" else ""}>{o}</option>'
                           for o in ("Most used", "A–Z", "Newest")) + '</select></label></div>')
        if find:
            return tools + empty(f"No tag matches “{find}”.", "Check the spelling, or clear the search to see every tag.",
                                 button("Clear search", here("manage"), "btn"), "search")
        head = ('<div class="adm-taghead" aria-hidden="true"><span>Tag</span><span>Events</span><span>Restaurants</span><span>Films</span>'
                '<span>Made by</span><span></span></div>')
        rows = ""
        for label in order:
            e, r, f = MANAGED[label]
            colour, meaning, by, when = STYLE.get(label, ("sand", "", "Priya Shah", "1 Jun"))
            said = f'<p class="adm-tagmeaning">{escape(meaning)}</p>' if meaning else '<p class="adm-tagmeaning adm-tagmeaning--none">No description</p>'
            num = lambda n, word: f'<span class="adm-tagnum{" adm-tagnum--none" if not n else ""}"><b>{n}</b><span class="adm-tagnum__word"> {word}</span></span>'
            acts = (button(i("pencil"), here("edit-tag"), "btn btn--ghost btn--icon", f' aria-label="Rename or edit {escape(label)}"')
                    + button(i("merge"), here("merge-tag"), "btn btn--ghost btn--icon", f' aria-label="Merge {escape(label)} into another tag"')
                    + button(i("trash"), here("delete-tag"), "btn btn--ghost btn--icon", f' aria-label="Delete {escape(label)}"'))
            rows += (f'<li class="adm-tagrow"><div class="adm-tagrow__tag"><a class="adm-tagrow__find" href="{here()}" '
                     f'aria-label="Find everything tagged {escape(label)}">{tag(label)}</a>{said}</div>'
                     f'<p class="adm-tagrow__counts">{num(e, "events")}{num(r, "restaurants")}{num(f, "films")}</p>'
                     f'<p class="adm-tagrow__by">{by} · {when}</p><div class="adm-tagrow__acts">{acts}</div></li>')
        return tools + head + f'<ul class="adm-list adm-taglist" aria-label="Tags in use">{rows}</ul>'

    def edit_dialog(state):
        name = {"edit-tag-merge": "Hidden gem", "edit-tag-invalid": "Date Night, sitter recommended for every family that books it early"}.get(state, "Date night")
        bad = state == "edit-tag-invalid"
        colour = "rose"
        problem = "A tag can’t contain a comma or a line break." if bad else ""
        hint = problem or "Up to 60 characters. Matching ignores capitals."
        swatches = "".join(f'<button type="button" class="adm-swatch adm-swatch--{c}" role="radio" aria-checked="{str(c == colour).lower()}" '
                           f'aria-label="{c.title()}"><span></span></button>' for c in COLOURS)
        merge = ('<p class="adm-alert adm-alert--info" role="status">' + i("info") + '<span>“Hidden gem” is already a tag. Saving merges the two.</span></p>'
                 if state == "edit-tag-merge" else "")
        error = ('<p class="adm-alert" role="alert">' + i("alert-circle") + '<span>Couldn’t save the change. Try again.</span></p>'
                 if state == "edit-tag-failed" else "")
        body = (error + f'<div class="field"><label class="label" for="tag-name">Name</label>'
                f'<input class="input{" input--invalid" if bad else ""}" id="tag-name" value="{escape(name)}" aria-describedby="tag-name-hint"'
                f'{" aria-invalid=" + chr(34) + "true" + chr(34) if bad else ""}>'
                f'<p class="adm-tagfield__foot text-caption{" text-danger" if bad else ""}" id="tag-name-hint"><span>{hint}</span><span>{len(name)}/60</span></p></div>'
                f'<fieldset class="adm-swatches"><legend class="label">Colour</legend><div role="radiogroup" aria-label="Colour">{swatches}</div></fieldset>'
                '<div class="field"><label class="label" for="tag-meaning">What it means <span class="text-muted">· optional</span></label>'
                '<textarea class="input" id="tag-meaning" rows="2" placeholder="So other admins use it the same way">'
                'Good for parents on a night off. Sitter recommended.</textarea></div>'
                f'<p class="adm-tagpreview"><span class="text-muted">Preview</span>{tag("Date Night") if not bad else tag("Date Night")}'
                '<span class="text-caption">Renames it on 5 items</span></p>' + merge)
        foot = button("Cancel", here("manage"), "btn btn--ghost") + button("Save", here("manage-saved"), "btn btn--primary", " disabled" if bad else "")
        return dialog("Edit “Date Night”", body, foot, under=page_manage("manage"), close_href=here("manage"))

    def merge_dialog():
        n = sum(MANAGED["Hidden gem"])
        options = "".join(f'<option{" selected" if label == "New and exciting" else ""}>{escape(label)}</option>' for label in MANAGED if label != "Hidden gem")
        body = (f'<p class="adm-tagmerge">{tag("Hidden gem")}{i("arrow-right")}{tag("New and exciting")}</p>'
                f'<div class="field"><label class="label" for="merge-into">Merge into</label><select class="select" id="merge-into">{options}</select></div>'
                f'<p class="text-muted">The {n} items tagged “Hidden gem” will be tagged “New and exciting” instead, and “Hidden gem” goes away.</p>')
        foot = button("Cancel", here("manage"), "btn btn--ghost") + button("Merge", here("manage-merged"), "btn btn--primary")
        return dialog("Merge tags", body, foot, under=page_manage("manage"), close_href=here("manage"))

    def delete_dialog():
        e, r, f = MANAGED["Expensive"]
        body = (f'<p class="text-muted">It comes off {e} event{"s" if e != 1 else ""}, {r} restaurants and {f} films. '
                'A query that uses it finds nothing for that part.</p>')
        foot = button("Keep it", here("manage"), "btn btn--ghost", " autofocus") + button("Delete tag", here("manage-deleted"), "btn btn--danger")
        return dialog("Delete “Expensive”?", body, foot, under=page_manage("manage"), close_href=here("manage"), sm=True, alert=True)

    def page_manage(state):
        note = f'{i("lock")}Admin only · {len(MANAGED)} tags across events, restaurants and films'
        head = f'<div class="page-head adm-heading"><div><h1>Tags</h1><p class="text-muted adm-tagnote">{note}</p></div></div>' + tabs("manage")
        if state == "manage-loading":
            body = skeleton()
        else:
            body = manage_list(state)
        return shell("tags", head + f'<div class="adm-tabpanel" id="tag-panel" role="tabpanel" aria-labelledby="tab-manage">{body}</div>')

    def manage(state):
        if state in ("edit-tag", "edit-tag-merge", "edit-tag-invalid", "edit-tag-failed"):
            return edit_dialog(state)
        if state == "merge-tag":
            return merge_dialog()
        if state == "delete-tag":
            return delete_dialog()
        said = {"manage-saved": "Saved “Date Night”. Every tagged item shows the new name.",
                "manage-merged": "Merged “Hidden gem” into “New and exciting”.", "manage-deleted": "Deleted “Expensive”."}.get(state)
        return page_manage(state) + (toast(said) if said else "")

    def page(state):
        quiet = state in ("loading", "error", "empty", "forbidden")
        total = 0 if state == "empty" else len(IN_USE)
        note = "&nbsp;" if state in ("loading", "error", "forbidden") else f'{i("lock")}Admin only · {total} tags across events, restaurants and films'
        head = f'<div class="page-head adm-heading"><div><h1>Tags</h1><p class="text-muted adm-tagnote">{note}</p></div></div>'
        if not quiet:
            head += tabs("find")
        if state == "loading":
            return shell("tags", head + skeleton())
        if state == "error":
            return shell("tags", head + empty("Couldn’t load tags.", "Check your connection and try again.", button("Try again", here(), "btn"), "wifi-off"))
        if state == "forbidden":
            return shell("tags", head + empty("You don’t have access to Tags", "Ask an owner to add you to Oggio Admin, then sign in again.",
                                              button("Back to Events", path("events"), "btn"), "lock"))
        if state == "empty":
            return shell("tags", head + empty("Nothing is tagged yet.", "Add a tag to an event, a restaurant or a film to find it here.",
                                              button("Go to Events", path("events"), "btn"), "tag"))
        any_of = state == "any"
        need = [] if state == "everything" else ["Date Night", "Snow day"] if state == "no-results" else ["Date Night", "18+"]
        without = ["Expensive"] if state == "leave-out" else []
        asked = state in ("query", "query-invalid")

        def fits(item):
            labels = item[4]
            if any(t in labels for t in without):
                return False
            return not need or (any if any_of else all)(t in labels for t in need)
        found = [] if state == "query-invalid" else [x for x in ITEMS if fits(x)]
        if asked:
            from query import query_field, FIELD, OP, VALUE, ERROR
            wrong = state == "query-invalid"
            words = ([(FIELD, "tag"), (OP, "="), (VALUE, '"Date Night"'), (ERROR, "AND tags")] if wrong else
                     [(FIELD, "tag"), (OP, "="), (VALUE, '"Date Night"'), (OP, "AND"), (FIELD, "tag"), (OP, "="), (VALUE, '"18+"')])
            box = ('<div class="adm-tagfind__head"><p class="pick-name">Query across events, restaurants and films</p>'
                   + button("Back to tags", here(), "adm-text") + '</div>'
                   + query_field(i, "Tag query", words, 'tag = "Date Night" AND NOT tag = "Fitness"', here("query"),
                                 "Unknown field. Try title. (column 24)" if wrong else "")
                   + ('' if wrong else '<p class="pick-small">Same language as the event picker. A restaurant or a film has no date, so a test of a date leaves it out.</p>'))
        else:
            word = "or" if any_of else "and"
            chips = "".join((f'<span class="adm-tagjoin">{word}</span>' if n else "") + tag(t, remove=True) for n, t in enumerate(need))
            chips += "".join(f'<span class="adm-tagjoin adm-tagjoin--not">not</span>{tag(t, remove=True, negated=True)}' for t in without)
            popular = "".join(f'<button type="button" class="adm-tagpick" data-mock-href="{here()}">{tag(t)}</button>'
                              for t, _ in [x for x in IN_USE if x[0] not in need and x[0] not in without][:6])
            text = (f'tag = "{need[0]}" {"OR" if any_of else "AND"} tag = "{need[1]}"' if len(need) > 1 else "")
            if without:
                text += f' AND NOT tag = "{without[0]}"'
            box = ('<div class="adm-tagfind__head"><p class="pick-name" id="tagged-with">Tagged with</p>'
                   '<div class="adm-tagmatch" role="radiogroup" aria-label="Match">'
                   f'<button type="button" role="radio" aria-checked="{str(not any_of).lower()}" data-mock-href="{here()}">All of them <span>· AND</span></button>'
                   f'<button type="button" role="radio" aria-checked="{str(any_of).lower()}" data-mock-href="{here("any")}">Any of them <span>· OR</span></button></div></div>'
                   f'<div class="adm-tagfield__box">{chips}<input class="adm-tagfield__input" type="text" role="combobox" aria-expanded="false" aria-controls="find-options" '
                   f'aria-labelledby="tagged-with" placeholder="{"Add a tag" if need else "Type a tag, for example Date Night"}"></div>'
                   f'<div class="adm-tagpopular"><span class="text-caption">Popular:</span>{popular}</div>'
                   f'<div class="adm-tagfind__foot"><code>{escape(text) or "No tags chosen. Showing everything tagged."}</code>'
                   + button(i("code") + "Edit as query", here("query"), "pick-round") + '</div>')
        body = f'<section class="adm-tagfind" aria-label="Find by tag">{box}</section>'
        kinds = "".join(f'<button type="button" class="pick-pill" aria-pressed="true" data-mock-href="{here()}">{i(SYMBOL[k])}{k}s '
                        f'<span>{sum(x[0] == k for x in found)}</span></button>' for k in ("Event", "Restaurant", "Film"))
        body += (f'<div class="adm-event-tools"><div class="pick-pills" role="group" aria-label="Kinds">{kinds}</div>'
                 f'<form class="search" role="search" action="{here()}">{i("search")}<input class="input" type="search" aria-label="Search titles and tags" placeholder="Search titles and tags"></form></div>')
        things = "thing" if len(found) == 1 else "things"
        said = ""
        if not asked and len(need) > 1:
            said = f' tagged with {"any" if any_of else "all"} of ' + (" or " if any_of else " and ").join(f"“{t}”" for t in need)
        elif not asked and need:
            said = f" tagged with “{need[0]}”"
        body += f'<p class="adm-tagcount" role="status"><b>{len(found)}</b> {things}{said}</p>'
        if state == "query-invalid":
            body += empty("Fix the query to see results", "The problem and where it starts are under the query.", "", "code")
        elif not found:
            body += empty("Nothing has all of those tags", "No event, restaurant or film carries both “Date Night” and “Snow day”.",
                          button("Match any of them instead", here("any"), "btn"), "tag")
        else:
            body += '<ul class="adm-list adm-taggedlist">' + "".join(result(x, need, state, n == 0) for n, x in enumerate(found)) + '</ul>'
        return shell("tags", head + body, editor=state == "read-only") + (toast("Tags saved") if state == "saved" else "")

    states = ("default", "loading", "empty", "error", "forbidden", "any", "leave-out", "everything", "no-results", "query", "query-invalid",
              "editing", "creating", "tag-invalid", "save-failed", "saved", "read-only")
    variants = {s: page(s) for s in states}
    for s in ("manage", "manage-loading", "manage-no-match", "manage-a-z", "edit-tag", "edit-tag-merge", "edit-tag-invalid", "edit-tag-failed",
              "merge-tag", "delete-tag", "manage-saved", "manage-merged", "manage-deleted"):
        variants[s] = manage(s)
    group("tags", "Tags", "L2-391 L2-393 L2-395 L2-396 L2-398 L2-399 L2-400", variants, route="/tags")
