"""Lift a piece of markup out of a built mock, so a specimen is the mock's own markup and cannot drift from it.

part("pages/admin-carousels/default", "adm-crow", 4) returns the fifth element whose class list holds adm-crow,
with links, asset paths and ids made safe for a documentation page under components/ or patterns/.
"""
from __future__ import annotations

import re
from functools import lru_cache
from pathlib import Path

MOCKS = Path(__file__).resolve().parents[2] / "mocks"
_OPEN = re.compile(r"<([a-zA-Z][\w-]*)\b([^<>]*)>")


@lru_cache(maxsize=None)
def _read(source: str) -> str:
    return (MOCKS / f"{source}.html").read_text(encoding="utf-8")


def raw(source: str, cls: str, nth: int = 0) -> str:
    """The outer HTML of the nth element carrying class `cls` in docs/mocks/<source>.html."""
    text, seen = _read(source), -1
    for m in _OPEN.finditer(text):
        classes = re.search(r'class="([^"]*)"', m.group(2))
        if not classes or cls not in classes.group(1).split():
            continue
        seen += 1
        if seen < nth:
            continue
        tag, depth, pos = m.group(1), 1, m.end()
        step = re.compile(rf"<(/?){tag}\b[^<>]*>")
        while depth:
            n = step.search(text, pos)
            if n is None:
                raise SystemExit(f"{source}: unclosed <{tag} class={cls}>")
            depth += -1 if n.group(1) else 1
            pos = n.end()
        return text[m.start():pos]
    raise SystemExit(f"{source}: no element {nth} with class {cls}")


def clean(markup: str) -> str:
    """Make mock markup safe on a documentation page: no navigation, assets from docs/mocks, unique ids."""
    out = re.sub(r'\sdata-mock-href="[^"]*"', "", markup)
    out = re.sub(r'href="(?:\.\./)+(?:pages|dialogs|notifications)/[^"]*"', 'href="#"', out)
    out = re.sub(r'(src|href)="(?:\.\./){2}assets/', r'\1="../../mocks/assets/', out)
    out = re.sub(r'href="(?:\.\./){4}[^"]*"', 'href="#"', out)
    ids = set(re.findall(r'\sid="([^"]+)"', out))
    for i in sorted(ids, key=len, reverse=True):
        out = re.sub(rf'(\s(?:id|for|aria-labelledby|aria-describedby|aria-controls)=")({re.escape(i)})(")', r"\1\2-{n}\3", out)
    return out


def part(source: str, cls: str, nth: int = 0) -> str:
    return clean(raw(source, cls, nth))
