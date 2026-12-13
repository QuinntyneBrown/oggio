# 12 · Travel limit

Set car availability and the furthest you’ll travel, from 5 to 60 minutes.

**[Music preview](12-travel-limit.preview.mp4) · 05:37.200** · 12 scenes · 819 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:25.350 | [01](slides.html#1) · [Travel limit](script.md#the-journey) | Set a one-way limit for a walk or a drive | [Setup · How far](../../mocks/pages/setup-travel/default.html) · Phone, default |
| 00:25.350–00:51.500 | [02](slides.html#2) · [Maya’s 25-minute drive](script.md#the-journey) | About ten kilometres each way in the Ottawa example | [Setup · How far](../../mocks/pages/setup-travel/default.html) · Desktop, default |
| 00:51.500–01:18.850 | [03](slides.html#3) · [How does the family travel?](script.md#the-experience) | None uses walking · Either car choice uses driving | [Setup · Cars](../../mocks/pages/setup-cars/default.html) · Tablet, default |
| 01:18.850–01:47.400 | [04](slides.html#4) · [Twenty minutes on foot](script.md#the-experience) | The sentence below the slider follows the chosen time | [Setup · How far](../../mocks/pages/setup-travel/walk.html) · Phone, walk |
| 01:47.400–02:13.950 | [05](slides.html#5) · [One answer for cars](script.md#design-system) | Make the label and the control easy to tap | [Radio group](../../design-system/components/radio-group.html) · Component |
| 02:13.950–02:42.900 | [06](slides.html#6) · [Five minutes per step](script.md#design-system) | From 5 to 60 minutes with the current value spoken aloud | [Slider](../../design-system/components/slider.html) · Component |
| 02:42.900–03:11.050 | [07](slides.html#7) · [From thumb to household](script.md#implementation) | Restore the draft or saved value before using the 25-minute default | [Save a limit](../../detailed-designs/household/configure-travel-limits/diagrams/sequence-save-a-limit.png) · [UML](../../detailed-designs/household/configure-travel-limits/diagrams/sequence-save-a-limit.puml) |
| 03:11.050–03:40.800 | [08](slides.html#8) · [How long is the trip?](script.md#implementation) | Estimate from distance, mode and fixed time, then round up | [Apply the saved limit](../../detailed-designs/household/configure-travel-limits/diagrams/sequence-apply-the-saved-limit.png) · [UML](../../detailed-designs/household/configure-travel-limits/diagrams/sequence-apply-the-saved-limit.puml) |
| 03:40.800–04:09.350 | [09](slides.html#9) · [The hint is approximate](script.md#exceptions) | A rounded 10 km hint can include a trip that takes 26 minutes | [Adjust the range](../../detailed-designs/household/configure-travel-limits/diagrams/sequence-adjust-the-range.png) · [UML](../../detailed-designs/household/configure-travel-limits/diagrams/sequence-adjust-the-range.puml) |
| 04:09.350–04:35.900 | [10](slides.html#10) · [Returning to a saved limit](script.md#exceptions) | Opening the slider leaves the existing allowance intact | [Setup · How far](../../mocks/pages/setup-travel/walk.html) · Dark phone, walk |
| 04:35.900–05:04.850 | [11](slides.html#11) · [Check the exact cutoff](script.md#acceptance) | At a 30-minute limit, a 31-minute trip drops out | [Today](../../mocks/pages/today/default.html) · Tablet, default |
| 05:04.850–05:37.200 | [12](slides.html#12) · [A limit the family can trust](script.md#acceptance) | The saved minutes govern which destinations qualify | [Setup · How far](../../mocks/pages/setup-travel/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 9 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-022 · Cars](../../specs/L2.md#l2-022-cars) | [Configure travel limits](../../detailed-designs/household/configure-travel-limits/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [12](slides.html#12) |
| [L2-023 · Travel limit slider](../../specs/L2.md#l2-023-travel-limit-slider) | [Configure travel limits](../../detailed-designs/household/configure-travel-limits/README.md#requirements) | 1 → [06](slides.html#6) · 2 → [04](slides.html#4) · 3 → [02](slides.html#2) · 4 → [12](slides.html#12) · 5 → [06](slides.html#6) |
| [L2-024 · Travel time model](../../specs/L2.md#l2-024-travel-time-model) | [Configure travel limits](../../detailed-designs/household/configure-travel-limits/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [11](slides.html#11) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
