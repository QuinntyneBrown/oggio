# 06 · Week ahead

Plan the next seven days with a confidence meter and plan tags.

**[Music preview](06-week-ahead.preview.mp4) · 05:55.600** · 12 scenes · 865 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:30.150 | [01](slides.html#1) · [Week ahead](script.md#the-journey) | Seven local dates show where a family outing might fit | [Ahead](../../mocks/pages/ahead/default.html) · Phone, default |
| 00:30.150–00:58.700 | [02](slides.html#2) · [Saturday through Friday](script.md#the-journey) | After ballet today · A tentative movie night on Friday | [Ahead](../../mocks/pages/ahead/default.html) · Desktop, default |
| 00:58.700–01:27.650 | [03](slides.html#3) · [Start with today](script.md#the-experience) | The week opens first, with thirty days one switch away | [Ahead](../../mocks/pages/ahead/default.html) · Tablet, default |
| 01:27.650–01:57.800 | [04](slides.html#4) · [Monday stays in place](script.md#the-experience) | Leave room for a quiet day between two outings | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |
| 01:57.800–02:26.750 | [05](slides.html#5) · [One row per date](script.md#design-system) | A fixed date column leaves room for titles and plan tags | [Day list](../../design-system/components/day-list.html) · Component |
| 02:26.750–02:56.100 | [06](slides.html#6) · [Three levels of confidence](script.md#design-system) | The words beside the bars explain what each level means | [Confidence meter](../../design-system/components/confidence-meter.html) · Component |
| 02:56.100–03:25.450 | [07](slides.html#7) · [A local calendar](script.md#implementation) | Start from one clock reading in the household’s time zone | [Resolve the requested horizon](../../detailed-designs/ahead/retrieve-a-local-forecast/diagrams/sequence-resolve-the-requested-horizon.png) · [UML](../../detailed-designs/ahead/retrieve-a-local-forecast/diagrams/sequence-resolve-the-requested-horizon.puml) |
| 03:25.450–03:54.800 | [08](slides.html#8) · [Where the tag comes from](script.md#implementation) | The leading pick carries a separate plan title | [Read the weekly list](../../detailed-designs/ahead/display-the-next-week/diagrams/sequence-read-the-weekly-list.png) · [UML](../../detailed-designs/ahead/display-the-next-week/diagrams/sequence-read-the-weekly-list.puml) |
| 03:54.800–04:24.550 | [09](slides.html#9) · [How firm is Sunday?](script.md#exceptions) | Verified, Likely and Early look describe different evidence | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Phone, default |
| 04:24.550–04:53.500 | [10](slides.html#10) · [A quiet week](script.md#exceptions) | Keep the seven dated rows beneath the introduction | [Ahead](../../mocks/pages/ahead/empty.html) · Desktop, empty |
| 04:53.500–05:22.050 | [11](slides.html#11) · [Seven or thirty](script.md#acceptance) | A late night in Vancouver still starts on Vancouver’s date | [Ahead](../../mocks/pages/ahead/month.html) · Phone, month |
| 05:22.050–05:55.600 | [12](slides.html#12) · [A week Maya can read](script.md#acceptance) | See which days look promising and which plans could change | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Tablet, default |

## Requirements and detailed designs

This journey covers 9 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-040 · Forecast API](../../specs/L2.md#l2-040-forecast-api) | [Retrieve a local forecast](../../detailed-designs/ahead/retrieve-a-local-forecast/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [11](slides.html#11) · 3 → [11](slides.html#11) |
| [L2-041 · Next 7 days](../../specs/L2.md#l2-041-next-7-days) | [Display the next week](../../detailed-designs/ahead/display-the-next-week/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [04](slides.html#4) |
| [L2-043 · Confidence meter and "How sure?"](../../specs/L2.md#l2-043-confidence-meter-and-how-sure) | [Explain forecast confidence](../../detailed-designs/ahead/explain-forecast-confidence/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [09](slides.html#9) · 3 → [06](slides.html#6) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
