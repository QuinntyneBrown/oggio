# 19 · Month ahead

Preview thirty days on a calendar and open any day.

**[Music preview](19-month-ahead.preview.mp4) · 05:36.800** · 12 scenes · 818 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.950 | [01](slides.html#1) · [Month ahead](script.md#the-journey) | Browse 30 days from today and open any date | [Ahead](../../mocks/pages/ahead/month.html) · Phone, month |
| 00:24.950–00:51.500 | [02](slides.html#2) · [A Friday at the movies](script.md#the-journey) | Compare June’s family movie night with other Fridays | [Ahead](../../mocks/pages/ahead/default.html) · Desktop, default |
| 00:51.500–01:20.050 | [03](slides.html#3) · [A Saturday start](script.md#the-experience) | Five empty spaces align the first date under Saturday | [Ahead](../../mocks/pages/ahead/month.html) · Tablet, month |
| 01:20.050–01:49.000 | [04](slides.html#4) · [Open Friday, then Monday](script.md#the-experience) | The panel shows the selected date and its best available suggestion | [Ahead](../../mocks/pages/ahead/month.html) · Dark phone, month |
| 01:49.000–02:15.950 | [05](slides.html#5) · [Seven days or thirty?](script.md#design-system) | Keep the active range visible above the forecast | [Segmented control](../../design-system/components/segmented-control.html) · Component |
| 02:15.950–02:44.500 | [06](slides.html#6) · [Give each date a voice](script.md#design-system) | Announce the full date and confidence, including No picks | [Day panel](../../design-system/components/day-panel.html) · Component |
| 02:44.500–03:13.450 | [07](slides.html#7) · [One local starting date](script.md#implementation) | Advance by calendar day and retain every quiet date | [Resolve the requested horizon](../../detailed-designs/ahead/retrieve-a-local-forecast/diagrams/sequence-resolve-the-requested-horizon.png) · [UML](../../detailed-designs/ahead/retrieve-a-local-forecast/diagrams/sequence-resolve-the-requested-horizon.puml) |
| 03:13.450–03:40.800 | [08](slides.html#8) · [Tap without reloading](script.md#implementation) | Read the selected entry directly from the loaded forecast | [Select a date](../../detailed-designs/ahead/browse-the-30-day-calendar/diagrams/sequence-select-a-date.png) · [UML](../../detailed-designs/ahead/browse-the-30-day-calendar/diagrams/sequence-select-a-date.puml) |
| 03:40.800–04:09.350 | [09](slides.html#9) · [A late night in Vancouver](script.md#exceptions) | Use the household’s date even when universal time has moved ahead | [Switch to the calendar](../../detailed-designs/ahead/browse-the-30-day-calendar/diagrams/sequence-switch-to-the-calendar.png) · [UML](../../detailed-designs/ahead/browse-the-30-day-calendar/diagrams/sequence-switch-to-the-calendar.puml) |
| 04:09.350–04:37.500 | [10](slides.html#10) · [When the range fails to load](script.md#exceptions) | Retry a failed request and keep quiet days in successful results | [Ahead](../../mocks/pages/ahead/error.html) · Phone, error |
| 04:37.500–05:05.650 | [11](slides.html#11) · [From June into July](script.md#acceptance) | 13 June to 12 July · Thirty selectable dates in order | [Ahead](../../mocks/pages/ahead/month.html) · Desktop, month |
| 05:05.650–05:36.800 | [12](slides.html#12) · [Find the right Friday](script.md#acceptance) | Each date reveals a pick and its confidence or a clear empty state | [Ahead](../../mocks/pages/ahead/month.html) · Phone, month |

## Requirements and detailed designs

This journey covers 4 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-042 · Next 30 days calendar](../../specs/L2.md#l2-042-next-30-days-calendar) | [Browse the 30-day calendar](../../detailed-designs/ahead/browse-the-30-day-calendar/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [06](slides.html#6) · 3 → [04](slides.html#4) · 4 → [05](slides.html#5) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
