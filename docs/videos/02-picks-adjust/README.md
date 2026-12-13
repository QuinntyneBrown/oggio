# 02 · Picks adjust

Get outings that leave time for weekly plans, round-trip travel and a buffer around each plan.

**[Narrated video](02-picks-adjust.mp4) · 05:15.433** · 12 scenes · 843 script words

[Slides](slides.html) · [Script](script.md) · [Narration](02-picks-adjust.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.660 | [01](slides.html#1) · [Picks adjust](script.md#the-journey) | Can the family fit storytime in after ballet? | [Plans](../../mocks/pages/plans/default.html) · Phone, default |
| 00:24.660–00:50.263 | [02](slides.html#2) · [An eleven o’clock story](script.md#the-journey) | Leave home six minutes before eleven for storytime | [Today](../../mocks/pages/today/default.html) · Tablet, default |
| 00:50.263–01:16.866 | [03](slides.html#3) · [Where the lesson happens](script.md#the-experience) | The place determines how much time to leave on either side | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Phone, edit |
| 01:16.866–01:42.948 | [04](slides.html#4) · [Leo’s Tuesday swim](script.md#the-experience) | A plan for one person reserves everyone’s time | [Ahead](../../mocks/pages/ahead/default.html) · Desktop, default |
| 01:42.948–02:07.149 | [05](slides.html#5) · [The weekly commitment](script.md#design-system) | The Change button identifies the activity by name | [Plan row](../../design-system/components/plan-row.html) · Component |
| 02:07.149–02:33.958 | [06](slides.html#6) · [After Swimming](script.md#design-system) | The plan tag explains timing · The meter shows confidence | [Day list](../../design-system/components/day-list.html) · Component |
| 02:33.958–03:00.365 | [07](slides.html#7) · [Leave and return](script.md#implementation) | Storytime occupies 57 minutes including the round trip | [Today](../../mocks/pages/today/one.html) · Desktop, one |
| 03:00.365–03:27.835 | [08](slides.html#8) · [Leave room around ballet](script.md#implementation) | A missing or unknown place adds 15 minutes on each side | [Calculate a conflict](../../detailed-designs/recommendations/reserve-time-around-plans/diagrams/sequence-calculate-a-conflict.png) · [UML](../../detailed-designs/recommendations/reserve-time-around-plans/diagrams/sequence-calculate-a-conflict.puml) |
| 03:27.835–03:54.162 | [09](slides.html#9) · [When two trips touch](script.md#exceptions) | Arriving at the boundary works · One minute later overlaps | [Plans](../../mocks/pages/plans/default.html) · Dark phone, default |
| 03:54.162–04:20.438 | [10](slides.html#10) · [A useful filter](script.md#exceptions) | Local day, departure and verification all matter | [Today](../../mocks/pages/today/empty.html) · Phone, empty |
| 04:20.438–04:47.257 | [11](slides.html#11) · [A two o’clock start](script.md#acceptance) | A ten minute trip conflicts with a plan ending at two | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Desktop, edit |
| 04:47.257–05:15.434 | [12](slides.html#12) · [Room for the whole family](script.md#acceptance) | Every suggested outing fits around the full journey | [Ahead](../../mocks/pages/ahead/default.html) · Dark phone, default |

## Requirements and detailed designs

This journey covers 8 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-044 · Exclusion rules](../../specs/L2.md#l2-044-exclusion-rules) | [Filter unsuitable activities](../../detailed-designs/recommendations/filter-unsuitable-activities/README.md#requirements) | 1 → [12](slides.html#12) · 2 → [12](slides.html#12) · 3 → [11](slides.html#11) · 4 → [10](slides.html#10) · 5 → [11](slides.html#11) |
| [L2-049 · Plan buffer and Who goes](../../specs/L2.md#l2-049-plan-buffer-and-who-goes) | [Reserve time around plans](../../detailed-designs/recommendations/reserve-time-around-plans/README.md#requirements) | 1 → [08](slides.html#8) · 2 → [08](slides.html#8) · 3 → [04](slides.html#4) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
