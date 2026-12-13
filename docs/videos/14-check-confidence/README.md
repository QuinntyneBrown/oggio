# 14 · Check confidence

See which days are verified, likely or an early look, and why.

**[Narrated video](14-check-confidence.mp4) · 05:15.433** · 12 scenes · 805 script words

[Slides](slides.html) · [Script](script.md) · [Narration](14-check-confidence.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.076 | [01](slides.html#1) · [Check confidence](script.md#the-journey) | Decide which family outings need another look | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Phone, default |
| 00:24.076–00:49.112 | [02](slides.html#2) · [Three ideas, three labels](script.md#the-journey) | Saturday storytime · Sunday songs · Friday movie night | [Ahead](../../mocks/pages/ahead/default.html) · Desktop, default |
| 00:49.112–01:11.412 | [03](slides.html#3) · [How firm is the forecast?](script.md#the-experience) | The explanation is one action away from the week | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Tablet, default |
| 01:11.412–01:37.665 | [04](slides.html#4) · [What the words mean](script.md#the-experience) | Verified, Likely and Early look describe the evidence for each idea | [How sure are we?](../../mocks/dialogs/how-sure/default.html) · Dark phone, default |
| 01:37.665–02:02.984 | [05](slides.html#5) · [Read the bars and words](script.md#design-system) | Three filled bars for Verified, two for Likely, one for Early look | [Confidence meter](../../design-system/components/confidence-meter.html) · Component |
| 02:02.984–02:30.146 | [06](slides.html#6) · [Ask without losing your place](script.md#design-system) | Closing the explanation returns focus to How sure | [Dialog](../../design-system/components/dialog.html) · Component |
| 02:30.146–02:59.071 | [07](slides.html#7) · [Evidence behind each pick](script.md#implementation) | Day offset, age of the check and agreeing source hosts | [Label the leading pick](../../detailed-designs/recommendations/calculate-confidence-labels/diagrams/sequence-label-the-leading-pick.png) · [UML](../../detailed-designs/recommendations/calculate-confidence-labels/diagrams/sequence-label-the-leading-pick.puml) |
| 02:59.071–03:27.009 | [08](slides.html#8) · [Friday is six days away](script.md#implementation) | At 30 hours, two agreeing hosts earn Likely on day six | [Ahead](../../mocks/pages/ahead/month.html) · Desktop, month |
| 03:27.009–03:57.253 | [09](slides.html#9) · [One label for the day](script.md#exceptions) | Use the first ranked pick even if a second has stronger evidence | [Inspect the evidence labels](../../detailed-designs/ahead/explain-forecast-confidence/diagrams/sequence-inspect-the-evidence-labels.png) · [UML](../../detailed-designs/ahead/explain-forecast-confidence/diagrams/sequence-inspect-the-evidence-labels.puml) |
| 03:57.253–04:22.401 | [10](slides.html#10) · [A quiet Monday](script.md#exceptions) | An empty day has no suggestion to rate | [Ahead](../../mocks/pages/ahead/default.html) · Phone, default |
| 04:22.401–04:47.660 | [11](slides.html#11) · [Test the cutoffs](script.md#acceptance) | Day zero through 25 hours · After 48 hours, Early look | [Ahead](../../mocks/pages/ahead/month.html) · Tablet, month |
| 04:47.660–05:15.443 | [12](slides.html#12) · [Know when to check again](script.md#acceptance) | The same outing carries the same evidence across both views | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 9 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-043 · Confidence meter and "How sure?"](../../specs/L2.md#l2-043-confidence-meter-and-how-sure) | [Explain forecast confidence](../../detailed-designs/ahead/explain-forecast-confidence/README.md#requirements) | 1 → [05](slides.html#5) · 2 → [03](slides.html#3) · 3 → [06](slides.html#6) |
| [L2-050 · Confidence labels](../../specs/L2.md#l2-050-confidence-labels) | [Calculate confidence labels](../../detailed-designs/recommendations/calculate-confidence-labels/README.md#requirements) | 1 → [07](slides.html#7) · 2 → [11](slides.html#11) · 3 → [08](slides.html#8) · 4 → [11](slides.html#11) |
| [L2-053 · Day label](../../specs/L2.md#l2-053-day-label) | [Calculate confidence labels](../../detailed-designs/recommendations/calculate-confidence-labels/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [10](slides.html#10) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
