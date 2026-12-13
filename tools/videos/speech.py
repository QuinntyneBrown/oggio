"""Kokoro narration from the Hugging Face Hub, spoken on this machine. No token or credits.

All timings come from decoded mono PCM samples.
"""

from array import array
from functools import lru_cache
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile
from urllib.request import urlopen
import wave


ROOT = Path(__file__).resolve().parents[2]
CACHE = ROOT / "docs/videos/.cache/speech"
MODELS = ROOT / "docs/videos/.cache/kokoro"
LEXICON = Path(__file__).with_name("pronunciations.json")
# The public ONNX export of hexgrad/Kokoro-82M, pinned to one revision and checked by SHA-256.
REPO = "onnx-community/Kokoro-82M-v1.0-ONNX"
REVISION = "1939ad2a8e416c0acfeecc08a694d14ef25f2231"
HUB = f"https://huggingface.co/{REPO}/resolve/{REVISION}/"
VOICE = "af_heart"
FILES = {
    "model.onnx": ("onnx/model.onnx", "8fbea51ea711f2af382e88c833d9e288c6dc82ce5e98421ea61c058ce21a34cb"),
    VOICE + ".bin": (
        f"voices/{VOICE}.bin",
        "d583ccff3cdca2f7fae535cb998ac07e9fcb90f09737b9a41fa2734ec44a8f0b",
    ),
}
SPEED = 1.0
RATE = 24000
MAX_CHARS = 240


def _digest(path):
    sha = hashlib.sha256()
    with path.open("rb") as file:
        while block := file.read(1 << 20):
            sha.update(block)
    return sha.hexdigest()


def _model_file(name):
    """Return a verified model file, downloading it from the Hub on first use."""
    source, digest = FILES[name]
    path = MODELS / name
    if not path.exists():
        MODELS.mkdir(parents=True, exist_ok=True)
        part = path.with_name(name + ".part")
        print(f"Downloading {REPO}/{source}", flush=True)
        try:
            with urlopen(HUB + source, timeout=60) as response, part.open("wb") as file:
                while block := response.read(1 << 20):
                    file.write(block)
        except OSError:
            part.unlink(missing_ok=True)
            raise RuntimeError(
                f"Could not download {source} from Hugging Face. Retry, or save it as {path}."
            ) from None
        if _digest(part) != digest:
            part.unlink()
            raise RuntimeError(f"Unexpected Hugging Face response for {source}.")
        part.replace(path)
    return path


@lru_cache(maxsize=1)
def _voice():
    try:
        from kokoro_onnx import Kokoro
        import numpy as np
    except ImportError:
        raise RuntimeError(
            "Install the narrator with python -m pip install -r tools/videos/requirements.txt"
        ) from None
    model, style = _model_file("model.onnx"), _model_file(VOICE + ".bin")
    for path in (model, style):
        if _digest(path) != FILES[path.name][1]:
            raise RuntimeError(f"Checksum differs for {path}. Delete it and run again.")
    # kokoro-onnx reads voices from an .npz. The Hub ships one raw float32 file per voice.
    pack = MODELS / (VOICE + ".npz")
    if not pack.exists():
        np.savez(pack, **{VOICE: np.fromfile(style, dtype=np.float32).reshape(-1, 1, 256)})
    return Kokoro(str(model), str(pack))


