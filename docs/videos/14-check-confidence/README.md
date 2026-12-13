# 14 · Check confidence

See which days are verified, likely or an early look, and why.

**[Music preview](14-check-confidence.preview.mp4) · 05:31.600** · 12 scenes · 805 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:27.350 | [01](slides.html#1) · [Check confidence](script.md#the-journey) | Decide which family outings need another look | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Phone, default |
| 00:27.350–00:52.700 | [02](slides.html#2) · [Three ideas, three labels](script.md#the-journey) | Saturday storytime · Sunday songs · Friday movie night | [Ahead](../../mocks/pages/ahead/default.html) · Desktop, default |
| 00:52.700–01:18.850 | [03](slides.html#3) · [How firm is the forecast?](script.md#the-experience) | The explanation is one action away from the week | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Tablet, default |
| 01:18.850–01:46.600 | [04](slides.html#4) · [What the words mean](script.md#the-experience) | Verified, Likely and Early look describe the evidence for each idea | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Dark phone, default |
| 01:46.600–02:13.150 | [05](slides.html#5) · [Read the bars and words](script.md#design-system) | Three filled bars for Verified, two for Likely, one for Early look | [Confidence meter](../../design-system/components/confidence-meter.html) · Component |
| 02:13.150–02:40.900 | [06](slides.html#6) · [Ask without losing your place](script.md#design-system) | Closing the explanation returns focus to How sure | [Dialog](../../design-system/components/dialog.html) · Component |
| 02:40.900–03:09.850 | [07](slides.html#7) · [Evidence behind each pick](script.md#implementation) | Day offset, age of the check and agreeing source hosts | [Label the leading pick](../../detailed-designs/recommendations/calculate-confidence-labels/diagrams/sequence-label-the-leading-pick.png) · [UML](../../detailed-designs/recommendations/calculate-confidence-labels/diagrams/sequence-label-the-leading-pick.puml) |
| 03:09.850–03:38.400 | [08](slides.html#8) · [Friday is six days away](script.md#implementation) | At 30 hours, two agreeing hosts earn Likely on day six | [Ahead](../../mocks/pages/ahead/month.html) · Desktop, month |
| 03:38.400–04:06.550 | [09](slides.html#9) · [One label for the day](script.md#exceptions) | Use the first ranked pick even if a second has stronger evidence | [Inspect the evidence labels](../../detailed-designs/ahead/explain-forecast-confidence/diagrams/sequence-inspect-the-evidence-labels.png) · [UML](../../detailed-designs/ahead/explain-forecast-confidence/diagrams/sequence-inspect-the-evidence-labels.puml) |
| 04:06.550–04:34.300 | [10](slides.html#10) · [A quiet Monday](script.md#exceptions) | An empty day has no suggestion to rate | [Ahead](../../mocks/pages/ahead/default.html) · Phone, default |
| 04:34.300–05:01.650 | [11](slides.html#11) · [Test the cutoffs](script.md#acceptance) | Day zero through 25 hours · After 48 hours, Early look | [Ahead](../../mocks/pages/ahead/month.html) · Tablet, month |
| 05:01.650–05:31.600 | [12](slides.html#12) · [Know when to check again](script.md#acceptance) | The same outing carries the same evidence across both views | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 9 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-043 · Confidence meter and "How sure?"](../../specs/L2.md#l2-043-confidence-meter-and-how-sure) | [Explain forecast confidence](../../detailed-designs/ahead/explain-forecast-confidence/README.md#requirements) | 1 → [05](slides.html#5) · 2 → [03](slides.html#3) · 3 → [06](slides.html#6) |
| [L2-050 · Confidence labels](../../specs/L2.md#l2-050-confidence-labels) | [Calculate confidence labels](../../detailed-designs/recommendations/calculate-confidence-labels/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [11](slides.html#11) · 3 → [08](slides.html#8) · 4 → [11](slides.html#11) |
| [L2-053 · Day label](../../specs/L2.md#l2-053-day-label) | [Calculate confidence labels](../../detailed-designs/recommendations/calculate-confidence-labels/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [10](slides.html#10) |

Music · [Galaxy](https://pixabay.com/music/beats-lo-fi-hip-hop-galaxy-132921/) by Alex-Productions on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
