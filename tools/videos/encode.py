"""Frame-accurate H.264/AAC finishing, with no subtitles or text from the transcript."""

import hashlib
import json
import os
import subprocess

from series import CACHE, write

FPS = 30
FFMPEG = os.getenv("FFMPEG_PATH") or "ffmpeg"
PROBE = os.getenv("FFPROBE_PATH") or "ffprobe"
# One hip hop bed for the series: Beautiful Boom Bap by Music_Unlimited, 92.99 BPM, 2:04.
# Pixabay ID, track page, SHA-256 of the download and its measured integrated loudness.
MUSIC = (
    113776,
    "https://pixabay.com/music/beats-beautiful-boom-bap-113776/",
    "3e59bfe4b04f0c2bedddf890f729fbbaf89bfc9803f6f380cb70bdc1bf972cfd",
    -12.4,
)


def track(number=None):
    """Return the cached music bed. Pixabay turns away scripted downloads, so it is saved by hand."""
    code, page, digest, lufs = MUSIC
    path = CACHE / f"{code}.mp3"
    if not path.exists():
        raise FileNotFoundError(f"Download the MP3 from {page} in a browser and save it as {path}")
    if hashlib.sha256(path.read_bytes()).hexdigest() != digest:
        raise ValueError(f"Music checksum differs for {path}")
    return path, lufs


def timeline(ep, seconds):
    # Work from cumulative sample times to prevent a rounding error at every cut.
    rows = ["ffconcat version 1.0"]

    def add(name, count):
        if count <= 0 or not (ep.cache / name).exists():
            raise ValueError(f"Bad source frame {name} ({count})")
        rows.extend([f"file '{name}'", "option framerate 30", f"duration {count/FPS:.9f}"])

    start = 0
    for i, s in enumerate(ep.slides):
        end = round(sum(seconds[: i + 1]) * FPS)
        hold = end - start
        if i:
            for j in range(1, 9):
                add(f"swipe-{i}-{j}.jpg", 1)
            hold -= 8
        if s.kind == "flow":
            add(f"{i:02}-1.jpg", hold // 3)
            add(f"{i:02}-2.jpg", hold // 3)
            hold -= 2 * (hold // 3)
        add(f"{i:02}.jpg", hold)
        start = end
    # concat needs a last packet to hold the preceding still to its full duration.
    add("11.jpg", 1)
    path = ep.cache / "frames.ffconcat"
    write(path, "\n".join(rows))
    return path, start


def soundtrack(ep, draft, length):
    song, lufs = track(ep.number)
    args = ["-i", str(song)]
    # Six passes cover ten minutes, including a gentle overlap on every repeat.
    filters = ["[1:a]aresample=48000,asplit=6[m0][m1][m2][m3][m4][m5]"]
    last = "m0"
    for i in range(1, 6):
        filters.append(f"[{last}][m{i}]acrossfade=d=3:c1=qsin:c2=qsin[loop{i}]")
        last = f"loop{i}"
    level = (-21 if draft else -33) - lufs
    filters.append(
        f"[{last}]atrim=duration={length},volume={level:.1f}dB,"
        f"afade=in:d=1.2,afade=out:st={length-2.6}:d=2.6[bed]"
    )
    if draft:
        filters.append("[bed]anull[mix]")
    else:
        args += ["-i", str(ep.folder / (ep.slug + ".mp3"))]
        filters.extend(
            [
                f"[2:a]loudnorm=I=-16:TP=-2:LRA=8,aresample=48000,aformat=channel_layouts=stereo,apad=whole_dur={length},asplit[voice][key]",
                "[bed][key]sidechaincompress=threshold=.06:ratio=1.6:attack=18:release=430[lower]",
                "[voice][lower]amix=inputs=2:duration=longest:normalize=0,alimiter=limit=.94:level=false:latency=1[mix]",
            ]
        )
    return [*args, "-filter_complex", ";".join(filters)]


def verify(path, frames=None):
    data = json.loads(
        subprocess.check_output(
            [PROBE, "-v", "error", "-show_streams", "-show_format", "-of", "json", str(path)]
        )
    )
    if [s["codec_name"] for s in data["streams"]] != ["h264", "aac"]:
        raise ValueError(f"Expected only H.264 and AAC in {path}")
    v, a = data["streams"]
    if (v["width"], v["height"], v["avg_frame_rate"], a["channels"]) != (1920, 1080, "30/1", 2):
        raise ValueError(f"Invalid format in {path}")
    duration = float(v["duration"])
    if not 300 <= duration <= 600 or abs(duration - float(a["duration"])) > 0.08:
        raise ValueError(f'Unexpected runtime or audio drift in {path}: {duration}s versus {a["duration"]}s')
    if frames and int(v["nb_frames"]) != frames:
        raise ValueError(f'Expected {frames} frames in {path}, got {v["nb_frames"]}')
    return duration


def encode(ep, seconds, draft):
    path, frames = timeline(ep, seconds)
    length = frames / FPS
    temp = ep.cache / "build.mp4"
    video = ["-c:v", "libx264", "-preset", "ultrafast", "-crf", "16", "-g", "300", "-threads:v", "5"]
    command = [
        FFMPEG,
        "-nostdin",
        "-y",
        "-hide_banner",
        "-loglevel",
        "error",
        "-f",
        "concat",
        "-safe",
        "0",
        "-i",
        str(path),
        *soundtrack(ep, draft, length),
        "-map",
        "0:v:0",
        "-map",
        "[mix]",
        "-vf",
        "scale=in_range=full:out_range=tv:out_color_matrix=bt709,format=yuv420p,fps=30",
        "-colorspace",
        "bt709",
        "-color_primaries",
        "bt709",
        "-color_trc",
        "bt709",
        *video,
        "-c:a",
        "aac",
        "-b:a",
        "160k",
        "-ac",
        "2",
        "-ar",
        "48000",
        "-t",
        str(length),
        "-metadata",
        "title=Oggio · " + ep.title + (" · Music preview" if draft else ""),
        "-movflags",
        "+faststart",
        str(temp),
    ]
    subprocess.run(command, check=True)
    verify(temp, frames)
    temp.replace(ep.video(draft))
    print(f"Published {ep.video(draft).name} ({length:.2f}s)", flush=True)
