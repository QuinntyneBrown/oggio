"""Markup helpers for specimens. Icons and art come from the mock builder, so they stay identical."""
from __future__ import annotations

import ast
from pathlib import Path

_source = (Path(__file__).resolve().parents[2] / "mocks" / "src" / "build.py").read_text(encoding="utf-8")
_wanted = {"ICONS", "MARK_SVG", "CONF_LABEL", "icon", "mark", "wordmark", "landscape", "art", "confidence", "esc"}
_ns: dict = {}
for _node in ast.parse(_source).body:
    name = getattr(_node, "name", None)
    if isinstance(_node, ast.Assign) and isinstance(_node.targets[0], ast.Name):
        name = _node.targets[0].id
    if name in _wanted:
        exec(compile(ast.Module(body=[_node], type_ignores=[]), "mocks/src/build.py", "exec"), _ns)

ICONS = _ns["ICONS"]          # name -> inner SVG
icon = _ns["icon"]            # icon("plus", "icon") -> <svg ...>
mark = _ns["mark"]            # mark("mark--muted") -> the Oggio mark
wordmark = _ns["wordmark"]    # wordmark("wordmark--lg") -> the wordmark
art = _ns["art"]              # art("art--pick", "art--leaf") -> landscape illustration
confidence = _ns["confidence"]  # confidence("verified"|"likely"|"early")
