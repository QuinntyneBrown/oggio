# 25 · Try again

Retry a failed request without starting over.

**[Narrated video](25-try-again.mp4) · 05:15.433** · 12 scenes · 809 script words

[Slides](slides.html) · [Script](script.md) · [Narration](25-try-again.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:25.716 | [01](slides.html#1) · [Try again](script.md#the-journey) | Recover the failed request and keep the family’s progress | [Today](../../mocks/pages/today/error.html) · Phone, error |
| 00:25.716–00:50.046 | [02](slides.html#2) · [A dropped connection](script.md#the-journey) | What can the browser keep while the family is offline? | [Setup · First name](../../mocks/pages/setup-about/error.html) · Desktop, error |
| 00:50.046–01:13.963 | [03](slides.html#3) · [Correct or retry](script.md#the-experience) | Maya’s name is still editable after a failed save | [Setup · First name](../../mocks/pages/setup-about/error.html) · Phone, error |
| 01:13.963–01:37.725 | [04](slides.html#4) · [While the daily check runs](script.md#the-experience) | Placeholders hold space for the outing cards | [Today](../../mocks/pages/today/loading.html) · Phone, loading |
| 01:37.725–02:02.052 | [05](slides.html#5) · [Put the problem beside the form](script.md#design-system) | Keep feedback available until the visitor can act | [Alert](../../design-system/components/alert.html) · Component |
| 02:02.052–02:27.400 | [06](slides.html#6) · [A clear way back](script.md#design-system) | The page explains what failed and how to recover | [Error page](../../design-system/components/error-page.html) · Component |
| 02:27.400–02:54.306 | [07](slides.html#7) · [One request at a time](script.md#implementation) | Keep the draft until the service accepts the answer | [Submit an answer](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.png) · [UML](../../detailed-designs/onboarding/save-and-restore-answers/diagrams/sequence-submit-an-answer.puml) |
| 02:54.306–03:21.799 | [08](slides.html#8) · [Recover outside the guard](script.md#implementation) | The independent page can open without a household check | [Retry startup](../../detailed-designs/experience/recover-from-unavailable-startup/diagrams/sequence-retry-startup.png) · [UML](../../detailed-designs/experience/recover-from-unavailable-startup/diagrams/sequence-retry-startup.puml) |
| 03:21.799–03:50.945 | [09](slides.html#9) · [A rejected answer](script.md#exceptions) | Announce the service’s explanation and preserve the input | [Setup · Who’s at home](../../mocks/pages/setup-about/invalid.html) · Phone, invalid |
| 03:50.945–04:18.881 | [10](slides.html#10) · [A successful check with no picks](script.md#exceptions) | The quiet day shows a real count of listings | [Today](../../mocks/pages/today/empty.html) · Dark phone, empty |
| 04:18.881–04:45.794 | [11](slides.html#11) · [Try a rapid double tap](script.md#acceptance) | One request should produce one transition | [Setup · First name](../../mocks/pages/setup-about/submitting.html) · Tablet, submitting |
| 04:45.794–05:15.438 | [12](slides.html#12) · [Back to the family’s day](script.md#acceptance) | Reload the daily resource while the page stays open | [Retry a failed check](../../detailed-designs/today/handle-quiet-days-and-retries/diagrams/sequence-retry-a-failed-check.png) · [UML](../../detailed-designs/today/handle-quiet-days-and-retries/diagrams/sequence-retry-a-failed-check.puml) |

## Requirements and detailed designs

This journey covers 7 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-010 · Save errors and double submits](../../specs/L2.md#l2-010-save-errors-and-double-submits) | [Save and restore answers](../../detailed-designs/onboarding/save-and-restore-answers/README.md#requirements) | 1 → [09](slides.html#9) · 2 → [07](slides.html#7) · 3 → [03](slides.html#3) · 4 → [11](slides.html#11) |
| [L2-037 · Today loading and error](../../specs/L2.md#l2-037-today-loading-and-error) | [Handle quiet days and retries](../../detailed-designs/today/handle-quiet-days-and-retries/README.md#requirements) | 1 → [04](slides.html#4) · 2 → [12](slides.html#12) |
| [L2-077 · Unavailable](../../specs/L2.md#l2-077-unavailable) | [Recover from unavailable startup](../../detailed-designs/experience/recover-from-unavailable-startup/README.md#requirements) | 1 → [06](slides.html#6) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
