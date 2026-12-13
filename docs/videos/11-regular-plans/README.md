# 11 · Regular plans

Add weekly plans during setup or finish without any.

**[Music preview](11-regular-plans.preview.mp4) · 05:42.800** · 12 scenes · 833 script words

[Slides](slides.html) · [Script](script.md) · [Storyboard](storyboard.tsv)

The full-length preview uses music only. Read the script alongside the preview. Hosted narration uses the af_heart voice of Kokoro-82M on Hugging Face and requires HF_TOKEN with Inference Providers access and available credits. Preview timings assume 150 words per minute plus a short pause between scenes. Final timings follow the recorded voice.

## Run sheet

Estimated scene times include three seconds of music at the end. Select a number to open that slide or a title to read its section of the script.

| Time | Scene | What to look for | Visual source |
|---|---|---|---|
| 00:00.000–00:26.950 | [01](slides.html#1) · [Regular plans](script.md#the-journey) | Keep time for lessons and leave the rest of the week open | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Phone, default |
| 00:26.950–00:55.500 | [02](slides.html#2) · [Saturday after ballet](script.md#the-journey) | Ada’s class ends at ten · Storytime begins at eleven | [Today](../../mocks/pages/today/default.html) · Tablet, default |
| 00:55.500–01:23.250 | [03](slides.html#3) · [An open week is welcome](script.md#the-experience) | Add a first plan or finish with an empty schedule | [Setup · Weekly plans](../../mocks/pages/setup-plans/empty.html) · Phone, empty |
| 01:23.250–01:52.200 | [04](slides.html#4) · [Three plans, one week](script.md#the-experience) | Tuesday swimming · Saturday ballet · Sunday Mass | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Desktop, default |
| 01:52.200–02:21.150 | [05](slides.html#5) · [The last setup question](script.md#design-system) | The footer keeps Finish separate from Add a plan | [Setup · Weekly plans](../../mocks/pages/setup-plans/default.html) · Detail, default |
| 02:21.150–02:49.700 | [06](slides.html#6) · [Each row has a name](script.md#design-system) | Identify a lesson by weekday, time and participant | [Plan row](../../design-system/components/plan-row.html) · Component |
| 02:49.700–03:17.450 | [07](slides.html#7) · [One lesson at a time](script.md#implementation) | Each confirmed entry belongs to the household | [Add or change a plan](../../mocks/dialogs/plan-editor/edit.html) · Tablet, edit |
| 03:17.450–03:46.800 | [08](slides.html#8) · [What Finish saves](script.md#implementation) | An empty answer completes setup and preserves every plan | [Complete the final step](../../detailed-designs/plans/finish-setup-with-plans/diagrams/sequence-complete-the-final-step.png) · [UML](../../detailed-designs/plans/finish-setup-with-plans/diagrams/sequence-complete-the-final-step.puml) |
| 03:46.800–04:13.750 | [09](slides.html#9) · [One request in flight](script.md#exceptions) | Resolve pending edits before the final save | [Setup · Weekly plans](../../mocks/pages/setup-plans/submitting.html) · Dark phone, submitting |
| 04:13.750–04:42.700 | [10](slides.html#10) · [A safe retry](script.md#exceptions) | Keep saved plans and the unfinished draft | [Setup · Weekly plans](../../mocks/pages/setup-plans/error.html) · Phone, error |
| 04:42.700–05:10.450 | [11](slides.html#11) · [A welcome, just once](script.md#acceptance) | An empty schedule also leads straight to Today | [Today message](../../mocks/notifications/today-toast/success.html) · Phone, success |
| 05:10.450–05:42.800 | [12](slides.html#12) · [Room for the day out](script.md#acceptance) | The first picks respect the family’s weekly schedule | [Today](../../mocks/pages/today/default.html) · Desktop, default |

## Requirements and detailed designs

This journey covers 3 acceptance criteria. The last column pairs each numbered criterion with the closest scene. Shared requirements can include cases covered in more depth in another journey.

| Requirement | Detailed design | Criterion → scene |
|---|---|---|
| [L2-030 · Plans during setup](../../specs/L2.md#l2-030-plans-during-setup) | [Finish setup with plans](../../detailed-designs/plans/finish-setup-with-plans/README.md#requirements) | 1 → [03](slides.html#3) · 2 → [04](slides.html#4) · 3 → [08](slides.html#8) |

Music · [Lofi Vibes](https://pixabay.com/music/beautiful-plays-lofi-vibes-113884/) by chill_background on Pixabay

[All journeys](../index.html) · [Design system](../../design-system/index.html) · [Mock gallery](../../mocks/index.html) · [Build instructions](../../../tools/videos/README.md)
