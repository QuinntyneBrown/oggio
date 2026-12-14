"""Offline checks. Nothing is downloaded and no speech model is loaded."""

import io
from pathlib import Path
import re
import subprocess
import tempfile
import unittest
from unittest.mock import patch

from encode import soundtrack, timeline, FFMPEG
from series import Episode, journey_fields, journeys, read, references
import speech


class SeriesTest(unittest.TestCase):
    def test_linking_a_journey_keeps_its_episode_title(self):
        for title in ("Picks adjust", "[Picks adjust](test-plans/picks-adjust.md)"):
            row = f"| {title} | Fit around [plans](plans.md). | L2-044, L2-049 | 100% | 3 |"
            self.assertEqual(
                journey_fields(row), ("Picks adjust", "Fit around [plans](plans.md).", "L2-044, L2-049")
            )

    def test_source_mapping(self):
        episodes = [Episode(n) for n in range(1, len(journeys) + 1)]
        self.assertEqual(len(episodes), 29)
        keys = {(ep.number, key) for ep in episodes for key in ep.ids}
        self.assertEqual(set(references), keys)
        distinct = {key: len(ep.checks[key]) for ep in episodes for key in ep.ids}
        self.assertEqual((len(distinct), sum(distinct.values())), (60, 191))
        for ep in episodes:
            self.assertEqual(ep.title, ep.slides[0].title)
            self.assertEqual(len(ep.speech), len(ep.slides))
            chunks = speech.prepare(ep.speech)
            self.assertTrue(all(0 < len(s) <= speech.MAX_CHARS for scene in chunks for s in scene))

    def test_portable_slides(self):
        for n in range(1, len(journeys) + 1):
            ep = Episode(n)
            html = read(ep.folder / "slides.html")
            self.assertEqual(html.count("<section "), 12)
            self.assertEqual(html.count("data-cue="), 11)
            self.assertNotRegex(html, r'<track|<video|<audio|<iframe|src="https?://')
            for url in re.findall(r'(?:src|href)="([^"]+)"', html):
                self.assertTrue((ep.folder / url).is_file(), url)
            for i, s in enumerate(ep.slides):
                if s.kind == "flow":
                    self.assertGreaterEqual(len(s.diagram()), 2)
                else:
                    suffix = "-3d" if not i or s.kind == "wide" else ""
                    self.assertIn(s.name + suffix + ".png", html)

    def test_frame_accounting(self):
        ep = Episode(1)
        with tempfile.TemporaryDirectory() as tmp:
            ep.cache = Path(tmp)
            for i, s in enumerate(ep.slides):
                for suffix in ["", "-1", "-2"]:
                    (ep.cache / f"{i:02}{suffix}.jpg").touch()
                for j in range(1, 9):
                    (ep.cache / f"swipe-{i}-{j}.jpg").touch()
            lengths = ep.estimate()
            lengths[-1] += 3
            path, frames = timeline(ep, lengths)
            seq = read(path)
            self.assertEqual(seq.count("file 'swipe-"), 88)
            durations = re.findall(r"duration ([\d.]+)", seq)
            self.assertEqual(round(sum(map(float, durations[:-1])) * 30), frames)
            self.assertEqual(frames, round(sum(lengths) * 30))


class AudioTest(unittest.TestCase):
    def test_local_voice_and_cache(self):
        tone = b"\x01\x04\xff\xfb" * speech.RATE
        with (
            tempfile.TemporaryDirectory() as folder,
            patch.object(speech, "CACHE", Path(folder)),
            patch.object(speech, "_speak", return_value=tone) as call,
        ):
            text = speech.prepare(["Hello Oggio."])[0][0]
            self.assertEqual(text, "Hello Ohjeeoh.")
            self.assertEqual(speech._clip(text), tone)
            self.assertEqual(speech._clip(text), tone)
            call.assert_called_once_with(text)
            self.assertEqual(len(list(Path(folder).glob("*.wav"))), 1)

    def test_model_download_is_verified(self):
        with (
            tempfile.TemporaryDirectory() as folder,
            patch.object(speech, "MODELS", Path(folder)),
            patch.object(speech, "urlopen", return_value=io.BytesIO(b"not the model")) as call,
        ):
            with self.assertRaisesRegex(RuntimeError, "Unexpected Hugging Face response"):
                speech._model_file("model.onnx")
            self.assertTrue(call.call_args.args[0].startswith("https://huggingface.co/onnx-community/"))
            self.assertEqual(list(Path(folder).iterdir()), [])

    def test_timing_after_tempo_adjustment(self):
        # Simulate twelve unusually brisk takes. The MP3 and the run sheet must agree.
        tone = speech._ffmpeg(
            "-f", "lavfi", "-i", "sine=f=320:d=23", "-ar", str(speech.RATE), "-f", "s16le", "pipe:1"
        )
        with (
            tempfile.TemporaryDirectory() as tmp,
            patch.object(speech, "CACHE", Path(tmp)),
            patch.object(speech, "_clip", return_value=tone),
        ):
            directory = Path(tmp)
            durations = speech.synthesize(directory, ["One example."] * 12)
            mp3 = directory / (directory.name + ".mp3")
            pcm = speech._ffmpeg("-i", str(mp3), "-f", "s16le", "pipe:1")
            self.assertGreater(sum(durations), 300)
            self.assertAlmostEqual(sum(durations), len(pcm) / (2 * speech.RATE), places=4)

    def test_mix_with_synthetic_fixture(self):
        # Exercise the exact final graph against two short tones. No episode files are written.
        with tempfile.TemporaryDirectory() as tmp:
            ep = Episode(1)
            ep.folder = Path(tmp)
            bed = ep.folder / "bed.mp3"
            voice = ep.folder / (ep.slug + ".mp3")
            for path, hz, duration in [(bed, 200, 9), (voice, 800, 5)]:
                subprocess.run(
                    [
                        FFMPEG,
                        "-v",
                        "error",
                        "-f",
                        "lavfi",
                        "-i",
                        f"sine=f={hz}:d={duration}",
                        "-ac",
                        "2",
                        "-ar",
                        "48000",
                        str(path),
                    ],
                    check=True,
                )
            with patch("encode.track", return_value=(bed, -20)):
                args = soundtrack(ep, False, 8)
                pcm = subprocess.check_output(
                    [
                        FFMPEG,
                        "-v",
                        "error",
                        "-f",
                        "lavfi",
                        "-i",
                        "color=s=16x16:d=8",
                        *args,
                        "-map",
                        "[mix]",
                        "-ar",
                        "48000",
                        "-ac",
                        "2",
                        "-f",
                        "s16le",
                        "-",
                    ]
                )
            self.assertAlmostEqual(len(pcm) / (4 * 48000), 8, places=2)
            self.assertTrue(any(pcm))


if __name__ == "__main__":
    unittest.main()
