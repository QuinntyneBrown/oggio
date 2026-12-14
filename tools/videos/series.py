"""Read the journey catalogue, narration, visual cues and design evidence."""

import csv
import json
from pathlib import Path
import re
from dataclasses import dataclass

ROOT = Path(__file__).resolve().parents[2]
DOCS = ROOT / "docs"
VIDEOS = DOCS / "videos"
ASSETS = VIDEOS / "assets"
CACHE = VIDEOS / ".cache"
MOCKS = DOCS / "mocks"
DESIGNS = DOCS / "detailed-designs"
PARTS = ["The journey", "The experience", "Design system", "Implementation", "Exceptions", "Acceptance"]


def read(path):
    return path.read_text(encoding="utf-8-sig").strip()


def write(path, content):
    path.write_text(content.strip() + "\n", encoding="utf-8", newline="\n")


def journey_fields(row):
    title, goal, ids = (cell.strip() for cell in row.split("|")[1:4])
    link = re.fullmatch(r"\[([^\]]+)\]\(.+\)", title)
    return (link[1] if link else title), goal, ids


screens = {s["id"]: s for s in json.loads(read(MOCKS / "manifest.json"))["screens"]}
flows = {p.stem[9:]: p for p in DESIGNS.glob("*/*/diagrams/sequence-*.puml")}
owners = dict(
    re.findall(
        r"\[\x60L2-(\d+)\x60\].*?\| \[[^\]]+\]\(([^)]+?)/README.md#requirements\)", read(DESIGNS / "README.md")
    )
)
spec = dict(re.findall(r"^## L2-(\d+): (.*?)(?=^## |\Z)", read(DOCS / "specs/L2.md"), re.M | re.S))
journeys = [journey_fields(row) for row in read(DOCS / "journeys.md").splitlines() if "| L2-" in row]
references = {
    (int(episode), key): [int(k) for k in numbers.split()]
    for path in Path(__file__).parent.glob("criteria-*.tsv")
    for episode, key, numbers in csv.reader(read(path).splitlines(), delimiter="\t")
}


@dataclass
class Slide:
    visual: str
    title: str
    detail: str

    def __post_init__(self):
        self.kind, key = self.visual.split(":")
        self.slug, _, self.selector = key.partition("/")
        self.name = re.sub("[^a-z0-9-]+", "-", self.visual).strip("-")
        if self.kind == "component":
            component, _, variant = key.partition("@")
            self.variant = int(variant or 1)
            self.source = DOCS / "design-system/components" / f"{component}.html"
            self.label = component.replace("-", " ").capitalize()
        elif self.kind == "flow":
            self.source = flows[key]
            self.label = self.source.parents[1].name.replace("-", " ").capitalize()
        else:
            if self.kind not in ("phone", "dark", "wide", "tablet", "focus"):
                raise ValueError(self.visual)
            screen, _, state = self.slug.partition(".")
            model = screens[screen]
            self.source = MOCKS / (model["kind"] + "s") / screen / ((state or "default") + ".html")
            self.label = model["title"]
        if not self.source.is_file():
            raise FileNotFoundError(self.source)
        self.image = ASSETS / (self.name + ".png")

    def diagram(self):
        # Project the existing UML messages into an ordered, readable excerpt.
        uml = read(self.source)
        actors = dict((k, v) for v, k in re.findall(r'^\s*\w+ "(.+?)" as (\w+)', uml, re.M))
        rows = []
        branch = ""
        for line in uml.splitlines():
            if line.startswith(("alt ", "else ", "opt ", "loop ")):
                branch = line.split(" ", 1)[1]
            if line == "end":
                branch = ""
            message = re.match(r"(\w+) -+> (\w+)\s*:\s*(.+)", line.strip())
            if not message:
                continue
            a, b, action = message.groups()
            action = re.sub(r"^L2-\d+ ", "", action).replace(r"\n", " ")
            rows.append((actors[a], actors[b], action, branch, "L2-" in line))
        if not rows:
            raise ValueError(self.source)
        # Prefer requirement-bearing exchanges, preserving message order.
        indices = [i for i, row in enumerate(rows) if row[-1]][:5]
        for i in [0, len(rows) - 1, len(rows) // 2, 1, len(rows) - 2, *range(len(rows))]:
            if len(indices) < 5 and i not in indices and 0 <= i < len(rows):
                indices.append(i)
        return [rows[i] for i in sorted(indices)]


class Episode:
    def __init__(self, number):
        self.number = number
        self.title, self.goal, ids = journeys[number - 1]
        self.slug = f"{number:02}-" + self.title.lower().replace("'", "").replace(" ", "-")
        self.folder = VIDEOS / self.slug
        self.ids = [
            f"{k:03}"
            for a, b in re.findall(r"L2-(\d+)(?:–L2-(\d+))?", ids)
            for k in range(int(a), int(b or a) + 1)
        ]
        self.designs = list(dict.fromkeys(owners[k] for k in self.ids))
        self.checks = {}
        for k in self.ids:
            scenes = references[(number, k)]
            if len(scenes) != len(re.findall(r"^\d+\. ", spec[k], re.M)) or not all(
                1 <= i <= 12 for i in scenes
            ):
                raise ValueError(f"Check the criterion links for {number} / L2-{k}")
            self.checks[k] = scenes
        blocks = re.split(r"\n\s*\n", read(self.folder / "script.md"))
        if not blocks[0].startswith(f"# {number:02} · ") or blocks[1::3] != ["## " + p for p in PARTS]:
            raise ValueError(f"Expected title and six chapter pairs for {self.slug}")
        self.speech = [b.strip() for b in blocks if not b.startswith("#")]
        self.words = sum(len(b.split()) for b in self.speech)
        self.cues = [" ".join(p.split()[:7]) for p in self.speech]
        if (
            len(self.speech) != 12
            or not 750 <= self.words <= 1500
            or any("\n" in b or re.search(r"[\[\]<>|]|https?://", b) for b in self.speech)
        ):
            raise ValueError(f"{self.slug} has invalid narration or length ({self.words} words)")
        if any(" ".join(self.speech).count(cue) != 1 for cue in self.cues):
            raise ValueError(f"Ambiguous narration cues in {self.slug}")
        self.slides = [
            Slide(*line)
            for line in csv.reader(read(self.folder / "storyboard.tsv").splitlines(), delimiter="\t")
        ]
        if len(self.slides) != 12 or not {"component", "flow", "phone"} <= {s.kind for s in self.slides}:
            raise ValueError(f"Incomplete board for {self.slug}")
        for s in self.slides:
            if s.kind == "flow":
                s.diagram()
        self.cache = CACHE / self.slug
        self.cache.mkdir(parents=True, exist_ok=True)

    def estimate(self):
        return [len(p.split()) * 60 / 150 + 0.55 for p in self.speech]

    def video(self, draft):
        return self.folder / (self.slug + (".preview" if draft else "") + ".mp4")

    def criteria(self):
        return sum(map(len, self.checks.values()))
