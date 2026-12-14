# Producing the Oggio journey films

[Watch locally](../../docs/videos/index.html) · [Episode directory](../../docs/videos/README.md) · [Journey catalogue](../../docs/journeys.md)

Every numbered directory contains the spoken script, a twelve-scene storyboard, an editable HTML deck, a poster and a guide. Each guide links the requirements and their individual criteria to the closest scenes. The films describe the intended experience for the product delivery team. Shared requirements may span multiple episodes.

Open a deck from disk. Use the left and right arrow keys, tap either side or swipe to navigate. Use `#5` to open slide five and `?play` to advance automatically. The motion respects reduced-motion preferences in the browser. The finished MP4s use swipes. No subtitles or narration text are rendered.

## Build from the repository root

The video tools are isolated from the application. This build uses Python 3.12, Node 24, Chrome with hardware WebGPU, FFmpeg and ffprobe on PATH and Blender 4.5 LTS. Set `BLENDER_PATH` to the executable or extract the portable Windows ZIP from the [Blender archive](https://download.blender.org/release/Blender4.5/) under `docs/videos/.cache/` after verifying its SHA-256 against the published checksum. The tested version is 4.5.17. Blender runs in background mode with factory settings. The build also honours `FFMPEG_PATH` and `FFPROBE_PATH`.

```powershell
npm ci --prefix tools/videos
python -m pip install -r tools/videos/requirements.txt
python tools/videos/build.py --check
python tools/videos/build.py --slides-only --episode 1
python tools/videos/build.py --preview --episode 1
python tools/videos/test_videos.py -v
```

Omit `--episode` to build all 29 in catalogue order. A list such as `--episode 1 7 19` selects specific episodes. The preview is a separately named `.preview.mp4` with instrumental music, estimated at 150 words per minute plus pauses. It contains no narration. Rendering needs the music track in the cache. The offline check needs neither the music nor the speech model.

## Narration and final export

The narrator is [Kokoro-82M](https://huggingface.co/hexgrad/Kokoro-82M) with the `af_heart` voice. It runs on this machine through `kokoro-onnx`. No token, account or credits are needed, and no script text leaves the machine. The first final build downloads the pinned [ONNX export](https://huggingface.co/onnx-community/Kokoro-82M-v1.0-ONNX) from the Hugging Face Hub into `docs/videos/.cache/kokoro/` (about 310 MB) and checks its SHA-256. To skip the download, copy `onnx/model.onnx` and `voices/af_heart.bin` from another checkout as `model.onnx` and `af_heart.bin`.

```powershell
python tools/videos/build.py --narrate
python tools/videos/build.py --final --episode 1
python tools/videos/build.py --final --episode 2 3 4
python tools/videos/build.py --verify
```

Use `python tools/videos/build.py --final` for the full series. `--narrate` speaks the scripts into the clip cache without rendering. It is optional, and several runs on separate episode lists can work at once to use every core. Speech takes about half the running time of the narration on one process. Listen to the first episode to check the pronunciation of Oggio, the family names, pauses and background level. The renderer validates and caches each spoken chunk by text, voice and model revision, assembles the narrator-only MP3, and measures the decoded samples for the scene timings. It adjusts tempo without changing pitch when a take falls outside the target range. The timing manifest stays in the episode cache. The build preserves the preceding completed files.

Final MP4s include the mixed recording and three seconds of music after the narration. The gallery prefers completed narrated files. `--verify` checks the preferred file for every selected journey. Run `--index` after moving files to update playback links. Local MP4s, MP3s, intermediate frames, tools, audio takes and downloaded music are excluded from Git. Keep the episode folders and their assets together when copying the gallery. Include the design system, mocks, specifications and detailed designs to retain the reference links.

## Edit an episode

- Use the title and six chapter headings in the existing script. Each chapter contains two spoken paragraphs. The first seven words of each paragraph must be unique within that episode. Pronunciation changes belong in `pronunciations.json`. Kokoro reads capitals joined by hyphens as letters, so spell a reading in lower case, as in `Ohjeeoh`.
- Each storyboard line has three tab-separated fields in narration order. The first identifies the visual, followed by the headline and a short detail. Keep the title shot as a phone. The mock identifiers come from the [manifest](../../docs/mocks/manifest.json).
- Use `phone:today.one`, `dark:today.one`, `tablet:ahead` or `wide:welcome.resume` for screens. Widths are 360, 768 and 1280 CSS pixels. The mock toolbar is hidden. `focus:today/.pick-mini` captures a specific element.
- A component entry such as `component:dialog@2` captures the second example in the design system. The default variant is the first. A flow entry such as `flow:check-eligibility` selects a detailed design's PlantUML sequence and progressively reveals selected exchanges in order.
- The three criteria tables record the episode number, L2 number and a space-separated scene number for each numbered criterion. Check the mapping after changing a script.
- Rebuild with `--refresh` after changing source HTML, fonts, shared styles or Blender geometry. The build keeps the still frames, three progressive diagram states and eight intermediate swipe frames for each transition under the episode cache. Rebuild from the script and storyboard to preserve changes when regenerating the HTML.
- Review the 1920 × 1080 frames before export. Check that the example matches the intended state, long labels remain readable, and every transition lands at the right moment.

## Production assets

The scene models come from `props.py`. Three.js renders the phone and browser frames, Oggio mark and calendar in WebGPU and generates the 300 ms swipe frames. The build rejects an accidental WebGL fallback. The slide typography uses Fredoka and DM Sans. Their font licences accompany the local font files.

Every episode uses [Beautiful Boom Bap by Music_Unlimited](https://pixabay.com/music/beats-beautiful-boom-bap-113776/), a 93 BPM hip hop instrumental. Pixabay turns away scripted downloads. Save the MP3 from the track page in a browser as `docs/videos/.cache/113776.mp3`. The build checks its hash, crossfades loops, ducks the music during narration and fades the ending. The source link, file hash and measured level are in `encode.py`. The original download stays private in the local cache. Distribute the finished videos under the [Pixabay Content License](https://pixabay.com/service/license-summary/).
