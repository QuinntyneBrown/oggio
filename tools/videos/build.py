"""Produce, check or re-index the Oggio journey films from the project root."""

import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys

from deck import build_deck
from encode import encode, verify, track
from guide import guide, index
from series import CACHE, Episode, journeys, write
from speech import narrate, prepare, synthesize

HERE = Path(__file__).resolve().parent


def prepare_stage(refresh):
    bundle = HERE / "node_modules/.bin" / ("esbuild.cmd" if os.name == "nt" else "esbuild")
    if not bundle.exists():
        raise RuntimeError("Install the pinned renderer with npm ci --prefix tools/videos")
    subprocess.run(
        [str(bundle), "stage.js", "--bundle", "--minify", f'--outfile={CACHE/"stage.js"}'], check=True, cwd=HERE
    )
    if refresh or any(
        not (CACHE / f"{prop}.glb").exists() for prop in ("calendar", "phone", "browser", "mark")
    ):
        portable = list(CACHE.glob("blender-*-windows-x64/blender.exe"))
        cmd = os.getenv("BLENDER_PATH") or shutil.which("blender") or (str(portable[-1]) if portable else None)
        if not cmd:
            raise RuntimeError(
                "Set BLENDER_PATH to a Blender executable or unpack portable Blender under docs/videos/.cache"
            )
        subprocess.run(
            [cmd, "-b", "--factory-startup", "--python-exit-code", "1", "-P", str(HERE / "props.py")],
            check=True,
        )


def validate(episodes):
    ids = set()
    words = 0
    characters = 0
    for ep in episodes:
        seconds = ep.estimate()
        if min(seconds) < 4 or max(seconds) > 90 or not 300 <= sum(seconds) + 3 <= 600:
            raise ValueError(f"Check scene lengths for {ep.slug}")
        chunks = prepare(ep.speech)
        characters += sum(len(chunk) for scene in chunks for chunk in scene)
        ids.update(ep.ids)
        words += ep.words
        print(f"{ep.slug} · {ep.words} words · {sum(seconds)+3:.1f}s estimated · {ep.criteria()} checks")
    print(f"{len(episodes)} films · {len(ids)} requirements · {words} words · {characters} speech characters")


def write_timing(ep, durations, draft):
    timing = {
        "narrated": not draft,
        "scenes": [
            {"cue": cue, "start": sum(durations[:i]), "duration": seconds}
            for i, (cue, seconds) in enumerate(zip(ep.cues, durations))
        ],
    }
    write(ep.cache / "timing.json", json.dumps(timing, indent=2))


def run(args):
    numbers = args.episode or range(1, len(journeys) + 1)
    episodes = [Episode(n) for n in dict.fromkeys(numbers)]
    if args.index:
        for ep in episodes:
            draft = not ep.video(False).is_file()
            if draft:
                durations = ep.estimate()
                durations[-1] += 3
                write_timing(ep, durations, draft)
            elif (ep.cache / "timing.json").is_file():
                data = json.loads((ep.cache / "timing.json").read_text(encoding="utf-8"))
                if not data["narrated"]:
                    continue
                durations = [scene["duration"] for scene in data["scenes"]]
            else:
                continue
            guide(ep, durations, draft)
        index()
        return
    validate(episodes)
    if args.check:
        return
    if args.verify:
        for ep in episodes:
            draft = not ep.video(False).is_file()
            path = ep.video(draft)
            duration = verify(path)
            print(f"Checked {path.name} · {duration:.2f}s")
        return
    if args.narrate:
        for ep in episodes:
            seconds = sum(map(len, narrate(ep.speech))) / 48000
            print(f"Spoke {ep.slug} · {seconds:.1f}s", flush=True)
        return
    from capture import browser

    prepare_stage(args.refresh)
    draft = not args.final
    with browser() as studio:
        try:
            for ep in episodes:
                print(f"Preparing {ep.slug}", flush=True)
                if not args.slides_only:
                    track(ep.number)
                durations = ep.estimate() if draft else synthesize(ep.folder, ep.speech)
                durations[-1] += 3
                if not 300 <= sum(durations) <= 600:
                    raise ValueError(f"Check narration runtime for {ep.slug}")
                studio.render(ep, args.refresh)
                build_deck(ep, durations)
                studio.frames(ep)
                if not args.slides_only:
                    studio.swipes(ep)
                    encode(ep, durations, draft)
                write_timing(ep, durations, draft)
                guide(ep, durations, draft)
        finally:
            index()


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument(
        "--check", "--dry-run", action="store_true", help="Check narration, timing and sources offline"
    )
    mode.add_argument(
        "--slides-only", action="store_true", help="Build HTML, posters and check every slide in Chrome"
    )
    mode.add_argument("--preview", action="store_true", help="Render a separate estimated music-only cut")
    mode.add_argument(
        "--final", action="store_true", help="Speak the scripts with local Kokoro and render narrated files"
    )
    mode.add_argument(
        "--narrate", action="store_true", help="Speak the scripts into the clip cache without rendering"
    )
    mode.add_argument(
        "--verify", action="store_true", help="Check existing media with ffprobe, preferring narrated files"
    )
    mode.add_argument("--index", action="store_true", help="Regenerate the gallery from available media")
    parser.add_argument("--episode", type=int, nargs="+", choices=range(1, len(journeys) + 1), metavar="N")
    parser.add_argument(
        "--refresh", action="store_true", help="Rebuild Blender models and recapture source pages"
    )
    try:
        run(parser.parse_args())
    except (RuntimeError, ValueError, FileNotFoundError, subprocess.CalledProcessError) as err:
        sys.exit(str(err))


if __name__ == "__main__":
    main()
