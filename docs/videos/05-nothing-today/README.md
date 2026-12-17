# 05 · Nothing today

Know when nothing nearby fits, with the real number checked and tomorrow's pick.

**[Narrated video](05-nothing-today.mp4) · 05:15.467** · 12 scenes · 851 script words

[Slides](slides.html) · [Script](script.md) · [Narration](05-nothing-today.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:24.161 | [01](slides.html#1) · [Nothing today](script.md#the-journey) | What did Oggio check before suggesting a day at home? | [Today](../../mocks/pages/today/empty.html) · Phone, empty |
| 00:24.161–00:48.025 | [02](slides.html#2) · [Maya’s Saturday](script.md#the-journey) | 14 nearby listings · 25 minutes each way · No suitable outing | [Today](../../mocks/pages/today/empty.html) · Desktop, empty |
| 00:48.025–01:11.421 | [03](slides.html#3) · [An answer for today](script.md#the-experience) | Explain the result in the context of Leo, Ada and ballet | [Today](../../mocks/pages/today/empty.html) · Tablet, empty |
| 01:11.421–01:36.422 | [04](slides.html#4) · [Look ahead to Sunday](script.md#the-experience) | Songs and stories at the Vanier branch after Mass | [Ahead](../../mocks/pages/ahead/default.html) · Phone, default |
| 01:36.422–02:03.975 | [05](slides.html#5) · [The quiet day treatment](script.md#design-system) | A muted mark leaves the emphasis on the message | [Empty state](../../design-system/components/empty-state.html) · Component |
| 02:03.975–02:30.428 | [06](slides.html#6) · [One link to tomorrow](script.md#design-system) | The complete title and reason stay available to screen readers | [Next card](../../design-system/components/next-card.html) · Component |
| 02:30.428–02:56.530 | [07](slides.html#7) · [What counts as checked?](script.md#implementation) | Count distinct local listings within reach before filtering | [Today](../../mocks/pages/today/empty.html) · Dark phone, empty |
| 02:56.530–03:23.794 | [08](slides.html#8) · [Today and tomorrow](script.md#implementation) | Pair the real count with an optional forecast preview | [Report an empty day](../../detailed-designs/today/handle-quiet-days-and-retries/diagrams/sequence-report-an-empty-day.png) · [UML](../../detailed-designs/today/handle-quiet-days-and-retries/diagrams/sequence-report-an-empty-day.puml) |
| 03:23.794–03:50.344 | [09](slides.html#9) · [Keep Sunday in its place](script.md#exceptions) | A Tuesday suggestion cannot fill a gap tomorrow | [Ahead](../../mocks/pages/ahead/default.html) · Desktop, default |
| 03:50.344–04:16.187 | [10](slides.html#10) · [When the check fails](script.md#exceptions) | Offer another attempt without claiming zero results | [Today](../../mocks/pages/today/error.html) · Phone, error |
| 04:16.187–04:46.628 | [11](slides.html#11) · [Wait for the actual count](script.md#acceptance) | Verify the date and distance boundaries with known listings | [Today](../../mocks/pages/today/loading.html) · Phone, loading |
| 04:46.628–05:15.458 | [12](slides.html#12) · [A day the family can plan](script.md#acceptance) | Keep today’s answer even if tomorrow’s preview fails | [Ahead](../../mocks/pages/ahead/default.html) · Tablet, default |

## Requirements and detailed designs

This journey covers 3 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-035 · Nothing today](../../specs/L2.md#l2-035-nothing-today) | [Handle quiet days and retries](../../detailed-designs/today/handle-quiet-days-and-retries/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [11](slides.html#11) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
