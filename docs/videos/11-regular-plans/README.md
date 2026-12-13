# 11 · Regular plans

Add weekly plans during setup or finish without any.

**[Narrated video](11-regular-plans.mp4) · 05:15.467** · 12 scenes · 833 script words

[Slides](slides.html) · [Script](script.md) · [Narration](11-regular-plans.mp3) · [Storyboard](storyboard.tsv)

Local Kokoro-82M narration from Hugging Face · af_heart · No captions

## Run sheet

Narration-based scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:21.841 | [01](slides.html#1) · [Regular plans](script.md#the-journey) | Keep time for lessons and leave the rest of the week open | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Phone, default |
| 00:21.841–00:48.595 | [02](slides.html#2) · [Saturday after ballet](script.md#the-journey) | Ada’s class ends at ten · Storytime begins at eleven | [Today](../../mocks/pages/today/default.html) · Tablet, default |
| 00:48.595–01:13.703 | [03](slides.html#3) · [An open week is welcome](script.md#the-experience) | Add a first plan or finish with an empty schedule | [Setup · Weekly plans](../../mocks/pages/setup-plans/empty.html) · Phone, empty |
| 01:13.703–01:42.115 | [04](slides.html#4) · [Three plans, one week](script.md#the-experience) | Tuesday swimming · Saturday ballet · Sunday Mass | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Desktop, default |
| 01:42.115–02:08.377 | [05](slides.html#5) · [The last setup question](script.md#design-system) | The footer keeps Finish separate from Add a plan | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Detail, default |
| 02:08.377–02:34.151 | [06](slides.html#6) · [Each row has a name](script.md#design-system) | Identify a lesson by weekday, time and participant | [Plan row](../../design-system/components/plan-row.html) · Component |
| 02:34.151–02:59.386 | [07](slides.html#7) · [One lesson at a time](script.md#implementation) | Each confirmed entry belongs to the household | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Tablet, edit |
| 02:59.386–03:27.301 | [08](slides.html#8) · [What Finish saves](script.md#implementation) | An empty answer completes setup and preserves every plan | [Complete the final step](../../detailed-designs/plans/finish-setup-with-plans/diagrams/sequence-complete-the-final-step.png) · [UML](../../detailed-designs/plans/finish-setup-with-plans/diagrams/sequence-complete-the-final-step.puml) |
| 03:27.301–03:52.095 | [09](slides.html#9) · [One request in flight](script.md#exceptions) | Resolve pending edits before the final save | [Setup · Weekly plans](../../mocks/pages/setup-plans/submitting.html) · Dark phone, submitting |
| 03:52.095–04:19.712 | [10](slides.html#10) · [A safe retry](script.md#exceptions) | Keep saved plans and the unfinished draft | [Setup · Weekly plans](../../mocks/pages/setup-plans/error.html) · Phone, error |
| 04:19.712–04:45.081 | [11](slides.html#11) · [A welcome, just once](script.md#acceptance) | An empty schedule also leads straight to Today | [Today message](../../mocks/notifications/today-toast/success.html) · Phone, success |
| 04:45.081–05:15.472 | [12](slides.html#12) · [Room for the day out](script.md#acceptance) | The first picks respect the family’s weekly schedule | [Today](../../mocks/pages/today/default.html) · Desktop, default |

## Requirements and detailed designs

This journey covers 3 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-030 · Plans during setup](../../specs/L2.md#l2-030-plans-during-setup) | [Finish setup with plans](../../detailed-designs/plans/finish-setup-with-plans/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [08](slides.html#8) |

Music · [Beautiful Boom Bap](https://pixabay.com/music/beats-beautiful-boom-bap-113776/) by Music_Unlimited on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
