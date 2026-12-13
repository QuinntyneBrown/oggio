"""Validate one spec file on its own: python docs/design-system/src/check_spec.py c_inputs|patterns"""
import os
import sys
from pathlib import Path

os.environ["SPEC_ONLY"] = name = sys.argv[1]
sys.path.insert(0, str(Path(__file__).resolve().parent))
import build  # noqa: E402

problems = []
pages = [(c, build.component_page) for c in build.COMPONENTS] + [(p, build.pattern_page) for p in build.PATTERNS]
for spec, render in pages:
    page = render(spec)
    for s in spec["sources"]:
        if not (build.MOCKS / f"{s}.html").is_file():
            problems.append(f'{spec["slug"]}: no mock {s}')
    if render is build.component_page:
        if not build.section_css(spec["slug"]):
            problems.append(f'{spec["slug"]}: no "component: {spec["slug"]}" section in components.css')
        if len(spec["dos"]) < 2:
            problems.append(f'{spec["slug"]}: needs two do/don\'t pairs')
    for literal in __import__("re").findall(r'style="[^"]*(#[0-9a-fA-F]{3,8}|rgb\(|\bwhite\b|\bblack\b)[^"]*"', page):
        problems.append(f'{spec["slug"]}: raw colour {literal} in a style attribute')
    print("ok", spec["slug"])
print("\n".join(problems) or f"{len(pages)} specs valid")
sys.exit(1 if problems else 0)
