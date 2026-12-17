"""The Admin query field: a query coloured by its parts, with suggestions for the next word.

The event picker and Sources share it. The real field colours the words as they are typed.
"""
from html import escape


def query_field(icon, label, words, placeholder, clear="", error="", suggestions=(), active=-1):
    """`words` holds (kind, text) pairs: field, op, value, keyword, mark or error, or None for plain text."""
    text = " ".join(word for _, word in words)
    ink = " ".join(f'<span class="adm-query__{kind}">{escape(word)}</span>' if kind else escape(word) for kind, word in words)
    slug = label.lower().replace(" ", "-")
    bad = f' aria-invalid="true" aria-describedby="{slug}-error"' if error else ""
    pointed = f' aria-controls="{slug}-next"' if suggestions else ""
    if active >= 0:
        pointed += f' aria-activedescendant="{slug}-next-{active}"'
    options = "".join(
        f'<li role="option" id="{slug}-next-{n}" aria-selected="{str(n == active).lower()}"><code>{escape(name)}</code>{f"<span>{hint}</span>" if hint else ""}</li>'
        for n, (name, hint) in enumerate(suggestions))
    listbox = f'<ul class="adm-query__next" role="listbox" aria-label="Suggestions" id="{slug}-next">{options}</ul>' if options else ""
    cross = (f'<button type="button" class="adm-query__clear" aria-label="Clear query" data-mock-href="{clear}">{icon("x")}</button>'
             if text else "")
    mistake = f'<p class="adm-query__mistake" id="{slug}-error" role="alert">{icon("alert-circle")}{error}</p>' if error else ""
    return (f'<div class="adm-query{" adm-query--wrong" if error else ""}{" adm-query--open" if options else ""}"><div class="adm-query__box">'
            f'<div class="adm-query__text"><div class="adm-query__ink" aria-hidden="true">{ink or f"<i>{escape(placeholder)}</i>"}&#8203;</div>'
            f'<textarea aria-label="{label}" aria-autocomplete="list" rows="1" maxlength="2000" spellcheck="false" placeholder="{escape(placeholder)}"{bad}{pointed}>{escape(text)}</textarea></div>'
            f'{cross}<button type="button" class="btn btn--sm">Apply</button></div>{listbox}</div>{mistake}')


FIELD, OP, VALUE, KEYWORD, ERROR = "field", "op", "value", "keyword", "error"