def _speak(text):
    """Speak one chunk and return 24 kHz mono 16-bit PCM without the silence at either end."""
    import numpy as np

    samples, rate = _voice().create(text, voice=VOICE, speed=SPEED, lang="en-us")
    if rate != RATE:
        raise RuntimeError(f"Kokoro spoke at {rate} Hz, expected {RATE}.")
    samples = np.asarray(samples, dtype=np.float32).reshape(-1)
    loud = np.flatnonzero(np.abs(samples) > 0.02 * max(1e-9, float(np.abs(samples).max())))
    if len(loud):
        samples = samples[max(0, loud[0] - RATE // 100) : loud[-1] + RATE // 25]
    return (np.clip(samples, -1, 1) * 32767).astype("<i2").tobytes()


def prepare(paragraphs: list[str]) -> list[list[str]]:
    """Apply the spoken lexicon and group complete sentences within each scene, offline."""
    if not paragraphs:
        raise ValueError("No narration scenes supplied.")
    words = json.loads(LEXICON.read_text(encoding="utf-8"))
    pattern = re.compile(r"\b(?:" + "|".join(map(re.escape, words)) + r")\b")
    scenes = []
    for number, paragraph in enumerate(paragraphs, 1):
        text = paragraph.strip().translate(str.maketrans({"’": "'", "“": "", "”": "", "…": "."}))
        text = pattern.sub(lambda match: words[match[0]], text)
        if not text or "\n" in text or not any(c.isalpha() for c in text):
            raise ValueError(f"Expected one spoken paragraph in scene {number}.")
        chunks = []
        for sentence in re.split(r"(?<=[.?!])\s+", text):
            while len(sentence) > MAX_CHARS:
                cut = sentence.rfind(", ", MAX_CHARS // 2, MAX_CHARS + 1)
                cut = cut + 1 if cut >= 0 else sentence.rfind(" ", 1, MAX_CHARS + 1)
                if cut < 1:
                    raise ValueError(f"Word too long in scene {number}.")
                chunks.append(sentence[:cut])
                sentence = sentence[cut:].lstrip()
            if chunks and len(chunks[-1]) + 1 + len(sentence) <= MAX_CHARS:
                chunks[-1] += " " + sentence
            else:
                chunks.append(sentence)
        scenes.append(chunks)
    return scenes


def _ffmpeg(*args, data=None):
    command = [os.getenv("FFMPEG_PATH") or "ffmpeg", "-nostdin", "-v", "error", "-xerror", *args]
    try:
        return subprocess.run(command, input=data, capture_output=True, check=True, timeout=90).stdout
    except FileNotFoundError:
        raise RuntimeError("Install FFmpeg or set FFMPEG_PATH to its executable.") from None
    except (subprocess.CalledProcessError, subprocess.TimeoutExpired):
        raise RuntimeError("FFmpeg could not decode or encode the narration audio.") from None


def _valid(pcm, text):
    # Reject empty, silent and implausibly short responses before publishing a cache entry.
    seconds = len(pcm) / (2 * RATE)
    if not max(0.15, len(text.split()) / 6) <= seconds <= 90 or len(pcm) % 2:
        return False
    samples = array("h", pcm)
    return max(samples) - min(samples) > 128


def _clip(text):
    recipe = json.dumps({"model": REPO, "revision": REVISION, "voice": VOICE, "speed": SPEED, "input": text})
    path = CACHE / (hashlib.sha256(recipe.encode()).hexdigest() + ".wav")
    try:
        with wave.open(str(path), "rb") as wav:
            if (wav.getnchannels(), wav.getsampwidth(), wav.getframerate()) == (1, 2, RATE):
                pcm = wav.readframes(90 * RATE + 1)
                if len(pcm) == 2 * wav.getnframes() and _valid(pcm, text):
                    return pcm
    except (FileNotFoundError, wave.Error, EOFError):
        pass
    pcm = _speak(text)
    if not _valid(pcm, text):
        raise RuntimeError("Kokoro returned silent or incomplete audio for: " + text[:60])
    CACHE.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(dir=CACHE) as directory:
        temp = Path(directory) / path.name
        with wave.open(str(temp), "wb") as wav:
            wav.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
            wav.writeframes(pcm)
        temp.replace(path)
    return pcm


def narrate(paragraphs: list[str]) -> list[bytes]:
    """Speak every scene into the clip cache and return one gapless take per scene."""
    breaks = bytes(2 * round(0.16 * RATE))
    return [breaks.join(_clip(chunk) for chunk in scene) for scene in prepare(paragraphs)]


def synthesize(folder: Path, paragraphs: list[str]) -> list[float]:
    """Write a gapless narration MP3 and return each scene's length including its pauses."""
    clips = narrate(paragraphs)
    pause = bytes(2 * round(0.55 * RATE))
    # Bring very brisk or slow takes inside the episode window without changing pitch.
    seconds = sum(map(len, clips)) / (2 * RATE)
    tempo = seconds / min(572, max(306, seconds))
    if not 0.8 <= tempo <= 1.25:
        raise ValueError("Unexpected speech rate. Check the cached takes before encoding.")
    if tempo != 1:
        clips = [
            _ffmpeg(
                "-f",
                "s16le",
                "-ar",
                str(RATE),
                "-ac",
                "1",
                "-i",
                "pipe:0",
                "-af",
                f"atempo={tempo}",
                "-f",
                "s16le",
                "pipe:1",
                data=clip,
            )
            for clip in clips
        ]
    track = b"".join(clip + pause for clip in clips)
    durations = [(len(clip) + len(pause)) / (2 * RATE) for clip in clips]
    dest = folder / (folder.name + ".mp3")
    with tempfile.TemporaryDirectory(dir=folder) as directory:
        temp = Path(directory) / dest.name
        _ffmpeg(
            "-f",
            "s16le",
            "-ar",
            str(RATE),
            "-ac",
            "1",
            "-i",
            "pipe:0",
            "-c:a",
            "libmp3lame",
            "-b:a",
            "128k",
            str(temp),
            data=track,
        )
        decoded = _ffmpeg("-i", str(temp), "-f", "s16le", "pipe:1")
        # The MP3 decoder may return a sample or two more than was encoded.
        if abs(len(decoded) - len(track)) > 2 * RATE // 200:
            raise RuntimeError("Narration length does not match its scene timings.")
        temp.replace(dest)
    return durations
